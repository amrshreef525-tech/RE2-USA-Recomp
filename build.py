"""Offline builder for the two exact US NTSC dumps. No disc data is distributed."""
import sys,os,shutil,subprocess,zipfile,hashlib,datetime
from pathlib import Path
from video import apply_video_fix
from integrate import patch_game
kit=Path(__file__).resolve().parent
source=Path(os.environ.get('RE2_SOURCE',kit/'Discs')).resolve()
tools=Path(os.environ.get('RE2_TOOLS',r'C:\Recomp Library\crash2recomp'))
tc=Path(sys.executable).parent.parent
cli=tools/'recompiler'
def run(args,wd,log):
    with (wd/log).open('wb') as file:
        p=subprocess.run(args,cwd=wd,stdout=file,stderr=subprocess.STDOUT)
    if p.returncode: raise RuntimeError('Build failed. See '+str(wd/log))
def unpack(root,i,person):
    name='Resident Evil 2 (USA) (Disc %d)'%i
    out=root/'Discs'/person
    out.mkdir(parents=True,exist_ok=True)
    with zipfile.ZipFile(source/(name+'.zip')) as archive:
        expected={name+' (Track 1).bin':(0x940c0934 if i==1 else 0x943d695e),
                  name+' (Track 2).bin':0x7976083e, name+'.cue':(0x8139e98b if i==1 else 0xd7590ad1)}
        if len(archive.infolist())!=3 or {a.filename:a.CRC for a in archive.infolist()}!=expected:
            raise ValueError('Disc does not match US NTSC edition: '+name)
        for f in expected: archive.extract(f,out)
    return out/(name+'.cue')
def compilegame(d,person,stage=True):
    key=('1cd618bc4390db4bd60735b0db1e91534f6134ede56fae454eb580be2aa686ef' if person=='Leon' else
         '2800c21f6a468cf030af75703b952062d8dc98c20753c8f8735558764f2f6814')
    if hashlib.sha256(next((d/'input').glob('SLUS*')).read_bytes()).hexdigest()!=key:
        raise ValueError('Unexpected PS1 executable for '+person)
    if stage:apply_video_fix(d,cli/'libexec/psxrecomp-game.exe',person)
    patch_game(d,person)
    if stage:
        run(['cmake','-S',d,'-B',d/'build','-G','Ninja','-DCMAKE_BUILD_TYPE=Release',
            '-DCMAKE_C_FLAGS_RELEASE=-O2 -DNDEBUG','-DCMAKE_CXX_FLAGS_RELEASE=-O2 -DNDEBUG',
            '-DPSX_RECOMP_UI=OFF','-DPSX_DEPS_OFFLINE=ON','-DPSX_DEBUG_TOOLS=OFF',
            '-DPSX_NETPLAY=OFF','-DPSX_ENABLE_VULKAN=OFF','-DPSX_STATIC_RUNTIME=ON',
            '-DSDL3_DIR='+str(tc/'deps/lib/cmake/SDL3'),'-DZLIB_ROOT='+str(tc/'deps')],d,'configure.log')
    run(['cmake','--build',d/'build','--target','psx-runtime','--parallel',str(min(9,os.cpu_count() or 2))],d,'compile.log')
def install(root,d,i,person):
    out=root/person
    out.mkdir(exist_ok=True)
    for f in ('openbios.bin','OpenBIOS.LICENSE'):
        (out/'bios').mkdir(exist_ok=True)
        shutil.copy2(d/'build/bios'/f,out/'bios'/f)
    shutil.copy2(next((d/'build').glob('RE2*.exe')),out/('RE2-'+person+'.exe'))
    cfg=(d/'game.toml').read_text(encoding='utf-8')
    cue=next((root/'Discs'/person).glob('*.cue'))
    a=cfg.split('[recompiler]')[0].split('disc = "')[0]
    b=cfg.split('disc = "',1)[1].split('"',1)[1].split('[recompiler]')[0]
    txt=a+'disc = "../Discs/'+person+'/'+cue.name+'"'+b
    txt+='[recompiler]'+cfg.split('[recompiler]')[1].split('[runtime]')[0]
    txt+='[runtime]\nwindow_title = "Resident Evil 2  /  '+person+'  /  USA"\nmemcard_dir = "../Saves"\nbios_hle = false\noverlay_cache = true\n\n[video]\nrenderer = "opengl"\n'
    (out/'game.toml').write_text(txt,encoding='utf-8')
    lic=root/'Licenses'
    lic.mkdir(exist_ok=True)
    for f in ['LICENSE','THIRD_PARTY_ATTRIBUTION.md']:
        shutil.copyfile(d/'psxrecomp'/f,lic/f)
    shutil.copytree(d/'psxrecomp/runtime/licenses',lic,dirs_exist_ok=True)
    shutil.copyfile(d/'build/bios/OpenBIOS.LICENSE',lic/'OpenBIOS.LICENSE')
    print('Ready:',out,flush=True)
def build_launcher(root,work):
    csc=Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
    run([csc,'/nologo','/platform:x64','/target:winexe','/optimize+','/codepage:65001',
         '/out:'+str(root/'RE2-Launcher.exe'),kit/'Launcher.cs'],work,'launcher.log')
    run(['clang','-O2','-shared','-s',kit/'Pad.c','-I'+str(tc/'deps/include'),
         tc/'deps/lib/libSDL3.a','-lkernel32','-luser32','-lgdi32','-lwinmm','-limm32',
         '-lole32','-loleaut32','-lversion','-luuid','-ladvapi32','-lsetupapi','-lshell32',
         '-ldinput8','-o',root/'RE2-Pad.dll'],work,'pad.log')
    for f in ['Guide.txt','SDL3-LICENSE.txt','PSXRecomp-LICENSE.txt']:
        shutil.copy2(kit/f,root/f)
    (root/'Media').mkdir(exist_ok=True)
    shutil.copy2(kit/'HD.png',root/'Media/HD.png')
    fx=root/'Mods/Graphics'
    fx.mkdir(parents=True,exist_ok=True)
    for f in ['sha256.txt','SOURCES.txt','GPUOpen-Effects-ffx_fsr1.h','GPUOpen-Effects-license.txt',
              'CeeJayDK-LICENSE','CeeJayDK-Curves.fx','CeeJayDK-Technicolor2.fx','CeeJayDK-Vibrance.fx']:
        shutil.copy2(kit/f,fx/f)
def main():
    os.environ['PATH']=str(tc/'bin')+os.pathsep+str(tc/'python')+os.pathsep+os.environ['PATH']
    os.environ.update(CC='clang',CXX='clang++',ZLIB_ROOT=str(tc/'deps'),SDL3_DIR=str(tc/'deps/lib/cmake/SDL3'))
    existing=len(sys.argv)==4 and sys.argv[1]=='--finish'
    if existing:
        root,work=map(lambda d:Path(d).resolve(),sys.argv[2:])
    else:
        home=kit
        if not (cli/'psxrecomp.exe').exists(): raise FileNotFoundError(cli/'psxrecomp.exe')
        missing=[f'Resident Evil 2 (USA) (Disc {i}).zip' for i in (1,2) if not (source/f'Resident Evil 2 (USA) (Disc {i}).zip').is_file()]
        if missing: raise FileNotFoundError('Place both disc archives in Discs or drag their folder onto Rebuild.cmd. Missing: '+', '.join(missing))
        root=home/'Play'
        if root.exists():root=home/('Play-'+datetime.datetime.now().strftime('%Y%m%d-%H%M%S'))
        root.mkdir()
        work=home/('Build-'+root.name)
        work.mkdir()
    (root/'Saves').mkdir(exist_ok=True)
    for i,person in enumerate(('Leon','Claire'),1):
        d=work/person
        print('Disc',i,person,flush=True)
        if not existing:
            cue=unpack(root,i,person)
            run([cli/'psxrecomp.exe','build','--disc',cue,'--bios',cli/'framework/bios/openbios.bin','--output',d,'--name','RE2 USA - '+person],work,person+'.log')
        compilegame(d,person,not existing)
        install(root,d,i,person)
    build_launcher(root,work)
    print('Open',root/'RE2-Launcher.exe')
if __name__=='__main__':main()
