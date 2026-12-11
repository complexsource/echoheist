"""Windows phone preview for Echo Heist. The HTTP server never serves a directory."""
from argparse import ArgumentParser
from hashlib import sha256
from http.cookies import CookieError, SimpleCookie
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from ipaddress import IPv4Address, IPv4Network
import io
import json
from pathlib import Path
import secrets
import socket
import sys
from threading import Event, Thread
import time
from urllib.parse import parse_qs, urlsplit
import webbrowser

import phone_build as unity

TOOLS = Path(__file__).resolve().parent
sys.path.insert(0, str(unity.CACHE / "lib"))

PORT = 8814
DEFAULT = "Save web styles for immediate updates. Unity changes reload after compilation. Keep the preview running while you work."
STOP = Event()
STOP_FILE = unity.CACHE / "stop.request"


def local_address():
    # Selecting a route on a UDP socket does not transmit a packet.
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sock:
        sock.connect(("192.0.2.1", 80))
        return sock.getsockname()[0]


def private(ip):
    return any(IPv4Address(ip) in IPv4Network(cidr) for cidr in ("10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16"))


def qr(url):
    import segno
    out = io.BytesIO()
    segno.make_qr(url, error="m").save(out, kind="png", scale=10, border=4, dark="#07162b")
    return out.getvalue()


def shell():
    return {name: (unity.WEB / name).read_bytes() for name in unity.SHELL}


def short(data):
    return sha256(data).hexdigest()[:16]


class Preview:
    def __init__(self, address, port):
        self.address, self.port = address, port
        self.key = secrets.token_urlsafe(20)
        self.link = f"http://{address}:{port}/play/?key={self.key}"
        self.code = qr(self.link)
        self.panel = (TOOLS / "phone_panel.html").read_text(encoding="utf-8-sig").replace(
            "SESSION_ID", short(self.key.encode())).replace("TOKEN", self.key).replace(
            "ADDRESS", f"{address}:{port}").encode()
        self.clients = {}
        self.current, self.previous = {}, {}
        self.version, self.css = "", ""
        self.status("busy", "STARTING", "Checking for a saved Unity player.")
        self.js = (TOOLS / "phone_live.js").read_bytes()
        self.wrapper = shell()
        self.built = None
        for root in (unity.LAST, unity.ROOT / "Builds/EchoWeb"):
            try:
                data = unity.player(root)
                if root == unity.LAST:
                    self.built = json.loads((root / "source.json").read_text())
                self.publish(data)
                break
            except (OSError, ValueError):
                continue

    def status(self, state, title, hint):
        self.info = dict(state=state, title=title, hint=hint)

    def publish(self, game=None):
        if game is not None:
            self.game = game
            self.game_id = secrets.token_hex(8)
        if not hasattr(self, "game"):
            return
        files = {**self.game, **self.wrapper, "live.js": self.js}
        version = self.game_id + short(files["runner.js"] + files["game.webmanifest"])
        css = short(files["runner.css"])
        dev = f'<script src="live.js" data-version="{version}" data-css="{css}"></script>'
        files["index.html"] = files["index.html"].replace(b"</body>", dev.encode() + b"</body>")
        # Do not install the production offline cache on the loopback preview.
        files["runner.js"] = files["runner.js"].replace(b"fit();cachePlayer();", b"fit();")
        if game is not None:
            self.previous = {k: v for k, v in self.current.items() if k.startswith("Build/")}
        self.current = files
        self.version, self.css = version, css

    def watch(self):
        seen, changed = None, 0
        attempted = None
        while not STOP.is_set() and not STOP_FILE.exists():
            try:
                new = shell()
                if new != self.wrapper and all(new.values()):
                    self.wrapper = new
                    self.publish()
                    print("Web shell updated.", flush=True)
                files = unity.inputs()
                if files != seen:
                    seen, changed = files, time.monotonic()
                elif seen != attempted and time.monotonic() - changed > 1.25:
                    fingerprint = unity.digest(files)
                    if fingerprint != self.built:
                        self.status("busy", "UNITY IS BUILDING", "The last working player stays available. The new build will load automatically.")
                        attempted = seen
                        data = unity.build(files, fingerprint)
                        if unity.inputs() != seen:
                            continue
                        self.publish(data)
                        self.built = fingerprint
                    attempted = seen
                    self.status("ready", "LIVE RELOAD ON", DEFAULT)
            except (OSError, RuntimeError, ValueError) as error:
                self.status("error", "BUILD NEEDS ATTENTION", "Check the preview terminal and Builds/PhonePreview/unity.log. Save an edit or restart to retry.")
                print(error, flush=True)
            STOP.wait(0.75)


class Handler(BaseHTTPRequestHandler):
    timeout = 15

    def log_message(self, *args):
        # QR tokens should never appear in a request log.
        pass

    def send(self, data, kind="text/plain", status=200, cookie=None, immutable=False):
        self.send_response(status)
        self.send_header("Content-Type", kind)
        self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header("Referrer-Policy", "no-referrer")
        self.send_header("X-Frame-Options", "DENY")
        self.send_header("Cross-Origin-Resource-Policy", "same-origin")
        self.send_header("Cache-Control", "private, max-age=31536000, immutable" if immutable else "no-store")
        self.send_header("Content-Length", str(len(data)))
        if cookie:
            self.send_header("Set-Cookie", f"EchoPreview={cookie}; HttpOnly; SameSite=Lax; Path=/play/")
            self.send_header("Location", "/play/")
        self.end_headers()
        if self.command != "HEAD":
            try:
                self.wfile.write(data)
            except (ConnectionError, TimeoutError):
                pass

    def json(self, data):
        self.send(json.dumps(data).encode(), "application/json")

    def do_HEAD(self):
        self.do_GET()

    def do_GET(self):
        app = self.server.app
        host, port = self.server.server_address
        local = host == "127.0.0.1"
        if self.headers.get("Host") != f"{host}:{port}" or not (local or private(self.client_address[0])):
            return self.send(b"Wrong host", status=403)
        try:
            url = urlsplit(self.path)
        except ValueError:
            return self.send(b"Bad URL", status=400)
        if local:
            if url.path == "/":
                return self.send(app.panel, "text/html; charset=utf-8")
            if url.path == "/qr.png":
                return self.send(app.code, "image/png")
            if url.path == "/display.ttf":
                return self.send((unity.ROOT / "game/Assets/EchoHeist/Resources/BarlowCondensed-Bold.ttf").read_bytes(), "font/ttf")
            if url.path == "/status":
                now = time.monotonic()
                count = sum(t > now - 10 for t in app.clients.copy().values())
                return self.json(dict(**app.info, phones=count, session=short(app.key.encode())))
        if not url.path.startswith("/play/"):
            return self.send(b"Not found", status=404)
        name = url.path[6:] or "index.html"
        cookies = SimpleCookie()
        try:
            cookies.load(self.headers.get("Cookie", ""))
        except (ValueError, CookieError):
            return self.send(b"Bad cookie", status=400)
        scan = name == "index.html" and parse_qs(url.query).get("key") == [app.key]
        # Exchange the QR key before loading even the first-build waiting page.
        if scan:
            return self.send(b"", status=303, cookie=app.key)
        if "EchoPreview" not in cookies or cookies["EchoPreview"].value != app.key:
            return self.send(b"Scan the current Echo Heist QR code on your PC.", status=403)
        if name == "revision":
            if not local:
                now = time.monotonic()
                app.clients[self.client_address[0]] = now
                if len(app.clients) > 32:
                    for ip, last in app.clients.copy().items():
                        if now - last > 60:
                            app.clients.pop(ip, None)
            return self.json(dict(version=app.version, css=app.css))
        if not app.current and name == "index.html":
            return self.send(b'<meta http-equiv="refresh" content="5"><body style="background:#07162b;color:white;font:24px system-ui">Preparing Echo Heist. This page will refresh automatically.</body>', "text/html")
        data = app.current.get(name, app.previous.get(name))
        if data is None:
            return self.send(b"Not found", status=404)
        kind = {".html": "text/html; charset=utf-8", ".css": "text/css", ".js": "text/javascript",
                ".png": "image/png", ".ttf": "font/ttf", ".webmanifest": "application/manifest+json",
                ".txt": "text/plain"}.get(Path(name).suffix, "application/octet-stream")
        self.send(data, kind, immutable=name.startswith("Build/"))


def serve(app):
    servers = []
    try:
        for ip in dict.fromkeys(("127.0.0.1", app.address)):
            server = ThreadingHTTPServer((ip, app.port), Handler)
            server.app = app
            servers.append(server)
            Thread(target=server.serve_forever, daemon=True).start()
        return servers
    except OSError:
        for server in servers:
            server.shutdown()
            server.server_close()
        raise


def main():
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("--address", help="Override the default adapter with the PC's private LAN address")
    parser.add_argument("--no-open", action="store_true")
    parser.add_argument("--stop", action="store_true", help="Stop the local preview when the current build finishes")
    args = parser.parse_args()
    if args.stop:
        unity.CACHE.mkdir(parents=True, exist_ok=True)
        STOP_FILE.touch()
        print("Stop requested. An active Unity build will finish first.")
        return
    unity.CACHE.mkdir(parents=True, exist_ok=True)
    ip = str(IPv4Address(args.address or local_address()))
    if not private(ip):
        raise SystemExit("Connect to a trusted local network and specify --address <PC LAN IPv4>.")
    dashboard = f"http://127.0.0.1:{PORT}/"
    try:
        with socket.create_connection(("127.0.0.1", PORT), timeout=1):
            import urllib.request
            with urllib.request.urlopen(dashboard + "status", timeout=2) as response:
                if "phones" not in json.load(response):
                    raise RuntimeError("Port 8814 is in use by another application.")
            print("Preview already running at", dashboard)
            if not args.no_open:
                webbrowser.open(dashboard)
            return
    except (ConnectionRefusedError, TimeoutError):
        pass
    print("Unity:", unity.editor(), flush=True)
    app = Preview(ip, PORT)
    servers = serve(app)
    STOP_FILE.unlink(missing_ok=True)
    picture = unity.CACHE / "Scan-Echo-Heist.png"
    picture.write_bytes(app.code)
    print("PC dashboard:", dashboard, "\nQR image:", picture, "\nWi-Fi address:", ip,
          "\nKeep this terminal open. Stop with Ctrl+C.", flush=True)
    if not args.no_open:
        webbrowser.open(dashboard)
    try:
        app.watch()
    except KeyboardInterrupt:
        print("Stopping the preview.")
    finally:
        STOP.set()
        picture.unlink(missing_ok=True)
        STOP_FILE.unlink(missing_ok=True)
        for server in servers:
            server.shutdown()
            server.server_close()


if __name__ == "__main__":
    main()
