"""Run from repository root. No macOS SDK or host-specific ZIP extraction needed."""
from runtime import runtime, root
from pathlib import Path
from PIL import Image
from io import BytesIO
from zipfile import ZipFile, ZIP_DEFLATED
from hashlib import sha256
import plistlib, sys, shutil, struct

source=Path('mac')
stage=root/'mac-test'
art=stage/'assets'
art.mkdir(parents=True,exist_ok=True)
files=[]
def include(src, rel):
    dst=stage/rel
    shutil.copyfile(src,dst)
    files.append(rel)
for name in ('main.cjs','preload.cjs','package.json','index.html','output.html','style.css',
             'desk.js','render.js','library.js','library.cjs','output.js'):
    include(source/name,name)
include('SOURCES.txt','SOURCES.txt')
for name in ('redraw.png','uk11.png','uk12.png','singapore.jpg','bishan.jpg','bukit_timah.jpg','toa_payoh.jpg'):
    include(Path('assets')/name,'assets/'+name)
for name in 'indoor outdoor urban atrium rainforest waterfront heritage garden courtyard civic coastal'.split():
    for variant in ('-uhd','-morning','-night'):
        jpg='assets/'+name+variant+'.jpg'
        include(jpg,jpg)
        thumb=jpg.replace('-uhd','').replace('.jpg','.thumb')
        with Image.open(jpg) as im:
            assert im.size==(5376,3024)
            im.thumbnail((480,270))
            im.save(stage/thumb,'JPEG',quality=87)
        files.append(thumb)
if '--test' in sys.argv:
    include(source/'smoke.cjs','smoke.cjs')
    with ZipFile(runtime('win32-x64')) as z:
        if not (root/'electron/electron.exe').exists():z.extractall(root/'electron')
    sys.exit()
icon=BytesIO()
with Image.open('assets/SPECTRE.ico') as original:
    original.save(icon,format='ICNS')
checks=[]
for arch,cpu in [('arm64',0x100000c),('x64',0x1000007)]:
    dest=root/('SPECTRE-macOS-'+arch+'.zip')
    base='SPECTRE.app/Contents/'
    prefix=base+'Resources/app/'
    with ZipFile(runtime('darwin-'+arch)) as src,ZipFile(dest,'w',ZIP_DEFLATED,compresslevel=3) as z:
        for info in src.infolist():
            if info.filename.endswith('/default_app.asar'):continue
            content=src.read(info)
            info.filename=info.filename.replace('Electron.app/','SPECTRE.app/',1)
            if info.filename==base+'Info.plist':
                p=plistlib.loads(content)
                p.update(CFBundleDisplayName='SPECTRE',CFBundleName='SPECTRE',
                         CFBundleIdentifier='com.kuanrz.spectre',CFBundleShortVersionString='0.12.0',CFBundleVersion='1201')
                content=plistlib.dumps(p)
            elif info.filename.endswith('.app/Contents/Info.plist'):
                p=plistlib.loads(content)
                p['CFBundleExecutable']=Path(info.filename).parents[1].stem
                assert info.filename.removesuffix('Info.plist')+'MacOS/'+p['CFBundleExecutable'] in [n.replace('Electron.app/','SPECTRE.app/',1) for n in src.namelist()]
                label=p['CFBundleExecutable'].replace('Electron','SPECTRE')
                p.update(CFBundleDisplayName=label,CFBundleName=label,CFBundleIdentifier='com.kuanrz.spectre.helper')
                content=plistlib.dumps(p)
            elif info.filename==base+'Resources/electron.icns':
                content=icon.getvalue()
            z.writestr(info,content,compresslevel=3)
        for name in files:z.write(stage/name,prefix+name)
        z.write(source/'START-HERE.txt','START-HERE.txt')
    with ZipFile(dest) as z:
        assert z.testzip() is None
        binary=z.getinfo(base+'MacOS/Electron')
        assert binary.external_attr>>16&0o111 and struct.unpack_from('<II',z.read(binary))==(0xfeedfacf,cpu)
        assert z.getinfo(base+'Frameworks/Electron Framework.framework/Versions/Current').external_attr>>28==10
        for name in files:assert z.read(prefix+name)==(stage/name).read_bytes()
        assert not any('local-packs' in name or 'smoke.cjs' in name for name in z.namelist())
    checks.append(sha256(dest.read_bytes()).hexdigest()+'  '+dest.name)
    print(checks[-1])
(root/'SPECTRE-macOS-SHA256.txt').write_text('\n'.join(checks)+'\n',encoding='ascii')
