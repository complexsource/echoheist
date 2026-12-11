"""Run the Unity touch client against the isolated database and deployed server."""
import os
import subprocess
import sys
import threading
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer


def exercise(req, root, mail_container=None):
    class Bridge(BaseHTTPRequestHandler):
        def serve(self):
            if self.headers.get('Host') != authority or self.headers.get('Origin', local) != local:
                return self.send_error(403)
            if not self.path.startswith('/') or self.path.startswith(('//','/admin')):
                return self.send_error(404)
            size = int(self.headers.get('Content-Length', 0))
            if not 0 <= size <= 110000:
                return self.send_error(413)
            headers = {k: self.headers[k] for k in ('Authorization','Content-Type','If-Match') if k in self.headers}
            status, data, meta = req(self.command, self.path, self.rfile.read(size) if size else None, headers)
            self.send_response(status)
            for key in ('Content-Type','Content-Encoding','Cache-Control','ETag','Location'):
                if key in meta:
                    self.send_header(key, meta[key])
            self.send_header('Content-Length', str(len(data)))
            self.end_headers()
            self.wfile.write(data)

        do_GET = do_POST = do_PUT = do_DELETE = serve

        def log_message(self, *_):
            pass

    with ThreadingHTTPServer(('127.0.0.1', 0), Bridge) as server:
        authority = '127.0.0.1:' + str(server.server_port)
        local = 'http://' + authority
        threading.Thread(target=server.serve_forever, daemon=True).start()
        try:
            for engine in os.environ.get('ECHO_PLAYER_ENGINES','chrome').split():
                assert engine in ('chrome', 'webkit')
                modes=['crew-email'] if mail_container else os.environ.get('ECHO_PLAYER_SCENARIOS','player-safety crew crew-sync').split()
                for mode in modes:
                    assert mode in ('player-safety','crew','crew-sync') or mode=='crew-email' and mail_container
                    subprocess.run([sys.executable,'-B','-u','tests/runner_web.py',local+'/',engine,'--'+mode],
                                   cwd=root, check=True, timeout=360,env={**os.environ,'ECHO_UI_MAIL_CONTAINER':mail_container or ''})
        finally:
            server.shutdown()
