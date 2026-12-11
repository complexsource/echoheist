// Injected into the local preview only. Never shipped in a native build or Pages.
(() => {
  const {version, css} = document.currentScript.dataset;
  let current = css, busy = false, reloading = false, replacing = false;
  async function check() {
    if (busy || reloading || document.hidden) return;
    busy = true;
    try {
      const response = await fetch('revision', {cache: 'no-store', signal: AbortSignal.timeout?.(7000)});
      if (response.status === 403) {
        reloading = true;
        window.dispatchEvent(new Event('blur'));
        const notice = document.createElement('div');
        notice.setAttribute('role', 'alert');
        notice.style.cssText = 'position:fixed;top:8%;left:10%;right:10%;z-index:2147483647;padding:12px;text-align:center;background:#07162b;color:white;font:16px system-ui;pointer-events:none';
        notice.textContent = 'Preview restarted. Scan the new QR code on your PC to reconnect.';
        document.body.append(notice);
        return;
      }
      if (!response.ok) return;
      const next = await response.json();
      if (!next.version) return;
      if (next.version !== version) {
        reloading = true;
        // The normal Unity blur handler checkpoints campaign progress before a full reload.
        window.dispatchEvent(new Event('blur'));
        setTimeout(() => location.reload(), 900);
      } else if (!replacing && current !== next.css) {
        const old = document.querySelector('link[href*="runner.css"]');
        if (!old) return;
        replacing = true;
        const sheet = old.cloneNode();
        sheet.href = 'runner.css?v=' + next.css;
        sheet.onload = () => { current = next.css; replacing = false; old.remove(); };
        sheet.onerror = () => { replacing = false; sheet.remove(); };
        old.after(sheet);
      }
    } catch { /* A sleeping phone or temporary disconnect recovers on the next poll. */ }
    finally { busy = false; }
  }
  setInterval(check, 2000);
  document.addEventListener('visibilitychange', check);
  window.addEventListener('online', check);
})();
