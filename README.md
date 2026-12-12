# Space Girl

Working name for a horizontal arcade shooter. This checkout is the Unity Universal 2D project. Open it with the editor version in `ProjectSettings/ProjectVersion.txt`.

## Supported languages

Space Girl targets [30 interface languages](Docs/Localization.md). English is the source and fallback. The other 29 translations are pending.

## Play the campaign

Open `Assets/_Game/Boot/Boot.unity` and press Play, or launch the macOS development build from `Builds/TwoStageCampaign/Space Girl.app`. Choose **Play**, then select a record to start Midnight Garden as Glam Rock, Disco Queen or Space Racer. Retry, Next Level and Continue keep the same heroine. Defeat Solar Bloom and review **Level stats**. **Next Level** enters Chrome Canyon immediately. **Quit Game** lets you leave and choose **Continue** on the next launch with the same score, hearts and loadout. Defeat the Switchyard Warden to save the entrance to **Level 3 · The Sky Is an Ocean**. Defeat the Tidekeeper Ray to reach **Level 4 · The Electric City**. Rescue the rooftop kitten, collect the obsidian Prism, and release it to trigger the selected heroine’s emergency effect. Defeat the Grid Conductor to save the entrance to **Level 5 · Inside the Prism**. Defeat the Hollow Sun for final level and cumulative campaign stats.

Choose **Practice** to replay a reached level with any heroine on Easy, Normal, or Hard with its fixed starting kit. Practice unlocks survive campaign completion.

## Edit Chrome Canyon

In Unity, open **Space Girl → Level Editor → Chrome Canyon**. Pick **Copper Viaduct** and move the frame slider toward **Switchback Foundry** to see the descent. **Frame playfield** brings the game rectangle back into view after panning.

- In **Scenery**, drop a Project sprite onto a landmark to swap its art, or onto empty space to place it. Select overlapping landmarks by name in the window. Drag the center dot to move and the corner square to resize. Green outlines mark solid platforms. **Stage-wide artwork** changes the shared background strips or platform sprite.
- In **Camera path**, click in the Scene view to place a knot at the scrubbed time. Dragging a knot reshapes the camera’s flight. Undo and Redo work for scenery, platforms, and the path. **Save edits** writes the artwork and route. Platform changes save when you release the handle.
- **Play From Here** flies the recorded approach with Canyon’s Normal Practice kit, then hands over to your controller. **Retry** returns to the selected frame. Stop Play Mode to resume editing. This playtest uses its own in-memory progression.

## Local Unity dependency

Campaign checkpoints, Practice unlocks, and control bindings use Moodkie Easy Save 3 (tested with 3.5.27). On a fresh checkout, import the licensed **Easy Save** package from Unity Package Manager → My Assets. Import its bundled `Assets/Plugins/Easy Save 3/Editor/ES3Asmdefs.unitypackage`, then add `Unity.TextMeshPro`, `UnityEngine.UI`, and `Unity.VisualScripting.Core` to the references on its **EasySave3** runtime assembly definition. The vendor files live in the Git-ignored `Assets/Plugins/` directory. The game-owned adapters live under `Assets/_Game/Persistence/`.

## Start with Codex

1. Open **this repository** in Codex, not the planning folder.
2. Read [AGENTS.md](AGENTS.md), then `../space-girl-planning/CODEX-HANDOFF.md` on the development Mac. The planning folder is intentionally not in Git. For a remote task without that folder, attach the handoff and the relevant local plans rather than committing the whole folder.
3. Use [the first playable guide](Docs/FirstPlayable.md) for the campaign entry scene, controls and development build. Expand later milestones only when the requested scope and checks allow it.

Keep the pinned Unity version and use the local dependency listed above. Steam integration and release packaging require separate direction.

For system ownership, interface contracts, and the campaign roadmap, see the [application design](Docs/Architecture.md).
