// Hostinger's process manager requires this entry synchronously. Keep the
// asynchronous import graph behind a function, including in the ZIP build.
async function start() {
  const { existsSync } = await import('node:fs');
  if (!['web/index.html','runtime/wwwroot/main.mjs','dist/admin.js'].every(path =>
    existsSync(new URL('./'+path,import.meta.url)))) {
    await import('./build-host.mjs');
  }
  await import('./server.mjs');
}
start().catch(error=>{
  console.error('Echo Heist startup failed',error.code||error.name);
  process.exit(1);
});
