# Supported interface languages

All 30 locales have catalogs for menus, controls, tutorials, HUD messages, results, achievements, stages and boss encounters. English is the source and fallback. The translations still need native-speaker review before release.

| Language | Locale | Language | Locale |
| --- | --- | --- | --- |
| Bulgarian | `bg` | Korean | `ko` |
| Chinese (Simplified) | `zh-Hans` | Malay | `ms` |
| Chinese (Traditional) | `zh-Hant` | Norwegian (Bokmål) | `nb` |
| Czech | `cs` | Polish | `pl` |
| Danish | `da` | Portuguese (Portugal) | `pt-PT` |
| Dutch | `nl` | Portuguese (Brazil) | `pt-BR` |
| English | `en` | Romanian | `ro` |
| Finnish | `fi` | Russian | `ru` |
| French | `fr` | Spanish (Spain) | `es-ES` |
| German | `de` | Spanish (Latin America) | `es-419` |
| Greek | `el` | Swedish | `sv` |
| Hungarian | `hu` | Thai | `th` |
| Indonesian | `id` | Turkish | `tr` |
| Italian | `it` | Ukrainian | `uk` |
| Japanese | `ja` | Vietnamese | `vi` |

Settings → Language lists each language in its own script. Selecting one applies it immediately and saves it with the display preferences. System default follows the device UI culture. Launch with `-sg-language pt-BR` to override it for one session. Unqualified `zh`, `pt` and `es` default to Simplified Chinese, Portugal and Spain. Norwegian tags `no` and `nn` use Bokmål. Unsupported languages and missing tables fall back to English.

Scores, pickup bonuses, statistics and percentages use the selected locale. A specific region such as `fr-CA` or `es-AR` keeps its regional number conventions when the runtime supports it. The generic Latin American Spanish tag `es-419` uses Mexican number formatting. Arcade counters keep their leading zeros, and elapsed time uses minutes and seconds. Save data, identifiers and version strings remain language-independent.

## Main menu title

The menu uses a localized logo for `zh-Hans`, `zh-Hant`, `ja`, `ko` and `th` even when menu labels fall back to English. Other locales use the English logo. The [editable wordmarks](../ArtSource/UI/Wordmarks) have matching 1280 × 640 transparent PNGs in [Resources](../Assets/_Game/UI/Resources/Localization/Wordmarks).

Both Chinese locales use **紫光幻境** (roughly “Violet Light Dreamscape”). This is the approved Chinese name for *Ultraviolet Chrome*. Use the same four characters in both scripts, with the regional lettering for each locale.

## Heroine album covers

The record picker uses the same `record.GlamRock`, `record.DiscoQueen` and `record.SpaceRacer` names as the Play prompt. Names matching the English originals retain the hand-lettered covers. The original covers also serve `Glamrock` and German `Disco-Queen`, preserving those spellings in the Play prompt. Translated Latin-script Space Racer covers use [two-line lettering](../ArtSource/UI/Wordmarks/SpaceRacer.svg). Each 1098 × 246 row exports to [Racing](../Assets/_Game/UI/Resources/Localization/Racing) under its locale code. Update the matching row and PNG whenever the catalog name changes. Play prompts retain the catalog spelling. Other translated names use [untitled artwork](../Assets/_Game/UI/Resources/Localization/Sleeves.png) with live lettering, plus [lightning and neon accents](../ArtSource/UI/SleeveAccents.svg). Review the line breaks in `RecordCarousel.StackTitle` when changing names written without spaces.

## Maintain the catalogs

1. Add new keys to the [English catalog](../Assets/_Game/UI/Resources/Localization/en.txt) and every sibling locale file. Each file uses UTF-8 with one key and one value per line, separated by a tab. Pass formatted numbers as arguments, as in `notice.album`, so translators can reposition the bonus without hardcoding a thousands separator.
2. Translate the value only. Preserve `\n` line breaks, rich-text tags and numbered arguments. Reorder arguments as needed. For example, `hud.level` receives the level number in `{0}` and the stage title in `{1}`. Each stat row and loadout item has its own `results.*` entry. Keep each on one line. In `results.charge`, `{0}` is the localized ability name and `{1}` is the count. Missing, blank or invalid placeholder entries retain the English value.
3. Keep English `source.*` values in sync with the exact names and messages supplied by stage assets, timelines, abilities, controls and settings. Translate those rows in each target table. Leave gameplay IDs and input paths unchanged. Device-specific button names come from Unity Input System. Lettering embedded in the wordmark and stage artwork needs separate art review.
4. Install the [UI fonts](../README.md#local-unity-dependencies). Latin labels use Barlow ExtraBold. A heading uses Oleo Script Bold when it covers the entire string. Greek and Cyrillic use Noto Sans Bold, Thai uses Kanit Bold, and Japanese, Korean, Simplified Chinese and Traditional Chinese use their regional Noto Sans faces. Without a translated catalog the game keeps the English styling. A font at `Resources/Localization/Fonts/<locale>` overrides both roles for a translated catalog.
5. Keep menu, pause and result illustrations free of text. To localize the title artwork, supply a separate Sprite under `Assets/_Game/UI/Resources/Localization/Wordmarks/<locale>`. The menu falls back to the prefab wordmark.

## Verify

Run `GameTextTests` in Edit Mode. Launch from Boot at 1280 × 800, then 1280 × 720. Check the main menu, record selection, Practice, remapping, sliders, HUD at 115%, notices, pause and results. Check glyphs, Thai combining marks, CJK line breaks, accented text, long labels, and keyboard and controller focus. Confirm a missing row falls back to English. Repeat on Steam Deck when available.
