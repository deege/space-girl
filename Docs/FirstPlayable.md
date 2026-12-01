# Midnight Garden playtest

Open `Assets/_Game/Boot/Boot.unity` in Unity 6000.6.10f1 and press Play. For the macOS development player, use **Space Girl → Build macOS Playtest**. It writes `Builds/Milestone1/Space Girl.app` and reports build size in the Console.

## Play

Choose **Play** with Enter or the controller's south button. Move with WASD, arrows, D-pad or the left stick. Hold Z, Space or the south button for forward fire. Hold X or the west button for Ground Bomb. Esc or Start opens Pause. Retry starts the encounter from the beginning. Main Menu → Play also starts with three hearts, zero score and Power 1.

Destroy the first yellow Petal Punk and collect its green Prism for two close-set forward bolts. Bomb the rooted Snaptraps or fly through the gap in their rings. Survive the last wave to clear the encounter. Top-row **0** saves one PNG per press under the player's persistent data directory in `Screenshots/`.

## Playtest artwork

The heroine, Garden, flowers and green Prism are provisional milestone 1 art. The bent-knee heroine uses `Player/HeroineFlight.png`, a 6 × 6 sheet of 228 × 112 px sprites. Frames run left to right from the top row at 15 fps. Each frame pivots on the chest star at (144, 56) in sprite pixels and draws on a 171 × 84 px canvas at the 1280 × 800 target resolution.

The star marks the center of the 13 px circular hitbox. In level flight the forward hand fires 50 playfield pixels ahead and 10 above it. The rainbow cape attaches to the rear collar and has about 97 px of fabric. Its native TrailRenderer sends folds toward the hem, lets the cloth brush her back, and limits its drop along the trailing leg and boot.

## Code map

| Area | Entry point |
| --- | --- |
| Player flow | `Boot/GardenGame.cs` connects input, the encounter, the UI and audio. The Boot scene supplies their assets. |
| Input | `Input/GardenControls.inputactions` defines gameplay. The project's existing UI actions handle menu navigation. Human controls and test routes supply one `FlightCommand` per tick. |
| Encounter | `Levels/MidnightGarden/MidnightGarden.json` defines six timed spawns at 60 Hz with seed 1971. `Combat/GardenEncounter.cs` owns collision, damage, pickup and completion. |
| Presentation | `UI/GardenPanel.uxml` and `Garden.uss` define the menu and HUD. `Levels/MidnightGarden/GardenField.cs` renders the playfield with SpriteRenderers. `Player/FlightCape.cs` draws the fabric as a native TrailRenderer and keeps its sections at a fixed length through turns. The Boot scene supplies the provisional sprites. SVG masters are outside Unity under `ArtSource/MidnightGarden/`. Export at the SVG's declared dimensions with transparency. |
| Audio | `Audio/GardenAudio.cs` plays the original groove and event cues. Regenerate the WAVs with `python3 ArtSource/Audio/render_garden.py`. |

Paths in the table are relative to `Assets/_Game/` unless they begin with `ArtSource/`.

## Verify

In Test Runner, run the **SpaceGirl.EditorTests** Edit Mode assembly. Replay tests exercise the shipping wave score with tick-stamped movement and weapon commands, including a direct hit, a near miss, a ring gap, a bomb kill and two clean resets. The Input System fixture exercises keyboard and gamepad bindings with synthetic devices. Run **SpaceGirl.PlayModeTests** for the Boot → Play → Pause → Main Menu → Play route on both device types.

For desktop review, launch the development player at 1280 × 800. Check short taps, reversals and diagonal flight on a physical controller. Hold each weapon, collect Power, pause, return to the menu and play again. Hold 0 during flight and check for one capture. At ultrawide resolution the combat area should keep the same proportions and the HUD should remain inside it. Record hardware, build size and any timing or readability issues with the playtest.
