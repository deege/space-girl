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

        /// <summary>An interrupted staging write cannot replace the last complete entrance.</summary>
        [Test]
        public void IncompleteWriteLeavesCommittedSlotReadable()
        {
            var store = new EasySaveRunStore(directory);
            store.Save(StageEntry.Starter.Checkpoint("chrome-canyon"));
            File.WriteAllText(Path.Combine(directory, "Campaign.es3.partial.pending"), "{");
            Assert.That(StageEntry.TryRestore(new EasySaveRunStore(directory).Load(), out _), Is.True);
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
            Assert.That(completed.LoadLedger().unlocked, Is.EqualTo(new[] { CampaignClearLedger.FirstLight, CampaignClearLedger.Campaign }));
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
                CampaignClearLedger.OneCredit, CampaignClearLedger.Album }));
        }

        /// <summary>Creates one confirmed clear for the persistence test's run.</summary>
        private static CampaignStageClear Clear(CampaignRunIdentity identity, string stageId, int score) =>
            new CampaignStageClear { runId = identity.Id, stageId = stageId, difficulty = "Normal", score = score, ticks = 60 };
    }
}
