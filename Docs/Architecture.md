# Space Girl application design

Midnight Garden is the first full stage. Play in the Boot scene starts its five-section route through Solar Bloom. Short Garden and Prism Test are development routes that use the same simulation. The next architectural milestone is a two-stage run, with Chrome Canyon as the planned second stage. The table describes the code in the checkout today.

## Who owns what

| Owner | Contract | Responsibility |
| --- | --- | --- |
| Boot | `GardenGame` | Constructs the scene adapters, selects a route, owns the current run, and handles pause, retry, results, and return to title. |
| Controls | `IGardenControls`, `IFlightInput` | The host samples devices once per frame. The encounter asks for one command per simulation tick. Held weapons can repeat. A buffered Prism press is consumed once. A replay implements the same tick contract. |
| Stage | `IGardenTimeline`, `IGardenSpawns` | The timeline reads the authored tracks in tick order, seeds enemy movement, and requests spawns. Combat owns the actors from admission to defeat or despawn. |
| Combat | `IGardenRun` | One encounter owns movement, collisions, pickups, score, boss defeat, and completion. Retry creates a fresh encounter from the selected stage definition. |
| World presentation | `IGardenField`, `IGardenWorldView` | The field reads positions, poses, section landmarks, and stable actor identities. It owns the camera, scenery, rig, and effects. Actor views expose observations in playfield pixels. |
| HUD and audio | `IGardenMenu`, `IGardenReadout`, `IGardenAudio` | The HUD formats counters, notices, and results. Audio maps cues to clips and section changes to music. Both consume outcomes already resolved by combat. |

The run advances at 60 ticks per second. A frame can advance zero or several ticks. Boot delivers each tick’s events before the next step reuses the list, then renders the latest world and HUD once. Subscribers that need history must copy the event values they keep. The clock, actor collections, and score have one writer. This lets a seeded route run through the same combat code in a player, a replay, or a test.

## Next milestone — Garden to Chrome Canyon

| Change | Design | Acceptance check |
| --- | --- | --- |
| Stage selection | Give each stage a stable ID and a stage-owned definition that binds its waves, boss, art, and music. Move Garden-specific references out of Boot as the second stage arrives. Both stages use the same host and input path. | Play starts Garden, defeating Solar Bloom enters Canyon once, and Canyon loads its own content. Each stage also runs independently from a known starting kit. |
| Campaign continuity | Introduce a small run record for mode, difficulty, next stage ID, score, Power, Prism stock, and eligible allies. A stage clear transfers the agreed values and creates a fresh encounter. Actors, shots, tick events, and camera state expire with the stage. | Complete Garden, inspect the Canyon starting state, and repeat the transition. Score and inventory transfer once. Starting a new campaign restores the starter kit. |
| Resume and Continue | Save a versioned record at the stage boundary through a game-owned store interface. Resume restores the saved score and inventory. Defeat Continue resets the score. Confirm its restart position and equipment rules by playtest. | Quit at the boundary and resume into the same stage and loadout. Test an interrupted write, an unsupported save version, and a failed load using an in-memory store and the real disk adapter. |
| Player UI | Add controller-navigable settings and separate keyboard/gamepad binding profiles through the input adapter. Practice unlocks on first Campaign arrival, uses its own standard loadout, and offers Easy, Normal, and Hard. | Relaunch with a remap. Verify that Practice Retry restores its preset and that Practice cannot advance Campaign achievements. |
| One-stage demo | Select one stage by ID at build time and package only its dependencies and shared assets. The Full build owns the ordered Campaign catalog. | Build a Garden-only and a Canyon-only demo from the same revision. Inspect packed assets and install size, then play each selected stage offline to results. |

## After the two-stage run

Add one stage at a time using the same stage definition and transition tests. The working sequence continues through The Sky Is an Ocean, Electric City, and the Prism. Confirm stage order and pacing during playable reviews. Keep Prism capacity, kitten loss, and Continue equipment rules adjustable until those reviews settle them.

Add local metrics when a stage summary can identify the run, mode, stage, difficulty, and confirmed award source. Evaluate achievements from eligible Campaign outcomes. Put Steam achievement and leaderboard delivery behind separate adapters so an offline retry can use the same local record. Final ranking rules and demo eligibility still need a product decision.

## Change and verification rules

- Put new behavior with its owner. Add a game-owned interface when another system needs to call it. Wire concrete adapters in Boot. Keep Unity Input System, UI Toolkit, storage, and platform types inside their adapters.
- Document every C# method and constructor, including Unity callbacks, private helpers, and tests. Use `<inheritdoc/>` for implementations that honor an already documented contract.
- Run the method documentation check from the repository root with `dotnet run --project Tools/MethodDocs` using .NET SDK 8. The pinned macOS Unity installation includes that SDK at `/Applications/Unity/Hub/Editor/6000.6.10f1/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet`.
- Pair changes to simulation rules with a seeded input regression. For scene wiring, use the Boot → Play → Pause → Retry → Main Menu path with keyboard and controller. Check desktop at 1280 × 800 with the 1280 × 720 playfield, and record physical Steam Deck results separately.

The local planning folder holds the design brief, milestone handoff, input and Practice rules, weapon progression, metrics, and packaging policy. The tracked playtest guide lists the current entry points and player checks. [Midnight Garden playtest](FirstPlayable.md)
