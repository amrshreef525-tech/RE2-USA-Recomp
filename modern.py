import shutil
from ntsc import edit
def enhance(c,rt,local,disc):
    def before(key,s):
        nonlocal c
        if c.count(key)!=1:raise ValueError('Incompatible controller or renderer: '+key)
        c=c.replace(key,s+'\n    '+key)
    shutil.copyfile(local/'steering.h',rt/'steering.h')
    shutil.copyfile(local/'prompt_nav.h',rt/'prompt_nav.h')
    before("static void sample_pad_into_sio(int override) {",'#define RE2_DISC %d\n#include "steering.h"'%disc)
    c=c.replace('if (!capture_pad_slot(s, &pad)) continue;  /* no device in this port */',
                'if (!capture_pad_slot(s, &pad)) continue;\n        if(s==0 && !psx_netplay_active()) re2move::sample(pad);')
    assert c.count('re2move::sample(pad)')==1
    before('psx_event_step_conservative_env_init();','''player_device[0]="auto";
    player_mode[0]=PSXRecompV4::PAD_MODE_DIGITAL;
    player_deadzone[0]=re2move::dead;''')
    before('static int pause_menu_open = 0;', '''extern "C" void re2_panel_info(char* dst,int len) {
    std::snprintf(dst,len,"%dX  %dHZ  F4 %s",g_video_scale,
       g_frame_interpolation?g_frame_interpolation_fps:60,
       re2move::modern?"FREE":"CLASSIC");
}''')
    before('if (!key_repeat && !psx_netplay_active() && re2pal::onKey(key)) continue;','''if (!key_repeat && key==SDLK_F4 && !psx_netplay_active()) {
                    re2move::engaged=false;re2move::modern=!re2move::modern;
                    host_osd_push(re2move::modern?"Movement: camera relative":"Movement: classic",1800);
                    continue;
                }''')
    before('if (g_video_scale < 1) g_video_scale = 1;', '''if (!net_cfg.enabled && !g_headless && g_video_renderer==1) {
        using re2move::setting;
        g_video_scale=setting("RE2_SCALE",5,1,9);
        g_video_texfilter=setting("RE2_FILTER",0,0,1);
        g_video_aa=setting("RE2_SMOOTH",1,0,1);
        g_fullscreen=setting("RE2_FULL",0,0,1);
        int fps=setting("RE2_FPS",60,60,144);
        g_frame_interpolation=(fps>60);
        g_frame_interpolation_fps=fps>60 ? fps:0;
        g_frame_interpolation_blend=setting("RE2_FLOW",1,0,1);
        g_video_vsync=0;
        if(setting("RE2_WIN",0,0,1) && !g_fullscreen){
            g_video_win_w=960;g_video_win_h=720;
            g_video_win_h_explicit=g_video_win_w_explicit=true;
        }
    }''')
    c=c.replace('if (g_video_scale > SW_MAX_INTERNAL_SCALE)', 'if (g_video_renderer!=1 && g_video_scale > SW_MAX_INTERNAL_SCALE)')
    def gl(t):
        t=t.replace('#define GL_MAX_INTERNAL_SCALE 8','#define GL_MAX_INTERNAL_SCALE 9')
        if 'const int re2_requested' not in t:
            t=t.replace('s_scale = s_req_scale;', '''s_scale = s_req_scale;
    const int re2_requested = s_scale;
    GLint re2_tex=0, re2_rb=0;
    glGetIntegerv(GL_MAX_TEXTURE_SIZE,&re2_tex);
    glGetIntegerv(PSXGL_MAX_RENDERBUFFER_SIZE,&re2_rb);
    while(s_scale>1 && ((re2_tex>0 && VRAM_W*s_scale>re2_tex) ||
                       (re2_rb>0 && VRAM_W*s_scale>re2_rb))) --s_scale;
    if(s_scale!=re2_requested) fprintf(stdout,"RE2: internal scale limited to %dx by GPU.\\n",s_scale);''')
        return t.replace('PSXGL_MAX_RENDERBUFFER_SIZE,&re2_rb','0x84E8 /* GL_MAX_RENDERBUFFER_SIZE */,&re2_rb')
    from motion import modify
    edit(rt/'gpu_gl_renderer.c',lambda s:modify(gl(s)))
    return c

def restyle(v):
    if 're2_panel_info' in v:return credit(v)
    v=v.replace('static void rasterize_panel(void)\n{','extern void re2_panel_info(char *dst,int len);\nstatic void rasterize_panel(void)\n{')
    v=v.replace('snprintf(buf, sizeof(buf), "%s: RESUME", key[0] ? key : "HOME");','re2_panel_info(buf,64);')
    v=v.replace('buf, PM_SOFT, 1);','buf, 0xFF69DDB0u, 1);')
    v=v.replace('0xFF2B2830u','0xFF4A232Du').replace('0xFF191D27u','0xFF1B1D25u')
    v=v.replace('stroke_rect(s_panel, PM_ROWS_X, y, PM_ROWS_W, PM_ROW_H, edge);',
        '''if(sel) fill_rect(s_panel, PM_ROWS_X, y, 4, PM_ROW_H, edge);''')
    v=v.replace('draw_text(dst, x + 5, y + 5, "X", 0xFF5FA8FFu, 1);','draw_text(dst, x + 5, y + 5, "A", 0xFF69DDB0u, 1);')
    i=v.index('fill_disc(dst, x + 9, y + 9, 6, 0xFFFF6B6Bu);')
    j=v.index('break;',i)
    v=v[:i]+'draw_text(dst, x + 5, y + 5, "B", 0xFFFF7177u, 1);\n        '+v[j:]
    v=v.replace('F1 HEALTH   F2 AMMO   F3 INK RIBBONS','F1 HEALTH   F2 AMMO   F3 INK   HOME RESUME')
    assert 're2_panel_info(buf,64)' in v
    return credit(v)

def credit(v):
    if 'RECOMP BY AMR SHREEF' not in v:
        key='draw_note(s_panel, PM_ROWS_X + 2, PM_NOTE_Y, row_note(s_selected), PM_SOFT);'
        assert key in v
        v=v.replace(key,'draw_text_r(s_panel,PM_W-PM_ROWS_X, s_caption_y[0]+2,"RECOMP BY AMR SHREEF",PM_SOFT,1);\n    '+key)
    return v
