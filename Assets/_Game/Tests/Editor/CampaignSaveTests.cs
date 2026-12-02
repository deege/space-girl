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
            record.charges = 2;
            record.kittens = 1;
            record.ticks = 16094;
            record.enemiesDefeated = 18;
            record.hitsTaken = record.rescues = 1;
            first.Save(record);
            IRunSaveStore reopened = new EasySaveRunStore(directory);
            var saved = reopened.Load();
            Assert.That(saved.stageId, Is.EqualTo("chrome-canyon"));
            Assert.That(StageEntry.TryRestore(saved, out var entry), Is.True);
            Assert.That((entry.Score, entry.Hearts, entry.Power, entry.ChargeKind, entry.Charges, entry.Kittens),
                Is.EqualTo((7450, 2, 3, (PrismKind?)PrismKind.Groundwave, 2, 1)));
            Assert.That(entry.History.Value, Is.EqualTo(new FlightStats(16094, 18, 1, 1)));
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
        [TestCase(3, null, 0)]
        [TestCase(1, "FuturePrism", 1)]
        [TestCase(1, "Groundwave", 0)]
        [TestCase(1, null, 2)]
        public void BadCheckpointIsUnavailable(int version, string kind, int charges)
        {
            var record = StageEntry.Starter.Checkpoint("chrome-canyon");
            record.version = version;
            record.chargeKind = kind;
            record.charges = charges;
            Assert.That(StageEntry.TryRestore(record, out _), Is.False);
        }
    }
}
