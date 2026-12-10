"""Bake the original vector HUD sheet via Chromium. Run when the SVG changes."""
from base64 import b64encode,b64decode
from pathlib import Path
from playwright.sync_api import sync_playwright
root=Path(__file__).resolve().parents[1]
source=Path(__file__).with_name("heist-icons.svg").read_bytes()
with sync_playwright() as p:
    browser=p.chromium.launch(channel="chrome")
    page=browser.new_page()
    png=page.evaluate("""async url=>{
        const sprite=new Image();sprite.src=url;await sprite.decode();
        const c=document.createElement("canvas");c.width=1024;c.height=512;
        c.getContext('2d').drawImage(sprite,0,0);
        return c.toDataURL('image/png').split(',')[1]
    }""","data:image/svg+xml;base64,"+b64encode(source).decode())
    (root/"game/Assets/Runner/Resources/HeistIcons.bytes").write_bytes(b64decode(png))
    browser.close()
