from pathlib import Path
import shutil,sys
from ntsc import timer,clock,edit

def once(s,a,b):
    if s.count(a)!=1: raise ValueError('Different runtime version: '+a[:56])
    return s.replace(a,b)
def patch_game(root,name):
    root=Path(root)
    local=Path(__file__).resolve().parent
    rt=root/'psxrecomp/runtime/src'
    src=rt/'main.cpp'
    original=root/'base-main.cpp'
    if not original.exists(): shutil.copy(src,original)
    c=clock(original.read_bytes().decode('latin1'))
    c=once(c,'freeze_heartbeat_start("psx-runtime");',
        'if (std::getenv("RE2_DIAGNOSTICS")) freeze_heartbeat_start("psx-runtime");')
    disc={'Leon':1,'Claire':2}[name]
    shutil.copyfile(local/'re2_assists.h',rt/'re2_assists.h')
    h='#define RE2_DISC %d\n#include "re2_assists.h"\n'%disc
    c=once(c,'static int pause_menu_open = 0;',h+'static int pause_menu_open = 0;')
    start=c.index('extern "C" int crash2_cheat_lives_enabled(void);')
    end=c.index('/* Index order must match',start)
    c=c[:start]+c[end:]
    c=c.replace('crash2_cheat_lives_enabled()', 're2pal::healthEnabled').replace('crash2_cheat_aku_level()', 're2pal::stock')
    c=once(c,'crash2_cheat_set_lives(!re2pal::healthEnabled);','re2pal::healthEnabled=!re2pal::healthEnabled;')
    c=once(c,'crash2_cheat_set_aku(i);','re2pal::setStock(i);')
    c=c.replace('menu_prefs_note(MENU_PREF_LIVES);','').replace('menu_prefs_note(MENU_PREF_AKU);','')
    c=c.replace('"off", "keep_masks", "no_damage"','"off", "ammo", "ink", "both"')
    c=c.replace('cheat_infinite_lives','health_lock').replace('cheat_aku_aku','supplies')
    mark='if (key == SDLK_ESCAPE && psx_netplay_active()) {'
    c=once(c,mark,'if (!key_repeat && !psx_netplay_active() && re2pal::onKey(key)) continue;\n                '+mark)
    mark='if (!g_headless) update_controller_rumble();'
    active='if (!psx_netplay_active() && fntrace_is_game_started()) re2pal::tick();\n    '
    c=once(c,mark,active+mark)
    mark='savestate_configure(memcard_dir.string().c_str(),'
    c=once(c,mark,'''const auto re2_state_path=memcard_dir / "'''+name+'''";
        { std::error_code err; std::filesystem::create_directories(re2_state_path,err); }
        savestate_configure(re2_state_path.string().c_str(),''')
    from modern import enhance
    c=enhance(c,rt,local,disc)
    from expansion import update
    c=update(c,rt,local,disc)
    shutil.copyfile(local/'re2_disc_retry.h',rt/'re2_disc_retry.h')
    c=once(c,'#include "re2_assists.h"','#include "re2_assists.h"\n#include "re2_disc_retry.h"')
    c=once(c,active.strip(),'if (!psx_netplay_active() && fntrace_is_game_started() && !pause_menu_open) re2disc::watch.tick();\n    '+active.strip())
    src.write_bytes(c.encode('latin1'))
    edit(rt/'interrupts.c',timer)
    header=rt.parent/'include/psx_pause_menu.h'
    edit(header,lambda v:v.replace('PSX_PAUSE_AKU_COUNT    3','PSX_PAUSE_AKU_COUNT    4'))
    def menu(v):
        for a,b in [
            ('"KEEP 99 LIVES", "AKU AKU"','"HEALTH LOCK", "SUPPLIES"'),
            ('"OFF", "KEEP 2 MASKS", "NO DAMAGE"','"OFF", "AMMO", "INK", "AMMO + INK"'),
            ('LIVES STAY AT 99. THE COUNT IS SAVED TO YOUR MEMORY CARD.','F1   RESTORE HEALTH WHILE THE PLAYER IS ALIVE.'),
            ('KEEP 2 MASKS ALWAYS ABSORBS A HIT. NO DAMAGE KEEPS CRASH INVINCIBLE.','F2   HOLD LOADED AMMO.   F3   REFILL INK RIBBONS YOU CARRY.'),
            ('"ASSISTS"','"CHEATS"'),('0xFFF07E1E','0xFFFF7177'),
            ('"PAUSED"','"RE2 / '+name.upper()+'"'),
            ('"CHANGES HERE RESET ON NEXT LAUNCH"','"F1 HEALTH   F2 AMMO   F3 INK RIBBONS"')]:
            v=v.replace(a,b)
        assert '"HEALTH LOCK"' in v and '"AMMO + INK"' in v
        from modern import restyle
        return restyle(v)
    edit(rt/'psx_pause_menu.c',menu)
if __name__=='__main__':
    patch_game(sys.argv[1],sys.argv[2])
