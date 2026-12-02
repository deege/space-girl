# Space Girl

A horizontal arcade shooter. This is the Unity project; the sibling `space-girl-planning/` folder is local, unversioned design material. Read its `CODEX-HANDOFF.md` and only the plans relevant to the task. Do not copy that folder, scratch notes, or reference collections into this repository. If the planning folder is missing, ask for the relevant brief rather than guessing at approved design.

## Project baseline

- Unity **6000.6.10f1**, Universal 2D (URP 2D), and the Unity Input System. Use the editor version pinned in `ProjectSettings/ProjectVersion.txt`. Do not change the editor, packages, or render pipeline as incidental work.
- The player entry point is `Assets/_Game/Boot/Boot.unity`. Follow the [code map](Docs/FirstPlayable.md) and [application design](Docs/Architecture.md) when extending Midnight Garden.
- Keep gameplay 2D and Deck-first: 1280 × 800 target screen, 1280 × 720 playfield. Support keyboard and gamepad. Validate first on desktop at target size while physical Deck testing is unavailable; do not report desktop results as handheld validation.

## Work in the project

- Stay within the requested milestone. When authorized, the first slice is a standalone Main Menu → Play → brief Midnight Garden encounter, with flight, Fire, Ground Bomb, two enemy types, one green Power upgrade, and a clean retry. Do not add later campaign systems to the POC just because they are planned.
- Keep game-owned content together by feature under `Assets/_Game/` as it is introduced. Preserve Unity `.meta` files with assets. Keep gameplay logic independent of UI and vendor implementations. Use small game-owned interfaces at system boundaries, short methods, and single-responsibility classes. Do not add plugin dependencies before discussing why they are needed.
- Give every C# method and constructor XML documentation, including private helpers, Unity callbacks, editor tools, and tests. Use `<inheritdoc/>` for implementations of documented contracts.
- Prefer uGUI for player-facing UI when practical. Keep the presentation behind game-owned interfaces.
- Author original art as editable SVG first and export approved transparent PNGs for gameplay. Keep source/reference collections outside Unity's import folders. Install third-party assets under the Git-ignored `Assets/Plugins/` folder and keep them out of Git. Document their local setup in the README.
- Check Git status before edits and before handoff. Preserve unrelated changes. Keep caches, build output, generated packaging files, and editor-local settings out of Git. Do not stage all changes while a build is running.
- Validate the changed behavior through the player-facing entry point when possible. Report editor tests, standalone builds, and device checks separately. Note any unverified step. Do not start release builds, uploads, or publishes without direction.
