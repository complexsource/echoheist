"""Check Echo Heist on Windows or export a signed IPA on a provisioned Mac. Never uploads."""
import argparse
import os
from pathlib import Path
import plistlib
import re
import subprocess
import sys
import tempfile

BUNDLE = "com.complexsource.echoheist"
ROOT = Path(__file__).resolve().parents[1]


def check(condition, message):
    if not condition:
        raise SystemExit(message)


def options(team, profile):
    check(re.fullmatch("[A-Z0-9]{10}", team), "Set ECHO_IOS_TEAM_ID to your Apple team ID.")
    check(profile.strip() and not any(ord(c) < 32 for c in profile), "Set ECHO_IOS_PROFILE to the installed App Store profile name.")
    return dict(method="app-store-connect", destination="export", signingStyle="manual",
                signingCertificate="Apple Distribution", teamID=team, manageAppVersionAndBuildNumber=False,
                provisioningProfiles={BUNDLE: profile}, uploadSymbols=True)


def run(*args):
    subprocess.run(args, check=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--xcode", type=Path, default=ROOT / "Builds/EchoHeist/iOS/Xcode")
    parser.add_argument("--export", action="store_true", help="Archive, sign and export using the Mac keychain")
    args = parser.parse_args()
    src = args.xcode.resolve()
    project = src / "Unity-iPhone.xcodeproj"
    check((project / "project.pbxproj").is_file(), "Export the Unity iOS project first.")
    pbx = (project / "project.pbxproj").read_text()
    check(f"PRODUCT_BUNDLE_IDENTIFIER = {BUNDLE};" in pbx, "Incorrect app identifier.")
    check('PROVISIONING_PROFILE_SPECIFIER = "$(PROVISIONING_PROFILE_SPECIFIER_APP)"' in pbx,
          "App-only signing setting missing. Check the Unity export.")
    impact = src / "Libraries/Runner/Plugins/iOS/EchoImpact.mm"
    privacy = src / "UnityFramework/PrivacyInfo.xcprivacy"
    check("EchoImpact.mm" in pbx and impact.is_file() and impact.stat().st_size, "Missing iOS haptics plugin.")
    check("PrivacyInfo.xcprivacy" in pbx and privacy.is_file() and
          plistlib.loads(privacy.read_bytes()).get("NSPrivacyAccessedAPITypes"), "Missing privacy manifest or API reasons.")
    info = plistlib.loads((src / "Info.plist").read_bytes())
    check(info.get("CFBundleIdentifier") in (BUNDLE, "${PRODUCT_BUNDLE_IDENTIFIER}", "$(PRODUCT_BUNDLE_IDENTIFIER)"),
          "Unexpected Info.plist app identity.")
    version, build = info["CFBundleShortVersionString"], info["CFBundleVersion"]
    check(re.fullmatch(r"\d+\.\d+\.\d+", version) and build.isdigit() and int(build) > 0, "Invalid build number.")
    print(f"Validated Unity export for {BUNDLE} {version} ({build}).", flush=True)
    if not args.export:
        print("Configuration check only. No signing or upload.")
        return
    opts = options(os.getenv("ECHO_IOS_TEAM_ID", ""), os.getenv("ECHO_IOS_PROFILE", ""))
    check(sys.platform == "darwin", "Export requires a Mac with Xcode and signing assets installed.")
    sdk = subprocess.check_output(["xcrun", "--sdk", "iphoneos", "--show-sdk-version"], text=True)
    check(int(sdk.split(".")[0]) >= 26, "Select Xcode 26 or newer with the iOS 26 SDK or later.")
    out = ROOT / "Builds/EchoHeist/AppStore" / f"{version}-{build}"
    # Preserve failed export diagnostics without blocking a retry of the same build.
    out.mkdir(parents=True, exist_ok=True)
    out = Path(tempfile.mkdtemp(prefix="export-", dir=out))
    archive = out / "EchoHeist.xcarchive"
    export = out / "ExportOptions.plist"
    export.write_bytes(plistlib.dumps(opts))
    # Unity's app-specific specifier keeps the profile off the UnityFramework target.
    run("xcodebuild", "-project", project, "-scheme", "Unity-iPhone", "-configuration", "Release",
        "-destination", "generic/platform=iOS", "-archivePath", archive, "CODE_SIGN_STYLE=Manual",
        "CODE_SIGN_IDENTITY=Apple Distribution", "DEVELOPMENT_TEAM=" + opts["teamID"],
        "PROVISIONING_PROFILE_SPECIFIER_APP=" + opts["provisioningProfiles"][BUNDLE], "archive")
    run("xcodebuild", "-exportArchive", "-archivePath", archive, "-exportPath", out / "ipa",
        "-exportOptionsPlist", export)
    ipas = list((out / "ipa").glob("*.ipa"))
    check(len(ipas) == 1, "Expected one signed IPA.")
    with tempfile.TemporaryDirectory() as scratch:
        run("ditto", "-x", "-k", ipas[0], scratch)
        app, = (Path(scratch) / "Payload").glob("*.app")
        run("codesign", "--verify", "--deep", "--strict", app)
        metadata = plistlib.loads((app / "Info.plist").read_bytes())
        check(metadata["CFBundleIdentifier"] == BUNDLE and metadata["CFBundleVersion"] == build and
              metadata["CFBundleShortVersionString"] == version, "Unexpected IPA identity or version.")
        profile = plistlib.loads(subprocess.check_output(["security", "cms", "-D", "-i", app / "embedded.mobileprovision"]))
        check(profile.get("Name") == opts["provisioningProfiles"][BUNDLE] and
              profile["Entitlements"].get("application-identifier", "").partition(".")[2] == BUNDLE and
              opts["teamID"] in profile["TeamIdentifier"] and not profile.get("ProvisionsAllDevices")
              and not profile.get("ProvisionedDevices") and not profile["Entitlements"].get("get-task-allow"),
              "Expected an App Store distribution profile.")
    print("Signed IPA verified locally. No upload.", ipas[0])


if __name__ == "__main__":
    main()
