# DRIFTLIGHT

A single-player, third-person space fighter game built in Unity 6000.6.2f1. Fly one interceptor through four planetary orbits, destroy 54 fighters and survive all 12 waves.

## Flight plan

| Orbit | Battlefield | Wave 1 | Wave 2 | Wave 3 |
|---|---|---:|---:|---:|
| 01 Verdance | Open paths through a debris belt around a relay | 2 | 3 | 4 |
| 02 Glacius | Tilted bands of ice around a ringed planet | 3 | 4 | 5 |
| 03 Cinder | Six orbital foundries between layers of rock | 4 | 5 | 6 |
| 04 Tempest | Five illuminated gates through a storm belt | 5 | 6 | 7 |

Every third wave includes a gold ace. Later planets increase fighter speed, durability, attack range, fire rate and damage. As fighters fall, reinforcements can arrive to fill out the current wave. The HUD count includes incoming fighters. Your jet gets fresh hull and shields between waves. After each third wave you jump automatically. Clearing Tempest ends the run.

## Controls

| Input | Action |
|---|---|
| Enter | Launch or fly again |
| C in the hangar | Continue a saved flight |
| Mouse or arrow keys | Steer |
| J or left click | Hold to fire |
| W / S | Thrust / brake |
| A / D | Strafe |
| Q / E | Roll |
| Space / left Ctrl | Climb / descend |
| Shift + W | Boost |
| M | Switch between keyboard and mouse steering |
| Esc | Pause, adjust sensitivity, or return to the hangar |
| V | Toggle all game audio |

The game starts muted each time. The hangar and settings panel also have a sound button. Control settings persist across launches.

The game saves after each wave. A lost jet retries the current wave with its starting kill count. Time and retries still count toward your result. Returning to the hangar keeps your checkpoint. Launching twice confirms replacement of an existing save. Clearing all 12 waves removes the checkpoint. The flight save uses a separate slot from the previous exploration campaign.

## Run and build

Open the repository in Unity and press Play in `Assets/Scenes/Space.unity`. This is the only enabled scene. `OrbitField` configures the planet, light, layout and obstacles for the current orbit. `EncounterDirector` runs the three waves and `GameState` tracks progress. All gameplay stays in flight.

Use **DRIFTLIGHT → Build macOS App** or **Build Windows App**. The corresponding batch build methods are `Driftlight.EditorTools.DriftlightBuild.BuildMac` and `Driftlight.EditorTools.DriftlightBuild.BuildWindows`. The Mac build goes to `Builds/macOS/DRIFTLIGHT.app`. Generated builds and test logs stay local. The scene builder overwrites the generated scene, so use it only when you intend to regenerate the space template.

## Verification

Run the built executable with `-batchmode -nographics`, one flag below and a separate `-logFile` path. Expect exit code 0 and a `[TEST] PASS` entry. The pilot flies through the normal steering and crosshair aiming system with live damage. It checks the wave sequence, final kill count, mute state and replay reset.

| Flag | Test |
|---|---|
| `-verifyCampaign` | All 12 waves and replay |
| `-verifyRecovery` | Force a mid-wave loss in orbit 2 and verify the retry |
| `-verifySave` then `-verifyResume` | Quit after seven waves and restore in a fresh process using a separate test slot |

For a silent, continuous recording run the graphical executable with `-verifyCampaign -capture <empty-folder>`. The game writes a 30 fps JPEG sequence from a fixed 60 Hz simulation. Encode at 30 fps for normal speed. Use `-reel <empty-folder>` only for short visual checks of the four arenas.

## Team

Miguel Reese · Mark Guggenheim · Enzo Weiss
