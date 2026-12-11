"""Local owner enrollment. Display secrets only in this window, never write them to logs or files."""
import base64
import hashlib
import hmac
import io
import json
from pathlib import Path
import secrets
import sys
import time
import tkinter as tk
from tkinter import ttk, messagebox

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "Builds/PhonePreview/lib"))
import segno


def otp(seed, step):
    mac = hmac.digest(seed, step.to_bytes(8, "big"), "sha1")
    offset = mac[-1] & 15
    value = int.from_bytes(mac[offset:offset + 4], "big") & 0x7fffffff
    return f"{value % 1000000:06d}"


def digest(value):
    return hashlib.sha256(value.encode()).hexdigest().upper()


def configuration(seed, secret, codes):
    return json.dumps([dict(id="owner", digest=digest(secret), totpHex=seed.hex(),
                            recovery=[digest(code) for code in codes],
                            roles=["security", "publisher", "moderator", "support", "analyst"])],
                      separators=(",", ":"))


def main():
    seed = secrets.token_bytes(20)
    secret = secrets.token_urlsafe(36)
    codes = [secrets.token_hex(10).upper() for _ in range(8)]
    uri = "otpauth://totp/Echo%20Heist:owner?issuer=Echo%20Heist&secret=" + base64.b32encode(seed).decode()
    png = io.BytesIO()
    segno.make_qr(uri, error="m").save(png, kind="png", scale=5, border=4)
    root = tk.Tk()
    root.title("Echo Heist | Private owner setup")
    root.resizable(False, False)
    box = ttk.Frame(root, padding=22)
    box.pack()
    qr = tk.PhotoImage(data=base64.b64encode(png.getvalue()).decode())
    def label(text, heading=False):
        ttk.Label(box, text=text, wraplength=550, justify="left",
                  font=("Segoe UI", 15 if heading else 10, "bold" if heading else "normal")).pack(anchor="w", pady=4)
    label("1   Pair your authenticator", True)
    label("Scan this private QR code with your authenticator app. Enter the six digits below. Do not share the QR or send codes in chat.")
    ttk.Label(box, image=qr).pack()
    entry = ttk.Entry(box, width=12, justify="center", font=("Consolas", 17))
    entry.pack(pady=6)
    entry.focus_set()
    def close():
        if messagebox.askyesno("Close setup?", "Have you saved your key, recovery codes and server settings? Closing discards this copy."):
            root.destroy()
    def verify():
        step = int(time.time()) // 30
        code = entry.get().strip()
        if not code.isascii() or not any(hmac.compare_digest(code, otp(seed, step+d)) for d in (0, -1, 1)):
            return messagebox.showerror("Check the code", "Use a current six-digit code and automatic time on your phone.")
        root.unbind("<Return>")
        root.protocol("WM_DELETE_WINDOW", close)
        for widget in box.winfo_children():
            widget.destroy()
        label("2   Save your owner credentials privately", True)
        label("Save the access key in a password manager. Store these eight single-use backup codes separately, away from the phone. Each code still requires the access key.")
        def field(value, lines):
            text = tk.Text(box, height=lines, width=59, font=("Consolas", 11), wrap="none")
            text.insert("1.0", value)
            text.configure(state="disabled")
            text.pack(pady=5)
            text.bind("<Control-a>", lambda e: (text.tag_add("sel", "1.0", "end-1c"), "break")[-1])
        field(secret, 1)
        field("\n".join(codes), 8)
        label("3   Configure Hostinger only after the update is live", True)
        label("In the game website's environment variables add ECHO_OPERATORS. Use the entire line below as its value (click the field, Ctrl+A, Ctrl+C). It contains a private seed. Do not put it in GitHub or chat. Leave other settings alone. Save and redeploy.")
        field(configuration(seed, secret, codes), 2)
        label("Sign in at https://echoheist.cxsource.tech/admin/ using your new access key and the current six-digit code. If locked out, remove ECHO_OPERATORS and redeploy to return to read-only access.")
        ttk.Button(box, text="Close private setup", command=close).pack(pady=5)
    ttk.Button(box, text="Verify locally", command=verify).pack(pady=5)
    root.bind("<Return>", lambda event: verify())
    root.mainloop()


if __name__ == "__main__":
    main()
