"""Drive the bundled dashboard through the same loopback proxy as the staging API."""
import os
import json
import csv
import secrets
import time
from pathlib import Path
from urllib.parse import urlsplit

from playwright.sync_api import expect, sync_playwright


def exercise_ui(req, origin, key, empty_studio=False):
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
            if empty_studio:
                button("Content studio").click()
                expect(page.get_by_text("No content has been created yet.",exact=True)).to_be_visible()
                expect(page.get_by_label("Find content")).to_have_count(0)
                for width in (1180,390):
                    page.set_viewport_size({"width":width,"height":900})
                    library=page.locator(".content-index").bounding_box()
                    form=page.locator(".studio-form").bounding_box()
                    assert library["height"]<130 and form["y"]>=library["y"]+library["height"]
                    assert form["width"]>.8*library["width"] and form["y"]<.55*900
                    page.screenshot(path=out/f"studio-empty-{engine}-{width}.png")
                page.get_by_label('Content type').select_option('practice')
                page.get_by_role('combobox',name='Vault',exact=True).select_option('50')
                page.get_by_label('Customize this layout').check()
                first=page.locator('.crossing').first
                expect(first).to_be_visible()
                expect(page.locator('.crossing')).to_have_count(7)
                expect(button('Add crossing')).to_be_disabled()
                first.get_by_role('button',name='Remove').click()
                button('Add crossing').click()
                page.locator('.crossing').last.get_by_role('button',name='Move up').click()
                page.get_by_label('Right to left on crossing 1').click()
                page.get_by_label('Pendulum on crossing 1').click()
                page.get_by_label('Reflection on crossing 1').click()
                assert page.evaluate('document.documentElement.scrollWidth<=innerWidth+1')
                page.get_by_role('combobox',name='Vault',exact=True).select_option('11')
                page.get_by_label('Customize this layout').check()
                expect(page.locator('.crossing')).to_have_count(2)
                page.get_by_label('Add challenge passages').check()
                expect(page.get_by_label('Objective 1')).to_have_value('1101')
                page.get_by_label('Objective 2').select_option('1101')
                page.get_by_label('Threat 2').select_option('0')
                page.get_by_label('Power 2').select_option('8')
                page.get_by_label('Right to left on crossing 1').click()
                button('Verify route and preview').click()
                expect(page.get_by_text('verified points',exact=False)).to_be_visible(timeout=15000)
                for width in (390,1180):
                    page.set_viewport_size({"width":width,"height":900})
                    assert page.evaluate('document.documentElement.scrollWidth<=innerWidth+1')
                    page.screenshot(path=out/f"studio-crossing-{engine}-{width}.png")
                page.get_by_label('Manta on crossing 1').check()
                expect(page.get_by_text('verified points',exact=False)).to_have_count(0)
                print('PASS district editing, preview and evidence invalidation',engine,flush=True)
                context.unroute_all(behavior="wait")
                assert not errors,errors
                browser.close()
                print("PASS empty Content Studio layout",engine,flush=True)
                continue
            # Navigate all sections using both the rail and the native mobile selector.
            sections={"Overview":"overview","Gameplay analytics":"analytics","Content studio":"content","Coins & rewards":"economy",
                      "Tournaments":"tournaments","Multiplayer arena":"arena","Service health":"service-health","Rankings":"board","Players":"players",
                      "Reports":"reports","Activity log":"audit","Launch policy":"launch"}
            for title,value in sections.items():
                page.set_viewport_size({"width":1440,"height":820})
                button(title).click()
                expect(page.get_by_role("heading",name=title,exact=True,level=1)).to_be_visible()
                expect(button("Refresh")).to_be_enabled()
                for width in (1440,1180,820,768,390,320):
                    page.set_viewport_size({"width":width,"height":820})
                    assert page.evaluate("document.documentElement.scrollWidth <= innerWidth+1"),(engine,title,width)
                    if width<=800:expect(page.get_by_label("Dashboard section")).to_have_value(value)
                    if value=="arena":
                        expect(page.get_by_role("heading",name="Match history")).to_be_visible()
                        if width<=820:
                            assert page.locator(".arena-history .table").evaluate("el=>el.scrollWidth<=el.clientWidth+1")
                        if width in (1180,390):page.screenshot(path=out/f"arena-{engine}-{width}.png")
                    if value=="content":
                        library=page.locator(".studio .content-index").bounding_box()
                        form=page.locator(".studio-form").bounding_box()
                        assert form["y"]>=library["y"]+library["height"] and form["width"]>=library["width"]*.8,(engine,width)
                        if width<=390:
                            shelf=page.locator(".studio .library-grid")
                            assert shelf.evaluate("el=>el.scrollWidth>el.clientWidth && el.clientHeight<150"),(engine,width)
                        if width in (1180,390):page.screenshot(path=out/f"studio-review-{engine}-{width}.png")
            code,body,_=req("POST","/api/guest",{})
            assert code==200,code
            guest=json.loads(body)
            player_id=guest["id"]
            stream,run=secrets.token_hex(32),secrets.token_hex(16)
            for count in (40,40,21):
                rows=[dict(id=secrets.token_hex(16),run=run,kind="hit",platform="ios",activity="campaign",level=1,
                           mode=1,build=24,zone=0,at=int(time.time())) for _ in range(count)]
                status,_,_=req("POST","/api/measurement",dict(stream=stream,consent=1,events=rows),
                               {"Authorization":"Bearer "+guest["token"],"X-Forwarded-For":"192.0.2.51" if engine=="chrome" else "192.0.2.52"})
                assert status==204,status
            page.get_by_label("Dashboard section").select_option("players")
            page.get_by_label("Search players").fill(player_id)
            page.get_by_role("button",name=player_id,exact=False).click()
            dialog=page.get_by_role("dialog")
            expect(dialog.get_by_text("Account details",exact=True)).to_be_visible()
            assert dialog.evaluate("d=>d.scrollWidth<=d.clientWidth+1")
            dialog.get_by_role("button",name="Show older activity").click()
            expect(dialog.get_by_role("button",name="Show older activity")).to_have_count(0)
            expect(dialog.get_by_role("region",name="Time, Event, Vault, Platform, Build").get_by_role("row")).to_have_count(102)
            page.keyboard.press("Escape")
            expect(dialog).to_have_count(0)
            trigger=page.get_by_role("button",name=player_id,exact=False)
            trigger.focus()
            trigger.press("Enter")
            expect(dialog.get_by_text("Account details",exact=True)).to_be_visible()
            dialog.get_by_role("button",name="View private details").click()
            expect(dialog.get_by_text("Registered email",exact=True)).to_be_visible()
            dialog.get_by_role("button",name="Edit profile").click()
            dialog.get_by_label("Game username",exact=True).fill("Review Runner")
            dialog.get_by_label("Reason for account action").select_option("Profile correction")
            dialog.get_by_role("button",name="Save profile").click()
            expect(dialog.get_by_text("Profile updated.",exact=True)).to_be_visible()
            for action,reason in (("Suspend account","Player request"),("Reactivate account","Review completed")):
                dialog.get_by_role("button",name=action,exact=True).click()
                dialog.get_by_label("Reason for account action").select_option(reason)
                dialog.get_by_role("button",name="Confirm "+action.lower()).click()
                expect(dialog.get_by_role("button",name="Reactivate account" if action.startswith("Suspend") else "Suspend account",exact=True)).to_be_visible()
            dialog.get_by_role("button",name="Permanently delete",exact=True).click()
            dialog.get_by_label("Reason for account action").select_option("Test account cleanup")
            expect(dialog.get_by_role("button",name="Confirm permanently delete")).to_be_disabled()
            dialog.get_by_role("button",name="Cancel",exact=True).click()
            dialog.get_by_role("button",name="Permanently delete",exact=True).click()
            dialog.get_by_label("Type the player ID to confirm").fill(player_id)
            dialog.get_by_label("Reason for account action").select_option("Test account cleanup")
            dialog.get_by_role("button",name="Confirm permanently delete").click()
            expect(dialog).to_have_count(0)
            expect(page.get_by_text("Player account permanently deleted.",exact=True)).to_be_visible()
            page.set_viewport_size({"width":1320,"height":920})
            for tab,heading in (("Gameplay analytics","Returning players"),("Content studio","Content library"),("Coins & rewards","Achievement rewards"),("Tournaments","Event calendar"),("Service health","Service response times")):
                button(tab).click()
                expect(page.get_by_role("heading",name=heading,exact=True)).to_be_visible()
                if tab=='Service health':
                    expect(page.get_by_role('heading',name='Live friend races')).to_be_visible()
                    expect(page.get_by_role('heading',name='Game reliability',exact=False)).to_be_visible()
                for width in (390,320,1320):
                    page.set_viewport_size({"width":width,"height":900})
                    assert page.evaluate("document.documentElement.scrollWidth<=window.innerWidth+1"),(tab,engine,width)
            button("Gameplay analytics").click()
            button("30 days").click()
            expect(page.get_by_role("heading",name="Vault activity")).to_be_visible()
            button("Save this view").click()
            expect(button("Load saved view")).to_be_visible()
            with page.expect_download() as exported:
                button("Export daily CSV").click()
            csv_path=out/f"dashboard-daily-{engine}.csv"
            exported.value.save_as(csv_path)
            with csv_path.open(encoding="utf-8",newline="") as saved:
                days=list(csv.DictReader(saved))
            assert len(days)==30 and len({r["Date (UTC)"] for r in days})==30
            assert all(r["Starts"].isdigit() and r["Clears"].isdigit() for r in days)
            page.get_by_label('Vault',exact=True).select_option('2')
            page.get_by_label('Map measure').select_option('links')
            page.get_by_label('Inspect a deck').select_option('-1')
            expect(page.locator("p").filter(has_text="Airborne")).to_contain_text("echo links")
            button("Content studio").click()
            page.get_by_label("Content type",exact=True).select_option("practice")
            page.get_by_label("Customize this layout").check()
            button("Verify route and preview").click()
            expect(page.get_by_label("Replay time",exact=False)).to_be_visible()
            page.get_by_label("Content type",exact=True).select_option("course")
            button("Add deck").click()
            button("Verify new course").click()
            expect(page.get_by_label("Replay time",exact=False)).to_be_visible()
            page.get_by_label("Content type",exact=True).select_option("outfit")
            page.get_by_label("Victory animation").select_option("3")
            expect(page.get_by_label("Minimum build")).to_have_value("26")
            item="review-news-"+engine
            page.get_by_label("Content type",exact=True).select_option("news")
            page.get_by_label("Content ID",exact=True).fill(item)
            page.get_by_label("Title",exact=True).fill("Field review "+engine)
            page.get_by_label("Message",exact=True).fill("Packaged dashboard qualification")
            page.get_by_label("Change reason",exact=True).fill("Qualification draft")
            button("Save draft").click()
            expect(page.get_by_role("heading",name="Edit content")).to_be_visible()
            page.get_by_label("Find content").fill(item)
            expect(page.locator(".library-item")).to_have_count(1)
            page.get_by_label("Change reason",exact=True).fill("Qualification publication")
            button("Publish revision").click()
            button("Go back").click()
            button("Publish revision").click()
            button("Confirm publication").click()
            expect(page.locator(".library-item").filter(has_text=item)).to_contain_text("Published v1")
            page.get_by_label("Change reason",exact=True).fill("Qualification withdrawal")
            button("Withdraw item").click()
            button("Confirm withdrawal").click()
            expect(page.locator(".library-item").filter(has_text=item)).to_contain_text("Draft")
            button("Tournaments").click()
            page.get_by_label("Event ID").fill("review-event-"+engine)
            page.get_by_label("Title",exact=True).fill("Review event "+engine)
            page.get_by_label("Change or review reason").fill("Qualification calendar")
            button("Save tournament draft").click()
            expect(page.get_by_role("heading",name="Review event "+engine,exact=True)).to_be_visible()
            page.get_by_label("Change or review reason").fill("Qualification cancellation")
            button("Cancel tournament").click()
            button("Go back").click()
            button("Cancel tournament").click()
            button("Confirm cancellation").click()
            expect(page.locator(".library-item").filter(has_text="Review event "+engine)).to_contain_text("cancel")
            button("Multiplayer arena").click()
            page.get_by_label("Username, player ID or match ID").fill("Runner_test")
            page.locator(".arena-tools select[name=level]").select_option("2")
            button("Find matches").click()
            expect(page.locator(".arena-tools select[name=level]")).to_have_value("2")
            button("Clear filters").click()
            expect(page.locator(".arena-tools select[name=level]")).to_have_value("0")
            page.get_by_label("Event coins",exact=True).fill("9")
            page.get_by_label("Change reason",exact=True).fill("Verify daily award")
            button("Save arena reward").click()
            expect(page.get_by_text("Arena reward saved.",exact=True)).to_be_visible()
            expect(page.get_by_label("Event coins",exact=True)).to_have_value("9")
            page.get_by_label("Event coins",exact=True).fill("5")
            page.get_by_label("Change reason",exact=True).fill("Restore daily award")
            button("Save arena reward").click()
            expect(page.get_by_label("Change reason",exact=True)).to_have_value("")
            button("Coins & rewards").click()
            page.get_by_label("Reward ID").fill("review-"+engine)
            page.get_by_label("Callsign",exact=True).fill("Review "+engine)
            page.get_by_label("Change reason",exact=True).fill("Qualification reward")
            button("Save callsign").click()
            expect(page.get_by_role("combobox",name="Reward",exact=True)).to_have_value("review-"+engine)
            expect(page.get_by_label("Callsign",exact=True)).to_have_value("Review "+engine)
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
            expect(page.get_by_role("cell",name="Account erased",exact=True)).to_have_count(2)
            expect(page.get_by_role("cell",name="bootstrap",exact=True)).to_have_count(2)
            page.set_viewport_size({"width":320,"height":690})
            for path in ("/privacy","/terms","/cookies","/community","/support","/delete-account/","/delete-account/withdraw"):
                page.goto(origin+path)
                expect(page.locator("h1")).to_have_count(1)
                assert "CXSOURCE" in page.locator("body").inner_text()
                assert page.evaluate("document.documentElement.scrollWidth<=window.innerWidth+1"),(engine,path)
            page.goto(origin+"/admin/")
            button("Sign out").click()
            expect(page.get_by_role("heading",name="Admin sign in")).to_be_visible()
            context.unroute_all(behavior="wait")
            assert not errors,errors
            browser.close()
            print("PASS dashboard reports, launch restrictions, layout and audit",engine,flush=True)
