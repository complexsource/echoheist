"""Isolated, incremental Unity builds. Never switch the user's open project or publish a build."""
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import time

ROOT = Path(__file__).resolve().parents[1]
CACHE = ROOT / "Builds/PhonePreview"
WORK = CACHE / "work"
WEB = ROOT / "web/runner"
LOG = CACHE / "unity.log"
LAST = CACHE / "player"
VERSION = (ROOT / "game/ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
BASE = ("index.html", "icon.png", "maskable.png", "BarlowCondensed-Bold.ttf", "Barlow-SemiBold.ttf",
        "barlow-OFL.txt", "barlowcondensed-OFL.txt")
SHELL = ("runner.css", "runner.js", "game.webmanifest", "rooftops.webp", *(f"vault-score-{i}.wav" for i in range(1,6)))


def editor():
    configured = os.getenv("UNITY_EDITOR")
    paths = [Path(configured)] if configured else [
        Path(os.environ["LOCALAPPDATA"]) / "ReactorZero/Unity" / VERSION / "Editor/Unity.exe",
        Path(os.environ["ProgramFiles"]) / "Unity/Hub/Editor" / VERSION / "Editor/Unity.exe"]
    for exe in paths:
        if exe.is_file() and (exe.parent / "Data/PlaybackEngines/WebGLSupport/UnityEditor.WebGL.Extensions.dll").is_file():
            return exe
    raise RuntimeError(f"Unity {VERSION} with Web Build Support is required. Set UNITY_EDITOR to Unity.exe.")


def inputs():
    # A cheap metadata scan runs while idle. Hash contents only on a change.
    paths = {}
    for folder in ("Assets", "Packages", "ProjectSettings"):
        for path in (ROOT / "game" / folder).rglob("*"):
            if path.is_file() and not path.name.endswith(("~", ".tmp", ".swp")):
                stat = path.stat()
                paths[path.relative_to(ROOT).as_posix()] = (stat.st_size, stat.st_mtime_ns)
    return paths


def digest(files):
    sha = hashlib.sha256()
    for name in sorted(files):
        sha.update(name.encode() + b"\0")
        sha.update(hashlib.sha256((ROOT / name).read_bytes()).digest())
    return sha.hexdigest()


def player(folder):
    html = (folder / "index.html").read_text(encoding="utf-8-sig")
    assets = re.findall(r"'(Build/[a-f0-9]{32}\.(?:loader\.js|(?:framework\.js|data|wasm)\.unityweb))'", html)
    if len(set(assets)) != 4 or "window.echoPlayer.boot(" not in html:
        raise ValueError("Missing Echo Heist WebGL output")
    result = {name: (folder / name).read_bytes() for name in (*BASE, *assets)}
    if not all(result.values()):
        raise ValueError("Empty file in player")
    return result


def guard(path):
    # A junction or symbolic link must never redirect generated writes into source.
    if path.resolve() != path.absolute():
        raise ValueError("Unexpected link in preview build path")


def sync(files):
    guard(WORK)
    for root in (WORK / "game", WORK / "web", WORK / "Builds", LAST, LOG):
        guard(root)
    # Only delete obsolete inputs in our own generated project, never source files.
    for folder in ("Assets", "Packages", "ProjectSettings"):
        dest = WORK / "game" / folder
        guard(dest)
        for path in dest.rglob("*"):
            if path.is_file() and path.relative_to(WORK).as_posix() not in files:
                guard(path)
                path.unlink()
    for name in [*files, *("web/runner/" + f for f in SHELL)]:
        src, dest = ROOT / name, WORK / name
        guard(dest)
        dest.parent.mkdir(parents=True, exist_ok=True)
        if not dest.is_file() or src.read_bytes() != dest.read_bytes():
            shutil.copy2(src, dest)


def build(files, fingerprint):
    sync(files)
    if digest(files) != fingerprint:
        raise RuntimeError("Source changed during sync. Waiting for the next edit.")
    out = WORK / "Builds/EchoWeb"
    guard(out)
    started = time.time_ns()
    cmd = [str(editor()), "-batchmode", "-nographics", "-quit", "-projectPath", str(WORK / "game"),
           "-buildTarget", "WebGL", "-executeMethod", "EchoHeist.Editor.MobileBuild.RunnerWeb",
           "-logFile", str(LOG)]
    print("Compiling the Unity preview. See", LOG, flush=True)
    proc = subprocess.run(cmd, creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))
    if proc.returncode or not (out / "index.html").exists() or (out / "index.html").stat().st_mtime_ns < started:
        raise RuntimeError("Unity did not finish successfully. See " + str(LOG))
    # Keep the current game running until a complete export is available.
    result = player(out)
    guard(LAST / "Build")
    (LAST / "Build").mkdir(parents=True, exist_ok=True)
    marker = LAST / "source.json"
    marker.unlink(missing_ok=True)
    for name, data in result.items():
        guard(LAST / name)
        (LAST / name).write_bytes(data)
    marker.write_text(json.dumps(fingerprint))
    for old in (LAST / "Build").iterdir():
        if old.is_file() and "Build/" + old.name not in result:
            old.unlink()
    print(f"Preview built in {(time.time_ns()-started)/1e9:.1f}s.", flush=True)
    return result


if __name__ == "__main__":
    files = inputs()
    build(files, digest(files))
