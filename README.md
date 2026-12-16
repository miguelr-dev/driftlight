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

### Target pacing for a first run

| # | Stop | What happens | Time |
|---|---|---|---|
| 1 | **The Drift** | Defeat two fighter waves and the relay captain, then warp | ~2 min |
| 2 | **Verdance** | Glowing jungle at dusk. Tune three chimes, then recover signal fragment 1 | ~3 min |
| 3 | **Cinder** | Time jetpack jumps across 14 platforms and four lava vents to reach fragment 2 | ~3 min |
| 4 | **The Source** | Break the Warden’s seals, evade its pulse and recover the last fragment | ~2 min |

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

Choose an airframe with **S**, paint with **P**, and difficulty with **D**. Press **Enter** for a new flight or **C** to continue. The Courier is balanced, the Kestrel turns faster with less hull, and the Atlas trades speed for armor. Explorer widens aim assist and reduces damage. Veteran narrows aim assist and increases damage. **V** toggles the music.

1. **The Drift.** Clear two waves and the gold relay captain. Fast violet fighters circle wide. The armored gold ship in wave two is slower but fires faster. Hold **F** to warp once the relay is clear.
2. **Verdance.** Follow the scanner to each blue chime. Press **E** to listen and repeat the displayed pattern with **1**, **2** and **3**. Press **E** again for another demonstration. Once all three are tuned, follow the violet beam. Collect with **E**.
3. **Shipyards.** After each planet, press **Enter** to finish reading the log. Choose **1** for shields, **2** for blasters, or **3** for boost. Each upgrade costs 40 salvage and applies at the Source. Stack the same upgrade twice or press **F** to skip.
4. **Cinder.** Follow the arrows. At a vent, wait for blue. Sprint with **Shift + W**, then hold **Space** just before the rim. Release to land and refill. Use **E** at the last shard.
5. **The Source.** Break the orbiting seals, aim at the core, and watch for a second set of seals in overdrive. When the red pulse appears, move at least 18 metres before it closes. Read the last log and leave the system for your score.

**Optional route.** Scan with **R** and follow the changing distance to hidden gold echoes. Walk into each to recover it. Each planet holds two. Echoes earn salvage and improve your final rank. The results screen also shows time, accuracy, defeated enemies and retries.

### Checkpoints

One local save tracks the last cleared wave, chime, landing or level entrance, along with your frame, difficulty, upgrades and score. **Esc → Hangar** keeps that checkpoint. Continue restores it after closing the game. Choosing New Flight twice replaces a previous run. Finishing the story clears it. Play Again reuses your ship and difficulty with a fresh score.

### Campaign checks

Run the built executable with `-batchmode -nographics -verifyCampaign -logFile campaign.log`. Look for `[DEMO] PASS: replay reset` and exit code 0. Verification uses a fixed simulation step and normal damage. The pilot steers and fires automatically. These checks do not measure manual control feel.

| Alternative flag | Coverage |
|---|---|
| `-verifyAim` | Use the player crosshair instead of supplying the pilot’s own aim point |
| `-verifyRecovery` | Miss a landing and lose the ship during the boss fight |
| `-verifyEchoes` | Detour for all four optional echoes |
| `-verifyExplorer` and `-verifyVeteran` | Fly the Atlas and Kestrel with different difficulty, paint and upgrades |
| `-verifySave`, then `-verifyResume` | Quit at platform index 5 and restore that run in a new process using a separate test save |

To start a manual test use `-scene Verdance`, `-scene Cinder` or `-scene Source`. These launches leave the normal checkpoint alone. To record a highlight edit run the graphical player with `-reel <empty-folder>`. It writes a 30 fps JPEG sequence and the 24 kHz mono score in floating-point PCM. Regular `-autoplay` protects the ship for recordings. Use verification for gameplay checks.

---

## Getting started

1. Install **Unity 6000.6.2f1** (Unity 6) through Unity Hub.
2. Clone the repo:
   ```bash
   git clone https://github.com/miguelr-dev/driftlight.git
   ```
3. In Unity Hub choose **Add → Add project from disk** and pick the `driftlight` folder.
4. Open `Assets/Scenes/Space.unity` and press **Play**. Choose **New flight** in the Game view. **Esc** opens settings.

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
| E | Listen to a chime or recover a fragment |
| 1, 2, 3 | Repeat a chime pattern |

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

Use `Driftlight.EditorTools.DriftlightBuilder.BuildFinalLevels` to regenerate Cinder and the Source. The scenes, materials, textures and meshes in `Assets/Driftlight/Generated` and `Assets/Scenes` are generated from code by the **DRIFTLIGHT** menu in Unity (`Assets/Driftlight/Editor/DriftlightBuilder*.cs`): procedural skyboxes, planet textures, asteroids and the relay station. **Rebuilding a scene overwrites it**, so once someone starts hand-editing a scene, stop rebuilding that one.

## How we work

- Nothing is committed straight to `main`. Every change goes on its own branch (`feature/…`, `docs/…`, `setup/…`) and is merged through a pull request.
- Unity's generated folders (`Library/`, `Temp/`, `Logs/`, `UserSettings/`, builds) are kept out of git by `.gitignore`. Only `Assets/`, `Packages/` and `ProjectSettings/` are committed.
- Each of us owns different scenes, so we don't hit merge conflicts in scene files.
