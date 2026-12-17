"""Compile the MIT licensed AMD RCAS and SweetFX passes for this OpenGL 3.3 runtime."""
import hashlib,json,re
from ntsc import edit
def glsl(body):
    return '\n'.join('    '+json.dumps(line+'\n') for line in body.strip().splitlines())+'\n'
def build(v,root):
    if 'RE2_MODS_V5' in v:return v.replace('static int re2mods(void){\n static int fx=', 'static int re2mods(void){\n if(!postfx_active())return 0;\n static int fx=')
    for ln in (root/'sha256.txt').read_text(encoding='utf-8-sig').splitlines():
        expected,f=ln.split()
        if hashlib.sha256((root/f).read_bytes()).hexdigest().upper()!=expected:raise ValueError('Shader checksum: '+f)
    def read(name):return (root/name).read_text(encoding='utf-8-sig')
    fsr=read('GPUOpen-Effects-ffx_fsr1.h')
    rcas=fsr[fsr.index(' void FsrRcasF('):].split('  return;}')[0]+'  return;}'
    assert 'pixB=' in rcas
    rcas=re.sub('//[^\n]*','',rcas)
    # Explicit guarded reciprocal on black and white input. Keep the upstream denoising and range limiting.
    core="""uniform int re2_rcas;
#define AF1 float
#define AF1_ float
#define AF2 vec2
#define AF3 vec3
#define AF4 vec4
#define ASU2 ivec2
#define AU2 uvec2
#define AU4 uvec4
#define AF1_AU1 uintBitsToFloat
#define FSR_RCAS_DENOISE 1
#define FSR_RCAS_LIMIT (0.25-(1.0/16.0))
float AMax3F1(float x,float y,float z){return max(max(x,y),z);}
float AMin3F1(float x,float y,float z){return min(min(x,y),z);}
float ASatF1(float v){return clamp(v,0.,1.);}
float ARcpF1(float v){return abs(v)<1e-6?0.:1./v;}
float APrxMedRcpF1(float v){return ARcpF1(v);}
void FsrRcasInputF(inout float r,inout float g,inout float b){}
vec4 FsrRcasLoadF(ivec2 p){return texelFetch(u_src,clamp(p,ivec2(0),textureSize(u_src,0)-1),0);}
"""+rcas+"""
void main(){
 if(re2_rcas!=0){
   vec3 rgb;
   FsrRcasF(rgb.x,rgb.y,rgb.z,uvec2(gl_FragCoord.xy),uvec4(floatBitsToUint(0.57),0u,0u,0u));
   frag=vec4(clamp(rgb,0.,1.),1.);return;
 }"""
    mark='    "void main(){\\n"\n'
    pos=v.index(mark,v.index('static const char *FS_CAS'))
    v=v[:pos]+glsl(core)+v[pos+len(mark):]
    def sweet(name,begin):
        source=read('CeeJayDK-'+name+'.fx')
        s=source[source.index(begin):].split('return color;')[0]
        return re.sub('//[^\n]*','',s).replace('float3','vec3').replace('lerp(','mix(')
    vib=sweet('Vibrance','float3 coefLuma').replace('mix(luma,','mix(vec3(luma),')
    tech=sweet('Technicolor2','float3 temp =').replace('dot(color, 0.333)','vec3(dot(color, vec3(0.333)))')
    curve=next(line.strip().split('//')[0] for line in read('CeeJayDK-Curves.fx').splitlines() if line.strip().startswith('x = x*x*(3.0'))
    code="""uniform int re2_color;
vec3 re2Vibrance(vec3 color){
 float Vibrance=.155;vec3 VibranceRGBBalance=vec3(1.);
"""+vib+"""
 return color;}
vec3 re2Film(vec3 color){
 vec3 ColorStrength=vec3(.20);float Brightness=1.,Strength=.21,Saturation=.96;
"""+tech+"""
 return color;}
vec3 re2Curves(vec3 color){
 float luma=dot(color,vec3(.212656,.715158,.072186));float x=luma;
 """+curve+"""
 return color+vec3(mix(luma,x,.115)-luma);
}"""
    pos=v.index(mark,v.index('static const char *FS_COMPOSITE'))
    v=v[:pos]+glsl(code)+v[pos:]
    m='    "  if (u_grade1.y > 0.0)'
    pos=v.index(m,pos)
    v=v[:pos]+glsl("""  if((re2_color&1)!=0)c=re2Vibrance(clamp(c,0.,1.));
  if((re2_color&2)!=0)c=re2Curves(clamp(c,0.,1.));
  if((re2_color&4)!=0)c=re2Film(clamp(c,0.,1.));""")+v[pos:]
    mark='static const char *FS_CAS'
    v=v.replace(mark,'''/* RE2_MODS_V5 */
static int re2mods(void){
 if(!postfx_active())return 0;
 static int fx=-1;
 if(fx<0){const char* p=getenv("RE2_FX");fx=p?(atoi(p)&15):7;
 fprintf(stdout,"RE2 FX: RCAS=%d Vibrance=%d Curves=%d Technicolor2=%d\\n",fx&1,(fx>>1)&1,(fx>>2)&1,(fx>>3)&1);}
 return fx;
}
'''+mark)
    v=v.replace('if (s->sharpen > 0.0f &&','if ((s->sharpen > 0.0f || (re2mods()&1)) &&')
    v=v.replace('pass_begin(&s_pp[pp], P_CAS);','pass_begin(&s_pp[pp], P_CAS);\n        f_Uniform1i(U(P_CAS,"re2_rcas"),re2mods()&1);')
    v=v.replace('f_UseProgram(s_prog[P_COMP]);','f_UseProgram(s_prog[P_COMP]);\n    f_Uniform1i(U(P_COMP,"re2_color"),re2mods()>>1);')
    assert v.count('re2mods()')>=3
    return v
def install(rt,local):
    edit(rt/'gpu_gl_postfx.c',lambda v:build(v,local))

    def chain(v):
        if 'int re2_wants_fx' in v:return v
        head='int postfx_chain_wanted(const PostFxSettings *s) {'
        assert v.count(head)==1
        return v.replace(head,head+"""
    static int re2_wants_fx=-1;
    if(re2_wants_fx<0){
        const char *mask=getenv("RE2_FX");
        re2_wants_fx=mask ? (atoi(mask)&15) : 7;
    }
    if(re2_wants_fx)return 1;""")
    edit(rt/'gpu_postfx.c',chain)
