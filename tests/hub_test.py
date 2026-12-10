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
    if n==me["day"]%10+1:
        request("race",{**submission,"kind":"daily","day":me["day"]})
    week=(me["day"]+2)//7
    if n==(week*3)%10+1:
        request("race",{**submission,"kind":"relay","day":me["day"],"leg":0})
assert request("board?kind=campaign&level=1&mode=1&friend=")
print("PASS ten verified races, daily and weekly checks, duplicate suppression, tampered inputs, private profiles, friend filters and ghost download")
