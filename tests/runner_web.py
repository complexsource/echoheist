"""Exercise a real Unity build with phone dimensions. Only send player inputs."""
import datetime
import sys
from pathlib import Path
from playwright.sync_api import sync_playwright

url=sys.argv[1]
engine=sys.argv[2] if len(sys.argv)>2 else "webkit"
out=Path("Builds")/("EchoQA-"+engine)
out.mkdir(parents=True,exist_ok=True)
with sync_playwright() as p:
    browser=p.webkit.launch() if engine=="webkit" else p.chromium.launch(
        channel="chrome",args=["--enable-unsafe-swiftshader","--ignore-gpu-blocklist"])
    phone=p.devices["iPhone 13" if engine=="webkit" else "Pixel 5"]
    page=browser.new_page(**{**phone,"viewport":{"width":844,"height":390},"device_scale_factor":2})
    errors=[]
    def console(m):
        if m.type=="error" or "Exception:" in m.text or "Shader error" in m.text:
            errors.append(m.text[:290])
            print(m.text[:290],flush=True)
    page.on("console",console)
    page.on("pageerror",lambda e:errors.append(str(e)))
    def dismiss(dialog):
        errors.append(dialog.message)
        print(dialog.message[:140],flush=True)
        dialog.dismiss()
    page.on("dialog",dismiss)
    def state():
        return page.evaluate("()=>({...window.echoPlayer.status})")
    def expect(expression,timeout=9000):
        page.wait_for_function("()=>{const s=window.echoPlayer.status;return "+expression+"}",timeout=timeout)
    def ready():
        page.wait_for_selector("#loading[hidden]",state="attached",timeout=150000)
        # A slow first frame can consume the short menu reporting window.
        page.wait_for_timeout(1450)
    def capture(name):
        page.screenshot(path=out/(name+".png"),scale="css")
        print(name,state(),flush=True)
    def coords(x,y,anchor=""):
        w,h,(l,t,r,b)=page.evaluate("()=>[innerWidth,innerHeight,window.echoInsets||[0,0,0,0]]")
        sw,sh=w*(1-l-r),h*(1-t-b)
        scale=min(sw/1672,sh/941)
        dx,dy=(sw-1672*scale)/2,(sh-941*scale)/2
        if "right" in anchor:dx*=2
        elif "left" in anchor:dx=0
        if "bottom" in anchor:dy*=2
        elif "top" in anchor:dy=0
        return w*l+dx+x*scale,h*t+dy+y*scale
    def tap(x,y,dest=None,wait=320,anchor=""):
        if dest==3 and x>1535 and y<110:anchor="right-top"
        page.touchscreen.tap(*coords(x,y,anchor))
        if dest is not None:expect("s.page==="+str(dest))
        page.wait_for_timeout(wait)
    def orient():
        page.set_viewport_size({"width":390,"height":844})
        page.wait_for_timeout(880)
        print("portrait dimensions",page.evaluate("()=>[innerWidth,innerHeight,visualViewport.width,visualViewport.height,document.getElementById('rotate').hidden]"))
        page.wait_for_function("()=>!document.getElementById('rotate').hidden && innerHeight>innerWidth",timeout=12000,polling=200)
        expect("s.page===3")
        page.set_viewport_size({"width":844,"height":390})
        page.wait_for_selector("#rotate",state="hidden")
        page.wait_for_timeout(520)
    from time import monotonic
    held=None
    def move(key):
        global held
        if key==held:return
        if held:page.keyboard.up(held)
        if key:page.keyboard.down(key)
        held=key
    def walk(goal):
        t=monotonic()
        while monotonic()-t<18:
            st=state()
            if st['page']==4:break
            d=goal-st['x']
            if abs(d)<35:
                move(None)
                page.wait_for_timeout(210)
                if abs(state()['x']-goal)<44:break
            else:move("d" if d>0 else "a")
            page.wait_for_timeout(27)
        move(None)
        assert state()['page']==4 or abs(state()['x']-goal)<44,state()
    def climb(x,y,key):
        for attempt in range(5):
            walk(x)
            move(key)
            page.wait_for_timeout(815)
            move(None)
            if state()['page']==4 or abs(state()['y']-y)<5:break
        print("Ladder",x,y,state(),flush=True)
        assert abs(state()['y']-y)<5 or state()['page']==4
    def first_clear():
        walk(310);climb(427,601,"s");climb(650,802,"s")
        walk(390);page.keyboard.press("e");walk(1190);walk(649)
        climb(650,601,"w");climb(900,416,"w");walk(1538)
        move("w");expect("s.y<=-33",4000);move(None)
        capture("roof-01");walk(742)
        expect("s.page===4");page.wait_for_timeout(1300);capture("extraction")
        assert state()["count"]==8 and state()["lives"]>0
        tap(770,640,2,750);expect("s.level===2");capture("unlocked")
        tap(1596,49,3);tap(1139,743,0);tap(223,845,7);capture("ranking")
        if "--hub" in sys.argv:
            tap(1400,825)
            page.wait_for_selector("#backup")
            page.locator("#backup").click()
            page.wait_for_function("document.querySelector('output').textContent.includes('saved')")
            page.locator("#find").click()
            page.wait_for_selector("article button")
            capture("hub")
            page.locator("article button").first.click()
            expect("s.page===10")
            tap(613,712,2)
            expect("(s.flags&16)!==0")
            page.keyboard.press("Space")
            page.wait_for_timeout(550)
            capture("race")
            print("PASS local backup and verified rival race")
        assert not errors
        print("PASS via keyboard and taps: first extraction, advancing a vault, leaderboard")
    def bridge():
        # Simulate the local date for vault 02, retaining a ticking clock.
        page.add_init_script("""{
          const base=Date,offset=base.parse('2026-01-07T10:00:00Z')-base.now();
          window.Date=class extends base{
            constructor(...args){if(args.length)super(...args);else super(base.now()+offset)}
            static now(){return base.now()+offset}
          }
        }""")
        page.goto(url,wait_until="domcontentloaded",timeout=90000)
        ready()
        tap(521,749,9);tap(1260,403,2,800)
        print('daily selection',state(),flush=True)
        assert state()['level']==2
        climb(297,585,"w")
        walk(205)
        page.wait_for_timeout(150)
        capture("violet-one")
        move("d")
        page.wait_for_timeout(120)
        tap(1345,834,wait=45,anchor="right-bottom")
        walk(610)
        tap(1478,620,wait=60,anchor="right-bottom")
        expect("s.flags&1")
        page.wait_for_timeout(1670)
        capture("violet-synced")
        assert state()['score']>=500,state()
        walk(850)
        assert state()['y']==585,state()
        capture("bridge")
        climb(860,395,"w")
        assert not errors,errors
        print("PASS real live player: linked two violet pads with Echo, ran across new bridge and climbed the shortcut")
    def layouts():
        page.goto(url, wait_until="domcontentloaded",timeout=90000)
        ready()
        tap(525,840,5)
        tap(330,355,5) # mirrored
        tap(1124,470,5) # larger
        tap(370,671,13)
        tap(1260,260,13)
        tap(690,377,13)
        capture("mirrored-layout")
        tap(1459,81,5);tap(1459,81,0)
        tap(300,615,6);tap(840,832,2)
        page.wait_for_timeout(700)
        tap(144,797,wait=50,anchor="left-bottom");expect("s.flags&8")
        page.wait_for_timeout(975)
        tap(229,568,wait=30,anchor="left-bottom");expect("s.flags&1")
        tap(384,830,wait=40,anchor="left-bottom");expect("s.flags&2")
        capture("mirrored-play")
        tap(1598,63,3);tap(1120,734,0)
        tap(1100,834,12);tap(1257,668,2)
        expect("s.score===0")
        tap(1599,67,3);tap(1135,740,0)
        tap(333,615,2);expect("s.level===1")
        for w,h in [(667,375),(932,430),(1024,768)]:
            page.set_viewport_size({"width":w,"height":h})
            page.wait_for_timeout(1000)
            frame=page.locator("#frame").bounding_box()
            assert frame and frame["width"]<=w+1 and frame["height"]<=h+1 and abs(frame["width"]-w)<1 and abs(frame["height"]-h)<1,frame
            capture(f"landscape-{w}")
        assert not errors,errors
        print("PASS mirrored large fixed input, relay isolation and three aspect ratios")
    def performance():
        # Count indexed WebGL draws grouped by animation frame. This is a desktop comparison.
        page.add_init_script("""(()=>{
          window.fxCount=0;
          const proto=AudioBufferSourceNode.prototype, start=proto.start;
          proto.start=function(...args){window.fxCount++;return start.apply(this,args)};
          window.framesDrawn=[];window.drawCounts=[];window.drawing=false;
          let proto2=WebGL2RenderingContext.prototype,draw=proto2.drawElements;
          proto2.drawElements=function(...args){
            if(!window.drawing){
              window.drawing=true;window.drawCounts.push(0);
              window.framesDrawn.push(performance.now());
              requestAnimationFrame(()=>{window.drawing=false;});
            }
            window.drawCounts[window.drawCounts.length-1]++;return draw.apply(this,args)
          }
        })()""")
        page.goto(url,wait_until="domcontentloaded",timeout=100000)
        ready()
        tap(370,629,6);tap(815,825,2,850)
        page.keyboard.press("Space")
        page.wait_for_timeout(700)
        for mode in ["default","battery"]:
            if mode=="battery":
                tap(1598,65,3);tap(846,747,5);tap(430,557,5);tap(1460,97,3);tap(730,626,2,700)
            page.evaluate("window.framesDrawn.length=0;window.drawCounts.length=0")
            for key in ['Space','e','Space','Space','Space','Space']:
                page.keyboard.press(key)
                page.wait_for_timeout(875)
            info=page.evaluate("""()=>{let f=window.framesDrawn, dt=f.slice(1).map((t,i)=>t-f[i]).sort((a,b)=>a-b);
            const gl=document.querySelector('#game').getContext('webgl2'), ext=gl.getExtension('WEBGL_debug_renderer_info');
            return {avgDraws:window.drawCounts.reduce((a,b)=>a+b,0)/f.length,maxDraws:Math.max(...window.drawCounts),width:gl.drawingBufferWidth,height:gl.drawingBufferHeight,gpu:ext?gl.getParameter(ext.UNMASKED_RENDERER_WEBGL):"unknown",frames:f.length,ms:f.at(-1)-f[0],p50:dt[Math.floor(dt.length*.5)],p95:dt[Math.floor(dt.length*.95)],effects:window.fxCount,heap:performance.memory?.usedJSHeapSize}}""")
            print(mode,info,flush=True)
            assert info["effects"]>0 and info["frames"]>5
        tap(1590,67,3);tap(846,747,5);tap(500,266,5);tap(1460,107,3);tap(795,632,2,750)
        previous=page.evaluate("window.fxCount")
        page.keyboard.press('Space');page.wait_for_timeout(1200)
        assert page.evaluate("window.fxCount")==previous and not errors,errors
        print("PASS Web Audio started and mute suppressed further effects")
    def practice():
        page.goto(url,wait_until="domcontentloaded",timeout=90000)
        ready()
        tap(340,624,6);tap(840,829,2,580)
        walk(310)
        expect("s.count===1")
        tap(1590,60,3)
        saved=state()
        tap(1147,745,0)
        for i in (9,1,7,2,3,4,5,6,8,0):
            tap(223,735,1)
            tap(1144,100,1)
            tap(220+(i if i<5 else 9-i)*307,300 if i<5 else 480,1)
            if i==9:capture("practice-map")
            tap(1415,677,2,550)
            expect(f"s.level==={i+1} && s.lives===-1 && s.count===0")
            capture(f"practice-{i+1:02d}")
            if i==1:
                # Tap and hold the visible stick arrow. Let go to stop.
                touch=page.context.new_cdp_session(page)
                x,y=coords(272,773,"left-bottom")
                touch.send("Input.dispatchTouchEvent",{"type":"touchStart","touchPoints":[{"x":x,"y":y,"id":5}]})
                expect("s.x>=290")
                touch.send("Input.dispatchTouchEvent",{"type":"touchEnd","touchPoints":[]})
                page.wait_for_timeout(350)
                stopped=state()['x']
                page.wait_for_timeout(200)
                assert stopped==state()['x'],state()
                touch.detach()
            tap(1594,63,3)
            if i==9:
                tap(530,741,2)
                expect("s.level===10 && s.lives===-1")
                tap(1594,63,3)
            tap(1140,735,0)
        tap(350,614,2)
        restored=state()
        for key in ('level','x','y','count','score','lives'):
            assert restored[key]==saved[key],(saved,restored)
        assert not errors,errors
        print("PASS all ten practice vaults, unlimited lives, restart, thumb press/release and campaign restoration")
    def offline():
        page.goto(url,wait_until="domcontentloaded",timeout=90000)
        ready()
        page.wait_for_function("navigator.serviceWorker.controller!==null",timeout=90000)
        cached=page.evaluate("""async()=>{
            const names=(await caches.keys()).filter(k=>k.startsWith('echo-heist:'))
            const c=await caches.open(names[0])
            return (await c.keys()).map(r=>new URL(r.url).pathname)
        }""")
        assert sum('/Build/' in p for p in cached)==4,cached
        assert any('runner.css' in p for p in cached)
        assert sum(p.endswith('/icon.png') for p in cached)==2 and any(p.endswith('/maskable.png') for p in cached),cached
        tap(350,625,6);tap(840,830,2,550)
        walk(310);expect('s.count===1')
        tap(1595,55,3);saved=state()
        page.wait_for_timeout(680)
        page.context.set_offline(True)
        page.reload(wait_until="domcontentloaded",timeout=60000);ready()
        tap(350,625,2)
        after=state()
        for key in ['level','x','y','score','count','lives']:
            assert saved[key]==after[key],(saved,after)
        tap(1546,809,wait=80,anchor="right-bottom");expect('(s.flags&8)!==0')
        capture('offline')
        assert not errors,errors
        print('PASS offline reload, restored campaign and playable cached build')

    def presentation():
        page.goto(url,wait_until="domcontentloaded",timeout=90000)
        ready()
        tap(212,734,1);tap(1315,817,1)
        tap(1420,676,6);tap(866,823,2,520)
        expect("s.lives===1")
        walk(310);climb(427,601,"s");climb(650,802,"s")
        move("d");expect("s.page===4",18000);move(None)
        page.wait_for_timeout(720);capture("caught")
        tap(530,751,2)
        expect('s.lives===-1');tap(1200,849,2)
        tap(1599,57,3);tap(1150,743,0)
        tap(525,850,5)
        tap(1117,554,5);tap(252,465,5)
        tap(870,800,5);tap(1455,87,0)
        tap(337,628,2);tap(1598,60,3);tap(1126,745,0)
        tap(220,742,1);tap(1436,671,10);capture("replace")
        tap(1095,688,1);tap(1459,99,0)
        tap(317,623,2);expect("s.level===1 && s.lives===3")
        capture("reduced")
        assert not errors,errors
        print("PASS one-life defeat, guide recovery, saved-run confirmation, reduced effects and settings")

    def tour():
        page.goto(url,wait_until="domcontentloaded",timeout=90000)
        ready()
        tap(1100,77,14);capture("career")
        tap(1443,85,0);tap(217,737,1)
        tap(1181,688,2,200)
        tap(602,853,wait=120);tap(602,853,wait=150)
        capture("watch")
        expected=[4524,4351,5750,5147,5521,5841,7055,6477,7133,8205]
        for i,score in enumerate(expected):
            if i==9:
                expect("s.y<-1400 && s.level===10",90000);capture("upper-10")
            expect("s.page===4",90000)
            page.wait_for_timeout(1320)
            s=state()
            assert (s["score"],s["level"],s["lives"])==(score,i+1,-1),s
            capture("guide-%02d"%(i+1))
            tap(787,620,2 if i<9 else 14)
        capture("guide-end")
        tap(1460,100,0);tap(207,737,1)
        tap(1175,670,2);tap(620,862);tap(620,862);tap(620,862)
        tap(1250,850,2);capture("takeover")
        tap(1597,56,3);tap(1125,738,0)
        tap(354,625,6) # guides have neither trained nor unlocked the campaign
        assert not errors,errors
        print("PASS 10 Unity route guides with exact scores, changing playback speed and taking control without campaign rewards")

    def finale():
        import json
        page.goto(url,wait_until="domcontentloaded",timeout=90000)
        ready()
        for name in ["campaign-perfect","campaign-clear"]:
            data=json.loads(Path("Builds",name+".json").read_text())
            # Restore a separate test profile earned by the deterministic campaign.
            token=page.evaluate("localStorage.getItem('echo.local.key')")
            assert token
            response=page.request.put(url+"api/save",headers={"Authorization":"Bearer "+token},data=data)
            assert response.status==204,response.status
            tap(218,847,7);tap(1363,825)
            page.remove_listener("dialog",dismiss)
            page.once("dialog",lambda dialog:dialog.accept())
            page.locator("#restore").click()
            expect("s.page===0")
            page.on("dialog",dismiss)
            page.wait_for_timeout(380)
            capture(name+"-home")
            tap(350,618,14);capture(name)
            if name=="campaign-clear":
                tap(1200,822,2)
                assert state()["level"]==2
                tap(1593,68,3);tap(1131,748,0)
                # Check a saved mastery run takes priority over the end screen.
                tap(356,625,2);assert state()["level"]==2
                tap(1596,61,3);tap(1120,745,0)
            else:
                tap(689,821,11);tap(205,814,11);tap(1348,541,11);tap(847,830,11)
                tap(582,262,11);capture("nova")
                tap(1455,95,0);tap(1477,90,8);tap(353,291,8);tap(1461,93,0);capture("pinned")
        assert not errors,errors
        print("PASS real campaign and mastery profile restore, pursuit, favorite, achievements and unlocked gear")
    def devices():
        page.goto(url,wait_until="domcontentloaded",timeout=100000)
        ready()
        tap(340,624,6);tap(840,829,2,580)
        # Explicit test insets, including asymmetric camera cutouts and a bottom gesture bar.
        for w,h,l,t,r,b in [(874,402,62,0,62,21),(932,430,59,0,59,21),(812,375,44,0,44,21),
                            (800,360,38,0,0,12),(960,432,0,0,42,18),(667,375,0,0,0,0),
                            (1024,768,0,24,0,20),(896,824,22,12,8,22)]:
            page.set_viewport_size({"width":w,"height":h})
            page.evaluate("""p=>{document.body.style.padding=p.map(v=>v+'px').join(' ');
                dispatchEvent(new Event('resize'))}""",[t,r,b,l])
            page.wait_for_timeout(630)
            box=page.locator("#game").bounding_box()
            assert all(abs(box[k]-val)<1 for k,val in zip(['x','y','width','height'],[0,0,w,h])),box
            inset=page.evaluate("window.echoInsets")
            assert all(abs(a-b)<.001 for a,b in zip(inset,[l/w,t/h,r/w,b/h]))
            capture(f"edge-{w}")
            tap(1597,54,3)
            tap(768,626,2)
            tap(1528,797,wait=45,anchor="right-bottom")
            expect("s.flags&8",3500)
            page.wait_for_timeout(990)
        assert not errors,errors
        print('PASS full canvas, safe Pause and Jump on eight landscape layouts including 874x402 and foldable')
    def tune():
        page.goto(url,wait_until="domcontentloaded",timeout=100000)
        ready()
        tap(529,845,5);tap(330,684,13)
        session=page.context.new_cdp_session(page)
        def send(kind,pt=None,edge=""):
            points=[] if not pt else [dict(zip(("x","y"),coords(*pt,edge)),id=11)]
            session.send("Input.dispatchTouchEvent",{"type":kind,"touchPoints":points})
            page.wait_for_timeout(110)
        def drag(a,b,edge):
            send("touchStart",a,edge)
            send("touchMove",b,edge)
            send("touchEnd")
        # Change and move each control independently. The browser only sends player input.
        for i,(start,end) in enumerate([((168,773),(280,603)),((1528,797),(1275,447)),
                                        ((1288,830),(1260,756)),((1443,568),(1540,595))]):
            side="right-bottom" if i else "left-bottom"
            drag(start,end,side)
            tap(914,522,13,110);tap(854,635,13,110);tap(995,752,13,110)
        tap(690,385,13)
        capture("tuned")
        page.reload(wait_until="domcontentloaded",timeout=100000);ready()
        tap(345,621,6);tap(840,828,2,600)
        tap(1275,447,wait=60,anchor="right-bottom");expect("s.flags&8")
        page.wait_for_timeout(930)
        tap(1540,595,wait=40,anchor="right-bottom");expect("s.flags&1")
        send("touchStart",(175,604),"left-bottom");expect("s.x<425")
        send("touchEnd")
        tap(1260,756,wait=55,anchor="right-bottom");expect("s.flags&2")
        capture("tuned-play")
        tap(1597,54,3);tap(1140,740,0);tap(529,845,5);tap(333,670,13)
        tap(840,853,13);tap(1458,97,5);tap(1452,99,0);tap(344,627,2,1300)
        x=state()["x"]
        send("touchStart",(508,650),"left-bottom")
        page.wait_for_timeout(220)
        assert abs(state()["x"]-x)<3,state()
        send("touchMove",(650,650),"left-bottom")
        expect(f"s.x>{x+25}")
        send("touchEnd")
        page.wait_for_timeout(220)
        x=state()["x"]
        page.wait_for_timeout(200)
        assert abs(state()["x"]-x)<2
        assert not errors,errors
        print("PASS four draggable control positions, sliders, fixed mode, persistence, reset and free joystick")
    def two_thumbs():
        page.goto(url,wait_until="domcontentloaded",timeout=100000)
        ready()
        tap(340,624,6);tap(840,829,2,700)
        walk(427)
        session=page.context.new_cdp_session(page)
        def point(x,y,i=1):
            return dict(zip(("x","y"),coords(x,y,"left-bottom" if i==1 else "right-bottom")),id=i)
        def send(kind,*args):
            session.send("Input.dispatchTouchEvent",{"type":kind,"touchPoints":list(args)})
        home=point(168,773);up=point(168,643);down=point(168,900);left=point(38,773);jump=point(1528,797,2)
        send('touchStart',home);page.wait_for_timeout(70);send('touchMove',down)
        expect('(s.flags&4) && s.y>465',2200)
        expect('s.y===601 && !(s.flags&12)',2100)
        send('touchEnd');page.wait_for_timeout(135)
        send('touchStart',home);page.wait_for_timeout(85);send('touchMove',up)
        expect('(s.flags&4) && s.y<546',2200)
        print('Ascending',state())
        send('touchStart',up,jump)
        expect('(s.flags&12)===8 && s.y<490',1400)
        print('Released',state())
        for _ in range(8):
            page.wait_for_timeout(36)
            assert not state()['flags']&4,state()
        send('touchEnd')
        expect('!(s.flags&12)',2200)
        print('Landed',state())
        assert state()['y']==426,state()
        send('touchStart',home);page.wait_for_timeout(70);send('touchMove',down)
        expect('(s.flags&4) && s.y>480',1800)
        send('touchMove',left)
        expect('!(s.flags&4) && s.x<391',1700)
        send('touchEnd')
        expect('!(s.flags&12)',2000)
        print('Moved off the ladder',state())
        assert state()['y']==601 and state()['lives']==3 and not errors,(state(),errors)
        print("PASS two-thumb climb, jump with up held, no instant re-grab, landing and deliberate mid-ladder side exit")
    def ascent():
        page.goto(url,wait_until="domcontentloaded",timeout=90000)
        ready()
        tap(340,624,6);tap(840,829,2,1450);capture("standard-lens")
        tap(1597,54,3);tap(1200,130,3);capture("pause-map")
        tap(1280,760,2);tap(1597,54,3);tap(840,746,5)
        tap(297,879,5);tap(730,883,5);capture("wide-settings")
        tap(1455,98,3);tap(768,622,2,730);capture("wide-lens")
        walk(310);climb(427,601,"s")
        tap(1597,54,3);tap(1194,133,3);capture("visited-map");tap(1250,760,2)
        assert abs(state()["y"]-601)<4 and not errors
        print("PASS camera settings, pause map, descent and resume")
    try:
        if "--ascent" in sys.argv:
            ascent();sys.exit(0)
        if "--two-thumbs" in sys.argv:
            two_thumbs();sys.exit(0)
        if "--devices" in sys.argv:
            devices();sys.exit(0)
        if "--tune" in sys.argv:
            tune();sys.exit(0)
        if "--offline" in sys.argv:
            offline()
            sys.exit(0)
        if "--presentation" in sys.argv:
            presentation()
            sys.exit(0)
        if "--tour" in sys.argv:
            tour()
            sys.exit(0)
        if "--finale" in sys.argv:
            finale()
            sys.exit(0)
        if "--bench" in sys.argv:
            performance()
            sys.exit(0)
        if "--practice" in sys.argv:
            practice()
            sys.exit(0)
        if "--bridge" in sys.argv:
            bridge()
            sys.exit(0)
        if "--layout" in sys.argv:
            layouts()
            sys.exit(0)
        page.goto(url,wait_until="domcontentloaded",timeout=90000)
        ready()
        capture("home")
        tap(280,739,1);capture("levels")
        tap(1227,341,1)
        tap(1468,88,0);tap(520,845,5);capture("settings")
        tap(500,552,5);tap(500,552,5)
        tap(350,678,13);capture("controls")
        tap(950,272,13);tap(710,281,13)
        tap(1467,96,5);tap(1467,96,0)
        tap(1392,838,11);capture("locker")
        tap(232,390,11);tap(1330,359,11);capture("armor")
        tap(1460,93,0);tap(1090,849,12);capture("relay")
        tap(1460,93,0)
        tap(217,845,7);tap(780,840,8);capture("medals")
        tap(808,825,8);tap(1282,825,8);capture("challenges")
        tap(1450,100,0);tap(338,623,6);capture("training")
        tap(845,827,2,650);capture("start")
        assert state()["lives"]==3 and state()["x"]==498
        if "--route" in sys.argv:
            first_clear()
            sys.exit(0)
        tap(1540,810,wait=20,anchor="right-bottom")
        expect("(s.flags&8)!==0",3000)
        capture("jump")
        page.wait_for_timeout(950)
        if engine!="webkit":
            session=page.context.new_cdp_session(page)
            def multi(*points):
                touches=[dict(zip(("x","y"),coords(*pt,"left-bottom")),id=i) for i,pt in enumerate(points)]
                session.send("Input.dispatchTouchEvent",{"type":"touchStart" if not multi.active else ("touchMove" if points else "touchEnd"),"touchPoints":touches})
                multi.active=bool(points)
            multi.active=False
            multi((235,768))
            page.wait_for_timeout(175)
            multi((122,768))
            expect("s.x<454")
            x,y=coords(1541,805,"right-bottom")
            session.send("Input.dispatchTouchEvent",{"type":"touchStart","touchPoints":[{"x":x,"y":y,"id":1}]})
            expect("s.x<445 && (s.flags&8)!==0",3500)
            multi()
            capture("multitouch")
        else:
            page.keyboard.down("a")
            expect("s.x<360")
            page.keyboard.up("a")
        page.wait_for_timeout(800)
        tap(1490,608,wait=60,anchor="right-bottom")
        expect("(s.flags&1)!==0")
        capture("echo")
        tap(1340,836,wait=70,anchor="right-bottom");expect("(s.flags&2)!==0")
        orient();capture("rotated")
        tap(770,628,2)
        tap(1590,64,3);capture("pause")
        last=state()
        page.reload(wait_until="domcontentloaded",timeout=90000)
        ready();capture("resume")
        tap(369,625,2,100)
        current=state()
        assert current["level"]==last["level"] and current["count"]==last["count"] and current["score"]==last["score"]
        tap(1590,64,3)
        tap(1139,746,0)
        tap(534,748,9);capture("daily")
        tap(1261,413,2,500);capture("challenge")
        tap(1594,67,3);tap(1140,750,0)
        tap(389,649,2);assert state()["level"]==1
        capture("restored")
        if "--all-vaults" in sys.argv:
            tap(1594,65,3);tap(1150,750,0)
            seen=set()
            for i in range(10):
                date=datetime.datetime(2026,1,1,tzinfo=datetime.timezone.utc)+datetime.timedelta(days=i)
                page.clock.set_fixed_time(date)
                tap(531,735,9)
                tap(1261,413,2,540)
                for part in range(1,6):
                    page.clock.set_fixed_time(date+datetime.timedelta(milliseconds=160*part))
                    page.wait_for_timeout(95)
                page.wait_for_timeout(520)
                n=state()["level"]
                seen.add(n)
                capture("vault-%02d"%n)
                tap(1591,47,3);tap(1140,748,0)
            assert seen==set(range(1,11)),seen
        assert not errors,errors[:4]
        print("PASS",engine,"landscape menus, manual jump, echo, dash, pause, reload, rotation and daily isolation")
    except Exception:
        print("Errors",errors[:4])
        capture("failure")
        raise
    finally:
        browser.close()
