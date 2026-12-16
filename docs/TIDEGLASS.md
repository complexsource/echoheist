# Echo Heist 1.0.0 · Build 30 · Tideglass Bay

Build 30 updates vaults 11–20 of the [50-vault campaign](BUILD-29.md). It keeps rules 8 and the existing save format. No database reset or profile migration is needed.

## Playing the route

Open **Vaults → Practice → Tideglass Bay**. Choose **Play** for direct control or **Guide** to see a solution. Try these crossings in order.

1. **First Dive, 11**. Swim in any direction with the stick or movement keys. Tap Jump for a short kick, hold it to rise and steer down to dive. Release in still water to tread. Follow the violet ring and tap Echo when the lock lights up.
2. **Pearl Arcade, 12**. Swim over the floor reef or under a hanging reef. An amber outline warns of a sting. The expanded red field is dangerous. Wait, steer around it or dash through.
3. **Whale Passage, 16**. Watch the red manta track the swimmer. Echo can draw it away, and a dash through its core stuns it. The outer fins are decorative. A cyan ring and orbiting lights show a stun.
4. **Coral Crown and Undertow, 17–18**. Bubbles and chevrons show vertical flow. Use the sheltered pockets near bells to change direction. The water can carry a diver who releases the stick outside a pocket.
5. **Leviathan Lock, 20**. Combine the currents, twin locks and evasive moves in the final route.

## How it works

- The underwater controller converts kicks, coasting and reef assistance into ordinary two-axis commands before they are recorded. Replays, route guides and competitive verification consume those recorded commands directly. The other districts retain their existing controls.
- Movement during a gate transfer eases from the approach to the next inlet during the existing 45 inactive ticks. The swim pose uses actual movement across both axes. Echo and rivals reuse the captured stroke, turn and pitch information.
- The renderer uses the same current field, reef opening, lock proximity and pulse timing as gameplay. Bubbles and sonar rims share the existing effects batch. Reduced effects and battery saver retain warnings and suppress decorative water motion.
- The controls keep their normal touch targets. They fade when covering the diver, gates, active bell or threats. The new warning sounds respect the existing effects volume and mute setting.

## Regression checks

Run the simulation suite from the repository root with `dotnet run --project tests/Runner.Tests -c Release`. The Tideglass tests cover the kick, rise and dive, idle buoyancy, mirrored reefs, approach from both sides, lock behaviour, sting timing, dash stun, room transfers, checkpoint poses and recorded-input playback.

For offline gameplay checks, serve the local Unity WebGL export over HTTP. Run `python tests/runner_web.py http://127.0.0.1:8729/ chrome --tideglass` and repeat with `webkit`. Both check touch activation of the upward kick, movement, release, diving and all ten guide scores. Chrome uses a diagonal touch drag and WebKit uses movement keys for the diagonal. Also use Chrome `--district-input` and WebKit `--districts` to check the other districts. Browser emulation does not measure actual phone performance or haptic feel.

For guest registration, use the hosted game or the Node service with an isolated development database. A static server has no registration API. Verify that the service supplies `/hub.js` and `/api/registration/status`, then reload the whole page. A loopback address has no country, so the default registration minimum is 18. Solo play starts at 13.
