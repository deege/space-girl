using System;

namespace SpaceGirl
{
    /// <summary>A campaign stage entrance, stored independently of scenes, input and the storage backend.</summary>
    [Serializable]
    public sealed class RunCheckpoint
    {
        public const int CurrentVersion = 2;
        public int version;
        public string stageId;
        public int score, hearts, power, charges, kittens;
        public string chargeKind;
        public long ticks, enemiesDefeated, hitsTaken, rescues;
        public bool missingHistory;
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
}
