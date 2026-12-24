# Space Girl

Working name for a horizontal arcade shooter. This checkout is the Unity Universal 2D project. Open it with the editor version in `ProjectSettings/ProjectVersion.txt`.

## Created
- Created on 2026-11-29 15:36:41 -0700.

## Supported languages

The game includes [30 interface languages](Docs/Localization.md). Settings → Language switches the interface and number formats immediately. System default follows the system UI language and region. Use `-sg-language fr-CA` to override them for one session. English is the source and fallback.

## Play the campaign

Open `Assets/_Game/Boot/Boot.unity` and press Play, or launch the macOS development build from `Builds/TwoStageCampaign/Space Girl.app`. Choose **Play**, then select a record to start Midnight Garden as Glam Rock, Disco Queen or Space Racer. Retry, Next Level and Continue keep the same heroine. Defeat Solar Bloom and review **Level stats**. **Next Level** enters Chrome Canyon immediately. **Quit Game** lets you leave and choose **Continue** on the next launch with the same score, hearts and loadout. Defeat the Switchyard Warden to save the entrance to **Level 3 · The Great Balloon Race**. Beat Baron Bellows to reach **Level 4 · The Sky Is an Ocean** and Madame Inkwell to reach **Level 5 · The Electric City**. Rescue the rooftop kitten, collect the obsidian Prism, and release it to trigger the selected heroine’s emergency effect. Defeat the Grid Conductor to save the entrance to **Level 6 · Pinball Paradise**. Beat Lucky Sevens to enter **Level 7 · The Haunted Drive-In**. Beat the Reel Monster to enter **Level 8 · Saturn’s Roller Disco**. Saturn Ascendant guards the entrance to **Level 9 · The Sun Factory**. Beat Lady Sol to reach **Level 10 · Inside the Prism**. Defeat the Hollow Sun for final level and cumulative campaign stats.

Choose **Practice** to replay a reached level with any heroine on Easy, Normal, or Hard with its fixed starting kit. Practice unlocks survive campaign completion.

## Build Ultraviolet Chrome

Use the pinned Unity editor on macOS with Windows (Mono) and Mac build support. The **Build** menu creates non-development players. The **Space Girl** playtest commands remain separate.

| Unity menu | Output |
| --- | --- |
| **Build → Full → Build Windows** | Local Windows x64 player |
| **Build → Full → Build Mac** | Local universal Mac app |
| **Build → Full → Build All** | Both local players, itch.io ZIPs and SteamPipe scripts |
| **Build → Demo → Build All** | The same set for the selected Campaign Stage asset, with the one-stage content audit |

Each successful player build command advances the tracked patch counter in `version.txt` once. Both players in a pair show the same `1.0.<patch>` on the title screen. Keep the counter with the source revision. The editor restores the development settings after building. Distribution builds use Deege.games / Ultraviolet Chrome and a separate demo identity, so development saves stay separate. Mac apps are ad hoc signed for local use. Developer ID signing and notarization are separate steps.

Look in `Builds/Full/v<version>/` or `Builds/Demo/v<version>/`. Run the app in `Mac/` or the executable in `Windows/` with its supporting files. Each platform has an asset and install-size report beside its directory. Only **Build All** updates the variant's `latest.txt`.

- **itch.io** downloads are in `Itch/`. The same unpacked player directories can be used as Butler sources for the `windows` and `mac` channels.
- **Steam** uses the two player directories as depot roots. Put three space-separated numbers in `Builds/Steam/Full.txt` or `Builds/Steam/Demo.txt` in app ID, Windows depot ID, Mac depot ID order. Without IDs you get `.vdf.template` files. Use **Build → Steam → Prepare Latest Full** or **Prepare Latest Demo** to generate the VDFs after adding IDs or moving the checkout. These commands never upload or set a branch live.

For batch builds use `-batchmode -quit -projectPath "$PWD" -executeMethod SpaceGirl.Editor.DistributionBuild.BuildAll`. For a demo substitute `BuildDemo` and add `-sg-demo-stage <stage-id>`. Supply `-sg-source-revision <revision>` to label the size reports.

### Mac, iPhone and iPad

For local playtesting from the project root, connect and unlock your paired devices with Developer Mode enabled. Xcode must already have your Apple account and signing team configured.

| Command | Effect |
| --- | --- |
| `Tools/deploy-ios.py iphone --check` | Check device availability, the current export and team settings without building or installing. |
| `Tools/deploy-ios.py iphone --fresh` | With Unity closed, build Mac and export the current game to iOS, advance the version once, then install and launch on iPhone. |
| `Tools/deploy-ios.py ipad` | Build and deploy the existing export to iPad, keeping the version. |
| `Tools/deploy-ios.py ipad --development` | Build and launch a separate iOS development player with all ten Practice levels. Keeps the current version and skips the Mac build. |
| `Tools/deploy-ios.py both` | Check both devices first, then deploy the same export to each in turn. |

Use `iphone`, `ipad` or `both` with any one option. For local Practice testing, use `--development` each time. It exports to `Builds/Development/iOS` and leaves saved unlocks and Score Attack eligibility unchanged. Use `--fresh` for a new regular export with campaign unlock rules. Deploying without a flag reuses the regular export.

The helper uses the current regular export's team unless you set `SG_APPLE_TEAM`. It runs the scheme's ReleaseForRunning configuration, lets Xcode update provisioning, and replaces and relaunches the game on each selected device. If several devices of one kind are available, disconnect the extras first.

#### Manual Xcode workflow

Install Mac and iOS Build Support for the pinned editor and the iOS platform in Xcode. Close Unity and run `Tools/build-apple.sh`. To preselect a signing team, set `SG_APPLE_TEAM` to your Apple development team ID for the command.

The universal Mac build advances `version.txt` once. The landscape iPhone/iPad export reuses that number. For example, patch 3 produces version `1.0.3` and Apple build `3` for both. If the iOS export fails, the Mac build keeps its number.

Launch `Builds/Full/v<version>/Mac/UltravioletChrome.app` directly. The script opens `iOS/Unity-iPhone.xcodeproj` from the same version folder in Xcode. Select the **Unity-iPhone** scheme, confirm your team under **Signing & Capabilities**, choose an iPhone or iPad running iOS/iPadOS 16 or later and press **⌘R**. Running again keeps the version. Rerun the script after Unity content or code changes.

## Edit Chrome Canyon

In Unity, open **Space Girl → Level Editor → Chrome Canyon**. Pick **Copper Viaduct** and move the frame slider toward **Switchback Foundry** to see the descent. **Frame playfield** brings the game rectangle back into view after panning.

- In **Scenery**, drop a Project sprite onto a landmark to swap its art, or onto empty space to place it. Select overlapping landmarks by name in the window. Drag the center dot to move and the corner square to resize. Green outlines mark solid platforms. **Stage-wide artwork** changes the shared background strips or platform sprite.
- In **Camera path**, click in the Scene view to place a knot at the scrubbed time. Dragging a knot reshapes the camera’s flight. Undo and Redo work for scenery, platforms, and the path. **Save edits** writes the artwork and route. Platform changes save when you release the handle.
- **Play From Here** flies the recorded approach with Canyon’s Normal Practice kit, then hands over to your controller. **Retry** returns to the selected frame. Stop Play Mode to resume editing. This playtest uses its own in-memory progression.

## Sound effects

The [sound list](Docs/SoundEffects.md) shows the saved assignments. Selected replacement clips and their Unity metadata are tracked in [Audio/Effects](Assets/_Game/Audio/Effects/). Keep the full source libraries outside Git. The original clips in `Resources/Arcade` identify the cues and serve as fallbacks.

If you previously installed these clips manually in `Assets/Plugins/Audio/`, move any duplicate clips and their matching `.meta` files outside the project before opening Unity. The tracked copies retain the same GUIDs.

### Custom mixes

- **Perfect Album** combines Spectacular Sounds Bundle’s `Beeps_and_Bells_26.wav` at 0 seconds and `Beeps_and_Bells_34.wav` at 0.350 seconds (frame 15,435) at unity gain. Preserve both tails and export stereo 44.1 kHz 16-bit PCM without normalization.
- **Groove multipliers** use the bass clips from `two_notes_from_a_bas_#3-1797643480477.mp3` and `Bass_riff_smoke_on_t_#3-1797643648609.mp3`. Export stereo 48 kHz 16-bit WAVs to `Assets/_Game/Audio/Effects/` with a 1 ms fade-in per play. For Double and Triple, apply a 28 ms raised-cosine fade ending 10 ms before each repeat ends. For Max, use a 42 ms raised-cosine fade ending 76 ms before the clip ends. Silence the remaining samples to preserve timing. Repeat the first clip back-to-back twice for Double and three times for Triple. Match the riff’s RMS to Double for Max. Leave the 0.65 gain to the game.

## Local Unity dependencies

Run `python3 Tools/install-ui-fonts.py` before opening Unity. It downloads pinned releases of [Oleo Script](https://fonts.google.com/specimen/Oleo+Script), [Barlow](https://fonts.google.com/specimen/Barlow), [Kanit](https://fonts.google.com/specimen/Kanit), [Noto Sans](https://github.com/notofonts/noto-fonts) and [Noto Sans CJK](https://github.com/notofonts/noto-cjk/tree/main/Sans) with their SIL Open Font licenses to the ignored `Assets/Plugins/Typography/` folder. See [Localization](Docs/Localization.md) for locale selection and overrides.

Install the CC0 Kenney Input Prompts 1.5A before opening Unity. Run `python3 Tools/install-control-glyphs.py` from this checkout to use `../synty-assets-library/Assets/kenney_input-prompts`, or pass the extracted pack directory as the first argument. The script copies PNGs and the license into the ignored `Assets/Plugins/KenneyInputPrompts/` folder. Rerunning it preserves Unity metadata.

Menu help follows the last active device. Controller artwork follows the layout Unity receives, so Steam Input can present Xbox glyphs. Pause shows the current primary bindings. On touchscreens, drag the left stick, hold Fire or Bomb, tap Prism and use the upper-right pause button. Tap the screen to return from external controls. Keep bracketed action names in `Resources/Localization` intact when translating.

Campaign checkpoints, Practice unlocks, and control bindings use Moodkie Easy Save 3 (tested with 3.5.27). On a fresh checkout, import the licensed **Easy Save** package from Unity Package Manager → My Assets. Import its bundled `Assets/Plugins/Easy Save 3/Editor/ES3Asmdefs.unitypackage`, then add `Unity.TextMeshPro`, `UnityEngine.UI`, and `Unity.VisualScripting.Core` to the references on its **EasySave3** runtime assembly definition. The vendor files live in the Git-ignored `Assets/Plugins/` directory. The game-owned adapters live under `Assets/_Game/Persistence/`.

## Start with Codex

1. Open **this repository** in Codex, not the planning folder.
2. Read [AGENTS.md](AGENTS.md), then `../space-girl-planning/CODEX-HANDOFF.md` on the development Mac. The planning folder is intentionally not in Git. For a remote task without that folder, attach the handoff and the relevant local plans rather than committing the whole folder.
3. Use [the first playable guide](Docs/FirstPlayable.md) for the campaign entry scene, controls and development build. Expand later milestones only when the requested scope and checks allow it.

Keep the pinned Unity version and use the local dependencies listed above. [Online achievements and leaderboards](Docs/OnlineServices.md) use Steamworks.NET, GameKit or Google Play Games when configured. Store publishing requires separate direction.

For system ownership, interface contracts, and the campaign roadmap, see the [application design](Docs/Architecture.md).
