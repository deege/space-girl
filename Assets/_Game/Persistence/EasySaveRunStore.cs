using System;
using System.IO;

namespace SpaceGirl
{
    /// <summary>Stores campaign entrance and clear history together with Easy Save 3.</summary>
    public sealed class EasySaveRunStore : ICampaignProgressStore
    {
        private const string Key = "stageEntrance";
        private const string LedgerKey = "campaignClearLedger";
        private static readonly CampaignClearLedger MissingLedger = new();
        private readonly string path;
        private readonly ES3Settings settings;

        /// <summary>Uses the same slot on each launch for a given profile directory.</summary>
        public EasySaveRunStore(string directory)
        {
            path = Path.Combine(directory, "Campaign.es3");
            settings = new ES3Settings(ES3.Location.File);
        }

        /// <inheritdoc/>
        public RunCheckpoint Load()
        {
            if (!File.Exists(path)) return null;
            using var lease = OpenSlot();
            return ReadCheckpoint();
        }

        /// <inheritdoc/>
        public bool TryConsumeEntrance(string runId, string stageId, bool ranked, int consecutive)
        {
            using var lease = OpenSlot();
            var saved = ReadCheckpoint();
            if (saved == null || !saved.recordsEligible || saved.runId != runId || saved.stageId != stageId ||
                saved.ranked != ranked || saved.consecutive != consecutive || (!ranked && consecutive == 0)) return false;
            saved.ranked = false;
            saved.consecutive = 0;
            Publish(saved, ReadLedger());
            return true;
        }

        /// <inheritdoc/>
        public void Save(RunCheckpoint checkpoint)
        {
            if (checkpoint == null) throw new ArgumentNullException(nameof(checkpoint));
            using var lease = OpenSlot();
            Publish(checkpoint, ReadLedger());
        }

        /// <inheritdoc/>
        public void Clear()
        {
            using var lease = OpenSlot();
            Publish(null, ReadLedger());
        }

        /// <inheritdoc/>
        public CampaignClearLedger LoadLedger()
        {
            if (!File.Exists(path)) return new CampaignClearLedger();
            using var lease = OpenSlot();
            return ReadLedger() ?? new CampaignClearLedger();
        }

        /// <inheritdoc/>
        public bool RecordClear(CampaignStageClear clear, RunCheckpoint next, CampaignFeats feats = null)
        {
            if (next != null && (clear == null || !next.recordsEligible || next.runId != clear.runId))
                throw new ArgumentException("Checkpoint belongs to a different campaign.", nameof(next));
            using var lease = OpenSlot();
            var ledger = ReadLedger() ?? new CampaignClearLedger();
            bool unlocked = ledger.Record(clear, feats);
            Publish(next, ledger);
            return unlocked;
        }

        /// <inheritdoc/>
        public void RecordAttempt(CampaignStageClear attempt, CampaignFeats feats)
        {
            using var lease = OpenSlot();
            var ledger = ReadLedger() ?? new CampaignClearLedger();
            int before = ledger.unlocked.Count;
            ledger.RecognizeAttempt(attempt, feats);
            var saved = ReadCheckpoint();
            bool changed = before != ledger.unlocked.Count;
            if (saved != null && saved.runId == attempt.runId && feats != null)
            {
                int merged = saved.prismMask | feats.prismMask;
                changed |= merged != saved.prismMask;
                saved.prismMask = merged;
            }
            if (changed) Publish(saved, ledger);
        }

        /// <summary>Serializes local readers and writers so two players cannot overwrite one another's clear history.</summary>
        private FileStream OpenSlot()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            return new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }

        /// <summary>Reads the optional entrance while the caller holds the slot lease.</summary>
        private RunCheckpoint ReadCheckpoint() => ES3.Load<RunCheckpoint>(Key, path, null, settings);

        /// <summary>Loads the archive before replacing the slot, preserving an unsupported archive on disk.</summary>
        private CampaignClearLedger ReadLedger()
        {
            var ledger = ES3.Load(LedgerKey, path, MissingLedger, settings);
            if (ReferenceEquals(ledger, MissingLedger)) return null;
            if (ledger == null || ledger.version != CampaignClearLedger.CurrentVersion ||
                ledger.clears == null || ledger.unlocked == null)
                throw new InvalidDataException("Unsupported campaign clear history.");
            ledger.RestoreAwards();
            return ledger;
        }

        /// <summary>Publishes the complete slot with one same-volume replacement.</summary>
        private void Publish(RunCheckpoint checkpoint, CampaignClearLedger ledger)
        {
            if (checkpoint == null && ledger == null)
            {
                File.Delete(path);
                return;
            }
            string pending = path + "." + Guid.NewGuid().ToString("N") + ".pending";
            try
            {
                if (checkpoint != null) ES3.Save(Key, checkpoint, pending, settings);
                if (ledger != null) ES3.Save(LedgerKey, ledger, pending, settings);
                if (File.Exists(path)) File.Replace(pending, path, null);
                else File.Move(pending, path);
            }
            finally
            {
                File.Delete(pending);
                File.Delete(pending + ".tmp");
            }
        }
    }
}
