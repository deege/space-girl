# Space Girl

Working name for a horizontal arcade shooter. This checkout is the Unity Universal 2D project. Open it with the editor version in `ProjectSettings/ProjectVersion.txt`.

## Play the campaign

Open `Assets/_Game/Boot/Boot.unity` and press Play, or launch the macOS development build from `Builds/TwoStageCampaign/Space Girl.app`. Choose **Play** to fly Midnight Garden. Defeat Solar Bloom, review **Level stats**, then choose **Next Level** to enter Chrome Canyon. Defeat the Switchyard Warden to finish the current campaign.

## Start with Codex

1. Open **this repository** in Codex, not the planning folder.
2. Read [AGENTS.md](AGENTS.md), then `../space-girl-planning/CODEX-HANDOFF.md` on the development Mac. The planning folder is intentionally not in Git. For a remote task without that folder, attach the handoff and the relevant local plans rather than committing the whole folder.
3. Use [the first playable guide](Docs/FirstPlayable.md) for the campaign entry scene, controls and development build. Expand later milestones only when the requested scope and checks allow it.

Keep the existing Unity version and do not add packages as part of setup. Steam integration and release packaging require separate direction.

For system ownership, interface contracts, and the campaign roadmap, see the [application design](Docs/Architecture.md).
