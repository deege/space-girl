# Midnight Garden playtest

Open `Assets/_Game/Boot/Boot.unity` in Unity 6000.6.10f1 and press Play. For the macOS development player, use **Space Girl → Build macOS Playtest**. It writes `Builds/GardenPanorama/Space Girl.app` and reports build size in the Console. The previous verified short encounter remains in `Builds/PrismPrototype/Space Girl.app`.

## Play

Choose **Play** with Enter or the controller's south button. Move with WASD, arrows, D-pad or the left stick. Hold Z, Space or the south button for forward fire. Hold X or the west button for Ground Bomb. Press C or the north button to spend a stored Prism charge. Esc or Start opens Pause. Retry starts the encounter from the beginning. Main Menu → Play starts with three hearts, zero score and Power 1.

**Play** starts the full Midnight Garden. Destroy the first Petal Punk and collect its green Prism for two close-set forward bolts. The five authored sections teach open fire, a lone floating island, canopy routing, combined threats, then Solar Bloom. Solid islands have a bright rim, damage the torso once per continuous overlap, and stop friendly shots and hostile seeds. Dim planters and the scrolling hill strips are decorative. Bomb the rooted Snaptraps or fly through the gap in their rings. Defeat Solar Bloom to reach results; the starter kit is sufficient in the seeded replay. Top-row **0** saves one PNG per press under the player's persistent data directory in `Screenshots/`.

Development builds also show **Short Garden** (the earlier one-minute encounter) and **Prism Test** on the Main Menu. Prism Test uses the same playfield with a separate authored wave. The first green Prism is a fixed tutorial upgrade; later ordinary Prisms cycle Power → Sunburst → Groundwave → Star Lance → Power when struck by player bolts. The rare dark Spectrum Break Prism stays fixed. Green raises regular Power to a maximum of 3. Other colors store a charge; press Prism Release to spend one. The current prototype holds up to two charges of one type. A different type replaces the stock, and the HUD shows the active type and count. These capacity and replacement rules are provisional.

The full stage has two optional kitten rescues. A rescued kitten follows the player and emits a small bolt from its visible position while Fire is held. Kitten shots cannot cycle a Prism. Current configurable defaults in `MidnightGardenFull.json` are a three-kitten cap, one lost per damaging hit, and one support volley every 36 ticks. These are prototype choices, not settled loss or balance rules.

## Playtest artwork

See [Art and stage handoff](ArtAndStageHandoff.md) for how to supply art, level sketches, and wave charts, and how to extend the Seedbeds and Floating Planters panoramas.

The heroine, Garden, flowers and green Prism are provisional milestone 1 art. The new island, distant planter, kitten, Solar Bloom and three looping scenery strips have original SVG masters under `ArtSource/MidnightGarden/` and one transparent PNG set in the level's `Art/` folder. The bent-knee heroine uses `Player/HeroineFlight.png`, a 6 × 6 sheet of 228 × 112 px sprites. Frames run left to right from the top row at 15 fps. Each frame pivots on the chest star at (144, 56) in sprite pixels and draws on a 171 × 84 px canvas at the 1280 × 800 target resolution.

The star marks the center of the 13 px circular hitbox. In level flight the forward hand fires 50 playfield pixels ahead and 10 above it. The rainbow cape attaches to the rear collar and has about 97 px of fabric. Its native TrailRenderer sends folds toward the hem, lets the cloth brush her back, and limits its drop along the trailing leg and boot.

## Code map

| Area | Entry point |
| --- | --- |
| Player flow | `Boot/GardenGame.cs` connects input, the encounter, the UI and audio. The Boot scene supplies their assets. |
| Input | `Input/GardenControls.inputactions` defines gameplay. The project's existing UI actions handle menu navigation. Human controls and test routes supply one `FlightCommand` per tick. |
| Encounter | `Levels/MidnightGarden/MidnightGardenFull.json` defines the five-section main stage; `MidnightGarden.json` retains the short development encounter and `PrismTest.json` the weapon wave. All use 60 Hz and seed 1971. `Combat/GardenEncounter.cs` owns collision, damage, pickup and completion. Prototype weapon values are grouped in `GardenTuning` there. |
| Presentation | `UI/GardenPanel.uxml` and `Garden.uss` define the menu and HUD. `Levels/MidnightGarden/GardenField.cs` renders the playfield with SpriteRenderers. `Player/FlightCape.cs` draws the fabric as a native TrailRenderer and keeps its sections at a fixed length through turns. The Boot scene supplies the provisional sprites. SVG masters are outside Unity under `ArtSource/MidnightGarden/`. Export one with `swift ArtSource/MidnightGarden/export_svg.swift source.svg destination.png` at its declared dimensions with transparency. |
| Audio | `Audio/GardenAudio.cs` plays the original groove and event cues. Regenerate the WAVs with `python3 ArtSource/Audio/render_garden.py`. |

Paths in the table are relative to `Assets/_Game/` unless they begin with `ArtSource/`.

## Verify

In Test Runner, run the **SpaceGirl.EditorTests** Edit Mode assembly. Replay tests exercise tick-stamped movement and weapon commands, including hits, safe gaps, bomb kills and clean resets. Full-stage tests cover a starter-kit Solar Bloom clear, island contact and shot blocking, kitten support and loss, and continuous parallax over more than thirty screens. Prism tests exercise Power 3, charges and moving fire origins. The Input System fixture exercises keyboard and gamepad bindings with synthetic devices. Run **SpaceGirl.PlayModeTests** for the Boot → Play → Pause → Main Menu → Play route on both device types. Batchmode Play Mode currently fails its synthetic UI Submit before the game starts; actual desktop keyboard Enter opens Play.

For desktop review, launch the development player at 1280 × 800. Check short taps, reversals and diagonal flight on a physical controller. Hold each weapon, collect Power, pause, return to the menu and play again. Hold 0 during flight and check for one capture. At ultrawide resolution the combat area should keep the same proportions and the HUD should remain inside it. Record hardware, build size and any timing or readability issues with the playtest.
