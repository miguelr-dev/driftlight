# DRIFTLIGHT

> A single-player 3D space exploration shooter, built in Unity 6.

You're a lone scavenger pilot who picks up a mysterious signal from a dead star system. Every planet in the system once had a thriving civilization, and every one of them vanished on the same day. Fight your way past what guards it, explore two strange worlds on foot, upgrade your ship, and follow the signal to its source.

---

## Team

| Member | Main focus | Also works on |
|---|---|---|
| **Miguel Reese** | Ship flight, space combat, warp drive, ship upgrades | Visual effects, gameplay systems |
| **Mark Guggenheim** | Planet surfaces, on-foot exploration, tools, HUD and menus | Level design, story |
| **Enzo Weiss** | Audio: sound effects, music and ambience | Playtesting, balancing, the gameplay video |

We all work across the whole stack: the "backend" (gameplay code, AI, upgrade and save data) and the "frontend" (scenes, UI, effects, anything the player sees). The focus areas above say who owns what, so we can work in parallel without stepping on each other's scenes.

---

## Current target for the game

*Target as of the first group review: a tight, polished game of **about 10 minutes**. It will change as we playtest.*

**Genre:** single-player 3D action exploration (space combat + on-foot exploration), with a mystery story.

### The run (about 10 minutes)

| # | Stop | What happens | Time |
|---|---|---|---|
| 1 | **The Drift** | Space fight at the derelict signal relay, then warp | ~2 min |
| 2 | **Verdance** | Glowing jungle at dusk. Learn the **scanner**, follow the beam, recover signal fragment 1 | ~3 min |
| 3 | **Cinder** | Forge platforms above a lava field. Use the **jetpack** to cross the lava to fragment 2 | ~3 min |
| 4 | **The Source** | Short boss fight, fragment 3 and the story reveal | ~2 min |

Between planets you **pick 1 of 3 upgrades** (shields, fire rate or boost), paid for with the salvage you collected.

### Core loop
1. **Fight** enemy ships in space (arcade-style combat).
2. **Warp** to the next planet.
3. **Explore** the surface on foot with your tools.
4. **Recover** the planet's signal fragment, a piece of the story.
5. **Upgrade**, then warp deeper into the system.

### The mystery
There are three signal fragments, one on each stop. Each is a short log from the people who vanished, and together they explain what happened on the day everyone disappeared, and why the signal is calling *you*.

### Cut for time
Glacius, Mirage, Abyssa, Prism and Hollow, the grapple, and a full upgrade shop. We'll only bring one back if the 10-minute version is finished and polished.

---

## Goals for each member

### Miguel Reese
- Ship flight, chase camera and space combat (done for the first fight)
- Warp drive and travel between stops
- Verdance and The Source, including the boss fight
- Hooking the upgrade picker into the ship's stats
- Space visuals: skyboxes, explosions, engine trails, warp streaks

### Mark Guggenheim
- UI style and mockups (done, see `docs/mockups`)
- Main menu and the upgrade picker screen
- Cinder: level design, lava hazards and eruptions
- Story: the three signal-fragment logs and the final reveal (`docs/STORY.md`)
- Tools on foot: scanner and jetpack

### Enzo Weiss
- Replace the placeholder sound effects (synthesised in `Sfx.cs`) with recorded or designed ones: blasters, explosions, warp, pickups
- Music for each stop: The Drift, Verdance, Cinder and The Source
- Ambience: engine hum, jungle at dusk on Verdance, lava and eruptions on Cinder
- Playtesting and balancing the 10-minute run
- Recording and editing the final gameplay video

### All of us
- Playtesting and balancing
- Final polish

---

## Gameplay video

**[▶ Watch the 25-second gameplay clip (MP4)](docs/media/gameplay.mp4)**: flying through The Drift, the fight at the signal relay, and landing on Verdance.

![DRIFTLIGHT gameplay](docs/media/gameplay.gif)

*Recorded from a real build with the game's autoplay mode (`-autoplay -capture`), so it shows actual gameplay, not edited footage.*

---

## Progress

- [x] Repo, Unity `.gitignore` and README
- [x] Unity 6 project (URP)
- [x] UI style and mockups
- [x] Ship flight and chase camera
- [x] Space combat: blasters, enemy drones, waves, HUD
- [x] Warp drive and the first planet (Verdance)
- [x] Main menu
- [x] Story bible and fragment logs (`docs/STORY.md`)
- [x] Cinder
- [x] Upgrade picker
- [x] Scanner and jetpack
- [x] The Source, Warden fight, reveal and replay

## Playing through the campaign

1. Choose **Begin flight** or press **Enter**. Defeat both waves and hold **F** until the warp bar fills.
2. Follow the violet beam on Verdance. **R** shows direction and distance. Press **E** near the shard. Logs stay open until you press **Enter** or click through.
3. At each shipyard, choose **1** for shields, **2** for blasters, or **3** for boost. Each upgrade costs 40 salvage and applies at the Source. Press **F** to skip. You can stack the same upgrade twice.
4. On Cinder, follow the cyan arrows. Sprint with **Shift + W**, then hold **Space** just before the rim. Release Space to land and refill. Missing a jump returns you to the last platform. Use **E** at the final shard.
5. Defeat the Warden at the Source. It speeds up at half health. If you lose your ship here, you keep your upgrades and retry this fight. Read the last log and choose **Leave the system**. The credits offer **Play again** or **Quit**.

Checkpoints last for the current run. Starting over clears fragments, salvage and upgrades while keeping control settings.

### Campaign checks

Run the built executable with `-batchmode -nographics -verifyCampaign -logFile campaign.log`. The pilot uses normal movement, damage and collection, then checks that replay resets the run. Use `-verifyRecovery` instead to simulate a missed jump and a lost ship and test both checkpoints. Look for `[DEMO] PASS: replay reset` and process exit code 0. The separate `-autoplay` recording mode keeps the ship alive.

For manual testing, use `-scene Verdance`, `-scene Cinder` or `-scene Source` to start at a particular stop without upgrades. Rebuild the last two scenes with `Driftlight.EditorTools.DriftlightBuilder.BuildFinalLevels` only when changing their generator.

---

## Getting started

1. Install **Unity 6000.6.2f1** (Unity 6) through Unity Hub.
2. Clone the repo:
   ```bash
   git clone https://github.com/miguelr-dev/driftlight.git
   ```
3. In Unity Hub choose **Add → Add project from disk** and pick the `driftlight` folder.
4. Open `Assets/Scenes/Space.unity` and press **Play**. Choose **Begin flight** in the Game view. **Esc** opens settings.

### Controls

| Ship | |
|---|---|
| Arrow keys | Steer without using the trackpad |
| J (hold) | Fire blasters without clicking |
| M | Switch between keyboard and mouse steering |
| Mouse | Steer in mouse mode (the small diamond shows how hard you're turning) |
| Left click | Fire blasters |
| W / S | Thrust / brake |
| A / D | Strafe |
| Q / E | Roll |
| Space / Ctrl | Up / down |
| Shift | Boost |
| Hold F | Warp (unlocks once the relay is clear) |

| On foot | |
|---|---|
| Mouse / arrow keys | Look (saved sensitivity and control mode also apply on Verdance) |
| W A S D | Move |
| Shift | Sprint |
| Space | Jump, hold for jetpack on Cinder |
| R | Scan for the next landing or fragment |
| E | Interact (recover signal fragments) |

Click **SETTINGS** or press **Esc** to pause and adjust trackpad/mouse sensitivity
from **0.25x to 4x**. Try **2x** for smaller trackpad movements. Settings are saved
across respawns and restarts. **Reset** restores the original 1x mouse steering.

The settings panel also offers keyboard-only steering: use the **arrow keys** to
turn and hold **J** to fire, with **W/S** for thrust/brake. Mouse motion is ignored
in this mode so accidental trackpad touches do not turn the ship. Press **M**
to switch modes in flight. Arrow keys work in either mode, and a control reminder
remains visible along the bottom of the screen. These settings also apply on Verdance:
use **WASD** to walk, **arrow keys** or the trackpad to look, and **E** near the beam's
signal fragment to collect it.

### Independent fighter pilots

Enemy waves mix pursuers, flankers and skirmishers. Each pilot chooses its own
3D approach lane, maneuver duration, speed and firing bursts. Fighters dodge when
hit, stop shooting during evasive moves, and return for another pass. Their aim
estimates vary, and damaged pilots leave longer gaps between bursts.

Validate the pilots with `-executeMethod Driftlight.EditorTools.CombatChecks.RunFighterPilots`.

### Fighters, health and med kits

Hostile ships now have swept wings, twin cannons and visible cockpits. They fly toward
you, fire, break away after a close pass, and return for another attack. Red brackets
mark their position without covering the ship.

The lower-left **SHIP HEALTH** bar shows current / maximum hull, changes from green
to amber to red, and warns at 30% health. Shields still absorb damage first and recharge.

Fly toward the green **+ MED KIT** marker to repair **35 hull**. Two supply crates start
near your ship, and destroyed fighters drop more. Kits pull toward you within 22 metres
and collect within 7 metres, including fast boosted passes. Full health leaves a kit
intact; supplies expire after 90 seconds, with at most six in the scene. The nearest
kit has a distance marker and collecting one shows the amount actually repaired.

Existing scenes upgrade legacy drones at runtime. No scene regeneration is needed.
`DRIFTLIGHT > Rebuild Enemy Fighter Prefab` optionally saves the new model to the existing
prefab without rebuilding either scene. `DRIFTLIGHT > Validate Combat` checks healing,
shield interaction, death handling and pickup pass-through distances.

### Screenshots

| The Drift | Verdance |
|---|---|
| ![The Drift: the ship, the signal relay and Verdance](docs/screenshots/Space.png) | ![Verdance at dusk, with the signal beam over the ruins](docs/screenshots/Verdance.png) |

| Cinder | The Source |
|---|---|
| ![Cinder forge crossings](docs/screenshots/Cinder.png) | ![The Warden at the Source](docs/screenshots/Source.png) |

Both Unity terrain
modules must remain enabled in `Packages/manifest.json`; the build checks for them
so the planet's ground and collision are included.

### Scene builder

The scenes, materials, textures and meshes in `Assets/Driftlight/Generated` and `Assets/Scenes` are generated from code by the **DRIFTLIGHT** menu in Unity (`Assets/Driftlight/Editor/DriftlightBuilder*.cs`): procedural skyboxes, planet textures, asteroids and the relay station. **Rebuilding a scene overwrites it**, so once someone starts hand-editing a scene, stop rebuilding that one.

## How we work

- Nothing is committed straight to `main`. Every change goes on its own branch (`feature/…`, `docs/…`, `setup/…`) and is merged through a pull request.
- Unity's generated folders (`Library/`, `Temp/`, `Logs/`, `UserSettings/`, builds) are kept out of git by `.gitignore`. Only `Assets/`, `Packages/` and `ProjectSettings/` are committed.
- Each of us owns different scenes, so we don't hit merge conflicts in scene files.
