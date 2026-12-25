# Ultraviolet Chrome release checklists

Owner review for Steam Full, Steam Demo and the universal iPhone/iPad Full app. Checked against public guidance on 25 December 2026. No dashboard access or submission is implied. See the [findings](ReleaseReadiness.md) and [test records](ReleaseTests.md).

[Platform dashboards](#platform-dashboards) · [Remaining engineering](#remaining-engineering) · [Physical device QA](#physical-device-qa)

## Platform dashboards

### Shared records worksheet

- [ ] Use `Builds/Validation/Release-20261225/PlatformIDs.csv` and `StoreTranslations.csv` from this pass, or regenerate with `python3 Tools/Online/catalog.py` in a fresh checkout. The default output in `Builds/Validation/Online` gets overwritten. These mappings come from the existing generator. Reservation status is unknown. Compare with any existing console data before creating permanent identifiers. Reconcile any mismatch in both the generator and the adapter first.
- [ ] For each Full service, set up **40** standard, one-time awards and **36** all-time, integer, descending, best-score boards. Use one Easy, Normal and Hard board for each of Campaign 1CC, Boss Rush and Score Attack on each of ten stages. Each board is shared across heroines. Use the worksheet's exact case and punctuation. Never put secrets in Resources. Review all 30 translations for platform length limits, supported locales, original titles, names and requirements. The longest title is 66 characters in Ukrainian and the longest award description is 84 in Romanian. Supply the separate leaderboard descriptions and both locked and earned achievement descriptions where required.
- [ ] Keep achievements and boards off the Demo. For the Full store listing, advertise each service only after signed-in round trips have passed. See [service configuration and recovery](OnlineServices.md).

### Steamworks

- [ ] Verify partner onboarding, tax/bank details, fee status and the earliest release date shown for this app. For initial titles check the 21-day fee interval under the [Steam Direct timing rules](https://partner.steamgames.com/steamdirect). Allow at least two weeks of public Coming Soon visibility, both review queues and time for fixes. [Release process](https://partner.steamgames.com/doc/store/releasing)
- [ ] Confirm a Full App ID and a separate [linked Demo App ID](https://partner.steamgames.com/doc/store/application/demos). Pick the public demo stage. Record each app's own Windows and Mac depots and grant the correct packages to customers and test accounts. Set each ignored `Builds/Steam/{Full,Demo}.txt` to the app, Windows depot and Mac depot numbers, in that order. Set only the Full App ID in `steamAppId` in [OnlineServices.json](../Assets/_Game/UI/Resources/OnlineServices.json).
- [ ] Set OS-specific launch options matching actual depot contents. Use `UltravioletChrome.exe` or `UltravioletChromeDemo.exe` on Windows x64 and the matching `.app` on Mac. Verify the executable inside the signed bundle. Confirm controller configuration, supported OSes, system requirements, languages, pricing, screenshots, capsules, support details and [Content Survey](https://partner.steamgames.com/doc/gettingstarted/contentsurvey) including any applicable AI disclosures. Review the [store and build checklists](https://partner.steamgames.com/doc/store/review_process) separately for each edition.
- [ ] For Mac, verify Developer ID signing, hardened runtime, Steam overlay entitlements and notarization of the final bundle before checking the 64-bit and notarization flags. Keep the Steam build outside App Sandbox. [Valve platform guidance](https://partner.steamgames.com/doc/store/application/platforms)
- [ ] Map the worksheet's **Steam API name** column exactly. Supply unique display names, descriptions, locked and unlocked icons, and client-settable [achievements](https://partner.steamgames.com/doc/features/achievements). Pre-create each [leaderboard](https://partner.steamgames.com/doc/features/leaderboards) with numeric display, client writes enabled and global reads. Trusted-only writes are incompatible with this client. Make definitions available to entitled testers. Verify the overlay and global top five. Expect at most ten uploads per ten minutes, one at a time. [ISteamUserStats](https://partner.steamgames.com/doc/api/ISteamUserStats)

### Apple Developer and App Store Connect

- [ ] Confirm ownership of `com.deege.ultravioletchrome`, app record, team, signing profiles and iPhone/iPad availability. Enable Game Center on the identifier and app version, update profiles, then set `gameCenterBundle` to that exact registered ID. Verify the signed archive's Game Center entitlement and GameKit linkage. No Apple demo SKU is planned here. Use TestFlight for prerelease testing under [App Review guideline 2.2](https://developer.apple.com/app-store/review/guidelines/).
- [ ] Check the worksheet's **Game Center ID** column against existing definitions and accepted characters before saving. Apple describes alphanumeric identifiers up to 100 single-byte characters. The longest generated ID is 57 ASCII characters. Verify dots and underscores first. IDs are permanent. Use [classic leaderboards](https://developer.apple.com/help/app-store-connect/reference/game-center/leaderboards) with Best Score, high-to-low ordering, integer format, localized names and score units. Avoid a restrictive score range. Supply [achievement](https://developer.apple.com/help/app-store-connect/reference/game-center/achievements) localizations, before/after descriptions and required 1024 × 1024 RGB artwork. Confirm the [online services plan’s](OnlineServices.md) proposed 25 points per award for a total of 1,000. Disable repeatability.
- [ ] Use dedicated [prerelease test accounts](https://developer.apple.com/help/app-store-connect/configure-game-center/overview-of-testing-game-center) and plan for the shared service environment. Include the first Game Center components [with the app version](https://developer.apple.com/help/app-store-connect/manage-submissions-to-app-review/submit-game-center-components) when authorized.
- [ ] Supply the approved privacy policy URL in both the app and metadata. Compare the Xcode privacy report, all third-party SDKs, networking and storage with [app privacy answers](https://developer.apple.com/app-store/app-privacy-details/) and [required-reason APIs](https://developer.apple.com/documentation/BundleResources/describing-use-of-required-reason-api). Complete [export compliance](https://developer.apple.com/help/app-store-connect/manage-app-information/overview-of-export-compliance), current age rating, rights, pricing, territory, accessibility claims, support URL, review contact and instructions for reaching late-game features.
- [ ] Verify the final icon, localized metadata and actual landscape [iPhone and iPad screenshots](https://developer.apple.com/help/app-store-connect/reference/app-information/screenshot-specifications). Validate a distribution archive against [current SDK requirements](https://developer.apple.com/support/upcoming-requirements/). Recheck [the April 2027 SDK change](https://developer.apple.com/app-store/submitting/) if the submission slips.

## Remaining engineering

### Before producing a candidate

- [ ] Obtain the approved privacy policy URL. Add an accessible, localized link from Settings on iOS. Verify the destination, return to game and offline behavior. Keep it reachable before Play. Match the metadata in [App Review 5.1.1(i)](https://developer.apple.com/app-store/review/guidelines/).
- [ ] Pin the release source revision in the build receipts. Use Unity 6000.7.0f1, the game’s locked packages, licensed Easy Save installation, Kenney prompts and the five font families listed in the README. Verify the platform support modules. Confirm the demo stage and platform IDs before enabling services.
- [ ] Check the release path for an invalid or missing SDK, service sign-out and corrupted local files. Confirm Boot still reaches playable offline menus. Keep a fresh profile for each edition and account. Never test account switches with a customer's saves.
- [ ] Run the [muted suites](ReleaseTests.md) and finish a full real-time gamepad replay with enough wall time. Recheck the switchbacks in Saturn, Sun Factory and the saved entrance to Inside the Prism on actual player binaries. Resolve any editor versus player score, hit or replay differences before using a replay as a scoring reference.
- [ ] Reproduce `ChromeCutterTelegraphsBeforeFiring` with Space Racer. Trace the three active kitten renderers across simulation ticks, verify the beam and bolts, then confirm the cutter warning precedes the damaging rail and decay.
- [ ] Have native readers check HUD, tutorial, remapping, album results, award descriptions, credits and platform prompts in all 30 languages. Resolve the ambiguous “continues” wording on One Night Only and Live and Uncut. A first, unused stage-boundary resume remains eligible. No new strings should imply that a defeat resets an existing run for ranking.
- [ ] Confirm credits, font and control icon licenses, music rights and store artwork. Verify the current fallback credits are approved. Review any planned flashing or motion claims against the actual settings.

### When builds are authorized

- [ ] Rebuild Full and the chosen Demo as separate matching Windows x64 and universal Mac pairs. Use each edition’s own product and save identity. Verify titles, displayed versions, executable paths and both depot scripts against the final directories. Record patch and source revision. Keep build counters synchronized with receipts.
- [ ] Audit the new packed-asset receipts and installed file lists. Require ten stages for Full, exactly the chosen one for Demo, no development timelines, no developer overlays or loose replay data. Inspect nested files, Unity test assemblies, StreamingAssets, logs, symbols, archives, Steam ID overrides and source files. Ship only the platform player directory. Preserve required runtime libraries, licenses, signatures and symlinks. Check disk usage and retain the latest two verified builds per edition and platform.
- [ ] Sign and notarize Mac players, then recheck signatures and Steam launch behavior after any plist or binary changes. Regenerate any separately distributed archive from the final signed payload. Keep VDFs, receipts and archives outside the installed roots. Compare actual installed and compressed sizes.
- [ ] Export the matching universal iOS Full app. Inspect the archive’s product ID, short version, build number, 30 declared languages, icons, GameKit linkage, entitlements, signing identity, privacy report and distribution validation. Verify the app-thinning estimate for each target. Never distribute the Xcode export or a development install as the App Store package.
- [ ] Profile cold launch, stage loads, boss phase changes, retries, leaderboard refresh, saves and long sessions with Unity Profiler or Instruments. Record frame-time percentiles, worst frames, resident memory, allocations, thermal state and disk growth on the minimum hardware. Verify iOS frame pacing explicitly. Trial device-specific compression only on the largest sheets, compare edges, glow and text at native resolution, and keep editable masters unchanged.

## Physical device QA

For each run record the build and source revision, model, OS, screen, active account, controller or touch mode, language, repro steps and outcome. Keep the automated runs muted. Use short screenshots and profiler samples.

### Every target

- [ ] From a clean install start offline, relaunch after a settings change, then upgrade over the last verified install. Check Practice locks, main-menu focus, honest version text, language selection, audio channels, HUD scale, reduced flashes, shake and vibration settings. Test interrupted writes and low space on a disposable profile.
- [ ] Complete the ten-stage campaign and revisit each stage in Practice. Cover all heroines and difficulties across the device matrix. Check mid-boss arrival, readable attacks, pickups, prism colors and releases, kittens, Groove, death, Retry, Next Level, final totals, credits and skip. Focus on stages 2 → 3 and 5 → 6, Saturn at 2:33–3:25 and late Sun Factory.
- [ ] Quit after a clear, cold-start and resume the unused entrance. Check score, heroine, health, reserve, equipment, streak and unlocks. Relaunch during the next flight and verify a replayed entrance loses rank. Confirm Retry, Practice, Boss Revue and Demo never create a campaign leaderboard entry.
- [ ] With authorized test accounts, test each service offline, then online, signed out, sign-in cancelled and switched to a second player. Earn a new award, post lower and higher eligible scores, restart during a pending submission and check remote state after reconnection. Confirm one unlock, highest score only, no account crossover and correct board labels. Verify all 36 destinations against the worksheet, including Score Attack and Boss Rush defeats.

### Steam Deck

- [ ] Install Windows depots via Steam on actual Deck hardware. Launch Full and Demo in Gaming Mode under the supported Proton configuration, offline and online. Test built-in controls, suspend and resume, external pad reconnect, overlay, cloud settings if enabled and exit back to Steam. Check every screen without a keyboard or mouse. Verify icons match the device.
- [ ] Inspect 1280 × 800 and 1280 × 720. At 30 cm verify the smallest visible lettering is at least 9 pixels high at 800p. Check default and optional HUD scales, sharp CJK and Thai glyphs, achievement rows, moving hazards under the HUD and smooth default performance against [Valve’s compatibility criteria](https://partner.steamgames.com/doc/steamhardware/compat).

### Windows and macOS

- [ ] On a clean Windows machine test prerequisites, DirectX startup, Windows save location, write access without admin rights, DPI scaling, window changes, alt-tab, mouse selection, key remapping, controller swap, rumble, simultaneous inputs and overlay. Verify the intended controller glyphs with Steam Input on and off. Check Mac separately on Apple Silicon and Intel where supported, including first-launch Gatekeeper.
- [ ] Install Demo before Full and in reverse order. Complete, fail, retry, quit and relaunch each. Confirm separate saves, no transfer of unlocks, no Full menu or online access in Demo and no leftover files after updating from a previous depot.

### iPhone

- [ ] Test an older supported small display and a modern notched or Dynamic Island phone. Check both landscape orientations, home indicator, corner clipping and simultaneous move, Fire, Bomb, Prism and pause. Check readable touch legends after a language change while paused. Test lock, interruption, background termination, audio interruption, headphones and gamepad reconnect. Confirm deliberate resume and correct saved entrance.

### iPad

- [ ] Test a smaller and larger 4:3 display with both landscape orientations. Check letterboxing, HUD, album grids, touch reach, hardware keyboard, gamepad, gestures and multitasking behavior under the app’s actual full-screen setting. Check iPad-specific icons and launch screens, long-session memory pressure, thermal throttling and Game Center presentation and dismissal on both device families.
