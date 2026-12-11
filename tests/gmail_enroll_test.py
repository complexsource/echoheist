"""Offline checks only. No Google accounts, GUI, browser, or credentials needed."""
from pathlib import Path
import sys
from types import SimpleNamespace
from unittest.mock import Mock
from urllib.parse import parse_qs, urlsplit

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
import gmail_enroll as setup

sample = {"client_id": "example.apps.googleusercontent.com", "client_secret": "synthetic",
          "auth_uri": "https://example.invalid/auth", "token_uri": "https://example.invalid/token"}
flow = setup.sender_flow({"installed": sample})
flow.redirect_uri = "http://127.0.0.1:60000/"
url, state = flow.authorization_url(prompt="consent", access_type="offline")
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
assert "ECHO_EMAIL_SECRET" not in current and current["ECHO_GMAIL_REFRESH_TOKEN"] == "simulated"
assert len(bytes.fromhex(setup.authorize(mock, True)["ECHO_EMAIL_SECRET"])) == 32
for scopes, token in [([], "sample"), ([setup.SCOPE, "openid"], "sample"), ([setup.SCOPE], None)]:
    credentials.granted_scopes, credentials.refresh_token = scopes, token
    try:
        setup.authorize(mock, False)
    except ValueError:
        continue
    raise AssertionError("Unexpected approval")
print("PASS local sender setup, fixed Google destinations, PKCE, restricted scope and secret preservation")
