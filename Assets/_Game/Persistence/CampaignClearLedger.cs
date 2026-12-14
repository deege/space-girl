using System;
using System.Collections.Generic;

namespace SpaceGirl
{
    /// <summary>Counts discharges and discharges that damaged at least one enemy, per starter weapon.</summary>
    [Serializable]
    public struct WeaponAccuracy
    {
        public long fireFired, fireHits, bombsFired, bombHits;

        /// <summary>Checks that each accuracy numerator is within its discharge count.</summary>
        public bool IsValid() => fireHits >= 0 && fireHits <= fireFired && bombHits >= 0 && bombHits <= bombsFired;

        /// <summary>Combines two sets of discharges before calculating campaign percentages.</summary>
        public WeaponAccuracy Plus(WeaponAccuracy other) => new WeaponAccuracy
        {
            fireFired = fireFired + other.fireFired, fireHits = fireHits + other.fireHits,
            bombsFired = bombsFired + other.bombsFired, bombHits = bombHits + other.bombHits
        };
    }

    /// <summary>Confirmed totals for one completed campaign stage, keyed by run and authored stage ID.</summary>
    [Serializable]
    public sealed class CampaignStageClear
    {
        public string runId, stageId, difficulty;
        public int score;
        public long ticks, enemiesDefeated, hitsTaken, rescues, grazes, recordsCollected;
        public bool hasWeaponAccuracy;
        public WeaponAccuracy accuracy;
    }

    /// <summary>Versioned local clear history and the achievements derived from it.</summary>
    [Serializable]
    public sealed class CampaignClearLedger
    {
        public const string FirstLight = "first-light";
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public List<CampaignStageClear> clears = new();
        public List<string> unlocked = new();

        /// <summary>Records one stage clear for a campaign run and reports a newly earned First Light award.</summary>
        public bool Record(CampaignStageClear clear)
        {
            if (clear == null || !Guid.TryParseExact(clear.runId, "N", out _) ||
                string.IsNullOrEmpty(clear.stageId) || string.IsNullOrEmpty(clear.difficulty) ||
                clear.score < 0 || clear.ticks <= 0 || clear.enemiesDefeated < 0 || clear.hitsTaken < 0 || clear.rescues < 0 ||
                clear.grazes < 0 || clear.recordsCollected < 0 ||
                (clear.hasWeaponAccuracy && !clear.accuracy.IsValid()))
                throw new ArgumentException("Invalid campaign clear.", nameof(clear));
            if (clears.Exists(item => item.runId == clear.runId && item.stageId == clear.stageId)) return false;

            clears.Add(clear);
            if (clear.stageId != "midnight-garden" || unlocked.Contains(FirstLight)) return false;
            unlocked.Add(FirstLight);
            return true;
        }
    }
}
