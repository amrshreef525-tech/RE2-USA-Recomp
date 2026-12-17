import json
flow="""#version 330
in vec2 v_uv; uniform sampler2D a,b; out vec4 frag;
const vec2 stepUV=vec2(1./320.,1./240.);
float distAt(vec2 p,vec2 d){
 vec2 o=stepUV*d*.5;
 vec3 diff=abs(textureLod(a,p-o,0.).rgb-textureLod(b,p+o,0.).rgb);
 return dot(diff,vec3(.28,.52,.2));
}
float cost(vec2 d){
 vec2 u=vec2(2.,1.)*stepUV,v=vec2(-1.,2.)*stepUV;
 return (distAt(v_uv,d)*2.+distAt(v_uv+u,d)+distAt(v_uv-u,d)+distAt(v_uv+v,d)+distAt(v_uv-v,d))/6.+.001*length(d);
}
void main(){
 float base=cost(vec2(0)), best=base;
 vec2 dir=vec2(0);
 if(base>.014){
  for(int j=0;j<3;j++){
   vec2 center=dir;
   float stride=j==0?4.:j==1?2.:1.;
   for(int t=0;t<9;t++){
    if(t==4)continue;
    vec2 cand=center+stride*vec2(t%3-1,t/3-1);
    float e=cost(cand);
    if(e<best){best=e;dir=cand;}
   }
  }
 }
 float confidence=smoothstep(.10,.65,(base-best)/max(.001,base))*(1.-smoothstep(.06,.16,best));
 frag=vec4(dir/16.+.5,confidence,1.);
}"""
mix="""#version 330
in vec2 v_uv;uniform sampler2D u_prev,u_curr,motion;
uniform int u_blend_mode; uniform float u_alpha; out vec4 frag;
void main(){
 vec4 p=texture(u_prev,v_uv), q=texture(u_curr,v_uv);
 float t=u_alpha;
 vec3 delta=abs(p.rgb-q.rgb);
 float change=max(max(delta.x,delta.y),delta.z);
 vec4 fallback=mix(p,q,mix(t,step(.5,t),smoothstep(.09,.31,change)));
 if(u_blend_mode==0 || change<.008){frag=fallback;return;}
 vec3 field=texture(motion,v_uv).rgb;
 vec2 d=(field.xy-.5)*16./vec2(320,240);
 vec4 l=texture(u_prev,v_uv-d*t),r=texture(u_curr,v_uv+d*(1.-t));
 float w=field.z*(1.-smoothstep(.08,.42,length(l.rgb-r.rgb)));
 frag=mix(fallback,mix(l,r,t),w);
}"""
def modify(s):
    if 're2FlowProgram' in s:return cadence(s)
    i=s.index('static const char *INTERP_FS =')
    j=s.index('";',i)+2
    s=s[:i]+'''static GLuint re2FlowProgram,re2Motion,re2MotionFbo;
static const char *RE2_FLOW='''+json.dumps(flow)+';\nstatic const char *INTERP_FS='+json.dumps(mix)+';\n'+s[j:]
    s=s.replace('glGenTextures(3, s_interp_tex);','''re2FlowProgram=build_program(PRESENT_VS,RE2_FLOW);
            if(re2FlowProgram){
                re2Motion=make_tex(GL_RGBA8,160,120,GL_RGBA,GL_UNSIGNED_BYTE);
                glTexParameteri(GL_TEXTURE_2D,GL_TEXTURE_MIN_FILTER,GL_LINEAR);
                glTexParameteri(GL_TEXTURE_2D,GL_TEXTURE_MAG_FILTER,GL_LINEAR);
                if(!make_fbo(&re2MotionFbo,re2Motion,0))re2FlowProgram=0;
            }
            fprintf(stdout,"RE2 motion estimation available=%d\\n",!!re2FlowProgram);
            glGenTextures(3, s_interp_tex);''')
    s=s.replace('s_interp_captures++;','''if(re2FlowProgram && s_interp_blend_mode){
        p_glBindFramebuffer(PSXGL_FRAMEBUFFER,re2MotionFbo);
        glDisable(GL_SCISSOR_TEST);glDisable(GL_BLEND);glDisable(GL_STENCIL_TEST);
        glDisable(GL_DEPTH_TEST);glColorMask(GL_TRUE,GL_TRUE,GL_TRUE,GL_TRUE);
        glViewport(0,0,160,120);
        p_glUseProgram(re2FlowProgram);
        for(int k=0;k<2;k++){
            p_glActiveTexture(PSXGL_TEXTURE0+k);
            glBindTexture(GL_TEXTURE_2D,s_interp_tex[k?s_interp_cur:s_interp_prev]);
            glTexParameteri(GL_TEXTURE_2D,GL_TEXTURE_MIN_FILTER,GL_LINEAR);
            glTexParameteri(GL_TEXTURE_2D,GL_TEXTURE_MAG_FILTER,GL_LINEAR);
            p_glUniform1i(p_glGetUniformLocation(re2FlowProgram,k?"b":"a"),k);
        }
        image_uv_rect(p_glGetUniformLocation(re2FlowProgram,"u_uv_rect"),0.f,1.f,1.f,0.f);
        p_glBindVertexArray(s_present_vao);
        glDrawArrays(GL_TRIANGLES,0,3);
        p_glBindVertexArray(0);p_glUseProgram(0);
        p_glBindFramebuffer(PSXGL_FRAMEBUFFER,0);
        p_glActiveTexture(PSXGL_TEXTURE0);
    }
    s_interp_captures++;''')
    s=s.replace('p_glUniform1i(s_interp_uBlendMode, s_interp_blend_mode);','''p_glActiveTexture(PSXGL_TEXTURE0+2);
    glBindTexture(GL_TEXTURE_2D,re2Motion);
    p_glUniform1i(p_glGetUniformLocation(s_interp_prog,"motion"),2);
    p_glUniform1i(s_interp_uBlendMode, re2FlowProgram && s_interp_blend_mode);''')
    s=s.replace('p_glUniform1i(s_uDedither, postfx_dedither_active());','p_glUniform1i(s_uDedither, s_tb_filter || postfx_dedither_active());')
    s=s.replace('    float stpf =','    vec3 mean=(k00+k10+k01+k11)*.25;\\n"\\n    "    if(min(min(c10,c01),c11)>0) rgb=clamp(rgb+clamp((rgb-mean)*.24,vec3(-.045),vec3(.045)),0.,1.);\\n"\\n    "    float stpf ='.replace('"\\n','"\n'))
    return cadence(s)

def cadence(s):
    if 're2Phase' in s:return s
    s=s.replace('static GLuint re2FlowProgram','static int re2Phase;\nstatic GLuint re2FlowProgram')
    s=s.replace('    int dst = 0;\n    if (s_interp_valid == 1)', '''    /* NTSC rooms hold a new rendered frame for two fields. Span the
       whole interval instead of generating a burst followed by a hold. */
    if (s_interp_valid==2 && re2FlowProgram && s_interp_blend_mode &&
        source_path==GL_PRES_VRAM && w==320 && (h==240 || h==256)) {
        if (re2Phase==1) {
            re2Phase=2;
            s_interp_captures++;
            return 1;
        }
        re2Phase=1;
    } else re2Phase=0;
    int dst = 0;
    if (s_interp_valid == 1)''')
    assert 're2Phase=2' in s
    return s.replace('interp_draw_quad(alpha, lx, ly, lw, lh);','interp_draw_quad(re2Phase ? (alpha+re2Phase-1)*0.5f : alpha, lx, ly, lw, lh);')
