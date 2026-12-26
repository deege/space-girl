using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;

namespace SpaceGirl.Tests
{
    /// <summary>Drive platform completions against disposable offline profiles without signing in.</summary>
    internal sealed class OnlineRecordsTests
    {
        private sealed class Service : IOnlinePlatform
        {
            public string Name => "Test";
            public string Player { get; set; } = "pilot";
            public bool CanPostScore { get; set; } = true;
            internal readonly List<(string key, int? score)> sent = new();
            internal Action<bool> reply;

            /// <inheritdoc/>
            public void Submit(string key, int? score, Action<bool> complete)
            {
                sent.Add((key, score));
                reply = complete;
            }

            /// <inheritdoc/>
            public void Pump() { }
            /// <inheritdoc/>
            public void Open(string board, Action<bool, (string, int)[]> complete) => complete(false, null);
            /// <inheritdoc/>
            public void Dispose() { }
        }

        private string profile;
        private EasySaveRunStore saves;
        private ArcadeScores arcade;
        private Service service;

        /// <summary>Keep verification data outside the real player's files.</summary>
        [SetUp]
        public void SetUp()
        {
            profile = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
            saves = new EasySaveRunStore(profile);
            arcade = new ArcadeScores(profile);
            service = new Service();
        }

        /// <summary>Remove only this fixture's disposable files.</summary>
        [TearDown]
        public void TearDown() => Directory.Delete(profile, true);

        /// <summary>Reopen on the same profile to simulate a new app session.</summary>
        private OnlineRecords Connect() => new OnlineRecords(profile, service, saves, arcade, CampaignClearLedger.StageIds.ToArray());

        /// <summary>Only ranked campaign results compete, even when an unranked run scored higher.</summary>
        [Test]
        public void SyncEligibleBestsAndAchievementsOnce()
        {
            foreach (int score in new[] { 12, 34, 56 })
                saves.RecordClear(new CampaignStageClear
                {
                    runId = Guid.NewGuid().ToString("N"), stageId = "inside-the-prism", totalScore = score,
                    difficulty = "Hard", ticks = 90, ranked = score < 56, hitsTaken = 1
                }, null);
            arcade.Post("boss-rush", "Normal", new ArcadeScore { points = 55 });
            arcade.Post("chrome-canyon", "Easy", new ArcadeScore { points = 85 });
            using (var sync = Connect())
            {
                service.Player = null;
                sync.Tick(0, true);
                service.Player = "pilot";
                sync.Tick(1, false);
                Assert.That(service.sent, Is.Empty);
                for (int second = 2; second < 22; second++)
                {
                    sync.Tick(second, true);
                    service.reply?.Invoke(true);
                }
            }
            Assert.That(service.sent.Where(x => x.score.HasValue).Select(x => (x.key, x.score.Value)),
                Is.EquivalentTo(new[] { ("score.campaign.hard", 34), ("score.boss-rush.normal", 55), ("score.chrome-canyon.easy", 85) }));
            Assert.That(service.sent.Where(x => !x.score.HasValue).Select(x => x.key),
                Is.EquivalentTo(saves.LoadLedger().unlocked.Select(id => "award." + id)));
            service.sent.Clear();
            using var again = Connect();
            again.Tick(1, true);
            Assert.That(service.sent, Is.Empty);
            arcade.Post("boss-rush", "Normal", new ArcadeScore { points = 123 });
            again.Changed();
            again.Tick(3, true);
            Assert.That(service.sent.Single().score, Is.EqualTo(123));
        }

        /// <summary>Rebuild the complete board queue after an offline restart and acknowledge each best once.</summary>
        [Test]
        public void OfflineRestartSubmitsEachBoardBestOnce()
        {
            var expected = new Dictionary<string, int>();
            service.Player = null;
            using (var offline = Connect())
            {
                foreach (string difficulty in OnlineRecords.Difficulties)
                foreach (string challenge in CampaignClearLedger.StageIds.Concat(new[] { "boss-rush", "campaign" }))
                {
                    int best = 100 + expected.Count;
                    expected.Add($"score.{challenge}.{difficulty.ToLowerInvariant()}", best);
                    foreach (int value in new[] { best - 2, best, best - 1 })
                    {
                        if (challenge == "campaign")
                            saves.RecordClear(new CampaignStageClear
                            {
                                runId = Guid.NewGuid().ToString("N"), stageId = "inside-the-prism", totalScore = value,
                                difficulty = difficulty, ticks = 120, ranked = true
                            }, null);
                        else arcade.Post(challenge, difficulty, new ArcadeScore { points = value });
                    }
                }
                offline.Tick(0, true);
                Assert.That(service.sent, Is.Empty);
            }
            service.Player = "pilot";
            using (var online = Connect())
            {
                for (int second = 0; second < 80; second++)
                {
                    online.Tick(second, true);
                    service.reply?.Invoke(true);
                }
            }
            using var restart = Connect();
            restart.Tick(0, true);
            Assert.That(expected.Count, Is.EqualTo(36));
            Assert.That(service.sent.Where(x => x.score.HasValue).Select(x => (x.key, x.score.Value)),
                Is.EquivalentTo(expected.Select(x => (x.Key, x.Value))));
        }

        /// <summary>Preserve local bests across failures, stale callbacks, cooldowns and account changes.</summary>
        [Test]
        public void TimeoutAndLateReplyCannotLoseAnImprovement()
        {
            arcade.Post("boss-rush", "Hard", new ArcadeScore { points = 1 });
            using var sync = Connect();
            service.CanPostScore = false;
            sync.Tick(0, true);
            Assert.That(service.sent, Is.Empty);
            service.CanPostScore = true;
            sync.Tick(1, true);
            var late = service.reply;
            arcade.Post("boss-rush", "Hard", new ArcadeScore { points = 5 });
            sync.Changed();
            sync.Tick(32, true);
            sync.Tick(65, true);
            late(true);
            service.reply(false);
            sync.Tick(126, true);
            Assert.That(service.sent.Select(x => x.score.Value), Is.EqualTo(new[] { 1, 5, 5 }));
            service.Player = "someone else";
            service.reply(true);
            sync.Tick(200, true);
            Assert.That(service.sent.Count, Is.EqualTo(3));
            service.Player = "pilot";
            using var again = Connect();
            again.Tick(0, true);
            Assert.That(service.sent.Count, Is.EqualTo(4));
        }

        /// <summary>Enumerates the keys requested by the campaign, arcade and achievement adapters.</summary>
        private static string[] CatalogKeys() =>
            CampaignClearLedger.StageIds.Concat(new[] { "boss-rush", "campaign" })
                .SelectMany(stage => OnlineRecords.Difficulties.Select(level => OnlineSettings.Board(stage, level)))
                .Concat(CampaignClearLedger.Awards.Select(id => "award." + id)).ToArray();

        /// <summary>Checks the actual worksheet against platform adapters without contacting a store.</summary>
        [Test, Explicit("Generate the worksheet with python3 Tools/Online/catalog.py first.")]
        public void WorksheetMatchesPlatformIds()
        {
            var config = OnlineSettings.Load();
            string bundle = string.IsNullOrEmpty(config.gameCenterBundle) ? "com.deege.ultravioletchrome" : config.gameCenterBundle;
            var google = config.googleIds.ToDictionary(item => item.key, item => item.id);
            var rows = File.ReadLines("Builds/Validation/Online/PlatformIDs.csv").Skip(1)
                .ToDictionary(row => row.Substring(0, row.IndexOf(',')));
            Assert.That(rows.Keys, Is.EquivalentTo(CatalogKeys()));
            foreach (var (key, row) in rows)
            {
                google.TryGetValue(key, out string id);
                string ids = $",{OnlineSettings.SteamName(key)},{OnlineSettings.AppleId(bundle, key)},{id},";
                Assert.That(row, Does.Contain(ids), key);
            }
        }

        /// <summary>Check generated Play Console IDs and the complete production board matrix.</summary>
        [Test]
        public void CatalogRejectsIncompleteOrDuplicateIds()
        {
            var keys = CatalogKeys();
            var config = new OnlineSettings { googleIds = keys.Select(key => new OnlineSettings.Mapping { key = key, id = "id-" + key }).ToArray() };
            Assert.That(config.GoogleMap(CampaignClearLedger.StageIds), Has.Count.EqualTo(76));
            config.googleIds[1].id = config.googleIds[0].id;
            Assert.Throws<InvalidDataException>(() => config.GoogleMap(CampaignClearLedger.StageIds));
            config.googleIds = config.googleIds.Skip(1).ToArray();
            Assert.Throws<InvalidDataException>(() => config.GoogleMap(CampaignClearLedger.StageIds));
        }

        /// <summary>Repeated Gradle exports must preserve unrelated manifest entries and install one dependency.</summary>
        [Test]
        public void AndroidExportIsRepeatable()
        {
            Directory.CreateDirectory(Path.Combine(profile, "src/main"));
            string manifest = Path.Combine(profile, "src/main/AndroidManifest.xml");
            File.WriteAllText(manifest, "<manifest><application><activity/></application></manifest>");
            string gradle = Path.Combine(profile, "build.gradle");
            File.WriteAllText(gradle, "apply plugin: 'com.android.library'");
            OnlineExport.Android(profile, "12345");
            OnlineExport.Android(profile, "12345");
            Assert.That(XDocument.Load(manifest).Descendants("meta-data").Count(), Is.EqualTo(1));
            Assert.That(XDocument.Load(manifest).Descendants("activity").Count(), Is.EqualTo(1));
            Assert.That(File.ReadAllLines(gradle).Count(line => line.Contains("play-services-games-v2")), Is.EqualTo(1));
            Assert.That(File.ReadAllText(Path.Combine(profile, "src/main/res/values/uc_game_services.xml")), Does.Contain("12345"));
        }
    }
}
