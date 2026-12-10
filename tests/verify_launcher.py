"""Reject blank launcher art in Android and iOS builds. Requires Pillow."""
import argparse
import io
import plistlib
import struct
import zipfile
import zlib
from pathlib import Path
from PIL import Image

def check(picture):
    rgb = picture.convert("RGB")
    extrema = rgb.getextrema()
    assert all(hi-lo > 65 for lo,hi in extrema), (picture.size,extrema)
    assert len(rgb.getcolors(128) or []) == 0, "Unexpectedly few distinct colors"

def apple_png(raw):
    # Xcode may encode an optimized CgBI PNG. A completely black RGB plane
    # always predicts zero in each RGB channel regardless of the PNG filter.
    if raw[12:16] != b"CgBI":
        check(Image.open(io.BytesIO(raw)))
        return
    pos,blocks=8,[]
    while pos<len(raw):
        size,kind = struct.unpack_from(">I4s",raw,pos)
        part=raw[pos+8:pos+8+size]
        if kind==b'IHDR':
            w,h,bits,mode=struct.unpack_from(">IIBB",part)
        if kind==b'IDAT':
            blocks.append(part)
        pos+=size+12
    pixels=zlib.decompress(b''.join(blocks),-15)
    channels=4 if mode==6 else 3
    stride=channels*w+1
    assert bits==8 and len(pixels)==stride*h
    rgb=[value for i,value in enumerate(pixels) if i%stride and (i%stride-1)%channels<3]
    assert len(set(rgb))>48 and sum(c!=0 for c in rgb)>w*h*.08, "Blank iOS launcher image"

def ios(path):
    if path.is_dir():
        files=list(path.rglob("AppIcon.appiconset/*.png"))
        assert files and max(Image.open(f).width for f in files)>=1024
        for file in files:
            with Image.open(file) as icon:
                assert icon.mode=="RGB" and icon.width==icon.height
                check(icon)
        print("PASS",len(files),"nonblank iOS icon catalog sizes")
        return
    with zipfile.ZipFile(path) as package:
        plist=plistlib.loads(package.read("Payload/EchoHeist.app/Info.plist"))
        assert plist['CFBundleDisplayName']=="Echo Heist" and plist['CFBundleIcons']['CFBundlePrimaryIcon']['CFBundleIconName']=='AppIcon'
        files=[f for f in package.namelist() if '/AppIcon' in f and f.endswith('.png')]
        assert files and 'Payload/EchoHeist.app/Assets.car' in package.namelist()
        for name in files:
            apple_png(package.read(name))
        print("PASS",len(files),"compiled iOS icon PNGs, app catalog and display name")

def android(path):
    with zipfile.ZipFile(path) as package:
        # aapt2 can shorten the names. Inspect every density by image contents.
        found=set()
        for name in package.namelist():
            if not name.startswith(('res/','base/res/')) or not name.endswith(('.webp','.png')):
                continue
            with Image.open(io.BytesIO(package.read(name))) as img:
                if img.width!=img.height or img.width not in (48,72,96,144,192,432):
                    continue
                img=img.convert("RGBA")
                if max(hi-lo for lo,hi in img.convert("RGB").getextrema()) < 100:
                    continue
                lo,hi=img.getchannel("A").getextrema()
                if img.width==432 and lo==0 and hi>=250 and img.convert("RGB").getcolors(256) is None:
                    check(img)
                    found.add("adaptive")
                elif img.width<=192 and img.convert("RGB").getcolors(128) is None:
                    check(img)
                    found.add(img.width)
        assert {48,72,96,144,192,"adaptive"}<=found,found
        print("PASS",path.suffix,"Android launcher densities and transparent adaptive foreground")

if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("paths",type=Path,nargs="+")
    for path in parser.parse_args().paths:
        (android if path.suffix in (".apk",".aab") else ios)(path)
