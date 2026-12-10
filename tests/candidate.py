"""Inspect a set of exports without installing them or accessing player accounts."""
import argparse
import hashlib
import json
import os
import plistlib
import re
import subprocess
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
    return results


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("candidate", type=Path)
    parser.add_argument("--build", type=int, required=True)
    parser.add_argument("--sdk", type=Path, default=Path(os.environ.get("ANDROID_SDK_ROOT", "")))
    args = parser.parse_args()
    result = inspect(args.candidate, args.build, args.sdk)
    (args.candidate / "checked.json").write_text(json.dumps(result, indent=2) + "\n")
    print("PASS matched web, iOS export and ARM64 APK", result["version"], args.build, "debug certificate", result["android"]["debugCertificate"])
