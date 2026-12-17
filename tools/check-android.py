"""Local Android release gate. Never signs, installs or uploads anything."""
import argparse, hashlib, os, re, struct, subprocess, zipfile
from xml.etree import ElementTree
from pathlib import Path

def require(value, message):
    if not value: raise ValueError(message)

def check_libs(path):
    count=0
    with zipfile.ZipFile(path) as z:
        require(z.testzip() is None and len(z.namelist())==len(set(z.namelist())), "Bad archive")
        for name in z.namelist():
            if "/arm64-v8a/" not in name or not name.endswith(".so"): continue
            data=z.read(name)
            require(data[:6]==b"\x7fELF\x02\x01" and struct.unpack_from("<H",data,18)[0]==183,name)
            ph=struct.unpack_from("<Q",data,32)[0]
            stride,total=struct.unpack_from("<HH",data,54)
            loads=0
            for j in range(total):
                kind,_,offset,addr,_,_,_,align=struct.unpack_from("<IIQQQQQQ",data,ph+j*stride)
                if kind!=1: continue
                loads+=1
                require(align>=16384 and (offset-addr)%16384==0,"16 KB incompatible PT_LOAD in "+name)
            require(loads,name)
            count+=1
    require(count,"No arm64 libraries")
    print(path.name,count,"ARM64 libraries passed ELF segment checks",hashlib.sha256(path.read_bytes()).hexdigest())

def command(*args):
    return subprocess.run(args,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,check=True).stdout

if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("apk",type=Path)
    parser.add_argument("aab",type=Path)
    parser.add_argument("--android",type=Path,required=True,help="Unity AndroidPlayer module")
    parser.add_argument("--build",type=int,required=True)
    parser.add_argument("--test",action="store_true",help="Test key only")
    args=parser.parse_args()
    bt=args.android/"SDK/build-tools/36.0.0"
    java=args.android/"OpenJDK/bin"
    ext=".exe" if os.name=="nt" else ""
    for path in (args.apk,args.aab):check_libs(path)
    data=command(bt/("aapt"+ext),"dump","badging",args.apk)
    require(f"package: name='com.complexsource.echoheist' versionCode='{args.build}' versionName='1.0.0'" in data, "Wrong package")
    target=int(re.search(r"targetSdkVersion:'(\d+)'",data)[1])
    require(target>=36 and 'application-debuggable' not in data,"Incorrect SDK or debuggable player")
    bundletool=next((args.android/"Tools").glob("bundletool-all-*.jar"))
    def bundle(*params):
        return command(java/("java"+ext),"-jar",bundletool,*params,"--bundle="+str(args.aab))
    bundle("validate")
    manifest=ElementTree.fromstring(bundle("dump","manifest"))
    android="{http://schemas.android.com/apk/res/android}"
    require(manifest.get("package")=="com.complexsource.echoheist" and
            manifest.get(android+"versionName")=="1.0.0" and
            manifest.get(android+"versionCode")==str(args.build),"Wrong AAB identity")
    require(manifest.find("uses-sdk").get(android+"targetSdkVersion")==str(target) and
            manifest.find("application").get(android+"debuggable","false")=="false","Incorrect AAB SDK or debuggable app")
    require("PAGE_ALIGNMENT_16K" in bundle("dump","config"),"AAB 16 KB packaging")
    command(bt/("zipalign"+ext),"-c","-P","16","4",args.apk)
    sig=command(java/("java"+ext),"-jar",bt/"lib/apksigner.jar","verify","--verbose","--print-certs",args.apk)
    require('Verified using v2 scheme (APK Signature Scheme v2): true' in sig or 'Verified using v3 scheme (APK Signature Scheme v3): true' in sig,"APK signature")
    jar=command(java/("jarsigner"+ext),"-J-Duser.language=en","-verify",args.aab)
    require("jar verified." in jar and 'unsigned entries' not in jar,"Bundle signature")
    cert=command(java/("keytool"+ext),"-J-Duser.language=en","-printcert","-jarfile",args.aab)
    sha=re.search(r'SHA256:\s*([\dA-F:]+)',cert)[1].replace(':','').lower()
    if args.test:
        require("Android Debug" in cert and sha in sig.lower(),"Test certificate mismatch")
    else:
        approved=os.environ.get("ECHO_UPLOAD_SHA256","").replace(":","").lower()
        require(approved==sha and "Android Debug" not in cert,"Missing or unapproved upload certificate")
    print("PASS APK package, signature, 16 KB ZIP alignment, target",target,"and AAB identity, SDK, 16 KB config and signature",
          "TEST ONLY" if args.test else "upload key verified, Play checks pending")
