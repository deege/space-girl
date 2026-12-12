# Supported interface languages

The game recognizes 30 locales. English is available now. The other 29 need translations, font coverage checks and in-game review before release.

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

Boot reads the runtime UI culture once. Launch with `-sg-language pt-BR` to override it for one session. Unqualified `zh`, `pt` and `es` default to Simplified Chinese, Portugal and Spain. Norwegian tags `no` and `nn` use Bokmål. Unsupported languages and missing tables fall back to English.

## Add a translation

1. Copy the [English catalog](../Assets/_Game/UI/Resources/Localization/en.txt) beside it as `<locale>.txt`, for example `es-419.txt`. Let Unity generate a new `.meta` file and commit it with the translation. Each file uses UTF-8 with one key and one value per line, separated by a tab.
2. Translate the value only. Preserve `\n` line breaks, rich-text tags and numbered arguments. Reorder arguments as needed. For example, `hud.level` receives the level number in `{0}` and the stage title in `{1}`. Keep results rows aligned. Missing, blank or invalid placeholder entries retain the English value.
3. Keep English `source.*` values in sync with the exact names and messages supplied by stage assets, timelines, abilities, controls and settings. Translate those rows in each target table. Leave gameplay IDs and input paths unchanged. Device-specific button names come from Unity Input System. Lettering embedded in the wordmark and album artwork needs separate art review.
4. For a locale requiring a different typeface, supply a licensed Unity `Font` under `Assets/_Game/UI/Resources/Localization/Fonts/<locale>` with a supported font extension. The menu, HUD, sliders and record picker use it when the translation loads. Otherwise they retain the prefab font.

## Verify

Run `GameTextTests` in Edit Mode. Launch from Boot at 1280 × 800, then 1280 × 720. Check the main menu, record selection, Practice, remapping, sliders, HUD at 115%, notices, pause and results. Check glyphs, Thai combining marks, CJK line breaks, accented text, long labels, and keyboard and controller focus. Confirm a missing row falls back to English. Repeat on Steam Deck when available.
