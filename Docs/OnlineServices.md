# Online achievements and leaderboards

The full player can use Steam on Windows and macOS, Game Center on iPhone and iPad, or Google Play Games on Android. These are separate platform accounts, rankings and achievement collections. There is no game account server, cross-platform leaderboard, server verification of client scores or cloud save restore.

The checked-in [configuration](../Assets/_Game/UI/Resources/OnlineServices.json) leaves all platforms off. Configure only the services you have registered. Use public product identifiers here. Keep signing material, secrets and partner credentials outside the project. No script in this workflow publishes a build or changes a service console.

## Prepare the definitions

Run `python3 Tools/Online/catalog.py` from the project root. It writes three reference files in `Builds/Validation/Online`. Run the explicit Edit Mode test `OnlineRecordsTests.WorksheetMatchesPlatformIds` after generation to compare the worksheet with the runtime identifiers.

- `PlatformIDs.csv` lists 40 standard achievements and 36 integer leaderboards. Create a descending, all-time, best-score board per difficulty for Campaign 1CC, Boss Rush and Score Attack on each of the ten stages. Use stable IDs exactly as shown.
- `StoreTranslations.csv` lists names and descriptions in all 30 game locales. Map these to the languages supported by each console, review length limits and supply required icons. These sheets are working references, not direct store import files.
- `OnlineServices.template.json` includes every Google ID slot. Fill it outside the generated folder, then copy the configured fields to the checked-in configuration. Running the generator again overwrites the template.

## Steam

1. Complete [Steamworks onboarding](https://partner.steamgames.com/steamdirect/) and obtain the game's own App ID. Use the same App ID as the first number in `Builds/Steam/Full.txt`. Enter it as a string in `steamAppId`. SteamPipe depot identifiers stay out of the runtime file.
2. In Steamworks, configure [achievements](https://partner.steamgames.com/doc/features/achievements) and [leaderboards](https://partner.steamgames.com/doc/features/leaderboards) using the Steam API names. Permit client writes. The game only looks up existing boards. Make the definitions available to developer accounts before testing.
3. Launch the full player through Steam with an entitled [test account](https://partner.steamgames.com/doc/store/testing). A public store page is unnecessary. For direct development launches follow Valve's [SDK setup](https://partner.steamgames.com/doc/sdk/api) and keep any steam_appid.txt out of depots. Check the Steam overlay for achievements and the in-game global top five for each board.

The pinned Steamworks.NET package includes the client library. Missing clients and App ID mismatches leave local play available. Steam score uploads are serialized and capped at ten per rolling ten-minute interval. See [ISteamUserStats](https://partner.steamgames.com/doc/api/ISteamUserStats).

## Apple Game Center

1. Register the app with Apple Developer and App Store Connect, enable Game Center for its identifier and regenerate signing profiles if needed. Set `gameCenterBundle` to the matching iOS bundle identifier. The worksheet defaults to `com.deege.ultravioletchrome`. Regenerate it after any identifier change.
2. Configure classic leaderboards and standard, nonrepeatable achievements. Assigning 25 points to each of 40 awards fits Apple's [1,000-point total](https://developer.apple.com/help/app-store-connect/reference/game-center/game-center-properties).
3. Export iOS through the existing build path. The export hook links GameKit, compiles the Objective-C++ bridge and enables the Game Center entitlement for configured exports. Verify automatic signing in Xcode. Test the native achievement and leaderboard sheets with [prerelease Game Center accounts](https://developer.apple.com/help/app-store-connect/configure-game-center/overview-of-testing-game-center). Use Apple's local Xcode testing support where available before connecting to the live service.

## Google Play Games

1. Create the game and [Play Games Services project](https://developer.android.com/games/pgs/console/setup). Select a permanent Android application identifier in Unity. Set `googlePackage` to that exact identifier and `googleProject` to the numeric Games project ID as a string.
2. Link Android OAuth credentials for the package and signing certificate fingerprints actually used by your testers, including Play App Signing for Play-distributed builds. Add authorized test accounts. Create the 76 definitions, then populate `googleIds` with the opaque IDs returned by Play Console.
3. Build with Android selected. The Gradle hook adds Play Games v2, manifest metadata, the Java bridge and shrinking rules. A configured build rejects incomplete or duplicate mappings. Use a clean export after disabling the integration. Confirm [automatic authentication](https://developer.android.com/games/pgs/android/android-signin), manual sign-in via a platform button, and each native dashboard on a signed device.

## Test and recovery

- The editor, demos, scripted replays, scenery tours and scratch profiles do not connect. Practice, tutorials and abandoned challenges do not submit results. Completed or lost Arcade attempts compete on their respective boards. Campaign rankings require a verified no-retry finish. Stage Bests stay local.
- From Arcade → Records open Achievements or 1CC High Scores, then choose the platform button. Score Attack and Boss Rush offer the same button on their score screens.
- In a disposable profile, play offline, reconnect and return to a menu. Verify the account, achievement and best score on the platform. Restart and repeat with a lower score. Test cancellation, offline play, rejected IDs and sign-out. A higher score should replace a previous best.
- Each service's local receipt file is bound to the first authenticated player in the profile. Existing local unlocks and eligible bests are submitted on first connection. A different player ID stops sync. Use separate OS profiles for different players. Local records are shared within one OS profile. Platform accounts do not restore the campaign ledger or each other's unlocks.
- Rejected or timed-out submissions are retried from the local save. A damaged receipt or storage error can disable the service for that session. Keep receipts with their original local saves. Clearing receipts can replay historical scores and achievements.
- Run `bash Tools/Online/check-native.sh` on macOS with Xcode, Unity Android Build Support and the Android 36 platform installed. This downloads the pinned Google compile dependencies to ignored validation output and compiles both bridges. Run the Unity OnlineRecordsTests and OnlineRecordsNavigation tests for offline coverage. Device authentication, store definitions, signing and live submissions require separate testing.
