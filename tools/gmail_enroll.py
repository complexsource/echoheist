"""One-time, local sender consent for an authorized Workspace administrator."""
import json
from pathlib import Path
import secrets
import sys
from threading import Thread
from queue import Queue, Empty
import tkinter as tk
from tkinter import ttk, filedialog, messagebox

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "Builds/GmailSetup/lib"))
from google_auth_oauthlib.flow import InstalledAppFlow

SCOPE = "https://www.googleapis.com/auth/gmail.send"


class SenderFlow(InstalledAppFlow):
    """Let the administrator open the library's consent URL in their approved browser."""
    show_link = None

    def authorization_url(self, **kwargs):
        url, state = super().authorization_url(**kwargs)
        if self.show_link:
            self.show_link(url)
        return url, state


def sender_flow(download):
    # Never take a consent or token destination from an untrusted JSON file.
    client = download["installed"]
    if not client["client_id"].endswith(".apps.googleusercontent.com") or not client["client_secret"]:
        raise ValueError("Use a Google Desktop app OAuth client.")
    config = dict(client_id=client["client_id"], client_secret=client["client_secret"],
                  auth_uri="https://accounts.google.com/o/oauth2/v2/auth",
                  token_uri="https://oauth2.googleapis.com/token", redirect_uris=["http://localhost"])
    return SenderFlow.from_client_config({"installed": config}, scopes=[SCOPE],
                                         autogenerate_code_verifier=True)


def authorize(flow, first_setup, show_link=None):
    flow.show_link = show_link
    credentials = flow.run_local_server(
        host="127.0.0.1", port=0, timeout_seconds=240, authorization_prompt_message=None,
        success_message="Return to Echo Heist setup to see whether Google approved this request.",
        open_browser=show_link is None, login_hint="echoheist@cxsource.tech",
        access_type="offline", prompt="consent")
    if set(credentials.granted_scopes or []) != {SCOPE} or not credentials.refresh_token:
        raise ValueError("A dedicated offline send-only grant is required.")
    values = {"ECHO_EMAIL_PROVIDER": "gmail", "ECHO_GMAIL_CLIENT_ID": credentials.client_id,
              "ECHO_GMAIL_CLIENT_SECRET": credentials.client_secret,
              "ECHO_GMAIL_REFRESH_TOKEN": credentials.refresh_token}
    if first_setup:
        values["ECHO_EMAIL_SECRET"] = secrets.token_hex(32)
    return values


def main():
    window = tk.Tk()
    window.title("Echo Heist | Private Gmail setup")
    panel = ttk.Frame(window, padding=22)
    panel.pack(fill="both", expand=True)
    ttk.Label(panel, text="Authorize the login-code sender", font=("Segoe UI", 15, "bold")).pack(anchor="w")
    ttk.Label(panel, text="Use an approved device and a dedicated Google Desktop client JSON.\n"
              "Choose the mailbox approved to send as echoheist@cxsource.tech.\n"
              "Google will ask for permission to send mail. No messages are sent during setup.",
              padding=(0, 12)).pack(anchor="w")
    fresh = tk.BooleanVar()
    first = ttk.Checkbutton(panel, text="First setup only — no ECHO_EMAIL_SECRET exists yet", variable=fresh)
    first.pack(anchor="w")
    status = ttk.Label(panel, text="Keep your existing email secret when reconnecting.", padding=(0, 10))
    status.pack(anchor="w")
    result = Queue()
    link_box = ttk.Frame(panel)
    link_value = tk.StringVar()
    link_entry = ttk.Entry(link_box, textvariable=link_value, state="readonly", width=70, exportselection=False)
    link_entry.pack(fill="x")

    def worker(flow, initial):
        try:
            values = authorize(flow, initial, lambda link: result.put(("link", link)))
            result.put(("done", values))
        except Exception:
            result.put(("done", None))  # Never print OAuth responses or file contents.

    def poll():
        try:
            stage, values = result.get_nowait()
        except Empty:
            window.after(200, poll)
            return
        if stage == "link":
            link_value.set(values)
            link_box.pack(fill="x")
            link_entry.focus_set()
            link_entry.selection_range(0, "end")
            status.configure(text="Copy this private Google link into your approved browser on this PC.\n"
                                  "Complete consent within four minutes. Do not share the link.")
            window.after(200, poll)
            return
        link_value.set("")
        link_box.pack_forget()
        if not values:
            status.configure(text="Consent failed, expired or returned unexpected access. Check with your administrator.")
            start.configure(state="normal")
            first.configure(state="normal")
            return
        status.configure(text="Use only in private Hostinger environment settings. Keep a secure backup.\n"
                              "Close this window when finished. It closes automatically in ten minutes.")
        start.destroy()
        fields = []
        for name, value in values.items():
            ttk.Label(panel, text=name).pack(anchor="w", pady=(7, 0))
            field = ttk.Entry(panel, width=75, show="*")
            field.insert(0, value)
            field.configure(state="readonly")
            field.pack(fill="x")
            fields.append(field)
        reveal = tk.BooleanVar()

        def toggle():
            for item in fields:
                item.configure(show="" if reveal.get() else "*")

        ttk.Checkbutton(panel, text="Reveal for manual copying in private", variable=reveal,
                        command=toggle).pack(anchor="w", pady=10)
        window.after(600_000, window.destroy)

    def begin():
        path = filedialog.askopenfilename(title="Select the sender's Desktop OAuth JSON",
                                          filetypes=[("Google OAuth configuration", "*.json")])
        if not path:
            return
        try:
            location = Path(path).resolve()
            if location.is_relative_to(ROOT) or location.stat().st_size > 65536:
                raise ValueError()
            flow = sender_flow(json.loads(location.read_text(encoding="utf-8-sig")))
        except Exception:
            messagebox.showerror("Check the OAuth file", "Select a valid Desktop app JSON outside the project folder.")
            return
        first.configure(state="disabled")
        start.configure(state="disabled")
        status.configure(text="Preparing the Google consent link on this PC…")
        Thread(target=worker, args=(flow, fresh.get()), daemon=True).start()
        window.after(200, poll)

    start = ttk.Button(panel, text="Select sender client file", command=begin)
    start.pack(anchor="w")
    window.mainloop()


if __name__ == "__main__":
    main()
