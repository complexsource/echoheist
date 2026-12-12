"""Drive the bundled dashboard through the same loopback proxy as the staging API."""
import os
from pathlib import Path
from urllib.parse import urlsplit

from playwright.sync_api import expect, sync_playwright


def exercise_ui(req, origin, key):
    out = Path(__file__).resolve().parents[2] / "Builds/Release100"
    out.mkdir(parents=True, exist_ok=True)
    with sync_playwright() as p:
        for engine in ("chrome", "webkit"):
            browser = p.chromium.launch(channel="chrome") if engine == "chrome" else (p.webkit.connect(os.environ["ECHO_WEBKIT_WS"]) if os.environ.get("ECHO_WEBKIT_WS") else p.webkit.launch())
            context = browser.new_context(viewport={"width": 1320, "height": 920})
            errors = []
            def dispatch(route):
                request = route.request
                if not request.url.startswith(origin + "/"):
                    route.abort()
                    errors.append("unexpected external request")
                    return
                url = urlsplit(request.url)
                forwarded = {k.title():v for k,v in request.all_headers().items()
                             if k in ("cookie","origin","x-echo-admin","content-type")}
                # Browser journeys run as independent devices behind the isolated proxy.
                forwarded['X-Forwarded-For']='192.0.2.31' if engine=='chrome' else '192.0.2.32'
                # During interception WebKit can omit the Cookie header. Forward
                # only same-origin secure cookies accepted by this isolated browser.
                if "Cookie" not in forwarded:
                    forwarded["Cookie"]="; ".join(c["name"]+"="+c["value"] for c in context.cookies(request.url))
                status, data, headers = req(request.method,url.path + ("?" + url.query if url.query else ""),
                                            request.post_data_buffer,forwarded)
                if status >= 400 and status != 401: errors.append((url.path,status))
                result = {k:v for k,v in headers.items()
                          if k.lower() in ("content-type","cache-control","content-security-policy","set-cookie")}
                if "Set-Cookie" in headers and status==204:
                    cookie=headers["Set-Cookie"].split(";",1)[0].split("=",1)
                    context.add_cookies([{"name":cookie[0],"value":cookie[1],"url":origin+"/",
                                          "secure":True,"httpOnly":True,"sameSite":"Strict"}])
                route.fulfill(status=status,headers=result,body=data)
            context.route("**/*",dispatch)
            page=context.new_page()
            page.on("pageerror",lambda exc: errors.append(str(exc)))
            page.goto(origin+"/admin/")
            def button(text):
                return page.get_by_role("button",name=text,exact=True)
            try:
                page.get_by_label("Access key").fill(key,timeout=6000)
                button("Open dashboard").click()
                expect(button("Launch policy")).to_be_visible()
            except Exception:
                print("Dashboard diagnostic",engine,errors,page.locator("body").inner_text()[:165],flush=True)
                raise
            for tab,heading in (("Gameplay analytics","Returning players"),("Content studio","Content library"),("Coins & rewards","Achievement rewards"),("Tournaments","Event calendar"),("Service health","Service response times")):
                button(tab).click()
                expect(page.get_by_role("heading",name=heading,exact=True)).to_be_visible()
                for width in (390,320,1320):
                    page.set_viewport_size({"width":width,"height":900})
                    assert page.evaluate("document.documentElement.scrollWidth<=window.innerWidth+1"),(tab,engine,width)
            button("Gameplay analytics").click()
            button("30 days").click()
            expect(page.get_by_role("heading",name="Vault activity")).to_be_visible()
            button("Save this view").click()
            expect(button("Load saved view")).to_be_visible()
            with page.expect_download():
                button("Export daily CSV").click()
            page.get_by_label('Vault',exact=True).select_option('2')
            page.get_by_label('Map measure').select_option('links')
            page.get_by_label('Inspect a deck').select_option('-1')
            expect(page.get_by_text('Airborne ·',exact=False).last).to_be_visible()
            button("Content studio").click()
            page.get_by_label("Content type",exact=True).select_option("practice")
            page.get_by_label("Customize this layout").check()
            button("Verify route and preview").click()
            expect(page.get_by_label("Replay time",exact=False)).to_be_visible()
            button("Reports").click()
            expect(page.get_by_text("dismissed",exact=False)).to_be_visible()
            button("Launch policy").click()
            expect(page.get_by_text("Private play",exact=True)).to_be_visible()
            expect(button("Save policy")).to_be_disabled()
            page.get_by_text("Country restrictions",exact=True).click()
            india=page.get_by_role("group",name="India",exact=False)
            age=india.get_by_label("Age floor")
            sharing=india.get_by_label("Allow social when approved")
            if engine=="chrome":
                age.select_option("21")
                sharing.uncheck()
            expect(age).to_have_value("21")
            expect(sharing).not_to_be_checked()
            for width in (1320,390,320):
                page.set_viewport_size({"width":width,"height":900})
                expect(page.get_by_label("Canada")).to_be_visible()
                assert page.evaluate("document.documentElement.scrollWidth<=window.innerWidth+1"),(engine,width)
                assert page.locator("nav").evaluate("n=>n.scrollWidth<=n.clientWidth+1"),(engine,width)
                page.screenshot(path=out / f"policy-{engine}-{width}.png",full_page=True)
            page.set_viewport_size({"width":1320,"height":920})
            if engine=="chrome":
                page.get_by_label("Canada").uncheck()
                page.get_by_label("Reason for change").fill("Staging review for Canada")
                button("Save policy").click()
                expect(page.get_by_text("Staging review for Canada",exact=True)).to_be_visible()
                page.reload()
                button("Launch policy").click()
                expect(page.get_by_label("Canada")).not_to_be_checked()
                page.get_by_text("Country restrictions",exact=True).click()
                expect(age).to_have_value("21")
                expect(sharing).not_to_be_checked()
            button("Activity log").click()
            expect(page.get_by_role("heading",name="Activity log")).to_be_visible()
            page.get_by_label("Activity type").select_option("moderation")
            expect(page.get_by_role("cell",name="Rate limit review",exact=True)).to_have_count(2)
            expect(page.get_by_role("cell",name="bootstrap",exact=True)).to_have_count(2)
            page.set_viewport_size({"width":320,"height":690})
            for path in ("/privacy","/terms","/cookies","/community","/support","/delete-account/","/delete-account/withdraw"):
                page.goto(origin+path)
                expect(page.locator("h1")).to_have_count(1)
                assert "CXSOURCE" in page.locator("body").inner_text()
                assert page.evaluate("document.documentElement.scrollWidth<=window.innerWidth+1"),(engine,path)
            context.unroute_all(behavior="wait")
            assert not errors,errors
            browser.close()
            print("PASS dashboard reports, launch restrictions, layout and audit",engine,flush=True)
