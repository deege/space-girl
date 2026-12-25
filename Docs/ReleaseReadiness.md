# Ultraviolet Chrome release readiness

**Hold Steam and App Store submission.** The ten-stage campaign cleared in the editor through Boot. The most important remaining gates are a customer-ready pair of Steam players, an accessible privacy link on Apple devices, a distribution-signed archive and real hardware and account tests.

25 December 2026 · Source `e5c5e3e` plus the changes in this pass · Unity 6000.7.0f1 · Existing Full 1.0.14 (14)

[Reproducible tests](ReleaseTests.md) · [Engineering](ReleaseChecklists.md#remaining-engineering) · [Platform setup](ReleaseChecklists.md#platform-dashboards) · [Device QA](ReleaseChecklists.md#physical-device-qa)

## Priorities

| Severity | Finding and evidence | Disposition |
| --- | --- | --- |
| Release blocker | No accessible in-game privacy policy link was found. No approved destination was supplied. Apple requires the link in the app and its metadata under [5.1.1(i)](https://developer.apple.com/app-store/review/guidelines/). | Add the approved URL to localized Settings and App Store Connect. Check access from first launch. |
| Release blocker | Neither Steam edition has a matching Windows and Mac release pair or local depot configuration. Mac 1.0.14 is ad hoc signed. Only earlier development demos have receipts. | Obtain separate app and depot IDs, stage and review both pairs, sign and notarize Mac and test through Steam. See [Valve’s Mac guidance](https://partner.steamgames.com/doc/store/application/platforms) and [demo requirements](https://partner.steamgames.com/doc/store/application/demos). |
| Release blocker | A local iOS install exists. A validated distribution archive and completed device pass are missing. The previous device logs prove installation and launch only. | Validate the final archive, provisioning, privacy report and app thinning. Complete iPhone, iPad and Windows QA. Verify any Deck compatibility claims on a real Deck. |
| Release blocker if advertised | Steam and Game Center are unconfigured. Both runtime identifiers are blank, the prior iOS app lacks the Game Center entitlement, and signed-in delivery has never been demonstrated here. | Either hold service claims or complete the [dashboard checklist](ReleaseChecklists.md#platform-dashboards) and verify remote results. Offline play remains available. |
| High priority | A second reader could start a previously consumed entrance as ranked. A backgrounded pilot could resume into live fire. | Fixed. Verify and consume rank and streak under one save lock, fail closed on mismatch, and require manual resume after an interruption. |
| High priority | Both 1.0.14 receipts include two development timelines. Recursive depot and ZIP staging accepted loose debug symbols, logs and other debris. | Fixed at source. Strip the two references from the release scene copy, reject packed fixtures and reject known loose development artifacts or mismatched launchers before packaging. Verify fresh receipts when builds are authorized. |
| High priority | Apple bundle metadata omitted every language despite 30 game catalogs. Changing languages while paused left the previous touch labels active. | Fixed the Apple export metadata and touch control recreation. Verify per-app language selection on iOS. [Apple’s guidance for manual localization](https://developer.apple.com/library/archive/qa/qa1828/_index.html) |
| High priority | A wide phone capture used the host screen’s safe area. The original HUD could shrink long Russian and Ukrainian Practice titles to approximately six pixels of capital height. | Calculate insets against the target surface, refresh on safe-area changes and wrap long stage titles. Physical readability, cutouts and home gestures remain device checks. |
| High priority | Identical commands produced different results under two Mono floating-point modes. The original Normal run finished with 2,829,550 points and three hits versus 2,811,200 and four. | Reproduced outside Unity by changing only the float mode. Verify parity in actual Windows, Proton and IL2CPP players. Do not treat replays as portable score attestations. |
| High priority | The iOS app is 992.9 MB. All stages are referenced by Boot. No customer-device measurements establish memory headroom, thermal behavior or smooth rendering. | Measure launch, boss effects and transitions on older devices. The exported app controller documents a 30 fps default. The game has a 60 Hz simulation and no explicit render-rate target. |
| High priority | Two PlayMode checks remain open. The continuous controller run stopped on the Electric City rescue assertion. Canyon sampled three unchanged kitten poses before the cutter warning check. | The shorter Boot rerun verified the rescue bonus. Repeat the full route and inspect the active kitten renderers and warning timing. The Canyon cause is unresolved. |
| Medium priority | Stage 3 and 6 shooter rates jump by 47% and 26%. Saturn’s Switchback and Ice Rings caused repeated route failures near 170–196 seconds. | Test the divider, passage, shots and recovery paths with people using touch and gamepad. No encounter, scoring, balance, music or artwork changes. |
| Medium priority | The Russian power notice used a missing arrow. A Japanese results button put the final vowel mark alone on a second line. | Replaced the unsupported character with a localized level abbreviation and adjusted the action row’s text allowance. Native review remains open. |
| Polish | Award text uses “continues” for a no-retry rule. Credits use the stage-list fallback and include English artwork or track markings. | Review wording, names and credits with the owner and native speakers. Keep the album presentation. |

## Campaign evidence

The authored Normal route as Glam Rock took **43 min 38.5 s** of simulation time. It earned 2,829,550 points, with three hits on Saturn. Each stage reached its mid-boss and boss. The same 90 fixed-input combinations produced identical outcomes across three editor runs. Only 11 cleared because a single recorded route does not account for different speeds, firing patterns and difficulty. All other attempts ended on zero hearts within the bound.

A separate tool searched for short movement corrections and saved ordinary controller inputs. Unity cleared all **90/90** stages from nine adjusted tracks, starting each campaign fresh and carrying equipment and scores forward. All **180/180** isolated mid-boss and boss matchups also cleared. These establish possible routes under the tested conditions. They do not estimate human success rates. See [the test record](ReleaseTests.md) for the distinction between compiled simulation, editor and controller evidence.

| Stage | Normal time | Shooter spawns/min | Main manual check |
| --- | ---: | ---: | --- |
| Midnight Garden | 4:11 | 53.2 | Opening skip, first green pickup and Solar Bloom phase |
| Chrome Canyon | 4:05 | 62.7 | Camera descent, rail warnings and Warden |
| The Great Balloon Race | 4:03 | 91.9 | Lanes, gates and 5.6 s quiet interval |
| The Sky Is an Ocean | 4:17 | 95.2 | Vents, electric eels and Star Lance |
| The Electric City | 4:26 | 97.4 | Rooftop rescue and each heroine’s obsidian special |
| Pinball Paradise | 4:28 | 122.5 | Flippers, ricochets and simultaneous hazards |
| The Haunted Drive-In | 4:27 | 124.0 | Ghost solidity and projector hit zones |
| Saturn’s Roller Disco | 4:29 | 124.5 | Switchback, moving divider and Ice Rings |
| The Sun Factory | 4:31 | 125.3 | Heat vents, Kiln Imp and Lady Sol beam |
| Inside the Prism | 4:41 | 125.6 | Corona, the Hollow Sun, final ledger, credits and return to menu |

Times are rounded to the nearest second. Counted shooter arrivals before the boss are a pressure indicator. Pre-boss occupancy ranges from 92% to 100%. No simulation stall reached 20,000 ticks. The longest and shortest default stages differ by about 38 seconds.

## Editions, persistence and records

- **Full** offers all ten stages, Glam Rock, Disco Queen and Space Racer on Easy, Normal or Hard. Practice follows reached stages. Score Attack uses those unlocks, Boss Revue offers 20 individual fights, and Boss Rush requires a campaign clear. Development Practice access is distinct from release progression.
- **Demo** starts one selected stage on Normal with Glam Rock and its authored kit. Play, Settings and desktop Quit remain. No campaign, heroine selection, Arcade, Practice, next-stage action or online connection is exposed. The runtime victory and retry check used Midnight Garden. All ten possible selections were checked for dependency separation. The public choice is still open.
- **Identity** uses Deege.games with Ultraviolet Chrome or Ultraviolet Chrome Demo, and `com.deege.ultravioletchrome` or `com.deege.ultravioletchrome.demo`. The editor’s development identity is separate. The universal Apple Full export uses the Full identifier. The development iOS export currently shares it, so protect existing data when testing. User data lives under Unity’s `Application.persistentDataPath`. Verify actual sandbox, LocalLow and Proton locations on target systems.
- **Eligibility** follows the [one-credit rule](FirstPlayable.md#groove-and-one-credit-clears). Earned hearts and the first load of an unused stage boundary are valid. A retry or repeated entrance ends ranking and resets the streak. There is no separate defeat Continue button. Only live campaign feats unlock awards. Stage bests are local. The three difficulty boards per mode are shared across heroines. Completed or defeated Score Attack and Boss Rush attempts have their own high scores.
- **Sync** reads the local campaign ledger and Arcade top fives, binds receipts to the first authenticated player and submits improvements from menus. An unavailable client at startup can require a restart. Failed, late or stale replies must never certify an improvement. A changed account or damaged receipt can disable sync for that session. There is no server-side score validation or cross-platform save service.
- **Catalog** covers ten progression goals, two difficulty goals, three heroine goals and 25 achievement, collection and mastery goals including Platinum. Checked 40 award and 36 board mappings and 2,280 localized rows from the existing generator. See the [worksheet generator](../Tools/Online/catalog.py) and local `Builds/Validation/Release-20261225/PlatformIDs.csv`. No live ID was assigned.

## Payload and platform review

| Artifact on disk | Evidence | Limits |
| --- | --- | --- |
| Full Mac 1.0.14 | 289,525,797 bytes, 202 files, Intel and Apple Silicon, Steam native bundle. Local deep strict signature verification passed. | Ad hoc signature. No notarization evidence. |
| iOS 1.0.14 | 2,315,348,727-byte Xcode export. Installed-format app has 38 files and 992,911,229 bytes. arm64, Metal, both landscape orientations, full-screen iPhone and iPad, minimum OS 16. | Running build, no App Store size estimate. Local signature trust check returned `CSSMERR_TP_NOT_TRUSTED`. Check the signing chain in the distribution archive. |
| Older Mac demos | Midnight Garden 198,877,490 bytes, Chrome Canyon 198,334,689 bytes, both at `c57ef52`. | Historical development evidence only. No matching Steam or Windows receipt. |

The inspected player roots contained no loose source files, logs or debug symbols. Script paths in the packed-asset report describe Unity dependencies. Both Full receipts contained `MidnightGarden.json` and `PrismTest.json` totaling 2,268 bytes. The five font licenses and runtime libraries are legitimate. Recheck new players for unexpected loose files since a denylist cannot prove minimality.

iOS `sharedassets0.assets.resS` is 720.4 MB. PNG-derived packed entries total 767.4 MB and include large Baron and Prism sheets. About 737.6 MB of entries have an uncompressed setting somewhere in their importer metadata. Confirm actual platform formats before making decisions. Test selective ASTC imports with edge and gradient comparisons. Avoid deleting stage art, audio or moving content into shared Resources. Keep future stage-specific loading work contingent on measured peak memory.

The existing Xcode 26.6 and iOS 26.5 SDK evidence is consistent with the [current SDK floor](https://developer.apple.com/support/upcoming-requirements/). [April 2027 guidance](https://developer.apple.com/app-store/submitting/) moves to SDK 27 and minimum deployment target 15. The embedded Unity framework has a privacy manifest with system uptime, disk space, user defaults and file timestamp entries. Validate the full archive’s [privacy report](https://developer.apple.com/app-store/app-privacy-details/) and actual data use. No store listing, account configuration, review, payment, upload or publication was performed.
