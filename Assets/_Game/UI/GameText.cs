using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace SpaceGirl
{
    /// <summary>The current UI strings and regional number formats.</summary>
    internal sealed class GameText
    {
        internal static readonly IReadOnlyList<string> Supported = Array.AsReadOnly(new[]
        {
            "bg", "zh-Hans", "zh-Hant", "cs", "da", "nl", "en", "fi", "fr", "de",
            "el", "hu", "id", "it", "ja", "ko", "ms", "nb", "pl", "pt-PT",
            "pt-BR", "ro", "ru", "es-ES", "es-419", "sv", "th", "tr", "uk", "vi"
        });

        private readonly Dictionary<string, string> strings = new();
        private readonly Dictionary<string, string> sources = new();
        internal string Locale { get; }
        internal CultureInfo Numbers { get; }
        internal bool HasTranslations { get; }
        internal string this[string key] => strings[key];

        /// <summary>Keeps the localized rows in the same order as the values and scorecard symbols.</summary>
        internal string[] ResultLabels => new[] { this["results.stats"], this["results.score"],
            this["results.time"], this["results.defeats"], this["results.hits"], this["results.rescues"],
            this["results.fireAccuracy"], this["results.bombAccuracy"] };

        /// <summary>Maps platform tags to the supported scripts and regions, with explicit script taking priority.</summary>
        internal static string Resolve(string tag)
        {
            string[] parts = (tag ?? "").Trim().Replace('_', '-').ToLowerInvariant().Split('-');
            string language = parts[0];
            switch (language)
            {
                case "zh":
                    if (parts.Contains("hans")) return "zh-Hans";
                    return parts.Any(part => part is "hant" or "tw" or "hk" or "mo" or "cht") ? "zh-Hant" : "zh-Hans";
                case "es":
                    return parts.Length == 1 || parts[1] is "es" or "gq" ? "es-ES" : "es-419";
                case "pt": return parts.Contains("br") ? "pt-BR" : "pt-PT";
                case "no": case "nn": return "nb";
                case "in": return "id";
                default: return Supported.Contains(language) ? language : "en";
            }
        }

        /// <summary>Loads the canonical English catalog, then overlays valid rows from an optional translation.</summary>
        internal GameText(string requested, Func<string, string> read)
        {
            Locale = Resolve(requested);
            Numbers = (CultureInfo)NumberCulture(requested, Locale).Clone();
            // Unity's Mono tables can supply an Arabic percent sign and bidi mark for French and Norwegian.
            Numbers.NumberFormat.PercentSymbol = "%";
            if (Locale is "en" or "ko" or "th" or "vi") Numbers.NumberFormat.PercentPositivePattern = 1;
            foreach (var (key, value) in Rows(read("en")))
            {
                strings.Add(key, value);
                if (key.StartsWith("source.", StringComparison.Ordinal)) sources.Add(value, key);
            }
            if (Locale == "en") return;
            foreach (var (key, value) in Rows(read(Locale)))
                if (strings.TryGetValue(key, out var original) && ValidTranslation(original, value))
                {
                    strings[key] = value;
                    HasTranslations = true;
                }
        }

        /// <summary>Keep the player's regional number conventions when several regions share a catalog.</summary>
        private static CultureInfo NumberCulture(string requested, string locale)
        {
            string tag = requested?.Trim().Replace('_', '-');
            if (!string.IsNullOrEmpty(tag) && tag.Contains("-") && tag != "es-419" &&
                (locale != "en" || tag.StartsWith("en-", StringComparison.OrdinalIgnoreCase)))
            {
                try
                {
                    var region = CultureInfo.GetCultureInfo(tag);
                    if (!region.IsNeutralCulture) return region;
                }
                catch (CultureNotFoundException) { /* Some Unity profiles lack script and region combinations. */ }
            }
            return locale switch
            {
                "zh-Hans" => CultureInfo.GetCultureInfo("zh-CN"),
                "zh-Hant" => CultureInfo.GetCultureInfo("zh-TW"),
                "es-419" => CultureInfo.GetCultureInfo("es-MX"),
                _ => CultureInfo.CreateSpecificCulture(locale)
            };
        }

        /// <summary>Groups point awards and totals according to the launch locale.</summary>
        internal string Number(long value) => value.ToString("N0", Numbers);

        /// <summary>Places and spaces the percent sign according to the launch locale.</summary>
        internal string Percent(double ratio) => ratio.ToString("P0", Numbers);

        /// <summary>Uses the same fixed bonus for the in-flight reward and results screen.</summary>
        internal string AlbumNotice => Format("notice.album", Number(GardenTuning.AlbumBonus));

        /// <summary>Read the language name without applying the catalog to the game.</summary>
        internal static string NativeName(string table) => Rows(table).FirstOrDefault(row => row.key == "settings.native").value;

        /// <summary>Read tab-separated catalog rows and decode embedded line breaks.</summary>
        private static IEnumerable<(string key, string value)> Rows(string table)
        {
            if (table == null) yield break;
            foreach (string line in table.Split('\n'))
            {
                int tab = line.IndexOf('\t');
                if (tab < 1) continue;
                string value = line.Substring(tab + 1).TrimEnd('\r').Replace("\\n", "\n");
                if (!string.IsNullOrWhiteSpace(value)) yield return (line.Substring(0, tab), value);
            }
        }

        /// <summary>Preserves numbered arguments and control glyphs while allowing translated word order.</summary>
        internal static bool ValidTranslation(string original, string translation)
        {
            const string token = @"\{[0-9]+\}|\[[^\]]+\]";
            if (Regex.IsMatch(Regex.Replace(translation, token, ""), @"[{}]")) return false;
            return Regex.Matches(original, token).Cast<Match>().Select(m => m.Value).OrderBy(s => s)
                .SequenceEqual(Regex.Matches(translation, token).Cast<Match>().Select(m => m.Value).OrderBy(s => s));
        }

        /// <summary>Formats an entire line so translators can reorder the values.</summary>
        internal string Format(string key, params object[] values) =>
            string.Format(Numbers, strings[key], values);

        /// <summary>Translates authored names and adapter messages without changing the underlying data or logs.</summary>
        internal string FromSource(string source) =>
            source != null && sources.TryGetValue(source, out var key) ? strings[key] : source;

        /// <summary>Preserves the original English all-caps styling while letting translations control their case.</summary>
        internal string Upper(string value) => HasTranslations ? value : value.ToUpperInvariant();
    }
}
