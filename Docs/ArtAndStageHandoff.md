# Art and stage handoff

Attach an annotated sketch and the editable art to the Codex chat, or give the local paths to a folder in the workspace. A rough timing note is enough to start. Tell me which parts are fixed and which I can interpret or tune.

## Art

| Send | What to include |
| --- | --- |
| Concept or reference | A marked up screenshot, sketch, or mood board. Point out the shapes, colors, scale, or motion you want carried into the game. Identify reference only art and any assets with reuse restrictions. |
| Gameplay sprites | Original editable SVGs, grouped by object or animation, with transparent backgrounds. Give each asset a short name and intended size in playfield pixels. For characters and weapons, mark the pivot, hurtbox center, and firing points on a separate layer or annotated image. |
| Backgrounds | One editable SVG per continuous scenery layer and section. For the current midground pipeline, use a 540 px tall master with a width divisible by 640. Show where adjoining sections meet. Label sky, midground, foreground, and solid terrain separately. |
| Animation | A pose or frame sequence with its order, frame rate, loop behavior, and the position that should stay anchored between frames. Loose frames or a contact sheet with annotations both work. |

The target screenshot is 1280 × 800, with a 1280 × 720 playfield. Measure positions from the playfield's upper left. X increases rightward and Y increases downward. Keep background contrast low in the flight lanes. Mark each solid or damaging obstacle and describe how Fire, Ground Bomb, and hostile shots should interact with it.

## Level layout

Send a wide drawing, a short table, or a list of sections in play order. Give each section a name, an approximate start time, the visual landmarks, and the skill it teaches. For obstacles, mark the size, travel direction, and route you expect a player to take. For a boss, note its readable attack cues, phase changes, and what counts as a clear.

| Time | Section | Scenery | Gameplay |
| --- | --- | --- | --- |
| 0:00 | Open Seedbeds | Low terraces, then the Moon Gate | Teach forward fire and the first Power pickup. |
| 0:50 | Floating Planters | Suspended basins and a distant glasshouse | Introduce a solid island alone, then add an enemy wave. |

## Waves

A spreadsheet, CSV, or Markdown table works. Give each wave a stable ID and a time, then describe where enemies enter, how they move and shoot, what they drop, and where the player can dodge. Seconds are fine. The prototype simulates 60 ticks per second and the implementation can convert times to ticks.

| Time | ID | Enemy and entrance | Movement and attack | Pickup or safe route |
| --- | --- | --- | --- | --- |
| 0:00.5 | first-bloom | Petal Punk, right edge, Y 360 | Flies left around 142 px/s. First aimed seed about 2.9 seconds after spawn. | Fixed green Prism. Dodge up or down. |
| 0:52 | planter-intro | Solid island, right edge, Y 208 | 170 × 95 px, drifts left at 125 px/s with a slight bob. | Fly below. The island blocks shots. |

When exact placement matters, include target coordinates, firing cues, and approximate spacing. A screenshot marked with the desired safe path gives enough information to build a seeded replay.

## Where the Garden pilot uses the files

- [ArtSource/MidnightGarden](../ArtSource/MidnightGarden) contains the SVG masters for Seedbeds, Planters, Canopy, Fissure, and Clearing. Their edges match end to end. Keep the shapes, colors, and opacity at each join aligned when replacing a section.
- [Garden artwork](../Assets/_Game/Levels/MidnightGarden/Art) contains the exported PNG sprites. To regenerate numbered panorama panels on macOS, run `swift ArtSource/MidnightGarden/export_svg.swift --panorama source.svg output.png`. The exporter adds `-01`, `-02`, and so on to the output name.
- [MidnightGarden.asset](../Assets/_Game/Levels/MidnightGarden/MidnightGarden.asset) assigns panorama sprites in the Scenery inspector. Use the matching section IDs and list the panels from left to right. The renderer places consecutive section art end to end and scrolls across the join. Tile counts determine when the next section first appears at the right edge.
- [MidnightGardenFull.json](../Assets/_Game/Levels/MidnightGarden/MidnightGardenFull.json) defines gameplay timing independently of the scenery. It holds the section IDs, wave timing, obstacle paths, and kitten rescues.

## Scenery depth in the five campaign stages

Each stage owns five additional scrolling illustrations in its **Scenery** inspector. Edit the SVGs under `ArtSource/<stage>/` and export each at its native size to `Assets/_Game/Levels/<stage>/Art/`. Match the left and right edges for continuous travel in both directions. Keep each image at least 1280 px wide with a centered pivot.

| Layer | Canvas | Movement relative to the route |
| --- | --- | ---: |
| Sky Details | 2048 × 480 | 9% |
| Skyline | 1920 × 552 | 32% |
| Foreground | 1792 × 264 | 82% |
| Overhead | 1920 × 220 | 118% |
| Near Edge | 1600 × 164 | 155% |

The Garden uses ground travel for these layers. Stages 2–5 follow their camera paths, including reversals. The upper and lower strips extend past the frame to allow for vertical travel. All five layers are decorative and draw behind enemies, pickups, shots and the pilot.

## Chrome Canyon placeholders

The Canyon SVGs cover sky, mountains, industrial scenery, solid platforms, enemies and the Warden. The descent hoist and casting galleries are examples of decorative landmarks positioned in camera-path world units. Drop a replacement sprite into the Canyon editor, then scrub to a frame where it appears and use **Play From Here** to check it during flight. Wave timing and collision dimensions live in the timeline. [Editable artwork](../ArtSource/ChromeCanyon) · [Editor controls](../README.md#edit-chrome-canyon) · [Canyon timeline](../Assets/_Game/Levels/ChromeCanyon/ChromeCanyon.json)

## Preview the Garden scenery route

From the project folder, launch the macOS development build with the scenery tour flag and choose **Play**. The tour uses the regular rendering and scroll clock for 4:40 without enemies or obstacles. Pause and Retry remain available.

```sh
open -n 'Builds/TwoStageCampaign/Space Girl.app' --args -sg-scenery-tour
```

Add `-sg-scenery-captures` to save the approach, center, and exit of each panorama join. The images are named `GardenScenery-…` in the same `Screenshots/` folder used by the 0 shortcut.
