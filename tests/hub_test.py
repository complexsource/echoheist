"""Run against the local-only server after generating 1.tape … 10.tape."""
import json
import secrets
import urllib.error
import urllib.request
from pathlib import Path

url = "http://127.0.0.1:8787/api/"
token = secrets.token_hex(32)
second = secrets.token_hex(32)

def request(route, value=None, method=None, key=token, status=200):
    headers = {"Content-Type": "application/json", "Authorization": "Bearer " + key}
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
me = request("me")
request("save", {"Best":[],"Gear":[]}, "PUT",status=400)
profile = {"Best":[0]*30,"Gear":[0]*6,"Unlocked":2}
request("save",profile,"PUT",status=204)
assert request("save") == profile
request("save",key=second,status=404)
guides=Path("game/Assets/Runner/Resources/HeistRoutes.txt").read_text().splitlines()
for n in range(1,11):
    tape=Path("Builds",str(n)+".tape").read_text()
    submission={"kind":"campaign","level":n,"mode":1,"day":0,"leg":-1,"tape":tape,"points":99999999}
    score=request("race",submission)
    assert 500 <= score["points"] < 100000
    request("race",submission)
    request("race",{**submission,"tape":tape[:16]},status=400)
    request("race",{**submission,"kind":"daily","day":-1},status=400)
    other=request(f"board?kind=campaign&level={n}&mode=1&friend="+me["id"],key=second)
    assert len(other)==1 and other[0]["points"]==score["points"]
    assert request("ghost/"+me["id"]+f"?level={n}&mode=1",key=second)["tape"]==tape
    alternate=request("race",{**submission,"tape":guides[n-1]})
    fastest=request(f"board?kind=campaign&level={n}&mode=1&friend="+me["id"]+"&sort=time")
    assert fastest[0]["ms"]==min(score["ms"],alternate["ms"])
    assert request("ghost/"+me["id"]+f"?level={n}&mode=1&sort=time")["tape"] in [tape,guides[n-1]]
    ranked=request(f"board?kind=campaign&level={n}&mode=1&friend="+me["id"])
    assert ranked[0]["points"]==max(score["points"],alternate["points"])
    if n==me["day"]%10+1:
        request("race",{**submission,"kind":"daily","day":me["day"]})
    week=(me["day"]+2)//7
points=ms=0
for leg in range(3):
    n=(week*3+leg*3)%10+1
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
