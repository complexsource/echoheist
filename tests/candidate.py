"""Inspect a set of exports without installing them or accessing player accounts."""
import argparse
import gzip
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


def inspect_deployment(web, package, html, assets):
    """Match the shipped, sanitized WebGL build with its export and both Git packs."""
    release = ROOT / "hosting/release"
    index = json.loads((release / "manifest.json").read_text())
    for source, digest in index["rulesSource"].items():
        code = (ROOT / "game/Assets/Runner" / source).read_text(encoding="utf-8")
        require(hashlib.sha256(code.encode()).hexdigest() == digest, f"Gameplay source changed: {source}")
    with zipfile.ZipFile(package) as z:
        names = z.namelist()
        require(len(names) == len(set(names)) and z.testzip() is None, "Duplicate or corrupt deployment entry")
        for name, prefix in (("player", "web/"), ("rules", "runtime/")):
            path = release / (name + ".zip")
            require(summary(path)["sha256"] == index[name], f"Incorrect {name} digest")
            with zipfile.ZipFile(path) as pack:
                require(sorted(pack.namelist()) == sorted(n for n in names if n.startswith(prefix)),
                        f"Unexpected files in {name} pack")
                for member in pack.namelist():
                    require(pack.read(member) == z.read(member), f"Deployment differs from Git pack: {member}")
        # Unity includes the local editor path in diagnostic strings. The only
        # allowed WASM change is the packaging step's length-preserving redaction.
        original = next(item for item in assets if item.endswith(".wasm.unityweb"))
        wasm = gzip.decompress((web / original).read_bytes())
        masked = re.sub(rb'[A-Za-z]:/Users/([^/\x00]+)/(?=AppData/Local/[^/\x00]+/Unity/[^/\x00]+/Editor/Data/il2cpp/libil2cpp/)',
                        lambda m: b'C:/Users/' + b'_' * len(m[1]) + b'/', wasm)
        public = "Build/" + hashlib.md5(masked).hexdigest() + ".wasm.unityweb"
        require(gzip.decompress(z.read("web/" + public)) == masked, "Wrong player binary")
        shell_names = ("offline.js", "game.webmanifest", "runner.css", "runner.js")
        shell = [(web / name).read_text(encoding="utf8").encode() for name in shell_names]
        source = html.replace(original, public)
        template = re.sub(r'(runner\.(?:js|css)\?v=)[\w.-]+', r'\1', source)
        artwork = web / "rooftops.webp"
        shell_inputs = [template.encode(), *shell]
        if artwork.is_file():
            shell_inputs.append(artwork.read_bytes())
        for song in sorted(web.glob("vault-score-*.wav")):
            raw = song.read_bytes()
            require(z.read("web/" + song.name) == raw, "Wrong browser score: " + song.name)
            shell_inputs.append(raw)
        digest = hashlib.sha256(b'\0'.join(shell_inputs)).digest()
        revision = str(int.from_bytes(digest[:8], 'big'))
        expected, count = re.subn(r'(runner\.(?:js|css)\?v=)[\w.-]+',lambda m:m[1]+revision,source)
        require(count==2 and z.read("web/index.html").decode("utf-8")==expected, "Wrong player shell or cache revision")
        if (web / "rooftops.webp").is_file():
            require(z.read("web/rooftops.webp")==(web / "rooftops.webp").read_bytes(),"Wrong loading artwork")
        for item in (assets - {original}) | {"runner.css", "runner.js", "icon.png", "maskable.png",
                                            "game.webmanifest", "offline.js"}:
            exported = shell[shell_names.index(item)] if item in shell_names else (web / item).read_bytes()
            require(z.read("web/" + item) == exported, f"Wrong player asset: {item}")
    return {**summary(package), "player": index["player"], "rules": index["rules"]}


def inspect(root, build, sdk, deployment=None, internal_set=False):
    product = json.loads((ROOT / "hosting/package.json").read_text())["version"]
    results = {"version": product, "build": build}
    web = root / "EchoWeb"
    html = (web / "index.html").read_text(encoding="utf-8-sig")
    require(f"productVersion:'{product}'" in html, "Wrong WebGL player version")
    assets = set(re.findall(r"Build/[a-f0-9]{32}\.(?:loader\.js|(?:framework\.js|data|wasm)\.unityweb)", html))
    require(len(assets) == 4, "Expected four WebGL build assets")
    results["web"] = {name: summary(web / name) for name in sorted(assets | {"index.html", "runner.js", "runner.css", "icon.png", "maskable.png"})}
    if deployment:
        results["deployment"] = inspect_deployment(web, deployment, html, assets)
    xcode = root / "EchoHeist/iOS/Xcode"
    info = plistlib.loads((xcode / "Info.plist").read_bytes())
    if build >= 22:
        require(info.get("UnityNotificationRequestAuthorizationOnAppLaunch") is False,
                "Notification permission interrupts first launch")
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
            if build >= 22:
                require(info.get("UnityNotificationRequestAuthorizationOnAppLaunch") is False,
                        "iPhone binary requests notification permission on launch")
            require(info["CFBundleIdentifier"] == ID and info["CFBundleShortVersionString"] == product and
                    info["CFBundleVersion"] == str(build), "Wrong iOS app identity")
            for binary in (info["CFBundleExecutable"], "Frameworks/UnityFramework.framework/UnityFramework"):
                with z.open(prefix + binary) as f:
                    require(struct.unpack("<II", f.read(8)) == (0xfeedfacf,0x0100000c), "Expected ARM64 iOS executable")
                require((z.getinfo(prefix + binary).external_attr >> 16) & 0o111, "Executable bit missing")
            require(all(prefix + rel not in z.namelist() for rel in ("embedded.mobileprovision","_CodeSignature/CodeResources")),
                    "Unexpected distribution material in unsigned app")
            results["unsignedIPA"] = {**summary(ipa), "sdk":info["DTSDKName"]}
    if internal_set:
        require("androidBundle" in results and "unsignedIPA" in results, "Internal handoff requires both the AAB and IPA")
        require(results["android"]["debugCertificate"] and results["androidBundle"]["debugCertificate"],
                "Unexpected signing identity for an internal test build")
        fingerprint = re.search(r"certificate SHA-256 digest: ([A-Fa-f0-9]{64})", cert)
        bundle_cert = re.search(r"SHA256: ([A-Fa-f0-9:]{95})", owner)
        require(fingerprint and bundle_cert and fingerprint[1].upper() == bundle_cert[1].replace(":", "").upper(),
                "APK and bundle signing certificates differ")
        results["distribution"] = "internal-only"
    return results


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("candidate", type=Path)
    parser.add_argument("--build", type=int, required=True)
    parser.add_argument("--sdk", type=Path, default=Path(os.environ.get("ANDROID_SDK_ROOT", "")))
    parser.add_argument("--deployment", type=Path, help="Compare a deployment ZIP to the Git packs and Unity export")
    parser.add_argument("--internal-set", action="store_true", help="Require a matching debug APK, test AAB and unsigned IPA")
    args = parser.parse_args()
    result = inspect(args.candidate, args.build, args.sdk, args.deployment, args.internal_set)
    if args.deployment:
        print("PASS deployment matches exported player, rules and Git packs")
    (args.candidate / "checked.json").write_text(json.dumps(result, indent=2) + "\n")
    if "unsignedIPA" in result:
        print("PASS unsigned iOS device app", result["unsignedIPA"]["sdk"])
    if "androidBundle" in result:
        print("PASS validated ARM64 App Bundle, debug certificate", result["androidBundle"]["debugCertificate"])
    print("PASS matched web, iOS export and ARM64 APK", result["version"], args.build, "debug certificate", result["android"]["debugCertificate"])
