using System;

namespace SpaceGirl
{
    /// <summary>A campaign stage entrance, stored independently of scenes, input and the storage backend.</summary>
    [Serializable]
    public sealed class RunCheckpoint
    {
        public const int CurrentVersion = 6;
        public int version;
        public string stageId;
        public string heroine;
        public int score, hearts, power, charges, kittens;
        public string chargeKind;
        public long ticks, enemiesDefeated, hitsTaken, rescues, grazes, recordsCollected;
        public bool missingHistory;
        public bool hasWeaponAccuracy;
        public WeaponAccuracy accuracy;
        public string runId;
        public bool recordsEligible;
        public bool ranked;
        public string difficulty = "Normal";
        public int reserve, groove;
        public int prismMask, consecutive;
    }

    /// <summary>Owns one local campaign checkpoint. A missing slot loads as null. Storage errors propagate to the host.</summary>
    public interface IRunSaveStore
    {
        /// <summary>Reads the last committed checkpoint.</summary>
        RunCheckpoint Load();

        /// <summary>Commits the complete next-stage entrance before the results screen offers Quit.</summary>
        void Save(RunCheckpoint checkpoint);

        /// <summary>Removes the completed campaign, including an already empty slot.</summary>
        void Clear();
    }

    /// <summary>Commits a local clear and campaign entrance as one transaction.</summary>
    public interface ICampaignProgressStore : IRunSaveStore
    {
        /// <summary>Atomically consumes the expected entrance's ranking and clear streak, rejecting stale menu snapshots.</summary>
        bool TryConsumeEntrance(string runId, string stageId, bool ranked, int consecutive);

        /// <summary>Records the first clear per run and stage. Returns true when First Light was awarded by this write.</summary>
        bool RecordClear(CampaignStageClear clear, RunCheckpoint next, CampaignFeats feats = null);

        /// <summary>Save non-clear achievements without advancing the checkpoint.</summary>
        void RecordAttempt(CampaignStageClear attempt, CampaignFeats feats);

        /// <summary>Reads the committed clear history and local awards, including after the checkpoint is cleared.</summary>
        CampaignClearLedger LoadLedger();
    }
}
