"""Smoke-test the real Unity Web build through the landscape touch UI."""
import sys
from pathlib import Path
from playwright.sync_api import sync_playwright

url=sys.argv[1]
engine=sys.argv[2] if len(sys.argv)>2 else "webkit"
out=Path("Builds")/("RunnerQA-"+engine)
out.mkdir(parents=True, exist_ok=True)
with sync_playwright() as p:
    browser=p.webkit.launch() if engine=="webkit" else p.chromium.launch(
        channel="chrome",args=['--enable-unsafe-swiftshader','--ignore-gpu-blocklist'])
    page=browser.new_page(**{**p.devices["iPhone 13"],"viewport":{"width":844,"height":390},"device_scale_factor":2})
    errors=[]
    def console(m):
        if m.type=="error" or "Exception:" in m.text or "Shader error" in m.text:
            errors.append(m.text[:300])
            print(m.text[:300],flush=True)
    page.on("console",console)
    page.on("pageerror",lambda e:errors.append(str(e)))
    def dismiss(dialog):
        print(dialog.message[:150],flush=True)
        if "Web Audio API" not in dialog.message: errors.append(dialog.message)
        dialog.dismiss()
    page.on("dialog",dismiss)
    def capture(name):
        page.screenshot(path=out/(name+".png"))
        print(name,page.locator("#count").text_content(),page.locator("#score").text_content(),flush=True)
    def tap(name):
        page.locator("#"+name).tap(timeout=5000)
        page.wait_for_timeout(380)
    try:
        page.goto(url,wait_until="domcontentloaded",timeout=90000)
        page.wait_for_selector("#hud:visible",timeout=100000)
        page.wait_for_timeout(1300)
        capture("skyline")
        assert page.locator("#count").text_content()=="0 / 8"
        page.touchscreen.tap(420,202)
        page.wait_for_timeout(230)
        capture("jump")
        page.wait_for_timeout(600)
        tap("echo")
        capture("shadow")
        tap("dash")
        tap("pause")
        capture("pause")
        assert page.locator("#overlay").is_visible()
        tap("swap")
        page.wait_for_timeout(900)
        assert page.locator("#name").text_content()=="MOLTEN VAULT"
        capture("molten")
        page.keyboard.down("ArrowRight")
        page.wait_for_timeout(590)
        page.keyboard.up("ArrowRight")
        page.wait_for_timeout(300)
        capture("collect")
        assert page.locator("#score").text_content()!="0"
        page.set_viewport_size({"width":390,"height":844})
        page.wait_for_timeout(700)
        print("Portrait check",page.evaluate("() => [innerWidth,innerHeight,visualViewport.width,visualViewport.height,document.querySelector('#rotate').hidden]"),flush=True)
        page.locator("#rotate").wait_for(state="visible",timeout=3500)
        page.set_viewport_size({"width":844,"height":390})
        page.wait_for_timeout(700)
        assert page.locator("#overlay").is_visible()
        tap("retry")
        assert page.locator("#count").text_content()=="0 / 10"
        assert not errors,errors
        print("PASS",engine,flush=True)
    finally:
        capture("final")
        browser.close()
