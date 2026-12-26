using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace SpaceGirl.Tests
{
    /// <summary>Checks the launch locale, translator contract and English fallback without opening a scene.</summary>
    internal sealed class GameTextTests
    {
        private const string DirectoryPath = "Assets/_Game/UI/Resources/Localization";

        /// <summary>Every supported locale still works when only the English table is installed.</summary>
        [Test]
        public void AllThirtyLocalesRoundTripAndUseEnglishWhenMissing()
        {
            Assert.That(GameText.Supported.Distinct().Count(), Is.EqualTo(30));
            string english = File.ReadAllText(Path.Combine(DirectoryPath, "en.txt"));
            foreach (var tag in GameText.Supported)
            {
                var text = new GameText(tag, locale => locale == "en" ? english : null);
                Assert.That(text.Locale, Is.EqualTo(tag));
                Assert.That(text["menu.play"], Is.EqualTo("Play"));
                Assert.That(text.Upper(text.FromSource("Midnight Garden")), Is.EqualTo("MIDNIGHT GARDEN"));
                Assert.That(text.ResultLabels, Has.Length.EqualTo(8));
            }
        }

        /// <summary>Preserves regional distinctions and honors explicit Chinese scripts over region inference.</summary>
        [TestCase("zh_CN", "zh-Hans")]
        [TestCase("zh-Hans-TW", "zh-Hans")]
        [TestCase("zh-TW", "zh-Hant")]
        [TestCase("zh-HK", "zh-Hant")]
        [TestCase("zh-Hant-CN", "zh-Hant")]
        [TestCase("es-MX", "es-419")]
        [TestCase("es", "es-ES")]
        [TestCase("pt_BR", "pt-BR")]
        [TestCase("pt", "pt-PT")]
        [TestCase("no-NO", "nb")]
        [TestCase("fr-CA", "fr")]
        [TestCase("unknown", "en")]
        [TestCase(null, "en")]
        public void ResolvesSystemLocales(string requested, string expected) =>
            Assert.That(GameText.Resolve(requested), Is.EqualTo(expected));

        /// <summary>Tests reordered substitutions, translated data and individual invalid or absent rows.</summary>
        [Test]
        public void MergesOnlyValidRowsFromTheRequestedTable()
        {
            const string english = "menu.play\tPlay\nsource.stage\tGarden\nlevel\tLevel {0} · {1}\nnext\tNext {0}\nscore\tScore";
            const string translated = "menu.play\t \r\nsource.stage\t庭園\r\nlevel\t{1}\\n第{0}面\r\nnext\t次 {1}";
            var text = new GameText("ja-JP", tag => tag == "en" ? english : tag == "ja" ? translated : null);
            Assert.That(text.Format("level", 2, text.FromSource("Garden")), Is.EqualTo("庭園\n第2面"));
            Assert.That(text.Format("next", "Garden"), Is.EqualTo("Next Garden"));
            Assert.That(text["menu.play"], Is.EqualTo("Play"));
            Assert.That(text["score"], Is.EqualTo("Score"));
            Assert.That(text.FromSource("New stage"), Is.EqualTo("New stage"));
            Assert.That(GameText.ValidTranslation("{0}", "{0} {"), Is.False);
            Assert.That(GameText.ValidTranslation("{0}", "missing"), Is.False);
        }

        /// <summary>Overrides must select both the translated reward and the regional number format.</summary>
        [TestCase("de-DE", "Perfektes Album  +10.000")]
        [TestCase("en-US", "PERFECT ALBUM  +10,000")]
        [TestCase("es-419", "Álbum perfecto +10,000")]
        [TestCase("pt-BR", "Álbum perfeito +10.000")]
        public void FormatsAlbumBonusForLaunchLanguage(string requested, string bonus)
        {
            var text = new GameText(requested, tag => File.ReadAllText(Path.Combine(DirectoryPath, tag + ".txt")));
            Assert.That(text.AlbumNotice, Is.EqualTo(bonus));
            Assert.That(text.Percent(.75), Does.Contain("75"));
        }

        /// <summary>Check symbol, direction and spacing independently of the editor’s language.</summary>
        [TestCase("fr", "85 %")]
        [TestCase("nb", "85 %")]
        [TestCase("tr", "%85")]
        [TestCase("en", "85%")]
        public void FormatsPercentageForLaunchLanguage(string tag, string expected)
        {
            var text = new GameText(tag, _ => null);
            Assert.That(text.Percent(.85).Replace('\u00a0', ' '), Is.EqualTo(expected));
        }

        /// <summary>Detects new boss and timeline names that would bypass translation in combat.</summary>
        [Test]
        public void AuthoredStageTextHasCatalogEntries()
        {
            var sources = File.ReadLines(Path.Combine(DirectoryPath, "en.txt"))
                .Where(row => row.StartsWith("source.", StringComparison.Ordinal))
                .Select(row => row.Split('\t')[1]).ToHashSet();
            var ids = UnityEditor.AssetDatabase.FindAssets("t:CampaignStage", new[] { "Assets/_Game/Levels" });
            Assert.That(ids, Is.Not.Empty);
            foreach (string id in ids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(id);
                var stage = UnityEditor.AssetDatabase.LoadAssetAtPath<CampaignStage>(path);
                var data = UnityEngine.JsonUtility.FromJson<GardenStageData>(stage.timeline.text);
                var titles = new[] { stage.title, stage.midBossTitle, stage.bossTitle }
                    .Concat(data.sections.Select(section => section.title))
                    .Concat(data.waves.Select(wave => wave.phaseTitle));
                foreach (string title in titles.Where(value => !string.IsNullOrEmpty(value)))
                    Assert.That(sources, Does.Contain(title), path);
            }
        }

        /// <summary>Checks every checked-in table for missing rows, duplicate IDs and invalid arguments.</summary>
        [Test]
        public void CatalogsMatchTheEnglishTemplate()
        {
            var english = File.ReadLines(Path.Combine(DirectoryPath, "en.txt")).Where(row => row.Length > 0)
                .Select(row => row.Split('\t')).ToDictionary(row => row[0], row => row[1]);
            Assert.That(english.Keys.Where(key => key.StartsWith("award.")),
                Is.EquivalentTo(CampaignClearLedger.Awards.Select(id => "award." + id)));
            string[] paths = Directory.GetFiles(DirectoryPath, "*.txt");
            Assert.That(paths.Select(Path.GetFileNameWithoutExtension), Is.EquivalentTo(GameText.Supported));
            foreach (string path in paths)
            {
                var keys = new HashSet<string>();
                foreach (string line in File.ReadLines(path))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] cells = line.Split('\t');
                    Assert.That(cells.Length, Is.EqualTo(2), line);
                    Assert.That(keys.Add(cells[0]), Is.True, line);
                    Assert.That(string.IsNullOrWhiteSpace(cells[1]), Is.False, path + " " + cells[0]);
                    if (cells[0].StartsWith("award."))
                        Assert.That(cells[1].Split(new[] { "  —  " }, StringSplitOptions.None), Has.Length.EqualTo(2), line);
                    Assert.That(GameText.ValidTranslation(english[cells[0]], cells[1]), Is.True, line);
                }
                Assert.That(keys, Is.EquivalentTo(english.Keys), path);
            }
        }
    }
}
