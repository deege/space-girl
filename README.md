# Space Girl

Working name for a horizontal arcade shooter. This checkout is the Unity Universal 2D project. Open it with the editor version in `ProjectSettings/ProjectVersion.txt`.

## Supported languages

Space Girl targets [30 interface languages](Docs/Localization.md). English is the source and fallback. The other 29 translations are pending.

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
| `Tools/deploy-ios.py both` | Check both devices first, then deploy the same export to each in turn. |

Use `iphone`, `ipad` or `both` with either option. Use `--fresh` after Unity changes. The helper uses the current export's team unless you set `SG_APPLE_TEAM`. It runs the scheme's ReleaseForRunning configuration, lets Xcode update provisioning, and replaces and relaunches the game on each selected device. If several devices of one kind are available, disconnect the extras first.

#### Manual Xcode workflow

Install Mac and iOS Build Support for the pinned editor and the iOS platform in Xcode. Close Unity and run `Tools/build-apple.sh`. To preselect a signing team, set `SG_APPLE_TEAM` to your Apple development team ID for the command.

The universal Mac build advances `version.txt` once. The landscape iPhone/iPad export reuses that number. For example, patch 3 produces version `1.0.3` and Apple build `3` for both. If the iOS export fails, the Mac build keeps its number.

Launch `Builds/Full/v<version>/Mac/UltravioletChrome.app` directly. The script opens `iOS/Unity-iPhone.xcodeproj` from the same version folder in Xcode. Select the **Unity-iPhone** scheme, confirm your team under **Signing & Capabilities**, choose an iPhone or iPad running iOS/iPadOS 16 or later and press **⌘R**. Running again keeps the version. Rerun the script after Unity content or code changes.

## Edit Chrome Canyon

In Unity, open **Space Girl → Level Editor → Chrome Canyon**. Pick **Copper Viaduct** and move the frame slider toward **Switchback Foundry** to see the descent. **Frame playfield** brings the game rectangle back into view after panning.

- In **Scenery**, drop a Project sprite onto a landmark to swap its art, or onto empty space to place it. Select overlapping landmarks by name in the window. Drag the center dot to move and the corner square to resize. Green outlines mark solid platforms. **Stage-wide artwork** changes the shared background strips or platform sprite.
- In **Camera path**, click in the Scene view to place a knot at the scrubbed time. Dragging a knot reshapes the camera’s flight. Undo and Redo work for scenery, platforms, and the path. **Save edits** writes the artwork and route. Platform changes save when you release the handle.
- **Play From Here** flies the recorded approach with Canyon’s Normal Practice kit, then hands over to your controller. **Retry** returns to the selected frame. Stop Play Mode to resume editing. This playtest uses its own in-memory progression.

## Local Unity dependencies

For Glam Rock’s shot, copy `1000videogamesoundeffects/SFX_Laser-Shoot/Laser_shoot 159.wav` from Spectacular Sounds Bundle to `Assets/Plugins/Audio/Spectacular Sounds Bundle/Laser_shoot 159.wav` before opening Unity. Copy `Assets/_Game/Audio/Resources/Arcade/Lightning.wav.meta` beside it as `Laser_shoot 159.wav.meta` and set its `guid` to `2a0dfd1bc5974cab90a1ef9eec97a378`. The licensed audio and metadata stay local. Without them the game uses Lightning.

For Glam Rock’s bomb throw and Disco Queen’s disc throw, copy `Epic Asian SFX Pack/Weapons/ThrowBomb03.mp3` from the same bundle to `Assets/Plugins/Audio/Spectacular Sounds Bundle/ThrowBomb03.mp3`. Copy the same Lightning metadata template as `ThrowBomb03.mp3.meta` with `guid` set to `f22c6cbd8faf4b799f8ae3f5bebc9697`. If the clip is missing, Glam Rock uses Fireball and Disco Queen uses Disc.

For the shared bomb impact, copy `Epic Asian SFX Pack/Weapons/BombExplosion01.mp3` from the same bundle to `Assets/Plugins/Audio/Spectacular Sounds Bundle/BombExplosion01.mp3`. Copy the Lightning metadata template as `BombExplosion01.mp3.meta` with `guid` set to `bf8b1a602db74f9889f922c3d388ae6c`. The impact falls back to Land if the clip is missing.

For Glam Rock’s Sunburst, copy `Magic_Spells_Sound_Pack/WAV/General Magic/Cast_02.wav` from the same bundle to `Assets/Plugins/Audio/Spectacular Sounds Bundle/Cast_02.wav`. Copy the Lightning metadata template as `Cast_02.wav.meta` with `guid` set to `2d80de29b1314b80a91f306883f05ab5`. The original Sunburst plays if the clip is missing.

For Glam Rock’s Groundwave, copy `Magic_Spells_Sound_Pack/WAV/Elemental Types/Arcane/Arcane_Spell_02.wav` from the same bundle to `Assets/Plugins/Audio/Spectacular Sounds Bundle/Arcane_Spell_02.wav`. Copy the Lightning metadata template as `Arcane_Spell_02.wav.meta` with `guid` set to `6b0adb8be10342aba88aab36d654f280`. The original Groundwave plays if the clip is missing.

For Glam Rock’s Star Lance, copy `Sci_Fi_Guns_Sounds/Plasma_Rifle_08.wav` from the same bundle to `Assets/Plugins/Audio/Spectacular Sounds Bundle/Plasma_Rifle_08.wav`. Copy the Lightning metadata template as `Plasma_Rifle_08.wav.meta` with `guid` set to `685c425692c54bbb8241640895e5ceb7`. The original Star Lance plays if the clip is missing.

For Glam Rock’s Spectrum Break, copy `200spacesoundeffects/Space-Robotic-Futuristic/spike_5.mp3` from the same bundle to `Assets/Plugins/Audio/Spectacular Sounds Bundle/spike_5.mp3`. Copy the Lightning metadata template as `spike_5.mp3.meta` with `guid` set to `25a5d9ff5e054b5e88029e0f5931e445`. The original Spectrum Break plays if the clip is missing.

For Disco Queen’s shot, copy `Sword Sounds Pro/Heavy sword wooshes/Heavy sword woosh 16.wav` from Ultimate SFX 3 to `Assets/Plugins/Audio/Ultimate SFX 3/Heavy sword woosh 16.wav`. Copy the Lightning metadata template as `Heavy sword woosh 16.wav.meta` with `guid` set to `0766761f8b5c4d0e90eccef6ebdd3385`. The shot falls back to Fan if the clip is missing.

For Disco Queen’s Mirrors, copy `Magic_Spells_Sound_Pack/WAV/General Magic/Cast_01.wav` from Spectacular Sounds Bundle to `Assets/Plugins/Audio/Spectacular Sounds Bundle/Cast_01.wav`. Copy the Lightning metadata template as `Cast_01.wav.meta` with `guid` set to `e904db2e54f64eadbbf3dd092a6e14cf`. The original Mirrors sound plays if the clip is missing.

For Disco Queen’s Bass Drop, copy `344 Audio - Bass Drops & Downers Vol. 2/DSGNBass_Bass Drop & Downer Fast 12_344 Audio_Bass Drops & Downers Vol 2.wav` from the Sonniss GDC 2026 bundle to `Assets/Plugins/Audio/Sonniss GDC 2026/344 Audio/Bass Drop Fast 12.wav`. Copy the Lightning metadata template as `Bass Drop Fast 12.wav.meta` with `guid` set to `ec72942ee75743ee897208f5da27dee8`. The original Bass Drop plays if the clip is missing.

For Disco Queen’s Chain Flash, copy `EchoEffect/Arcane_Magic_Spell_05.wav` from Retro RPG Sounds Bundle to `Assets/Plugins/Audio/Retro RPG Sounds Bundle/EchoEffect/Arcane_Magic_Spell_05.wav`. Copy the Lightning metadata template as `Arcane_Magic_Spell_05.wav.meta` with `guid` set to `930b188c5b1a415eaf9a96cbfa932bc4`. The original Chain Flash plays if the clip is missing.

For Disco Queen’s Star Party, copy `EchoEffect/General_Attack_02.wav` from Retro RPG Sounds Bundle to `Assets/Plugins/Audio/Retro RPG Sounds Bundle/EchoEffect/General_Attack_02.wav`. Copy the Lightning metadata template as `General_Attack_02.wav.meta` with `guid` set to `2ece09c6652f45448452336046e20060`. The original Star Party plays if the clip is missing.

For Space Racer’s shot, copy `NoEffect/Laser_Gun_Shot_DRY_05.wav` from Retro RPG Sounds Bundle to `Assets/Plugins/Audio/Retro RPG Sounds Bundle/NoEffect/Laser_Gun_Shot_DRY_05.wav`. Copy the Lightning metadata template as `Laser_Gun_Shot_DRY_05.wav.meta` with `guid` set to `4fd794f8d459430fa3d7aab5e00cd384`. The shot falls back to BurstShot if the clip is missing.

For Space Racer’s Vertical Drop, copy `MMFeedbacks/Demos/SequencingDemo/Sounds/Kit/MMSequencingBass3.wav` from Feel to `Assets/Plugins/Audio/Feel/MMSequencingBass3.wav`. Copy the Lightning metadata template as `MMSequencingBass3.wav.meta` with `guid` set to `c12223b0312f46ecb4e3652b4c2f67f7`. The original VerticalDrop plays if the clip is missing.

For Space Racer’s Laser Line, copy `200spacesoundeffects/Space-Robotic-Futuristic/laser2.mp3` from Spectacular Sounds Bundle to `Assets/Plugins/Audio/Spectacular Sounds Bundle/laser2.mp3`. Copy the Lightning metadata template as `laser2.mp3.meta` with `guid` set to `0e1a2d742186453f94a9607fec35932c`. The original Laser Line plays if the clip is missing.

For Space Racer’s Time Warp, copy `SPACE_WARPS/SPACE_WARP_Type_03_Warp_B_mono.wav` from `usfx-1-6` to `Assets/Plugins/Audio/usfx-1-6/SPACE_WARPS/SPACE_WARP_Type_03_Warp_B_mono.wav`. Copy the Lightning metadata template as `SPACE_WARP_Type_03_Warp_B_mono.wav.meta` with `guid` set to `b2b2c6b95da94e1fb72383500eda823d`. The original Time Warp plays if the clip is missing.

For the green Power upgrade, copy `NoEffect/Power_Up_Buff_DRY_04.wav` from Retro RPG Sounds Bundle to `Assets/Plugins/Audio/Retro RPG Sounds Bundle/NoEffect/Power_Up_Buff_DRY_04.wav`. Copy the Lightning metadata template as `Power_Up_Buff_DRY_04.wav.meta` with `guid` set to `f2fe4dae8be7411aa29152003baf9380`. The original Power sound plays if the clip is missing.

For Prism color changes, copy `Shapeforms Arcane Activations/Arcane UI/UI Item Select 03.wav` from Spectacular Sounds Bundle to `Assets/Plugins/Audio/Spectacular Sounds Bundle/UI Item Select 03.wav`. Copy the Lightning metadata template as `UI Item Select 03.wav.meta` with `guid` set to `670ce08042a7451aa4276df7ddeb1291`. The original PrismCycle sound plays if the clip is missing.

For a new Prism charge, copy `NoEffect/Power_Up_Buff_DRY_07.wav` from Retro RPG Sounds Bundle to `Assets/Plugins/Audio/Retro RPG Sounds Bundle/NoEffect/Power_Up_Buff_DRY_07.wav`. Copy the Lightning metadata template as `Power_Up_Buff_DRY_07.wav.meta` with `guid` set to `ae9873fc499c485097c67d5388b7535b`. The original Pickup sound plays if the clip is missing.

For a stacked Prism charge, copy `EchoEffect/Power_Up_Buff_07.wav` from Retro RPG Sounds Bundle to `Assets/Plugins/Audio/Retro RPG Sounds Bundle/EchoEffect/Power_Up_Buff_07.wav`. Copy the Lightning metadata template as `Power_Up_Buff_07.wav.meta` with `guid` set to `7e9777cd330b45c7b65a1245049ebba9`. The original LevelUp sound plays if the clip is missing.

For kitten rescues, copy `Animal Sounds Pro/Cat meows/Cat meow 4.wav` from Ultimate SFX 1 to `Assets/Plugins/Audio/Ultimate SFX 1/Cat meow 4.wav`. Copy the Lightning metadata template as `Cat meow 4.wav.meta` with `guid` set to `e0d2ffb7164a42edb9fe7cada47ce203`. The original Rescue sound plays if the clip is missing.

For vinyl pickups and Perfect Album, use `Beeps_and_Bells_26.wav` and `Beeps_and_Bells_34.wav` from `Infographic_SFX__44_16/01_Info_Elements/02_Alerts_Beeps_and_Bells/` in Spectacular Sounds Bundle. Place both playback files below in `Assets/Plugins/Audio/Spectacular Sounds Bundle/` and copy the Lightning metadata template beside each as `<filename>.meta` with the indicated `guid`.

- For Record, copy `Beeps_and_Bells_34.wav` unchanged. Use `cc705c53c7554d40b160bbffec782c00`.
- For Album, mix Bells 26 at 0 seconds and Bells 34 at 0.350 seconds (frame 15,435) at unity gain, preserving both tails. Export `Album_Bells_26_34_350ms.wav` as stereo 44.1 kHz 16-bit PCM without normalization. Use `dfed32e14e26492186d4e3729766ceca`. The game applies the 0.65 gain at playback.

For enemy and mid-boss explosions, copy `1000videogamesoundeffects/SFX_Explosion-Fire/Explosion 11 (3).wav` from Spectacular Sounds Bundle to `Assets/Plugins/Audio/Spectacular Sounds Bundle/Explosion 11 (3).wav`. Copy the Lightning metadata template as `Explosion 11 (3).wav.meta` with `guid` set to `44d685c049214e8cab60d0e02209a080`. The original Burst plays if the clip is missing.

For stage boss explosions, copy `Puzzle SFX Pack/Misc/Explosion 2.mp3` from Spectacular Sounds Bundle to `Assets/Plugins/Audio/Spectacular Sounds Bundle/Explosion 2.mp3`. Copy the Lightning metadata template as `Explosion 2.mp3.meta` with `guid` set to `cde091527f4f485d8ebefba322aee24e`. The original Finale plays if the clip is missing.

For terrain impacts, copy `retrogame_weaponsandfighting/Fusehive - 80s Retro Combat Weapons & Fighting Analog Arcade Game Sound Effects MINI PACK [HD WAV]/Classic Old School 8 Bit Retro Game - Body Hit or Hurt, Object Fall or Drop 03    [004899].wav` from Spectacular Sounds Bundle to `Assets/Plugins/Audio/Spectacular Sounds Bundle/Fusehive Body Hit 03 004899.wav`. Copy the Lightning metadata template as `Fusehive Body Hit 03 004899.wav.meta` with `guid` set to `7b949247be9d4fbeac3a1e8d49245312`. The original Terrain plays if the clip is missing.

For pilot hits, copy `Mediveal Fight Sounds - HD Remake/Staff Hitting (Flesh) 4.wav` from Ultimate SFX 2 to `Assets/Plugins/Audio/Ultimate SFX 2/Staff Hitting (Flesh) 4.wav`. Copy the Lightning metadata template as `Staff Hitting (Flesh) 4.wav.meta` with `guid` set to `1c91405e2cb04347bc02a55aea4c97c0`. The original Hurt plays if the clip is missing.

For pilot defeat, copy `MAGIC_SPELLS/MAGIC_SPELL_Energy_Beam_13_mono.wav` from `usfx-1-6` to `Assets/Plugins/Audio/usfx-1-6/MAGIC_SPELLS/MAGIC_SPELL_Energy_Beam_13_mono.wav`. Copy the Lightning metadata template as `MAGIC_SPELL_Energy_Beam_13_mono.wav.meta` with `guid` set to `b4c3e9c7e9c64ddcac451e89b4a0c9fe`. The original Defeat plays if the clip is missing.

For boss attack warnings, copy `Shapeforms Arcane Activations/Arcane UI/UI Arcane Alert 01.wav` from Spectacular Sounds Bundle to `Assets/Plugins/Audio/Spectacular Sounds Bundle/UI Arcane Alert 01.wav`. Copy the Lightning metadata template as `UI Arcane Alert 01.wav.meta` with `guid` set to `b67b773db9004102a1f944f7c1c8e505`. The original Warning plays if the clip is missing.

For Groove multipliers, use the bass clips from `two_notes_from_a_bas_#3-1797643480477.mp3` and `Bass_riff_smoke_on_t_#3-1797643648609.mp3`. Export stereo 48 kHz 16-bit WAVs to `Assets/Plugins/Audio/ElevenLabs/` with a 1 ms fade-in per play. For Double and Triple, apply a 28 ms raised-cosine fade ending 10 ms before each repeat ends. For Max, use a 42 ms raised-cosine fade ending 76 ms before the clip ends. Silence the remaining samples to preserve timing. Repeat the first clip back-to-back twice for Double and three times for Triple. Match the riff’s RMS to Double for Max. Leave the 0.65 gain to the game. Copy the Lightning metadata template beside each as `<filename>.meta` with the indicated `guid`.

- Groove ×2 (Double) — `Double-Bass-2x.wav` with `b37b7ffc536647e98e363346139f4eae`.
- Groove ×3 (Triple) — `Triple-Bass-3x.wav` with `24bf2a46ed834d9f8608b3ebab2eb24a`.
- Groove ×5 (MaxGroove) — `Max-Bass-Riff-Matched.wav` with `d27178994dfd47eea16ff23228a80075`.

For Groove Break, copy `MUSCSmpl-subtle_vinyl_record_-Elevenlabs.mp3` to `Assets/Plugins/Audio/ElevenLabs/Subtle Vinyl Record.mp3`. Copy the Lightning metadata template as `Subtle Vinyl Record.mp3.meta` with `guid` set to `e840e4930e5742f898097aff578e3490`. The original GrooveBreak plays if the clip is missing.

Run `python3 Tools/install-ui-fonts.py` before opening Unity. It downloads pinned releases of [Oleo Script](https://fonts.google.com/specimen/Oleo+Script), [Barlow](https://fonts.google.com/specimen/Barlow), [Kanit](https://fonts.google.com/specimen/Kanit), [Noto Sans](https://github.com/notofonts/noto-fonts) and [Noto Sans CJK](https://github.com/notofonts/noto-cjk/tree/main/Sans) with their SIL Open Font licenses to the ignored `Assets/Plugins/Typography/` folder. See [Localization](Docs/Localization.md) for locale selection and overrides.

Install the CC0 Kenney Input Prompts 1.5A before opening Unity. Run `python3 Tools/install-control-glyphs.py` from this checkout to use `../synty-assets-library/Assets/kenney_input-prompts`, or pass the extracted pack directory as the first argument. The script copies PNGs and the license into the ignored `Assets/Plugins/KenneyInputPrompts/` folder. Rerunning it preserves Unity metadata.

Menu help follows the last active device. Controller artwork follows the layout Unity receives, so Steam Input can present Xbox glyphs. Pause shows the current primary bindings. On touchscreens, drag the left stick, hold Fire or Bomb, tap Prism and use the upper-right pause button. Tap the screen to return from external controls. Keep bracketed action names in `Resources/Localization` intact when translating.

Campaign checkpoints, Practice unlocks, and control bindings use Moodkie Easy Save 3 (tested with 3.5.27). On a fresh checkout, import the licensed **Easy Save** package from Unity Package Manager → My Assets. Import its bundled `Assets/Plugins/Easy Save 3/Editor/ES3Asmdefs.unitypackage`, then add `Unity.TextMeshPro`, `UnityEngine.UI`, and `Unity.VisualScripting.Core` to the references on its **EasySave3** runtime assembly definition. The vendor files live in the Git-ignored `Assets/Plugins/` directory. The game-owned adapters live under `Assets/_Game/Persistence/`.

## Start with Codex

1. Open **this repository** in Codex, not the planning folder.
2. Read [AGENTS.md](AGENTS.md), then `../space-girl-planning/CODEX-HANDOFF.md` on the development Mac. The planning folder is intentionally not in Git. For a remote task without that folder, attach the handoff and the relevant local plans rather than committing the whole folder.
3. Use [the first playable guide](Docs/FirstPlayable.md) for the campaign entry scene, controls and development build. Expand later milestones only when the requested scope and checks allow it.

Keep the pinned Unity version and use the local dependencies listed above. Publishing and Steamworks runtime integration require separate direction.

For system ownership, interface contracts, and the campaign roadmap, see the [application design](Docs/Architecture.md).
