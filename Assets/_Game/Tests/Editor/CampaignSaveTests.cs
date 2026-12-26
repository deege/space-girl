using System;
using System.IO;
using NUnit.Framework;

namespace SpaceGirl.Tests
{
    internal sealed class CampaignSaveTests
    {
        private string directory;

        /// <summary>Creates a private save directory for each disk test.</summary>
        [SetUp]
        public void CreateSlot() => directory = Path.Combine(Path.GetTempPath(), "SpaceGirl-" + Guid.NewGuid().ToString("N"));

        /// <summary>Removes only the private directory created by this test.</summary>
        [TearDown]
        public void RemoveSlot()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        /// <summary>Only the first matching launch can spend a ranked stage entrance and its clear streak.</summary>
        [Test]
        public void OnlyMatchingEntranceCanBeConsumedOnce()
        {
            var first = new EasySaveRunStore(directory);
            var second = new EasySaveRunStore(directory);
            var checkpoint = StageEntry.Starter.Checkpoint("chrome-canyon");
            string id = checkpoint.runId = Guid.NewGuid().ToString("N");
            checkpoint.ranked = checkpoint.recordsEligible = true;
            checkpoint.consecutive = 1;
            first.Save(checkpoint);
            Assert.That(second.TryConsumeEntrance(id, "sky-ocean", true, 1), Is.False);
            Assert.That(second.TryConsumeEntrance(Guid.NewGuid().ToString("N"), "chrome-canyon", true, 1), Is.False);
            Assert.That(first.TryConsumeEntrance(id, "chrome-canyon", true, 1), Is.True);
            Assert.That(second.TryConsumeEntrance(id, "chrome-canyon", true, 1), Is.False);
            Assert.That(second.Load().consecutive, Is.Zero);
            Assert.That(second.Load().ranked, Is.False);
        }

        /// <summary>Reopens the ES3 file with a new adapter and verifies replacement, loadout and deletion.</summary>
        [Test]
        public void EasySaveReopensCompleteStageEntrance()
        {
            IRunSaveStore first = new EasySaveRunStore(directory);
            Assert.That(first.Load(), Is.Null);
            first.Save(StageEntry.Starter.Checkpoint("chrome-canyon"));
            var record = first.Load();
            record.hearts = 2;
            record.score = 7450;
            record.power = 3;
            record.chargeKind = "Groundwave";
            record.charges = 3;
            record.kittens = 1;
            record.ticks = 16094;
            record.enemiesDefeated = 18;
            record.hitsTaken = record.rescues = 1;
            record.grazes = 12;
            record.recordsCollected = 4;
            record.accuracy = new WeaponAccuracy { fireFired = 12, fireHits = 8, bombsFired = 3, bombHits = 1 };
            first.Save(record);
            IRunSaveStore reopened = new EasySaveRunStore(directory);
            var saved = reopened.Load();
            Assert.That(saved.stageId, Is.EqualTo("chrome-canyon"));
            Assert.That(StageEntry.TryRestore(saved, out var entry), Is.True);
            Assert.That((entry.Score, entry.Hearts, entry.Power, entry.ChargeKind, entry.Charges, entry.Kittens),
                Is.EqualTo((7450, 2, 3, (PrismKind?)PrismKind.Groundwave, 3, 1)));
            Assert.That(entry.History.Value, Is.EqualTo(new FlightStats(16094, 18, 1, 1, record.accuracy, 12, 4)));
            reopened.Clear();
            reopened.Clear();
            Assert.That(first.Load(), Is.Null);
        }

        /// <summary>A version-one save still resumes with its score and identifies unavailable historical counters.</summary>
        [Test]
        public void LegacyCheckpointRetainsScoreWithoutInventingTotals()
        {
            var record = StageEntry.Starter.Checkpoint("chrome-canyon");
            record.version = 1;
            record.score = 7450;
            Assert.That(StageEntry.TryRestore(record, out var entry), Is.True);
            Assert.That(entry.Score, Is.EqualTo(7450));
            Assert.That(entry.History, Is.Null);
            Assert.That(entry.Checkpoint("next").missingHistory, Is.True);
        }

        /// <summary>Preserves prior flight totals, leaving campaign accuracy unavailable when earlier stages predate it.</summary>
        [Test]
        public void VersionThreeCheckpointLeavesEarlierAccuracyUnknown()
        {
            var record = StageEntry.Starter.Checkpoint("chrome-canyon");
            record.version = 3;
            record.ticks = 600;
            Assert.That(StageEntry.TryRestore(record, out var entry), Is.True);
            var level = new FlightStats(300, 1, 0, 0, new WeaponAccuracy { fireFired = 2, fireHits = 1 });
            var campaign = entry.History.Value.Plus(level);
            Assert.That(campaign.Ticks, Is.EqualTo(900));
            Assert.That(campaign.Accuracy, Is.Null);
        }

        /// <summary>An orphaned pending file is ignored when loading an existing campaign entrance.</summary>
        [Test]
        public void LoadIgnoresOrphanedPendingFile()
        {
            var store = new EasySaveRunStore(directory);
            store.Save(StageEntry.Starter.Checkpoint("chrome-canyon"));
            File.WriteAllText(Path.Combine(directory, "Campaign.es3.partial.pending"), "{");
            var restored = new EasySaveRunStore(directory).Load();
            Assert.That(restored.stageId, Is.EqualTo("chrome-canyon"));
            Assert.That(StageEntry.TryRestore(restored, out _), Is.True);
        }

        /// <summary>Rejects versions and charge combinations the campaign cannot restore accurately.</summary>
        [TestCase(RunCheckpoint.CurrentVersion + 1, null, 0)]
        [TestCase(1, "FuturePrism", 1)]
        [TestCase(1, "Groundwave", 0)]
        [TestCase(1, "Groundwave", 4)]
        [TestCase(1, null, 2)]
        public void BadCheckpointIsUnavailable(int version, string kind, int charges)
        {
            var record = StageEntry.Starter.Checkpoint("chrome-canyon");
            record.version = version;
            record.chargeKind = kind;
            record.charges = charges;
            Assert.That(StageEntry.TryRestore(record, out _), Is.False);
        }

        /// <summary>Reopens the checkpoint, retries a clear, finishes, and retains a single offline First Light award.</summary>
        [Test]
        public void RecordedClearsSurviveResumeAndFinalCheckpointRemoval()
        {
            var identity = CampaignRunIdentity.Start(false);
            var store = new EasySaveRunStore(directory);
            var entrance = StageEntry.Starter.Checkpoint("chrome-canyon");
            entrance.runId = identity.Id;
            entrance.recordsEligible = true;
            var garden = Clear(identity, "midnight-garden", 900);
            garden.hasWeaponAccuracy = true;
            garden.accuracy = new WeaponAccuracy { fireFired = 176, fireHits = 91, bombsFired = 30, bombHits = 2 };
            Assert.That(store.RecordClear(garden, entrance), Is.True);

            var reopened = new EasySaveRunStore(directory);
            var restored = CampaignRunIdentity.Resume(reopened.Load(), false);
            Assert.That((restored.Id, restored.Eligible), Is.EqualTo((identity.Id, true)));
            Assert.That(reopened.RecordClear(Clear(restored, "midnight-garden", 1000), entrance), Is.False);
            Assert.That(reopened.LoadLedger().clears[0].score, Is.EqualTo(900));
            Assert.That(reopened.LoadLedger().clears[0].hasWeaponAccuracy, Is.True);
            Assert.That(reopened.LoadLedger().clears[0].accuracy, Is.EqualTo(garden.accuracy));
            Assert.That(reopened.RecordClear(Clear(restored, "inside-the-prism", 6000), null), Is.False);

            var completed = new EasySaveRunStore(directory);
            Assert.That(completed.Load(), Is.Null);
            Assert.That(completed.LoadLedger().clears.Count, Is.EqualTo(2));
            Assert.That(completed.LoadLedger().unlocked, Is.EquivalentTo(new[] { CampaignClearLedger.FirstLight,
                CampaignClearLedger.Campaign, "scratch-free", "sold-out" }));
            Assert.That(completed.RecordClear(Clear(CampaignRunIdentity.Start(false), "midnight-garden", 950), null), Is.False);
            Assert.That(completed.LoadLedger().clears.Count, Is.EqualTo(3));
        }

        /// <summary>Excludes replay-origin, replay-resumed, and legacy saves from local clear records.</summary>
        [Test]
        public void ReplayAndLegacyEligibilityCannotBeRestoredAsLive()
        {
            var live = CampaignRunIdentity.Start(false);
            var saved = StageEntry.Starter.Checkpoint("chrome-canyon");
            saved.runId = live.Id;
            saved.recordsEligible = true;
            Assert.That(CampaignRunIdentity.Start(true).Eligible, Is.False);
            Assert.That(CampaignRunIdentity.Resume(saved, true).Eligible, Is.False);
            saved.recordsEligible = false;
            Assert.That(CampaignRunIdentity.Resume(saved, false).Eligible, Is.False);
            saved.version = 2;
            saved.recordsEligible = true;
            Assert.That(CampaignRunIdentity.Resume(saved, false).Eligible, Is.False);
            Assert.That(StageEntry.TryRestore(saved, out _), Is.True);
        }

        /// <summary>Arcade totals survive relaunch without overwriting the other mode or another difficulty.</summary>
        [Test]
        public void ArcadeBoardsAreIndependent()
        {
            var scores = new ArcadeScores(directory);
            foreach (string key in new[] { "boss-rush", "chrome-canyon", "midnight-garden" })
                foreach (string level in new[] { "Easy", "Normal", "Hard" })
                    foreach (int points in new[] { 300, 500, 200, 400, 100, 600 })
                        scores.Post(key, level, new ArcadeScore { heroine = "SpaceRacer", points = points, cleared = true });
            var reopened = new ArcadeScores(directory);
            reopened.Post("boss-rush", "Easy", new ArcadeScore { heroine = "GlamRock", points = 700 });
            Assert.That(reopened.Read("boss-rush", "Easy")[0].points, Is.EqualTo(700));
            Assert.That(reopened.Read("boss-rush", "Normal")[0].points, Is.EqualTo(600));
            Assert.That(reopened.Read("midnight-garden", "Easy")[0].points, Is.EqualTo(600));
            Assert.That(Array.ConvertAll(reopened.Read("chrome-canyon", "Hard"), s => s.points),
                Is.EqualTo(new[] { 600, 500, 400, 300, 200 }));
            Assert.That(File.Exists(Path.Combine(directory, "Campaign.es3")), Is.False);
        }

        /// <summary>Keep retries in personal bests, segregate ranked scores and award milestones only once.</summary>
        [Test]
        public void RecordsSurviveReloadAndRespectEligibility()
        {
            var store = new EasySaveRunStore(directory);
            foreach (int score in new[] { 400, 700, 600, 550, 300, 200, 900, 800 })
            {
                var clear = Clear(CampaignRunIdentity.Start(false), "inside-the-prism", score);
                clear.totalScore = score * 10;
                clear.ranked = score != 900;
                clear.heroine = nameof(Heroine.SpaceRacer);
                clear.difficulty = score == 800 ? "Hard" : "Normal";
                clear.recordsCollected = 5;
                store.RecordClear(clear, null);
                store.RecordClear(clear, null);
            }
            var ledger = new EasySaveRunStore(directory).LoadLedger();
            Assert.That(ledger.clears.Count, Is.EqualTo(8));
            Assert.That(ledger.Best("inside-the-prism", "Normal"), Is.EqualTo(900));
            Assert.That(Array.ConvertAll(ledger.Leaders("Normal"), item => item.totalScore),
                Is.EqualTo(new[] { 7000, 6000, 5500, 4000, 3000 }));
            Assert.That(ledger.Leaders("Hard")[0].totalScore, Is.EqualTo(8000));
            Assert.That(ledger.Leaders("Easy"), Is.Empty);
            Assert.That(ledger.unlocked, Is.EquivalentTo(new[] { CampaignClearLedger.Campaign,
                CampaignClearLedger.OneCredit, CampaignClearLedger.Album, "sold-out", "stadium-rock",
                "space-racer", "first-pressing", "scratch-free", "live-uncut", "extended-mix" }));
        }

        /// <summary>Prove the complete catalog is attainable across runs, with Platinum awarded last.</summary>
        [Test]
        public void AllFortyAwardsSurviveReload()
        {
            var store = new EasySaveRunStore(directory);
            string[] stages = { "midnight-garden", "chrome-canyon", "balloon-race", "sky-ocean", "electric-city",
                "pinball-paradise", "haunted-drive-in", "saturn-disco", "sun-factory", "inside-the-prism" };
            foreach (string stage in stages)
            {
                var clear = Clear(CampaignRunIdentity.Start(false), stage, 100000);
                clear.recordsCollected = 5;
                clear.hasWeaponAccuracy = true;
                clear.heroine = "GlamRock";
                store.RecordClear(clear, null, new CampaignFeats());
            }
            var finale = Clear(CampaignRunIdentity.Start(false), "inside-the-prism", 500000);
            finale.heroine = "DiscoQueen";
            finale.difficulty = "Hard";
            finale.ranked = true;
            finale.totalScore = 1000000;
            finale.grazes = 50;
            finale.rescues = 3;
            store.RecordClear(finale, null, new CampaignFeats
            {
                maxPower = true, maxGroove = true, amplified = true, remix = true, prismMask = 31,
                peakKittens = 3, finalKittens = 3, usedSpecial = true, consecutive = 3,
                bossNoHit = true, bossNoSpecial = true
            });
            var ledger = store.LoadLedger();
            Assert.That(ledger.unlocked, Has.Count.EqualTo(38));
            Assert.That(ledger.unlocked, Does.Not.Contain("platinum"));
            var racer = Clear(CampaignRunIdentity.Start(false), "inside-the-prism", 50000);
            racer.heroine = "SpaceRacer";
            store.RecordClear(racer, null);
            ledger = new EasySaveRunStore(directory).LoadLedger();
            Assert.That(ledger.unlocked, Is.EquivalentTo(CampaignClearLedger.Awards));
            Assert.That(ledger.unlocked, Has.Count.EqualTo(40));
            Assert.That(ledger.unlocked[^1], Is.EqualTo("platinum"));
        }

        /// <summary>A failed stage can earn pickups but never a stage clear, a streak or a clean flight.</summary>
        [Test]
        public void PartialAttemptPreservesEntranceAndOnlyGrantsConfirmedFeats()
        {
            var store = new EasySaveRunStore(directory);
            var identity = CampaignRunIdentity.Start(false);
            var entrance = StageEntry.Starter.Checkpoint("chrome-canyon");
            entrance.runId = identity.Id;
            entrance.recordsEligible = true;
            store.Save(entrance);
            var attempt = Clear(identity, "chrome-canyon", 500);
            attempt.recordsCollected = 5;
            attempt.grazes = 49;
            attempt.totalScore = 99999;
            var feats = new CampaignFeats { prismMask = 15, peakKittens = 3, consecutive = 2 };
            store.RecordAttempt(attempt, feats);
            Assert.That(store.LoadLedger().clears, Is.Empty);
            Assert.That(store.LoadLedger().unlocked, Is.EquivalentTo(new[] { "first-pressing", "harmony" }));
            Assert.That(store.Load().prismMask, Is.EqualTo(15));
            Assert.That(store.Load().stageId, Is.EqualTo("chrome-canyon"));
            feats.usedSpecial = true;
            attempt.hitsTaken = 1;
            store.RecordClear(attempt, null, feats);
            Assert.That(store.LoadLedger().unlocked, Is.EquivalentTo(new[]
                { "first-pressing", "harmony", "heavy-metal", "perfect-album" }));
        }

        /// <summary>A better retry can add an album without overwriting the first score or counting a stage twice.</summary>
        [Test]
        public void RetryCanImproveTheCollectionIndependentlyOfTheFirstClear()
        {
            var store = new EasySaveRunStore(directory);
            var identity = CampaignRunIdentity.Start(false);
            store.RecordClear(Clear(identity, "midnight-garden", 200), null);
            var retry = Clear(identity, "midnight-garden", 300);
            retry.recordsCollected = 5;
            store.RecordClear(retry, null);
            store.RecordClear(retry, null);
            var ledger = store.LoadLedger();
            Assert.That(ledger.clears, Has.Count.EqualTo(1));
            Assert.That(ledger.clears[0].score, Is.EqualTo(200));
            Assert.That(ledger.perfectStages, Is.EqualTo(new[] { "midnight-garden" }));
            Assert.That(ledger.unlocked, Does.Contain(CampaignClearLedger.Album));
            Assert.That(ledger.unlocked, Does.Not.Contain("discography"));
        }

        /// <summary>Creates one confirmed clear for the persistence test's run.</summary>
        private static CampaignStageClear Clear(CampaignRunIdentity identity, string stageId, int score) =>
            new CampaignStageClear { runId = identity.Id, stageId = stageId, difficulty = "Normal", score = score, ticks = 60 };
    }
}
