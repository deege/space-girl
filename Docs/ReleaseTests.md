# Release verification record

25 December 2026 · [Release decision](ReleaseReadiness.md) · [Outstanding checks](ReleaseChecklists.md)

## Scope and baseline

Started on a clean `main` at `e5c5e3e`, counter 14, with about 30 GiB free. Only Boot was enabled. Used the pinned Mac editor and existing packages, test profiles, replay files and Apple receipts. All automated runs were muted. No platform player build, version change, hardware interaction, uploaded content or modification to existing builds. The two newest Apple versions (13 and 14) and earlier evidence were preserved.

Read the handoff, relevant campaign, scoring and distribution plans, README, [architecture](Architecture.md), [campaign guide](FirstPlayable.md), [language guide](Localization.md), [online guide](OnlineServices.md), tests and receipts. The previous Online run recorded 354 EditMode and 5 PlayMode passes. Earlier localization results had failures. The earlier controller receipt took 1,278 s and predates the ten-stage baseline. Neither that run nor the older pressure sample covers the current release.

New local evidence is in `Builds/Validation/Release-20261225/`. This directory is ignored by Git and occupies about 218 MiB including the additional input tracks, worksheets, snapshots and compiler scratch files. No video was generated. The table uses independent runs with overlapping test names. Do not add them together.

| Check | Before | Verification |
| --- | --- | --- |
| Editor | `baseline.xml` passed 369/369. | `edit-release.xml` passed 405/405, including 396 permanent tests and nine temporary route cases loaded against Unity's actual stage assets. After removing the temporary fixture, `edit-final.xml` passed **396/396**. |
| Boot | `boot-baseline.xml` passed 56/63. Five reference-pixel assertions used physical pixels at half scale. Two audio tests selected ambiguous sources. | Matched the intended channels and scaled text thresholds, retaining character and line checks. All seven passed in `boot-check.xml`. |
| Customer regressions | `boot-repro.xml` reproduced a stale ranked entrance, a flight continuing after backgrounding and English touch controls after a language change. | All three passed in `boot-check.xml`. Verified an unused entrance retains rank once, a repeated one loses it, and Resume returns to the same pilot. |
| Boss coverage | Hard Space Racer failed against Corona with a pilot aimed at the wrong height. The music transition assertion also ran before the authored damage cap permitted phase two. | Corrected test aim and per-heroine speed. All 180 isolated fights passed. Corrected the phase deadline using the authored minimum duration. |
| Packaging | `depot-before.xml` failed all six contamination checks. Both Full receipts included the same two development timelines. | Six rejection cases passed, as did mismatched-edition rejection, ten demo dependency checks and the release Boot dependency check. The tests used scratch folders and a preview scene. Newly packed bytes remain unverified. |
| Apple metadata | The 1.0.14 property lists lacked `CFBundleLocalizations`. | Ran the packaging helper twice on disposable copies. Exactly 30 unique tags were present. All 27 other iOS and 18 other Mac keys were unchanged. See `compile_results.log`. |
| Services | No configured platform account. | Local ledger and simulated platform tests cover 40 unlocks, completed and failed challenges, lower and higher scores, 36 offline bests across a restart, repeat receipts, wrong account, cooldown, timeout and late callback. No signed-in success is claimed. |
| Code paths | Installed editor libraries and previous online compiler harness. | Windows, Mac and iOS conditional compilation passed. Apple clang accepted the native Game Center bridge for arm64 iOS 16. The replay utility’s three Python tests passed. The project checker found 1,454/1,454 methods and constructors documented. This does not prove native linking or runtime behavior. |

The initial 33-case follow-up passed 32. Its remaining failure was the early boss phase assertion. The first language retest also expected uppercase French. The catalog preserves translated capitalization. **All 21 focused PlayMode checks passed** in `boot-release.xml` after the fixes, including the music transition. Intermediate results and failed attempts remain available.

## Campaign runs

1. The checked-in `Tools/Playtests/Campaign.json` ran against ten stages, three difficulties and three heroines. Compared every output field across `matrix-before.xml`, `edit-campaign.xml` and `edit-boards.xml`. All 90 rows matched. Normal Glam Rock cleared all ten. Easy Glam Rock cleared Canyon after a reset. The other 79 ended in defeat. The next stage used its Practice kit after a loss. No attempt exceeded 20,000 ticks. These rows test termination and score accounting.
2. An offline input search followed the recorded route and tried directional changes before hits. Only ordinary movement, Fire, Bomb and Prism commands were saved. No extra lives, forced damage, health edits or skipped stages were used for the final replays. This is a reachability test with advance knowledge of the hazards.
3. A separate Mono runner replayed those files without search. Each combination began with a fresh kit, inherited each exit, and reached exactly one mid-boss and boss on all ten stages. Both modes completed **90/90 stages** (1,414,821 simulation ticks each). The initial Easy Space Racer input died in Prism at tick 7,575 with the alternate float mode. The final set uses a different Prism approach in `Dual/SpaceRacer-Easy.json`.
4. Replayed all nine adjusted tracks in Unity EditMode. **90/90 stages cleared** with one mid-boss and one boss per stage. The table reports Unity results from `unity-replay-results.tsv`. The stage, clear, elapsed ticks, hits, points, running total and encounter counts matched the alternate Mono mode in every row. These are simulated scores for the adjusted tracks.

| Heroine | Easy, ticks / points | Normal, ticks / points | Hard, ticks / points |
| --- | ---: | ---: | ---: |
| Glam Rock | 155,875 / 2,734,800 | 157,112 / 2,824,600 | 158,536 / 2,942,250 |
| Disco Queen | 155,686 / 3,369,600 | 157,103 / 3,438,450 | 158,497 / 3,463,250 |
| Space Racer | 156,033 / 2,472,350 | 157,125 / 2,609,250 | 158,854 / 2,679,400 |

Ten of 90 rows differed in score, hits or cumulative totals between the two float modes. The authored controller route differed first at Pinball. Late damage changed the rest of a run. See `Probe/verify-default.txt` and `Probe/verify--float32.txt`. Avoid conclusions about heroine balance from these optimized routes. The ten-stage route with the highest elapsed time took 44 min 7.6 s. The fastest took 43 min 14.8 s.

### Controller and Boot

The continuous gamepad replay stopped after 1,262.6 seconds in `pad-route.xml`. It reached Electric City with 879,150 points in `pad-through-4.json`. The assertion recognized only the companion message. With three companions a rescued kitten earned a 500-point bonus at tick 569. Spectrum Break awarded 800 at tick 1,466. See `Dual/events.txt`. The test now recognizes both rescue outcomes. The previous 28-minute ceiling was also too short for a 43-minute route and is now 55 minutes. A new complete natural-speed replay is still required.

**7/7 PlayMode follow-ups passed** in `boot-carry.xml`. The ten-stage Boot check used recorded commands in fast simulation steps with keyboard and controller navigation. It went through the first 1,600 Electric City ticks using simulated pad inputs and verified both rescue and release messages. It reloaded Boot before Inside the Prism, continued the campaign, checked unlocks, the ranked score sum, the ending and controller exit. The failure presentation, controller loss, touch and localized layout checks passed. Midnight Garden Score Attack ran at one pad sample per tick for 252.73 seconds. It recorded its own result and left the entire campaign save byte-for-byte intact.

### Rendering checks

In `boot-visual.xml`, five of seven additional checks passed. These covered the Balloon Race, the Drive-In ghosts’ solid collision window, Garden patrols and parallax, and Saturn’s divider and lighting. The Canyon check expected a generic Laser sprite, while Space Racer uses a beam sliced from the Attacks sheet. The Factory capture overlapped a dodge at tick 11,701. The pilot died at 11,876. Resampling inputs during capture did not correct the failure in `boot-visual-fix.xml`. The Canyon beam cell check passed there, exposing another assertion that sampled a single frame of a looping animation. The last run used a steady input window at tick 11,690 and checked each kitten for a pose change over multiple frames. Sun Factory passed through Lady Sol in `boot-visual-final.xml`. Canyon remained red. None of the three sampled renderers changed poses before the check. A trial sprite assignment also failed in `boot-kittens.xml` and was removed. The existing effects path already assigns poses. Check the current renderer instances and tick timing before changing runtime code. The rail assertions after this check were never reached. No stage, collision or weapon tuning changed.

Across the overlapping receipts, the most recent result for **79 distinct PlayMode tests passed**. Two remain open, the full continuous controller run and Canyon. Run `coverage.py` to reconcile these results. This is incremental coverage across revisions. No complete final PlayMode suite or separate QA command-line bypass run was performed.

## Presentation, performance and scope limits

- The 30 catalogs each have 384 keys. The audit covered placeholders, markup, controls and uppercased font coverage. The only missing character found was U+2191 in Russian. After the edit all 30 mapped fonts covered the catalogs. Of 242 non-English rows identical to English across 28 keys, most were formats, short shared terms, names or loanwords. Review `identical.tsv` with native speakers. Character coverage does not prove shaping or translation quality.
- Checked all eight award pages per language and the generated Main Menu and Pause captions with 1280 × 720, 1280 × 800, 2556 × 1179 and 2732 × 2048 layout inputs. These are logical layouts on the editor canvas. The HUD test covered 900 stage title, difficulty and language combinations. The results action row passed in all 30 locales. Reviewed previous captures and targeted renders. In `boot-release-frames/` compare `PhoneWide.png` (simulated safe rectangle at 177, 63 measuring 2202 × 1116), `Tablet.png`, the two-line Russian title in `../boot-carry-frames/Hud-ru.png` and single-line メインメニュー in `Results-ja.png`. Full visual review on each device remains open.
- PlayMode exercised keyboard, pointer, synthetic touch, held controls, controller removal, disabling and reconnection, remap conflicts and reset, audio levels, HUD sizing, reduced flashes, shake and vibration preferences. Boot reloads used temporary profiles and actual save files. Reopening a scene is weaker evidence than killing and relaunching a signed app. No global reduced-motion mode was found.
- One headless Boot scene load logged 261 ms. Batch editor process RSS samples were about 2.34 GiB with graphics and 1.63 GiB headless. Cold player launch time and peak memory remain unknown. The Unity replay’s highest per-stage p99 was 119 µs and worst step 3.52 ms. In the separate headless Mono run those figures were 156 µs and 29.29 ms. Mono thread allocations including event inspection ranged from 2.55 to 4.60 MB per stage. Timing excludes rendering, input devices, save I/O, audio and presentation. No device frame-rate claim follows from it.
- Real save commits use a temporary file and replacement. Existing tests cover incomplete writes and incompatible data. Synchronous profile writes, stage loads and menu refreshes need player profiling. Boot caps accumulated frame time at 200 ms. Physical suspension, power loss during a save, account prompts and memory pressure remain open.
- Historical logs show iPhone 1.0.14 and iPad 1.0.12 installation and launch only. No new standalone, Deck, Windows, iPhone, iPad, Steamworks or Game Center run took place.

## Reproduce locally

With the main editor closed and the README dependencies present, run from the project root. These commands create unique local receipts and use the Boot scene. No build command is involved.

```sh
editor=/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity
out=$(mktemp -d /private/tmp/uc-release.XXXXXX)
python3 -B Tools/Playtests/test_garden.py
"$editor" -batchmode -nographics -noaudio -muteaudio -projectPath "$PWD" \
  -runTests -testPlatform EditMode -testResults "$out/edit.xml" -logFile "$out/edit.log"
cases='BossMusicFollowsTheEncounter;CampaignEndingControllerExit;LocalizedStageNamesFitHud;ResultActionsFitEveryLocale;MenuAndPauseCaptionsFitEveryLocale;TouchButtonsDriveFlight;SunsetVinylFitsPracticeAndNotices;BackgroundingRequiresManualResume;AlreadyConsumedContinueCannotRank;DemoVictoryRetryAndExitStayInDemo;RankedCheckpointIsConsumedOnce;ControllerLossPausesUntilManualResume;ControlGlyphsFollowDeviceAndRebinds;SettingsPersistBothDevicesAcrossBoot;AudioSlidersPersistControllerMix;AlbumResultsFitTranslatedLabels;PracticeAlbumsFitUnlocksAndTranslations;RecordCarouselFitsTranslatedHeading;OpeningSkipCutsOffPowerDown;AlbumResultsUseLocaleFonts;PracticeAlbumsFollowFocus'
"$editor" -batchmode -muteaudio -projectPath "$PWD" -screen-width 1280 -screen-height 800 \
  -runTests -testPlatform PlayMode -testFilter "$cases" \
  -testResults "$out/boot.xml" -logFile "$out/boot.log"
```

- For the seven follow-ups use `CampaignEndingControllerExit;CampaignFailurePreview;ControllerLossPausesUntilManualResume;LocalizedStageNamesFitHud;ResultActionsFitEveryLocale;ScoreAttackCompletesWithoutConsumingContinue;TouchButtonsDriveFlight` as the filter.
- For the seven additional rendering checks use `BalloonRaceFromStartingLineToBaron;ChromeCutterTelegraphsBeforeFiring;DriveInGhostsShowTheirCollisionWindow;GardenMusicPatrolsUseTheirOwnArt;LayeredSceneryTracksFlight;SaturnFromStardustToAscendant;SunFactoryFromDayShiftToLadySol` as the filter.
- For the ordinary natural-speed campaign select only `GamepadFliesCampaignAcrossSavedPrismEntrance` in the second command. Budget 55 minutes. For focused coverage add `PracticeControllerPreservesCampaign`, `AchievementPagesFitEveryLocale`, `ScoreAttackUsesReachedStages`, `BossRushPreservesCampaign` or `CampaignFailureRetryAfterVignette`. Use `SPACE_GIRL_PLAYTEST_CAPTURES="$out/frames"` only for short visual checks.
- The local evidence folder also contains `summary.py`, `coverage.py`, `audit_receipts.py`, `catalog_check.py`, `Glyphs.swift`, `LabelWidths.swift` and the platform compilation harness. Run the Python tools from the project root with `python3 -B` and the Swift checks with `swift`. The catalog check regenerates the two local worksheets. Preserve evidence before repeating. From a fresh checkout the tracked catalog command is `python3 Tools/Online/catalog.py`.
- To replay the nine additional routes on this Mac, use the local evidence folder as `d`. The untracked fixture `ReleaseRouteProbe.cs` names the nine relative files. With the editor closed, put only that fixture temporarily under `Assets/_Game/Tests/Editor`, run the muted EditMode command filtered to `ReleaseRouteProbe`, and remove only the temporary fixture and its generated meta afterward. The checked-in tests use the repository route and need no additional files.
- The engine-independent comparison used the project assembly compiled for the desktop code path and the bundled Mono runtime. Run `python3 -B "$d/Probe/compare_final.py"` with and without `MONO_ENV_OPTIONS=--optimize=-float32` and redirect stdout to fresh files. The probe reads local authored route and enemy dimensions outside Unity. Keep editor and standalone results separate.
