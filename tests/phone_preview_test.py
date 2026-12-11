"""Run after starting a preview. Use --compile for an isolated real Unity failure and recovery."""
from http.client import HTTPConnection
from pathlib import Path
import shutil
import sys
import tempfile
import threading
import time

from playwright.sync_api import sync_playwright

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
import phone_preview as dev
from phone_preview import unity


def wait_for(test, timeout=15):
    until = time.monotonic() + timeout
    while time.monotonic() < until:
        if test():
            return
        time.sleep(.25)
    raise AssertionError("Timed out waiting for preview state")


def exercise(root):
    # Edit disposable inputs only. Reuse the isolated Unity import cache, not the user's editor.
    original = unity.ROOT
    dev.STOP_FILE = root / "stop.request"
    shutil.copytree(original / "web/runner", root / "web/runner")
    for folder in ("Assets", "Packages", "ProjectSettings"):
        shutil.copytree(original / "game" / folder, root / "game" / folder)
    shutil.copytree(unity.LAST, root / "player")
    unity.ROOT, unity.WEB, unity.LAST = root, root / "web/runner", root / "player"
    unity.LOG = unity.CACHE / "test-compile.log"
    app = dev.Preview("127.0.0.1", 8815)
    assert app.built == unity.digest(unity.inputs()), "Run the preview until it finishes compiling first"
    servers = dev.serve(app)
    def request(path, headers=None):
        conn = HTTPConnection("127.0.0.1", app.port, timeout=5)
        try:
            conn.request("GET", path, headers=headers or {})
            res = conn.getresponse()
            return res.status, res.headers, res.read()
        finally:
            conn.close()
    watch = threading.Thread(target=app.watch, daemon=True)
    watch.start()
    try:
        wait_for(lambda: app.info["state"] == "ready")
        assert request("/status", {"Host":"unrelated.invalid"})[0] == 403
        assert request("/qr.png")[2].startswith(b"\x89PNG")
        assert request("/display.ttf")[0] == 200
        saved, app.current = app.current, {}
        try:
            status, headers, data = request("/play/?key=" + app.key)
            assert status == 303 and headers["Location"] == "/play/" and not data
            assert "HttpOnly" in headers["Set-Cookie"] and "Path=/play/" in headers["Set-Cookie"]
            auth = {"Cookie": headers["Set-Cookie"].split(";")[0]}
            assert b"Preparing Echo Heist" in request("/play/", auth)[2]
        finally:
            app.current = saved
        assert request("/play/maskable.png", auth)[2].startswith(b"\x89PNG")
        assert request("/play/../tools/phone_preview.py", auth)[0] == 404
        print("PASS clean QR redirect, first-build refresh, host filter, fonts and manifest icons")
        for path, status in [("/play/", 403), ("/play/?key=wrong", 403), ("/play/revision", 403),
                             ("/source", 404), ("/play/../tools/phone_preview.py", 403)]:
            assert request(path)[0] == status
        print("PASS unauthenticated requests blocked")
        with sync_playwright() as p:
            browser = p.chromium.launch(channel="chrome", args=["--ignore-gpu-blocklist", "--enable-unsafe-swiftshader"])
            panel = browser.new_page()
            panel.goto(f"http://127.0.0.1:{app.port}/")
            panel.wait_for_selector('#status[data-state="ready"]')
            assert panel.locator('img').evaluate("node => node.naturalWidth > 0")
            panel.close()
            page = browser.new_page(viewport={"width":844, "height":390}, has_touch=True)
            errors = []
            page.on("pageerror", lambda error: errors.append(str(error)))
            page.goto(app.link, wait_until="domcontentloaded")
            page.wait_for_selector("#loading[hidden]", state="attached", timeout=90000)
            page.wait_for_timeout(1500)
            for path in ("../../.git/config", "offline.js", "hub.js", "game/Assets/Runner/RunnerGame.cs", "%2e%2e%2fsecret"):
                assert page.evaluate("async path=>(await fetch(path)).status", path) == 404
            print("PASS no service worker, local hub, source or directory access")
            engine = p.webkit.launch()
            second = engine.new_page(viewport={"width":844, "height":390}, has_touch=True)
            second.on("pageerror", lambda error: errors.append(str(error)))
            second.goto(app.link, wait_until="domcontentloaded")
            second.wait_for_selector("#loading[hidden]", state="attached", timeout=90000)
            second.wait_for_timeout(1550)
            for tab in (page, second):
                assert tab.url.endswith('/play/') and not tab.evaluate("document.cookie.includes('EchoPreview')")
                assert tab.evaluate("async()=>!navigator.serviceWorker || !(await navigator.serviceWorker.getRegistrations()).length")
                tab.evaluate("window.keepAlive=1")
                frame = tab.locator("#frame").bounding_box()
                # Start Heist now enters vault one directly. Training is optional.
                tab.touchscreen.tap(frame['x']+340*frame['width']/1672,frame['y']+624*frame['height']/941)
                tab.wait_for_function("window.echoPlayer.status.page===2")
                tab.wait_for_timeout(580)
            with (unity.WEB / "runner.css").open("a") as f:
                f.write("\nbody{--phone-preview-test:green}\n")
            page.wait_for_function("getComputedStyle(document.body).getPropertyValue('--phone-preview-test')==='green'")
            second.wait_for_function("getComputedStyle(document.body).getPropertyValue('--phone-preview-test')==='green'")
            assert all(t.evaluate("window.keepAlive===1 && window.echoPlayer.status.page===2") for t in (page,second))
            print("PASS CSS changed in place without restarting Unity")
            with (unity.WEB / "runner.js").open("a") as f:
                f.write("\nwindow.testReboot=42;\n")
            page.wait_for_function("window.testReboot===42", timeout=30000)
            page.wait_for_selector("#loading[hidden]", state="attached", timeout=90000)
            second.wait_for_function("window.testReboot===42", timeout=30000)
            second.wait_for_selector("#loading[hidden]", state="attached", timeout=90000)
            assert all(t.evaluate("!window.keepAlive") for t in (page,second))
            for tab in (page, second):
                tab.wait_for_timeout(1550)
                frame = tab.locator("#frame").bounding_box()
                tab.touchscreen.tap(frame['x']+340*frame['width']/1672,frame['y']+632*frame['height']/941)
                tab.wait_for_function("window.echoPlayer.status.page===2")
            engine.close()
            print("PASS simultaneous Chrome and WebKit session recovery")
            print("PASS JS reload and new player boot")
            if "--compile" in sys.argv:
                old = app.version
                probe = root / "game/Assets/Runner/HeistRules.cs"
                text = probe.read_bytes()
                probe.write_bytes(b"#error Deliberate isolated test failure\n" + text)
                wait_for(lambda: app.info["state"] == "error", 240)
                assert app.version == old and "Deliberate isolated test failure" in unity.LOG.read_text(errors="replace")
                assert page.evaluate("!!window.echoPlayer && document.querySelector('#loading').hidden")
                print("PASS compiler error keeps last working player")
                probe.write_bytes(text + b"\n// local preview rebuild probe\n")
                wait_for(lambda: app.info["state"] == "ready" and app.version != old, 600)
                page.wait_for_function("version=>document.querySelector('script[data-version]')?.dataset.version===version",
                                       arg=app.version, timeout=40000)
                page.wait_for_selector("#loading[hidden]", state="attached", timeout=90000)
                print("PASS Unity source edit rebuilt and automatically reloaded")
            app.key = "expired-for-test"
            page.wait_for_selector('[role=alert]:has-text("Scan the new QR")', timeout=10000)
            print("PASS expired preview requests a new scan")
            assert not errors, errors
            browser.close()
    finally:
        dev.STOP.set()
        for server in servers:
            server.shutdown()
            server.server_close()
        watch.join(5)


if __name__ == "__main__":
    with tempfile.TemporaryDirectory(dir=unity.CACHE) as tmp:
        exercise(Path(tmp))
