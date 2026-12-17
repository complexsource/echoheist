"""Select only compiled game resources for a Git release. No environment files or data."""
from pathlib import Path
import hashlib,json,zipfile

def sync(package):
    base=Path(__file__).resolve().parent
    release=base/'release'
    release.mkdir(exist_ok=True)
    sha=lambda data:hashlib.sha256(data).hexdigest()
    manifest={'rulesSource':{}}
    for name in ['RunnerGame.cs','Districts.cs','Foundry.cs','Sentinels.cs','Gardens.cs','CampaignBook.cs','ProfileJournal.cs','Passage.cs','Vaults.cs','HeistRules.cs','HeistProfile.cs']:
        text=(base.parent/'game/Assets/Runner'/name).read_text(encoding='utf8')
        manifest['rulesSource'][name]=sha(text.encode())
    with zipfile.ZipFile(package) as source:
        for pack,prefix in [('player','web/'),('rules','runtime/')]:
            path=release/(pack+'.zip')
            names=sorted(n for n in source.namelist() if n.startswith(prefix))
            if not names:raise ValueError('No '+pack+' files')
            with zipfile.ZipFile(path,'w') as target:
                for name in names:
                    if '..' in name or '\\' in name:raise ValueError('Unexpected archive path')
                    info=zipfile.ZipInfo(name)
                    info.compress_type=zipfile.ZIP_DEFLATED
                    target.writestr(info,source.read(name))
            manifest[pack]=sha(path.read_bytes())
            print(pack,len(names),path.stat().st_size)
    (release/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf8')
