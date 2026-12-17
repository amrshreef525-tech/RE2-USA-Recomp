from ntsc import edit
import shutil
def update(c,rt,local,disc):
    for name in ['re2_sound.h','studio.h','goals.h','loadout.h']:
        shutil.copyfile(local/name,rt/name)
    def before(mark,s):
        nonlocal c
        assert c.count(mark)==1,mark
        c=c.replace(mark,s+'\n    '+mark)
    before('static void sdl_drc_callback(', '#include "re2_sound.h"')
    a='rab_pull(&s_drc, reinterpret_cast<int16_t*>(stream), frames);'
    c=c.replace(a,a+'\n    medalSound::mix(reinterpret_cast<int16_t*>(stream),frames);')
    before('audio_trace_pcm(AUDIO_TAP_HOST, sdl_audio_buf, frames);','medalSound::mix(sdl_audio_buf,frames);')
    before('static int pause_menu_open = 0;', '#include "studio.h"')
    before('if (g_video_scale < 1) g_video_scale = 1;', '''if (!net_cfg.enabled && !g_headless) {
        g_auto_skip_fmv=re2move::setting("RE2_SKIP",0,0,1);
        g_fullscreen=re2move::setting("RE2_FULL",0,0,1);
    }''')
    before('if (!psx_netplay_active() && fntrace_is_game_started()) re2pal::tick();','if (!psx_netplay_active() && !g_headless && fntrace_is_game_started()) studio::tick();')
    before('if (!key_repeat && key==SDLK_F4 && !psx_netplay_active()) {', 'if(!key_repeat && key==SDLK_F10){studio::showKit=!studio::showKit;host_osd_push(studio::showKit?"Inventory summary ON":"Inventory summary OFF",1300);continue;}')
    def extra(v):
        if 're2_overlay(' in v:return v.replace('for(int layer=1;layer<2;layer++)','for(int layer=0;layer<2;layer++)')
        a='static void gl_swap_with_osd(void) {'
        v=v.replace(a,'extern const uint32_t* re2_overlay(int,int*,int*,int*);\n'+a)
        a='margin = 8 * ui;'
        assert v.count(a)==1
        return v.replace(a,a+'''
            for(int layer=0;layer<2;layer++){
                int box[4];
                px=re2_overlay(layer,&ow,&oh,box);
                if(!px) continue;
                int w=ww*3>wh*4?wh*4/3:ww,h=w*3/4;
                int x=(ww-w)/2+w*box[0]/320,y=(wh-h)/2+h*box[1]/240;
                gl_draw_osd_image(px,ow,oh,w*box[2]/320,h*box[3]/240,x,y,ww,wh);
            }''')
    edit(rt/'gpu_gl_renderer.c',extra)
    def sharpen(v):
        if 're2Contour' in v:return v.replace(': k00*(1.-fx-fy)+k10*fx+k01*fy;',': (fx+fy<=1. ? k00*(1.-fx-fy)+k10*fx+k01*fy : k11*(fx+fy-1.)+k10*(1.-fy)+k01*(1.-fx));')
        m='    "    vec3 mean=(k00+k10+k01+k11)*.25;'
        assert v.count(m)==1
        src="""    if(min(min(c10,c01),c11)>0){
      vec3 re2Contour=vec3(.299,.587,.114);
      float diagA=abs(dot(k00-k11,re2Contour));
      float diagB=abs(dot(k10-k01,re2Contour));
      float amount=smoothstep(.045,.21,abs(diagA-diagB))*(v_persp!=0?.63:.43);
      vec3 xy=diagA<diagB ?
        (fx>fy ? k00*(1.-fx)+k10*(fx-fy)+k11*fy : k00*(1.-fy)+k01*(fy-fx)+k11*fx)
        : (fx+fy<=1. ? k00*(1.-fx-fy)+k10*fx+k01*fy : k11*(fx+fy-1.)+k10*(1.-fy)+k01*(1.-fx));
      rgb=mix(rgb,xy,amount);
    }
"""
        import json
        return v.replace(m,'    '+json.dumps(src)+'\n'+m)
    edit(rt/'gpu_gl_renderer.c',sharpen)
    def hd_ui(v):
        if 'studio_sampling' in v:return v.replace('ow==1030||ow==645||ow==1260||ow==800||ow==1480','ow==800')
        a=v.index('static void gl_draw_osd_image(')
        b=v.index('if (s_osd_tw',a)
        t=v[a:b].replace('GL_NEAREST);','studio_sampling);')
        t=t.replace('if (!s_osd_tex)', '''GLint studio_sampling = (ow==800) ? GL_LINEAR : GL_NEAREST;
    if (!s_osd_tex)''')
        return v[:a]+t+v[b:]
    edit(rt/'gpu_gl_renderer.c',hd_ui)
    def pause(v):
        if 'studio_menu(' not in v:return v
        return v[:v.index('    extern int studio_menu(')]+v[v.index('    if (pixels) *pixels = s_panel;'):]
    edit(rt/'psx_pause_menu.c',pause)
    import graphics
    graphics.install(rt,local)
    return c
