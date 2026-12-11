"""Offline checks only. No Google accounts, GUI, browser, or credentials needed."""
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
from queue import Queue
import sys
from types import SimpleNamespace
from unittest.mock import Mock, PropertyMock, patch
from urllib.parse import parse_qs, urlsplit, urlencode
from http.client import HTTPConnection

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
import gmail_enroll as setup

sample = {"client_id": "example.apps.googleusercontent.com", "client_secret": "synthetic",
          "auth_uri": "https://example.invalid/auth", "token_uri": "https://example.invalid/token"}
flow = setup.sender_flow({"installed": sample})
flow.redirect_uri = "http://127.0.0.1:60000/"
shown = []
flow.show_link = shown.append
url, state = flow.authorization_url(prompt="consent", access_type="offline")
assert shown == [url]
parts = urlsplit(url)
params = parse_qs(parts.query)
assert parts.scheme == "https" and parts.netloc == "accounts.google.com"
assert flow.client_config["token_uri"] == "https://oauth2.googleapis.com/token"
assert params["state"] == [state] and params["scope"] == [setup.SCOPE]
assert params["code_challenge_method"] == ["S256"] and "code_verifier" not in params
assert "synthetic" not in url
mock = Mock()
credentials = SimpleNamespace(client_id=sample["client_id"], client_secret=sample["client_secret"],
                              refresh_token="simulated", granted_scopes=[setup.SCOPE])
mock.run_local_server.return_value = credentials
current = setup.authorize(mock, False)
arguments = mock.run_local_server.call_args.kwargs
assert arguments["host"] == "127.0.0.1" and arguments["port"] == 0 and not arguments["authorization_prompt_message"]
assert arguments["open_browser"] and arguments["login_hint"] == "echoheist@cxsource.tech"
setup.authorize(mock, False, shown.append)
assert mock.run_local_server.call_args.kwargs["open_browser"] is False
assert "ECHO_EMAIL_SECRET" not in current and current["ECHO_GMAIL_REFRESH_TOKEN"] == "simulated"
assert len(bytes.fromhex(setup.authorize(mock, True)["ECHO_EMAIL_SECRET"])) == 32
for scopes, token in [([], "sample"), ([setup.SCOPE, "openid"], "sample"), ([setup.SCOPE], None)]:
    credentials.granted_scopes, credentials.refresh_token = scopes, token
    try:
        setup.authorize(mock, False)
    except ValueError:
        continue
    raise AssertionError("Unexpected approval")

# Exercise Google's installed library and its actual loopback listener. Only the
# token exchange is replaced. This test neither opens a browser nor contacts Google.
credentials.granted_scopes, credentials.refresh_token = [setup.SCOPE], "synthetic"
flow = setup.sender_flow({"installed": sample})
links = Queue()
with patch.object(flow, "fetch_token") as exchange, \
        patch.object(type(flow), "credentials", new_callable=PropertyMock, return_value=credentials), \
        patch("webbrowser.get", side_effect=AssertionError("Browser launched")), \
        ThreadPoolExecutor(max_workers=1) as executor:
    future = executor.submit(setup.authorize, flow, False, links.put)
    permission = urlsplit(links.get(timeout=5))
    assert permission.hostname == "accounts.google.com"
    request = parse_qs(permission.query)
    callback = urlsplit(request["redirect_uri"][0])
    assert callback.hostname == "127.0.0.1" and callback.port
    assert request["scope"] == [setup.SCOPE] and request["code_challenge_method"] == ["S256"]
    assert request["login_hint"] == ["echoheist@cxsource.tech"]
    conn = HTTPConnection(callback.hostname, callback.port, timeout=5)
    try:
        conn.request("GET", callback.path+"?"+urlencode({"state":request["state"][0],"code":"offline-fixture"}))
        reply = conn.getresponse()
        assert reply.status == 200 and b"Return to Echo Heist" in reply.read()
    finally:
        conn.close()
    assert future.result(timeout=5)["ECHO_GMAIL_REFRESH_TOKEN"] == "synthetic"
    claim = parse_qs(urlsplit(exchange.call_args.kwargs["authorization_response"]).query)
    assert claim["state"] == request["state"] and claim["code"] == ["offline-fixture"]
print("PASS local sender setup, manual-browser loopback, fixed Google destinations, PKCE, restricted scope and secret preservation")
