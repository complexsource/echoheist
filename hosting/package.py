"""Build a clean Hostinger upload from an exported Unity WebGL player and verified gameplay source."""
from pathlib import Path
import argparse, gzip, hashlib, json, re, subprocess, zipfile

base=Path(__file__).resolve().parent
root=base.parent
out=root/'Builds/Hosting17'
out.mkdir(parents=True,exist_ok=True)
args=argparse.ArgumentParser()
args.add_argument('--web',type=Path,default=out/'Web')
args.add_argument('--output',type=Path,default=out/'EchoHeist-Hostinger.zip')
args.add_argument('--sync',action='store_true',help='Refresh the two public binary packs used for Git deployment')
opts=args.parse_args()
web=opts.web.resolve()
runtime=out/'wasm'
subprocess.run(['dotnet','publish',str(base/'verifier'),'-c','Release','-o',str(runtime)],check=True)
subprocess.run(['node',str(base/'bundle.mjs')],check=True,cwd=base)
(runtime/'wwwroot/main.mjs').write_bytes((base/'verifier/main.mjs').read_bytes())
index=(web/'index.html').read_text(encoding='utf-8-sig')
assets=set(re.findall(r"Build/[a-f0-9]{32}\.(?:loader\.js|(?:framework\.js|data|wasm)\.unityweb)",index))
if len(assets)!=4 or 'echoPlayer.boot' not in index:raise ValueError('Export a complete Echo Heist WebGL player first')
# Unity embeds the local editor path in C++ diagnostic strings. Replace only
# those prefixes, keeping their byte length, Unity gzip metadata and asset hash.
wasm=next(n for n in assets if n.endswith('.wasm.unityweb'))
packet=(web/wasm).read_bytes()
raw=gzip.decompress(packet)
redacted=re.sub(rb'[A-Za-z]:/Users/([^/\x00]+)/(?=AppData/Local/[^/\x00]+/Unity/[^/\x00]+/Editor/Data/il2cpp/libil2cpp/)',
                lambda m:b'C:/Users/'+b'_'*len(m[1])+b'/',raw)
if redacted!=raw:
    if packet[3]!=0x18:raise ValueError('Unexpected Unity gzip header')
    header=packet[:packet.index(b'\0',packet.index(b'\0',10)+1)+1]
    packet=header+gzip.compress(redacted,compresslevel=9,mtime=0)[10:]
    if gzip.decompress(packet)!=redacted or len(raw)!=len(redacted):raise ValueError('WASM verification failed')
public_wasm='Build/'+hashlib.md5(redacted).hexdigest()+'.wasm.unityweb'
index=index.replace(wasm,public_wasm)
# One content key for the browser shell. Numeric keys also work with old offline workers.
shell={name:(root/'web/runner'/name).read_text(encoding='utf8').encode()
       for name in ['offline.js','game.webmanifest','runner.css','runner.js']}
template=re.sub(r'(runner\.(?:js|css)\?v=)[\w.-]+', r'\1',index)
digest=hashlib.sha256(b'\0'.join([template.encode(),*shell.values(),(web/'rooftops.webp').read_bytes(),*((web/f'vault-score-{i}.wav').read_bytes() for i in range(1,6))])).digest()
revision=str(int.from_bytes(digest[:8],'big'))
for name in ['runner.js','runner.css']:
    index,count=re.subn(re.escape(name)+r'\?v=[\w.-]+',name+'?v='+revision,index)
    if count!=1:raise ValueError('Missing or duplicate player reference: '+name)
manifest=json.loads((base/'package.json').read_text(encoding='utf-8-sig'))
lock=json.loads((base/'package-lock.json').read_text(encoding='utf-8-sig'))
manifest.pop('devDependencies',None)
manifest.update(main='server.js',scripts={'start':'node server.js'})
lock['packages']={k:v for k,v in lock['packages'].items() if not v.get('dev')}
lock['packages'][''].pop('devDependencies',None)
dest=opts.output.resolve()
dest.parent.mkdir(parents=True,exist_ok=True)
with zipfile.ZipFile(dest.with_suffix('.zip.tmp'),'w',compression=zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    z.writestr('package.json',json.dumps(manifest,indent=2))
    z.writestr('package-lock.json',json.dumps(lock,indent=2))
    for name in ['runtime-files.json','release/country.mmdb.gz',*json.loads((base/'runtime-files.json').read_text())]:
        z.write(base/name,name)
    for path in (runtime/'wwwroot/_framework').iterdir():
        if path.suffix in ['.js','.wasm']:z.write(path,'runtime/wwwroot/_framework/'+path.name)
    z.write(base/'verifier/main.mjs','runtime/wwwroot/main.mjs')
    sdk=Path.home()/'.nuget/packages/microsoft.netcore.app.runtime.mono.browser-wasm'
    for pattern in ['LICENSE.TXT','THIRD-PARTY-NOTICES.TXT']:
        found=sorted(sdk.glob('*/'+pattern))
        if found:z.write(found[-1],'runtime/'+pattern)
    z.writestr('web/index.html',index)
    z.writestr('web/'+public_wasm,packet)
    for name in sorted((assets-{wasm})|{f'vault-score-{i}.wav' for i in range(1,6)}|{'rooftops.webp','icon.png','Barlow-SemiBold.ttf','BarlowCondensed-Bold.ttf','barlow-OFL.txt','barlowcondensed-OFL.txt'}):
        z.write(web/name,'web/'+name)
    for name,data in shell.items():z.writestr('web/'+name,data)
    z.write(web/'maskable.png' if (web/'maskable.png').is_file() else root/'Builds/EchoHeist-1.6.0/Web/maskable.png','web/maskable.png')
with zipfile.ZipFile(dest.with_suffix('.zip.tmp')) as z:
    assert z.testzip() is None
    assert not any(re.search(r'(^|/)(\.env|\.git|node_modules|tests)|\.(log|key|db|pem|pfx|env|sqlite)$',n) for n in z.namelist())
    assert 'runtime/wwwroot/_framework/EchoCheck.wasm' in z.namelist()
dest.with_suffix('.zip.tmp').replace(dest)
print(dest, dest.stat().st_size, 'bytes',hashlib.sha256(dest.read_bytes()).hexdigest())
if opts.sync:
    from sync_release import sync
    sync(dest)
