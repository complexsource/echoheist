// Some deployment providers run only the start command on an Express app.
// Verify and unpack the two committed builds once on a fresh checkout.
import { existsSync } from 'node:fs';
if (!['web/index.html','runtime/wwwroot/main.mjs','dist/admin.js'].every(path =>
  existsSync(new URL('./'+path,import.meta.url)))) {
  await import('./build-host.mjs');
}
await import('./server.mjs');
