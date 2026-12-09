"""Exercise the compiled Unity player through its touch UI in a mobile browser.

Install playwright and its WebKit browser, then run
python tests/web_campaign.py http://127.0.0.1:8080/
"""
import argparse
from pathlib import Path
import re
import time

from playwright.sync_api import sync_playwright


CHAMBERS = [
    ("Reactor Zero", 300), ("Split Circuit", 359), ("Switchback", 459),
    ("Pulse Lock", 314), ("Sky Ferry", 382), ("Crossfire", 330),
    ("Sidewinder", 474), ("Deep Transfer", 424), ("Double Shift", 420),
    ("Event Horizon", 462),
]


def run(options):
    output = Path("Builds") / ("WebQA-" + options.browser)
    output.mkdir(parents=True, exist_ok=True)
    with sync_playwright() as playwright:
        if options.browser == "webkit":
            browser = playwright.webkit.launch()
        else:
            browser = playwright.chromium.launch(
                channel="chrome", args=["--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"])
        page = browser.new_page(**playwright.devices["iPhone 13"])
        messages, errors = [], []

        def log(msg):
            messages.append(msg.text)
            if msg.type == "error" or "Exception:" in msg.text:
                errors.append(msg.text)
            if "extracted:" in msg.text or msg.type == "error":
                print(msg.text[:300], flush=True)

        def screenshot(name):
            page.screenshot(path=output / (name + ".png"), scale="css")

        def dialog_opened(dialog):
            # Playwright's Windows WebKit build can lack Web Audio altogether.
            # Unity alerts once in that case. The game must still finish silently.
            if dialog.message == "Web Audio API is not supported in this browser":
                print(dialog.message, flush=True)
            else:
                errors.append(dialog.message)
            dialog.dismiss()

        def tap(x, y):
            bounds = page.locator("canvas").bounding_box()
            scale = min(bounds["width"] / 390, bounds["height"] / 740)
            page.touchscreen.tap(bounds["x"] + bounds["width"]/2 + (x-195)*scale,
                                 bounds["y"] + bounds["height"]/2 + (y-370)*scale)
            page.wait_for_timeout(700)

        page.on("console", log)
        page.on("pageerror", lambda e: errors.append(str(e)))
        page.on("dialog", dialog_opened)
        try:
            page.goto(options.url, wait_until="domcontentloaded", timeout=90000)
            page.wait_for_selector("#loading[hidden]", state="attached", timeout=120000)
            # The engine splash may still be fading after the loader resolves.
            page.wait_for_timeout(4500)
            screenshot("title")
            print("Player ready", page.locator("canvas").bounding_box(), flush=True)
            tap(90, 701)
            screenshot("levels")
            for index in options.levels:
                name, ticks = CHAMBERS[index-1]
                tap(170, 129 + 56*(index-1))
                screenshot(f"{index:02}-briefing")
                start = len(messages)
                tap(257, 701)
                page.wait_for_timeout(2400)
                screenshot(f"{index:02}-running")
                deadline = time.monotonic() + 75
                pattern = re.compile(re.escape(name) + rf" extracted: {ticks} ticks, 0 hits, digest ([0-9a-f]{{64}})")
                while not (match := pattern.search("\n".join(messages[start:]))):
                    if time.monotonic() > deadline:
                        raise AssertionError(f"No matching completion for {name}. Check {output}.")
                    page.wait_for_timeout(300)
                if index == 1:
                    assert match[1] == "7f11ee34212a835fc1fc9c0ea2705db3620e25e7f35a6d44c32579b871e195b1"
                page.wait_for_timeout(450)
                screenshot(f"{index:02}-result")
                tap(195, 501)
            screenshot("after-examples")
            assert not errors, errors
        finally:
            screenshot("last")
            (output / "console.txt").write_text("\n".join(messages + errors), encoding="utf-8")
            browser.close()


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("url")
    parser.add_argument("--browser", choices=["webkit", "chrome"], default="webkit")
    parser.add_argument("--levels", type=int, nargs="+", choices=range(1, 11), default=list(range(1, 11)))
    run(parser.parse_args())
