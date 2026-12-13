"""Exercise public fail-closed behavior separately from synthetic multiplayer traffic."""
import json
import time
import secrets
import os
import struct
import hmac
import hashlib


def exercise(req, headers, account, auth, docker, app, key):
    admin = {"Cookie": headers["Set-Cookie"].split(";")[0], "X-Echo-Admin": "1"}
    def post(path, body, credentials, status=204):
        code, data, _ = req("POST", path, body, credentials)
        assert code == status, (path, code, status)
        return json.loads(data) if code == 200 else None

    other = post("/api/guest", {}, {}, 200)
    second = {"Authorization": "Bearer " + other["token"]}
    a, b = account["id"], other["id"]
    ghost = f"/api/ghost/{a}?level=1&mode=1"
    assert req("GET", ghost, headers=second)[0] == 403
    sharing="/api/privacy"
    board="/api/board?kind=campaign&mode=1&level=1&details=true"
    def fetch(path,actor):
        status,raw,_=req("GET",path,headers=actor)
        assert status==200,(path,status)
        return json.loads(raw)
    assert fetch("/api/me",auth)["privacy"]==fetch(sharing,auth)
    link=post("/api/code",{"code":"device"},auth,200)["code"]
    linked={"Authorization":"Bearer "+post("/api/redeem",{"code":link},{},200)["token"]}
    pending=post("/api/code",{"code":"device"},auth,200)["code"]
    assert fetch("/api/me",linked)["id"]==a
    status,raw,_=req("DELETE","/api/sessions/others",headers=auth)
    assert status==200 and json.loads(raw)["removed"]>=1
    assert req("GET","/api/me",headers=linked)[0]==401
    post("/api/redeem",{"code":pending},{},400)
    assert fetch("/api/me",auth)["id"]==a
    def enable(actor):
        current=fetch(sharing,actor)
        assert not current["social"] and not current["rankings"]
        choice={**current,"social":True,"rankings":True}
        assert req("PUT",sharing,{**choice,"notice":999},actor)[0]==409
        assert req("PUT",sharing,{**choice,"advertising":True},actor)[0]==400
        assert req("PUT",sharing,choice,actor)[0]==200
        assert req("PUT",sharing,choice,actor)[0]==409
    assert not fetch(board,second)["rows"]
    enable(auth)
    assert [r["id"] for r in fetch(board,second)["rows"]]==[a]
    post("/api/friend", {"id": b, "action": "request"}, auth,403)
    enable(second)
    def become_friends():
        post("/api/friend", {"id": b, "action": "request"}, auth)
        post("/api/friend", {"id": a, "action": "accept"}, second)
        assert fetch("/api/friends",auth)["rows"][0]["id"]==b
    become_friends()
    assert req("DELETE",sharing,headers=auth)[0]==204
    assert not fetch(board,second)["rows"] and not fetch("/api/friends",second)["rows"]
    assert req("GET",ghost,headers=second)[0]==403
    enable(auth)
    become_friends()
    post("/api/challenge", {"id": b, "level": 1, "mode": 1}, auth)
    assert req("GET", ghost + "&invite=true", headers=second)[0] == 200
    recovery=post("/api/code",{"code":"recovery"},auth,200)["code"]
    revision=fetch("/admin/data/player?id="+a,admin)["account"]["revision"]
    post("/admin/data/player-change",{"action":"suspend","reason":"Policy violation","id":a,"revision":revision},admin)
    assert req("GET","/api/me",headers=auth)[0]==401
    assert not fetch("/api/friends",second)["rows"] and not fetch("/api/challenges",second)["rows"]
    assert not fetch(board,second)["rows"] and req("GET",ghost,headers=second)[0]==403
    post("/api/redeem",{"code":recovery},{},403)
    post("/admin/data/player-change",{"action":"reactivate","reason":"Review completed","id":a,"revision":revision+1},admin)
    auth["Authorization"]="Bearer "+post("/api/redeem",{"code":recovery},{},200)["token"]
    assert fetch("/api/friends",second)["rows"] and fetch("/api/challenges",second)["rows"]
    assert req("GET",ghost,headers=second)[0]==200
    post("/api/block", {"id": a, "blocked": True}, second)
    assert fetch("/api/blocks?page=0",second)=={"rows":[{"id":a}],"more":False}
    assert req("GET","/api/blocks?page=-1",headers=second)[0]==400
    assert fetch("/api/blocks",auth)["rows"]==[]
    post("/api/friend", {"id": b, "action": "request"}, auth, 403)
    post("/api/friend", {"id": a, "action": "request"}, second, 403)
    post("/api/challenge", {"id": b, "level": 1, "mode": 1}, auth, 403)
    assert req("GET", ghost, headers=second)[0] == 403
    assert req("GET", ghost + "&invite=true", headers=second)[0] == 403
    for path in ["friends", "challenges", "board?kind=campaign&mode=1&level=1&details=true"]:
        response = req("GET", "/api/" + path, headers=second)
        assert response[0] == 200 and not json.loads(response[1])["rows"], path
    post("/api/report", {"id": a, "category": "unlisted"}, second, 400)
    for _ in range(2):
        post("/api/report", {"id": a, "category": "replay"}, second)
    reports = json.loads(req("GET", "/admin/data/reports", headers=admin)[1])["rows"]
    assert len(reports) == 1 and "reporter" not in reports[0]
    close = {"ticket": reports[0]["ticket"], "status": "dismissed", "decision": "Verified replay comparison"}
    post("/admin/data/resolve", close, admin)
    post("/admin/data/resolve", close, admin, 409)
    post("/api/block", {"id": a, "blocked": False}, second)
    assert fetch("/api/blocks",second)["rows"]==[]
    assert req("GET", ghost, headers=second)[0] == 403
    for hidden in (True, False):
        post("/admin/data/visibility",{"id":b,"hidden":hidden,"reason":"Rate limit review"},admin)
    history=json.loads(req("GET","/admin/data/audit",headers=admin)[1])["rows"]
    assert [r["hidden"] for r in history]==[0,1] and all(r["operator_id"]=="bootstrap" for r in history)
    recovery = post("/api/code", {"code": "recovery"}, second, 200)["code"]
    page = "/delete-account/"
    assert req("GET", page)[0] == 200
    form = {"Content-Type": "application/x-www-form-urlencoded"}
    data = ("confirm=yes&code=" + recovery).encode()
    assert req("GET",page+"withdraw")[0]==200
    assert req("POST",page+"withdraw",data,{**form,"Origin":"https://other.invalid"})[0]==403
    assert req("POST",page+"withdraw",data,form)[0]==200
    assert not fetch(sharing,second)["social"]
    assert req("POST", page, data, {**form, "Origin": "https://other.invalid"})[0] == 403
    assert req("POST", page, data, form)[0] == 200
    assert req("POST", page, data, form)[0] == 400
    assert req("GET", "/api/me", headers=second)[0] == 401
    print("PASS friend-only ghosts, bilateral block, reports, review, deletion and token invalidation")

    # A second instance uses production restrictions with ephemeral authority keys.
    admin_secret = secrets.token_hex(32)
    seed = secrets.token_bytes(20)
    spare = secrets.token_hex(10).upper()
    users = json.dumps([dict(id="test-analyst", roles=["analyst"], totpHex=seed.hex(),
                             recovery=[hashlib.sha256(spare.encode()).hexdigest().upper()],
                             digest=hashlib.sha256(admin_secret.encode()).hexdigest().upper())])
    import subprocess
    subprocess.run(["docker","exec","-d","-e","PORT=3001","-e","ECHO_ISOLATED_TEST=0","-e","ECHO_OPERATORS",
                    app,"node","server.js"],env={**os.environ,"ECHO_OPERATORS":users},check=True)
    def public(method, path, body=None, headers=None):
        return req(method, path, body, headers, port=int(os.environ.get('ECHO_TEST_PORT',18772))+1)
    for _ in range(50):
        try:
            if public("GET", "/health")[0] == 200:
                break
        except OSError:
            pass
        time.sleep(.45)
    else:
        raise AssertionError("Private-play instance failed to start")
    assert public("POST","/api/guest",{"age":99,"country":"US"})[0] == 403
    assert public("GET","/api/me",headers=auth)[0] == 403
    assert public("GET","/signin/Google")[0] == 403
    assert public("GET",page)[0] == 200
    login="/admin/data/login"
    assert json.loads(public("GET",login)[1])=={"mfaRequired":True}
    assert json.loads(req("GET",login)[1])=={"mfaRequired":False}
    hdr={"X-Echo-Admin":"1"}
    creds={"key":admin_secret}
    assert public("POST",login,creds,hdr)[0]==401
    mac=hmac.new(seed,struct.pack(">Q",int(time.time())//30),hashlib.sha1).digest()
    creds["code"]=str((int.from_bytes(mac[mac[-1]&15:][:4],"big")&0x7fffffff)%1000000).zfill(6)
    status,_,out=public("POST",login,creds,hdr)
    assert status==204,status
    assert public("POST",login,creds,hdr)[0]==401
    analyst={"Cookie":out["Set-Cookie"].split(";")[0]}
    assert public("GET","/admin/data/overview",headers=analyst)[0]==200
    assert public("GET","/admin/data/arena",headers=analyst)[0]==200
    for path in ("player-change","player-identity","arena-prize"):
        assert public("POST","/admin/data/"+path,{"id":a},{**analyst,**hdr})[0]==403
    for path in ["players","player-history","reports","audit","launch","LAUNCH/","Reports/","unlisted"]:
        assert public("GET","/admin/data/"+path,headers=analyst)[0]==403

    assert public("POST",login,{"key":admin_secret,"code":"0"*20},hdr)[0]==401
    backup={"key":admin_secret,"code":spare}
    status,_,spare_session=public("POST",login,backup,hdr)
    assert status==204 and public("POST",login,backup,hdr)[0]==401
    assert public("GET","/admin/data/overview",headers=analyst)[0]==401
    replacement={"Cookie":spare_session["Set-Cookie"].split(";")[0],**hdr}
    detail=json.loads(public("GET","/admin/data/overview",headers=replacement)[1])["operator"]
    assert detail["mfa"] and detail["access"][0]["action"]=="recovery"
    assert public("POST","/admin/data/revoke",{},replacement)[0]==204
    assert public("GET","/admin/data/players",headers=replacement)[0]==403
    print("PASS one-use owner recovery, stale session revocation, audit and role limits")

    policy="/admin/data/launch"
    params={"revision":0,"reason":"Restricted QA markets","settings":{"accounts":True,"social":False,
            "events":False,"minimumAge":18,"countries":["IN","CA","GB","AU","US"]}}
    for change in [{"minimumAge":13},{"countries":["XX"]},{"advertising":True},{"purchases":True}]:
        post(policy,{**params,"settings":{**params["settings"],**change}},admin,400)
    current=post(policy,params,admin,200)
    assert current["current"]["revision"]==1 and not current["effective"]["accountAccess"]
    post(policy,params,admin,409)
    assert req("GET","/api/friends",headers=auth)[0]==403
    assert public("POST","/api/guest",{})[0]==403
    if os.environ.get("ECHO_DASHBOARD_QA")=="1":
        from operations_ui import exercise_ui
        exercise_ui(req,"https://staging.echo.invalid",key)
    assert public("PUT",sharing,{"social":True},auth)[0]==403
    assert public("DELETE",sharing,headers=auth)[0]==204
    status,raw,_=public("GET",sharing,headers=auth)
    assert status==200 and not json.loads(raw)["rankings"]
    print("PASS private defaults, notice and revision checks, withdrawal, social teardown and ranking visibility")
    assert public("DELETE","/api/sessions/others",headers=auth)[0]==200
    assert public("DELETE","/api/account",headers=auth)[0]==204
    assert public("DELETE","/api/account",headers=auth)[0]==401
    print("PASS restricted public access, MFA replay, roles, revision guard, release locks and deletion during lockdown")
