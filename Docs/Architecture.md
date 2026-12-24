# Space Girl application design

Play in the Boot scene opens the record collection. Confirming a heroine starts Midnight Garden. Its boss clear opens level stats, where Next Level starts Chrome Canyon. The Warden clear leads to The Great Balloon Race. Baron Bellows opens The Sky Is an Ocean, Madame Inkwell opens The Electric City, and the Grid Conductor opens Pinball Paradise. Lucky Sevens opens The Haunted Drive-In. The Reel Monster opens Saturn’s Roller Disco. Saturn Ascendant opens The Sun Factory. Lady Sol saves the entrance to Inside the Prism, where defeating the Hollow Sun completes the campaign. The development routes Short Garden and Prism Test use the same combat simulation and end at their own results.

## Who owns what

| Owner | Contract | Responsibility |
| --- | --- | --- |
| Boot | `GardenGame` | Constructs the scene adapters, owns the campaign order, and starts each stage from a fresh, carried, or saved entrance. |
| Controls | `IGardenControls`, `IFlightInput` | The host samples devices once per frame. The encounter asks for one command per simulation tick. Held weapons can repeat. A buffered Prism press is consumed once. A replay implements the same tick contract. |
| Control bindings | `IControlBindings`, `IBindingStore` | Settings edits the live gameplay map. Its binding IDs match the authored asset across launches. Easy Save stores keyboard and gamepad overrides and an independent rumble level in `Controls.es3`. Existing profiles without a rumble key default to High. |
| Stage | `IGardenTimeline`, `IGardenSpawns` | Each `CampaignStage` asset binds a stable ID, title, boss name, timeline and scenery. The timeline reads tracks in tick order, seeds enemy movement and requests spawns. Combat owns the actors from admission to defeat or despawn. |
| Combat | `IGardenRun` | One encounter owns movement, collisions, pickups, score, boss defeat, and completion. `StageResult` records elapsed ticks, kills, hits, rescues, score earned and exit loadout. Retry creates a fresh encounter from the original `StageEntry`. |
| World presentation | `IGardenField`, `IGardenWorldView` | The field reads positions, poses, section landmarks, and stable actor identities. It owns the camera, scenery, rig, and effects. Actor views expose observations in playfield pixels. |
| HUD and audio | `IGardenMenu`, `IGardenReadout`, `IGardenAudio` | The uGUI Canvas prefab presents the title, pause, results, flight counters and encounter notices. Audio maps cues to clips and section changes to music. Both consume outcomes already resolved by combat. |
| Localization | `GameText` | Boot selects one of the [30 supported locales](Localization.md) at launch. The menu and record carousel share its English fallback and translated strings. Simulation, save IDs and input action names remain language-independent. |
| Display settings | `IDisplaySettings`, `IDisplaySettingsStore` | The uGUI menu edits the local display profile. Boot applies HUD scale to the canvas and flash and shake preferences to the world renderer. Easy Save persists them together in `Display.es3`. |
| Persistence | `IRunSaveStore`, `ICampaignProgressStore` | Reads the campaign checkpoint and commits confirmed stage clears with the next entrance. The Easy Save adapter owns the file format and location. |

The run advances at 60 ticks per second. A frame can advance zero or several ticks. Boot delivers each tick’s events before the next step reuses the list, then renders the latest world and HUD once. Subscribers that need history must copy the event values they keep. The clock, actor collections, and score have one writer. This lets a seeded route run through the same combat code in a player, a replay, or a test.

## Stage boundaries

The Boot scene references ten stage assets in play order. They share a renderer that switches the backdrop, terrain, enemies and boss when a stage starts. Player sprites, shots and sound effects are shared. Each stage owns an ordered music playlist. Boot selects it on entry or retry, and the audio adapter handles playback and looping.

A clear or a fatal hit freezes the stage result. Between levels, stats open with Next Level selected. Victory opens with View Stats selected. A player-controlled campaign loss keeps the flight HUD through the pilot explosion, then plays the animated portrait beside the frozen stats. The results actions appear when the animation finishes. Practice, boss modes and automated runs retain the timed DEFEATED message. End-of-run stats focus Main Menu.

Next Level keeps the chosen heroine and copies the exit score, hearts, Power, Prism kind and stock, and surviving kittens into a new encounter. Time, actors, shots and per-stage counters start fresh. Each stage entrance also carries prior flight ticks, defeats, hits and rescues for cumulative results. Retry starts from that same snapshot, so discarded attempts do not add to the totals. Main Menu → Play restores the starter kit. The checked-in ten-stage pilot exercises the complete route through the ordinary flight-input interface.

### Boss encounters

The unranked Boss Revue orders all ten campaign stages by `campaignSlot`. Its two choices per stage use the same authored waves as Campaign. The optional `bossPreviews` list is empty.

A `midBoss` wave uses a bounded appearance on the scrolling route, awards 1,500 base points on defeat and leaves the stage playlist running. A `boss` wave owns the finale and loops its assigned boss music. `BossArena` isolates either wave and removes its retreat timer. `BossAct` computes live attack parts in playfield pixels each tick. The same points and widths drive hit tests and the field’s pooled sprite layers.

## Saved campaign entrance

Boot commits a versioned `RunCheckpoint` at a non-final campaign clear. Continue resolves its stable stage ID against the campaign catalog and uses the same stage-entry code as Next Level. Version 6 adds Groove, reserves, difficulty and ranked eligibility. Scores determine which milestones have paid. Starting a ranked stage consumes the saved eligibility before flight while the live attempt keeps it. Older checkpoints can resume unranked. Version 5 records the heroine by name. Earlier versions resume as Glam Rock. The record also contains score, remaining hearts, Power, Prism kind and stock, and surviving kittens. Combat and UI depend on game-owned types. `IRunSaveStore` owns loading, saving and clearing a single slot. Its Easy Save adapter writes to a staging file alongside the slot and replaces the previous checkpoint after serialization succeeds. Version-one checkpoints retain their score and loadout. Results mark their missing historical counters with a dash. An unsupported record or unknown stage leaves Play available. A save error is reported on results so the player can still advance in the current session.

A live Campaign run has a stable ID that survives retry and stage-boundary resume. Each stage stores its first confirmed clear for that ID, including score, active ticks, defeats, hits, rescues and weapon accuracy. First Light is awarded once per profile for clearing Midnight Garden. The same atomic write saves the ledger and next entrance. The finale removes the entrance and leaves the ledger in `Campaign.es3`. Older checkpoints still resume gameplay. Start a fresh Campaign to earn local records when the checkpoint predates run IDs. Practice, demos, and development routes stay outside the ledger.

Fire and Ground Bomb count an actual discharge after cooldown, then credit it once when any of its projectiles damages an enemy. Retry starts new stage counters and preserves eligible totals from the stage entrance. Version-four checkpoints carry the sum of hits and discharges, so campaign accuracy is calculated across shots. Version-three and older checkpoints preserve their existing data and show dashes for cumulative accuracy. Earlier clear records retain their original stats.

## Practice

The campaign records a stable stage ID on entry through `IPracticeUnlockStore`. Easy Save keeps those permanent unlocks in `Practice.es3`. An existing valid checkpoint establishes that earlier levels were visited, and Continue records arrival at its destination. Practice and development runs cannot grant unlocks.

Practice uses the same stage asset and simulation as Campaign. Choose a record after the stage and before the difficulty. Each stage defines its Practice starting Power and optional Prism color. The selected heroine determines the effect of that color. The selected difficulty scales enemy volley intervals in the encounter. Retry rebuilds the encounter from the same preset. Only campaign clears update the campaign checkpoint and only campaign results display cumulative stats.

## Going forward

| Change | Design | Acceptance check |
| --- | --- | --- |
| Canyon production pass | Review the paired battery formation, the Warden’s locked lane, and scenery contrast on a physical controller with the current placeholder layout. Replace sprites through the stage asset and assign the first Canyon track to its playlist when ready. | Clear the Warden with the starter kit, compare both salvo phases at 1280 × 800, and verify controller readability on hardware. |
| One-stage demo | Select one stage by ID at build time and package only its dependencies and shared assets. The Full build owns the ordered Campaign catalog. | Build a Garden-only and a Canyon-only demo from the same revision. Inspect packed assets and install size, then play each selected stage offline to results. |

## After the ten-stage run

Review pacing across the ten stages and both Hollow Sun phases with the existing transition tests and controller route. Keep Prism capacity, kitten loss, and Continue equipment rules adjustable until those reviews settle them.

The encounter captures confirmed events in `CampaignFeats`. Boot passes eligible attempts to the local ledger outside active simulation. The ledger preserves stable award IDs, the first recorded score per stage and run, and a separate set of Perfect Album stages so retries can add achievements. The entrance retains Prism progress and a consumable consecutive-clear count. Legacy checkpoints default both to zero. The [online adapters](OnlineServices.md) submit local achievements, ranked Campaign bests and per-challenge bests to the configured service. Offline history remains the source for retries. Only full players connect.

## Change and verification rules

- Put new behavior with its owner. Add a game-owned interface when another system needs to call it. Wire concrete adapters in Boot. Keep Unity Input System, uGUI, storage, and platform types inside their adapters.
- Document every C# method and constructor, including Unity callbacks, private helpers, and tests. Use `<inheritdoc/>` for implementations that honor an already documented contract.
- Run the method documentation check from the repository root with `dotnet run --project Tools/MethodDocs` using .NET SDK 8. The check includes editor and player methods. Unity 6.7 bundles .NET SDK 10, so use a separate .NET 8 installation for this check.
- Pair changes to simulation rules with a seeded input regression. For scene wiring, use the Boot → Play → Pause → Retry → Main Menu path with keyboard and controller. Check desktop at 1280 × 800 with the 1280 × 720 playfield, and record physical Steam Deck results separately.

The local planning folder holds the design brief, milestone handoff, input and Practice rules, weapon progression, metrics, and packaging policy. The tracked playtest guide lists the current entry points and player checks. [Campaign playtest](FirstPlayable.md)
