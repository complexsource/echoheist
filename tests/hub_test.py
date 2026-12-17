"""Run against the local-only server after generating 1.tape … 10.tape."""
import json
import os
import urllib.error
import urllib.request
from pathlib import Path

url=os.environ.get("ECHO_TEST_URL","http://127.0.0.1:8787/")+"api/"
tapes=Path(os.environ.get("ECHO_TEST_TAPES","Builds"))
token = ""
staged=os.environ.get("ECHO_HUB_STAGING")=="1"
legacy=os.environ.get("ECHO_LEGACY_HUB")=="1"
staging_port=int(os.environ.get('ECHO_TEST_PORT',18772))
if staged and (legacy or not 1024<=staging_port<=65534 or url!=f"http://127.0.0.1:{staging_port}/api/"):
    raise ValueError("Only the isolated loopback adapter can use test proxy headers")

def request(route, value=None, method=None, key=None, status=200,rev=None):
    if key is None:key=token
    headers = {"X-Echo-Rules":"11", "Content-Type": "application/json", "Authorization": "Bearer " + key}
    if staged:
        headers.update({"Host":"staging.echo.invalid","Origin":"https://staging.echo.invalid",
                        "X-Forwarded-Proto":"https","X-Forwarded-For":"192.0.2.18"})
    if rev is not None:headers["If-Match"]=str(rev)
    req = urllib.request.Request(url+route, None if value is None else json.dumps(value).encode(), headers, method=method)
    try:
        with urllib.request.urlopen(req, timeout=15) as response:
            result, data = response.status, response.read()
    except urllib.error.HTTPError as error:
        result, data = error.code, error.read()
    assert result == status, (route, result, data[:200])
    if data and status == 200:
        return json.loads(data)

request("me",key="fake",status=401)
request("me",key="a"*64,status=401)
token=request("guest",{},"POST")["token"]
second=request("guest",{},"POST")["token"]
me = request("me")
if not legacy:
    for actor in (token,second):
        prefs=request("privacy",key=actor)
        assert not prefs["social"] and not prefs["rankings"]
        request("privacy",{**prefs,"social":True,"rankings":True},"PUT",key=actor)
request("save", {"Best":[],"Gear":[]}, "PUT",status=400)
profile = {"Best":[0]*30,"Gear":[0]*6,"Unlocked":2,"LegacyRuns":[],"LegacyRoutes":[],"LegacyMillis":[]}
request("save",profile,"PUT",status=428)
request("save",profile,"PUT",status=204,rev=0)
assert request("save") == profile
request("save",key=second,status=404)
guides=Path("game/Assets/Runner/Resources/HeistRoutes.txt").read_text().splitlines()
for n in range(1,11):
    tape=(tapes/(str(n)+".tape")).read_text()
    submission={"kind":"campaign","level":n,"mode":1,"day":0,"leg":-1,"tape":tape,"points":99999999}
    score=request("race",submission)
    assert 500 <= score["points"] < 100000
    request("race",submission)
    request("race",{**submission,"tape":tape[:16]},status=400)
    request("race",{**submission,"kind":"daily","day":-1},status=400)
    other=request(f"board?kind=campaign&level={n}&mode=1&friend="+me["id"],key=second)
    assert len(other)==1 and other[0]["points"]==score["points"]
    if legacy:
        assert request("ghost/"+me["id"]+f"?level={n}&mode=1",key=second)["tape"]==tape
    else:
        request("ghost/"+me["id"]+f"?level={n}&mode=1",key=second,status=403)
        assert request("ghost/"+me["id"]+f"?level={n}&mode=1")["tape"]==tape
    alternate=request("race",{**submission,"tape":guides[n-1]})
    fastest=request(f"board?kind=campaign&level={n}&mode=1&friend="+me["id"]+"&sort=time")
    assert fastest[0]["ms"]==min(score["ms"],alternate["ms"])
    assert request("ghost/"+me["id"]+f"?level={n}&mode=1&sort=time")["tape"] in [tape,guides[n-1]]
    ranked=request(f"board?kind=campaign&level={n}&mode=1&friend="+me["id"])
    assert ranked[0]["points"]==max(score["points"],alternate["points"])
day=me["day"]
week=(day+2)//7
n=1+day%5*10+(day//5+day%5*3)%10
assert me["daily"]==n
played=set(range(1,11))|{n}
request("race",{**submission,"kind":"daily","day":day,"level":n,"tape":guides[n-1]})
points=ms=0
for leg in range(3):
    n=1+(week+leg*2)%5*10+(week//5+leg*3)%10
    played.add(n)
    entry={"kind":"relay","day":me["day"],"leg":leg,"mode":1,"level":n,"tape":guides[n-1]}
    if leg>0: request("race",entry,key=second,status=400)
    result=request("race",entry)
    request("race",entry)
    points+=result["points"]
    ms+=result["ms"]
    combined=request("board?kind=weekly&level=0&mode=1&friend="+me["id"])
    if leg<2: assert not combined
    else: assert combined==[{"id":me["id"],"points":points,"ms":ms}]
assert request("board?kind=campaign&level=1&mode=1&friend=")
print("PASS ten verified races, fastest runs, daily and combined weekly checks, duplicate suppression, tampered inputs, private profiles, friend filters and ghost download")
request("profile",{"name":"<script>","avatar":2},"PUT",status=400)
assert request("profile",{"name":"Comet-09","avatar":2},"PUT")["name"]=="Comet-09"
for i in range(3):
    u=request("checkin",{},"POST")
    assert u["total"]==u["streak"]==1 and u["lastLogin"]==me["day"]
assert u["wins"]==len(played) and u["seasonWins"]==len(played)
request("save",profile,"PUT",rev=0,status=409)
request("save",profile,"PUT",rev=1,status=204)
request("save",profile,"PUT",rev=1,status=409)
other=request("me",key=second)["id"]
def social(act,ident):return dict(action=act,id=ident,level=1,mode=1)
request("challenge",social("send",other),"POST",status=403)
request("friend",social("request",other),"POST",status=204)
request("friend",social("accept",other),"POST",status=400)
assert request("friends",key=second)["rows"][0]["status"]=="invite"
request("friend",social("accept",me["id"]),"POST",key=second,status=204)
request("challenge",social("send",other),"POST",status=204)
assert request("challenges",key=second)["rows"][0]["name"]=="Comet-09"
board="board?kind=campaign&level=1&mode=1&crew=true&details=true"
assert any(r["id"]==me["id"] for r in request(board,key=second)["rows"])
ghost="ghost/"+me["id"]+"?level=1&mode=1&invite=true"
assert request(ghost,key=second)["tape"]
request(ghost,status=404)
request("friend",social("remove",other),"POST",status=204)
request(ghost,key=second,status=404 if legacy else 403)
assert not request(board,key=second)["rows"]
for kind in ["device","recovery"]:
    code=request("code",{"code":kind},"POST")["code"]
    restore=request("redeem",{"code":code},"POST")
    request("redeem",{"code":code},"POST",status=400)
    assert restore["id"]==me["id"] and request("save",key=restore["token"])==profile
    if kind=="device":assert request("me")["id"]==restore["id"]
    else:request("me",status=401)
    token=restore["token"]
request("account",method="DELETE",status=204)
request("me",status=401)
request("account",method="DELETE",key=second,status=204)
print("PASS sessions, profile validation, check-in idempotency, sync conflict, friend permissions, invitations, recovery, revocation and deletion")
