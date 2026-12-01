# Two-stage campaign playtest

Open `Assets/_Game/Boot/Boot.unity` in Unity 6000.6.10f1 and press Play. For the macOS development player, use **Space Girl → Build macOS Playtest**. It writes `Builds/TwoStageCampaign/Space Girl.app` and reports build size in the Console.

## Play

Choose **Play** with Enter or the controller's south button. Move with WASD, arrows, D-pad or the left stick. Hold Z, Space or the south button for forward fire. Hold X or the west button for Ground Bomb. Press C or the north button to spend a stored Prism charge. Esc or Start opens Pause. Retry Level restarts the current stage with the score and equipment you had on entry. Main Menu → Play starts with three hearts, zero score and Power 1.

**Play** starts the full Midnight Garden. Destroy the first Petal Punk and collect its green Prism for two close-set forward bolts. The five authored sections teach open fire, a lone floating island, canopy routing, combined threats, then Solar Bloom. Solid islands have a bright rim, damage the torso once per continuous overlap, and stop friendly shots and hostile seeds. Dim planters and the scrolling hill strips are decorative. Bomb the rooted Snaptraps or fly through the gap in their rings. Defeat Solar Bloom to reach results; the starter kit is sufficient in the seeded replay. Top-row **0** saves one PNG per press under the player's persistent data directory in `Screenshots/`.

Development builds also show **Short Garden** (the earlier one-minute encounter) and **Prism Test** on the Main Menu. Prism Test uses the same playfield with a separate authored wave. The first green Prism is a fixed tutorial upgrade; later ordinary Prisms cycle Power → Sunburst → Groundwave → Star Lance → Power when struck by player bolts. The rare dark Spectrum Break Prism stays fixed. Green raises regular Power to a maximum of 3. Other colors store a charge; press Prism Release to spend one. The current prototype holds up to two charges of one type. A different type replaces the stock, and the HUD shows the active type and count. These capacity and replacement rules are provisional.

Midnight Garden has two optional kitten rescues. A rescued kitten follows the player and emits a small bolt from its visible position while Fire is held. Kitten shots cannot cycle a Prism. Current configurable defaults in `MidnightGardenFull.json` are a three-kitten cap, one lost per damaging hit, and one support volley every 36 ticks. These are prototype choices, not settled loss or balance rules.

## From Garden to Chrome Canyon

After Solar Bloom falls, **Level stats** shows the stage and campaign scores, time, enemies defeated, hits, rescues and remaining loadout. **Next Level** has initial focus. Press Enter or the controller’s south button to enter **Level 2 · Chrome Canyon**. Score, remaining hearts, Power, stored Prism charges and surviving kittens carry over.

Canyon opens with Rivet Skimmers in **The Chrome Cut**. **Copper Viaduct** introduces high and low rail platforms, a rescue and a fixed cyan Groundwave courier. Collect cyan and press Prism Release against the low batteries in **Switchback Foundry**. In **The Switchyard**, fly between the Warden’s horizontal salvos. It adds lanes at half health. Its defeat opens the final stats with **Main Menu** selected.

## Playtest artwork

See [Art and stage handoff](ArtAndStageHandoff.md) for how to supply art, level sketches, and wave charts, and how to preview the joins across all five Garden panoramas.

Chrome Canyon uses editable placeholder sprites and scenery in `ArtSource/ChromeCanyon/` with gameplay exports in `Assets/_Game/Levels/ChromeCanyon/Art/`. Both stages currently use the Garden music and effects. The heroine, Garden, flowers and green Prism are provisional milestone 1 art. The new island, distant planter, kitten, Solar Bloom and three looping scenery strips have original SVG masters under `ArtSource/MidnightGarden/` and one transparent PNG set in the level's `Art/` folder. The bent-knee heroine uses `Player/HeroineFlight.png`, a 6 × 6 sheet of 228 × 112 px sprites. Frames run left to right from the top row at 15 fps. Each frame pivots on the chest star at (144, 56) in sprite pixels and draws on a 171 × 84 px canvas at the 1280 × 800 target resolution.

The star marks the center of the 13 px circular hitbox. In level flight the forward hand fires 50 playfield pixels ahead and 10 above it. The rainbow cape attaches to the rear collar and has about 97 px of fabric. Its native TrailRenderer sends folds toward the hem, lets the cloth brush her back, and limits its drop along the trailing leg and boot.

## Code map

| Area | Entry point |
| --- | --- |
| Player flow | `Boot/GardenGame.cs` connects input, the encounter, the UI and audio. The Boot scene supplies the ordered campaign and shared assets. |
| Input | `Input/GardenControls.inputactions` defines gameplay. The project's existing UI actions handle menu navigation. Human controls and test routes supply one `FlightCommand` per tick. |
| Encounter | `Levels/MidnightGarden/MidnightGardenFull.json` defines the five-section main stage; `MidnightGarden.json` retains the short development encounter and `PrismTest.json` the weapon wave. `Levels/ChromeCanyon/ChromeCanyon.json` defines four sections ending at the Warden. Garden uses seed 1971, Canyon uses 1972 and both simulate at 60 Hz. `Combat/GardenEncounter.cs` owns collision, damage, pickup and completion. Prototype weapon values are grouped in `GardenTuning` there. |
| Presentation | `UI/GardenPanel.uxml` and `Garden.uss` define the menu and HUD. `Levels/MidnightGarden/GardenField.cs` renders the playfield with SpriteRenderers. `Player/FlightCape.cs` draws the fabric as a native TrailRenderer and keeps its sections at a fixed length through turns. Each stage asset supplies its own scenery, enemies and boss. SVG masters are outside Unity under `ArtSource/`. Export one with `swift ArtSource/MidnightGarden/export_svg.swift source.svg destination.png` at its declared dimensions with transparency. |
| Audio | `Audio/GardenAudio.cs` plays the original groove and event cues. Regenerate the WAVs with `python3 ArtSource/Audio/render_garden.py`. |

Paths in the table are relative to `Assets/_Game/` unless they begin with `ArtSource/`.

## Verify

In Test Runner, run the **SpaceGirl.EditorTests** Edit Mode assembly. Replay tests exercise tick-stamped movement and weapon commands, including hits, safe gaps, bomb kills and clean resets. Full-stage tests cover a starter-kit Solar Bloom clear, island contact and shot blocking, kitten support and loss, and continuous parallax over more than thirty screens. Prism tests exercise Power 3, charges and moving fire origins. The Input System fixture exercises keyboard and gamepad bindings with synthetic devices. Run **SpaceGirl.PlayModeTests** for the Boot → Play → Pause → Main Menu → Play route on both device types. The batchmode fixture enables UI Toolkit game-view input for the duration of each test. Campaign Edit Mode tests read the stage order from the Boot scene, clear both bosses, check carryover and retry state, and spend one collected cyan charge against the two low batteries. A separate route clears Canyon with only the starter weapons.

For desktop review, launch the development player at 1280 × 800. Check short taps, reversals and diagonal flight on a physical controller. Hold each weapon, collect Power, pause, return to the menu and play again. Hold 0 during flight and check for one capture. At ultrawide resolution the combat area should keep the same proportions and the HUD should remain inside it. Record hardware, build size and any timing or readability issues with the playtest.

To repeat the recorded two-stage flight on macOS, run this command from the project root after building. Press Enter on **Play** and again on **Next Level**. The development player replays movement and weapons through the same input contract used for live flight. Launch the app normally for manual control.

```sh
open -n 'Builds/TwoStageCampaign/Space Girl.app' --args -screen-width 1280 -screen-height 800 -screen-fullscreen 0 -sg-replay "$PWD/Tools/Playtests/TwoStageCampaign.json"
```

### Desktop playtest, 1 December 2026

The 1280 × 800 macOS development player used the checked-in flight replay and native keyboard Submit for Play and Next Level. Garden cleared at 4:28 with 7,450 points, two hearts and one kitten. The pilot blinked and the torso marker stayed visible after the hit. Canyon inherited the Garden exit state, cleared the Warden at 1:47 and finished at 14,200 total points. Retry Level restored the Canyon entry score and hearts. Physical Steam Deck verification remains open.
