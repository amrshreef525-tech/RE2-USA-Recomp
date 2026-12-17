from pathlib import Path
import subprocess,shutil,sys
def apply_video_fix(root,cli,who):
    root=Path(root)
    pc={'Leon':'80031D20','Claire':'80031CEC'}[who]
    cfg=root/'game.toml'
    text=cfg.read_text(encoding="utf-8")
    if 'ntsc-video-ready' not in text:
        text+='''
[[recompiler.patch]]
id = "ntsc-video-ready"
address = "0x'''+pc+'''"
expected = "0x1040FFFF"
replacement = "0x1040FFFA"
note = "Re-read the video completion byte while waiting for the asynchronous decoder."
'''
        cfg.write_text(text,encoding="utf-8")
    tmp=root/'video.toml'
    tmp.write_text(text.replace('out_dir = "generated"','out_dir = "regen"'), encoding='utf-8')
    with (root/'video.log').open('wb') as out:
        subprocess.run([cli,'--config','video.toml'],cwd=root,check=True,stdout=out,stderr=subprocess.STDOUT)
    change=[]
    for f in (root/'regen').glob('*'):
        dst=root/'generated'/f.name
        if f.is_file() and (not dst.exists() or f.read_bytes()!=dst.read_bytes()):
            shutil.copy(f,dst)
            change.append(f.name)
    print('USA video profile:',who,len(change),change[:5],flush=True)
if __name__=='__main__':apply_video_fix(*sys.argv[1:])
