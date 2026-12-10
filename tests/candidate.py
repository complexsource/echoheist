"""Inspect a set of exports without installing them or accessing player accounts."""
import argparse
import hashlib
import json
import os
import plistlib
import re
import subprocess
import struct
from xml.etree import ElementTree
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ID = "com.complexsource.echoheist"


def require(ok, why):
    if not ok:
        raise ValueError(why)


def summary(path):
    return {"bytes": path.stat().st_size, "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}


def inspect(root, build, sdk):
    product = json.loads((ROOT / "hosting/package.json").read_text())["version"]
    results = {"version": product, "build": build}
    web = root / "EchoWeb"
    html = (web / "index.html").read_text(encoding="utf-8-sig")
    require(f"productVersion:'{product}'" in html, "Wrong WebGL player version")
    assets = set(re.findall(r"Build/[a-f0-9]{32}\.(?:loader\.js|(?:framework\.js|data|wasm)\.unityweb)", html))
    require(len(assets) == 4, "Expected four WebGL build assets")
    results["web"] = {name: summary(web / name) for name in sorted(assets | {"index.html", "runner.js", "runner.css", "icon.png", "maskable.png"})}
    xcode = root / "EchoHeist/iOS/Xcode"
    info = plistlib.loads((xcode / "Info.plist").read_bytes())
    project = xcode / "Unity-iPhone.xcodeproj/project.pbxproj"
    require(info["CFBundleShortVersionString"] == product and str(info["CFBundleVersion"]) == str(build), "Wrong iOS version")
    require(ID in project.read_text() and "Security.framework" in project.read_text(), "Unexpected iOS target")
    require(set(info["UISupportedInterfaceOrientations"]) == {"UIInterfaceOrientationLandscapeRight", "UIInterfaceOrientationLandscapeLeft"}, "Wrong iPhone orientation")
    results["iosExport"] = summary(project)
    apk = root / "EchoHeist/Android/EchoHeist.apk"
    tools = sorted((sdk / "build-tools").glob("*/aapt.exe"), key=lambda t: tuple(int(x) for x in re.findall(r"\d+",t.parent.name)))[-1].parent
    env = {**os.environ, "JAVA_HOME": str(sdk.parent / "OpenJDK")}
    def output(*args):
        return subprocess.check_output(args, env=env, text=True, errors="replace").strip()
    meta = output(tools / "aapt.exe", "dump", "badging", apk)
    require(f"name='{ID}' versionCode='{build}' versionName='{product}'" in meta, "Wrong Android identity")
    require("application-debuggable" not in meta, "Debug mode enabled")
    with zipfile.ZipFile(apk) as z:
        require("lib/arm64-v8a/libil2cpp.so" in z.namelist() and z.testzip() is None, "Missing ARM64 or corrupt APK")
    cert = output(sdk.parent / "OpenJDK/bin/java.exe", "-jar", tools / "lib/apksigner.jar", "verify", "--print-certs", apk)
    results["android"] = {**summary(apk), "debugCertificate": "CN=Android Debug" in cert}
    bundle = root / "EchoHeist/AndroidBundle/EchoHeist-test.aab"
    if bundle.is_file():
        jars = sorted((sdk.parent / "Tools").glob("bundletool-all-*.jar"))
        require(jars, "Unity's bundletool is missing")
        java = sdk.parent / "OpenJDK/bin"
        cmd = [java / "java.exe", "-jar", jars[-1]]
        output(*cmd, "validate", "--bundle=" + str(bundle))
        manifest = ElementTree.fromstring(output(*cmd, "dump", "manifest", "--bundle=" + str(bundle)))
        android = "{http://schemas.android.com/apk/res/android}"
        require(manifest.get("package") == ID and manifest.get(android + "versionName") == product and
                manifest.get(android + "versionCode") == str(build), "Wrong Android App Bundle identity")
        require(manifest.find("application").get(android + "debuggable", "false") == "false", "Debug mode enabled in bundle")
        with zipfile.ZipFile(bundle) as z:
            require("base/lib/arm64-v8a/libil2cpp.so" in z.namelist() and z.testzip() is None, "Bad ARM64 bundle")
        signature = output(java / "jarsigner.exe", "-J-Duser.language=en", "-verify", bundle)
        require("jar verified." in signature.lower(), "Bundle signature was not verified")
        owner = output(java / "keytool.exe", "-printcert", "-jarfile", bundle)
        results["androidBundle"] = {**summary(bundle), "debugCertificate": "CN=Android Debug" in owner}
    ipa = root / f"EchoHeist/iOS/EchoHeist-{product}-build{build}-unsigned.ipa"
    if ipa.is_file():
        with zipfile.ZipFile(ipa) as z:
            paths = [p for p in z.namelist() if re.fullmatch(r"Payload/[^/]+[.]app/Info[.]plist",p)]
            require(len(paths)==1 and z.testzip() is None, "Bad iOS payload")
            prefix = paths[0][:-len("Info.plist")]
            info = plistlib.loads(z.read(paths[0]))
            require(info["CFBundleIdentifier"] == ID and info["CFBundleShortVersionString"] == product and
                    info["CFBundleVersion"] == str(build), "Wrong iOS app identity")
            for binary in (info["CFBundleExecutable"], "Frameworks/UnityFramework.framework/UnityFramework"):
                with z.open(prefix + binary) as f:
                    require(struct.unpack("<II", f.read(8)) == (0xfeedfacf,0x0100000c), "Expected ARM64 iOS executable")
                require((z.getinfo(prefix + binary).external_attr >> 16) & 0o111, "Executable bit missing")
            require(all(prefix + rel not in z.namelist() for rel in ("embedded.mobileprovision","_CodeSignature/CodeResources")),
                    "Unexpected distribution material in unsigned app")
            results["unsignedIPA"] = {**summary(ipa), "sdk":info["DTSDKName"]}
    return results


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("candidate", type=Path)
    parser.add_argument("--build", type=int, required=True)
    parser.add_argument("--sdk", type=Path, default=Path(os.environ.get("ANDROID_SDK_ROOT", "")))
    args = parser.parse_args()
    result = inspect(args.candidate, args.build, args.sdk)
    (args.candidate / "checked.json").write_text(json.dumps(result, indent=2) + "\n")
    if "unsignedIPA" in result:
        print("PASS unsigned iOS device app", result["unsignedIPA"]["sdk"])
    if "androidBundle" in result:
        print("PASS validated ARM64 App Bundle, debug certificate", result["androidBundle"]["debugCertificate"])
    print("PASS matched web, iOS export and ARM64 APK", result["version"], args.build, "debug certificate", result["android"]["debugCertificate"])
