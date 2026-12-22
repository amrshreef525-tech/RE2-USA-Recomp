"""Usage: python package.py original-v101.zip [compiled-launcher.exe]"""
from portable import adapt
import hashlib,sys,zipfile,subprocess,os,tempfile,json
from pathlib import Path
root=Path(__file__).resolve().parent
base=Path(sys.argv[1])
if hashlib.sha256(base.read_bytes()).hexdigest()!='8dba126d7e3c350973ab2447f9d8e4abe218456918dcb9ea9f000096cf174c38':
    sys.exit('Expected the original unmodified v1.0.1 Windows ZIP.')
with tempfile.TemporaryDirectory() as td:
    exe=Path(td)/'RE2-Launcher.exe'
    if len(sys.argv)>2:exe=Path(sys.argv[2])
    else:
        csc=Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
        subprocess.run([str(csc),'/define:PORTABLE','/target:winexe','/platform:x64','/optimize+','/codepage:65001','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/out:'+str(exe),str(root/'Launcher.cs'),str(root/'DiscSetup.cs')],check=True)
    files={'START-HERE.txt':root/'START-HERE.txt','RE2-Launcher.exe':exe,'recomplauncher.json':root/'recomplauncher.json','Source/Launcher.cs':root/'Launcher.cs','Source/DiscSetup.cs':root/'DiscSetup.cs','TESTING.txt':root/'TESTING.txt'}
    out=Path('RE2-USA-Recomp-v1.0.2-rc3-Windows-x64.zip')
    with zipfile.ZipFile(base) as old,zipfile.ZipFile(out,'w',zipfile.ZIP_DEFLATED,compresslevel=3) as z:
        for name in old.namelist():
            if name in files:continue
            data=old.read(name)
            if name in ("Tools/framework/main.cpp.obj","Claire/framework/main.cpp.obj"):
                data=adapt(data,1 if name.startswith("Tools") else 2)
            z.writestr(name,data)
        for src in ("dialog.c","prompt_nav.h"):z.write(root/src,"Source/"+src)
        for name,path in files.items():z.write(path,name)
    with zipfile.ZipFile(out) as z:
        assert z.testzip() is None
        manifest=json.loads(z.read('recomplauncher.json'))
        for stage in ['start','prepare']:assert manifest[stage]['program'][0] in z.namelist()
        assert not any(n.startswith(('Saves/','Awards/','Discs/','recompdata/')) for n in z.namelist())
