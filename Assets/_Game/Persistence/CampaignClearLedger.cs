using System;
using System.Collections.Generic;
using System.Linq;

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
        public string runId, stageId, difficulty, heroine;
        public int totalScore;
        public bool ranked;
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
        public const string HighTide = "high-tide", Campaign = "campaign-clear", OneCredit = "one-credit", Album = "perfect-album";
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public List<CampaignStageClear> clears = new();
        public List<string> unlocked = new();

        /// <summary>Records one stage clear for a campaign run and reports a newly earned First Light award.</summary>
        public bool Record(CampaignStageClear clear)
        {
            if (clear == null || !Guid.TryParseExact(clear.runId, "N", out _) ||
                string.IsNullOrEmpty(clear.stageId) || string.IsNullOrEmpty(clear.difficulty) ||
                clear.totalScore < 0 || clear.score < 0 || clear.ticks <= 0 || clear.enemiesDefeated < 0 || clear.hitsTaken < 0 || clear.rescues < 0 ||
                clear.grazes < 0 || clear.recordsCollected < 0 ||
                (clear.hasWeaponAccuracy && !clear.accuracy.IsValid()))
                throw new ArgumentException("Invalid campaign clear.", nameof(clear));
            if (clears.Exists(item => item.runId == clear.runId && item.stageId == clear.stageId)) return false;

            clears.Add(clear);
            bool first = !unlocked.Contains(FirstLight);
            Recognize(clear);
            return first && unlocked.Contains(FirstLight);
        }

        /// <summary>Derive achievements from older clear history without assuming one-credit eligibility.</summary>
        internal void RestoreAwards()
        {
            foreach (var clear in clears) Recognize(clear);
        }

        /// <summary>Keep achievement IDs stable across translated titles and repeat clears.</summary>
        private void Recognize(CampaignStageClear clear)
        {
            if (clear.stageId == "midnight-garden") Unlock(FirstLight);
            if (clear.stageId == "sky-ocean") Unlock(HighTide);
            if (clear.recordsCollected == 5) Unlock(Album);
            if (clear.stageId != "inside-the-prism") return;
            Unlock(Campaign);
            if (clear.ranked) Unlock(OneCredit);
        }

        /// <summary>Grant each local award only once.</summary>
        private void Unlock(string id)
        {
            if (!unlocked.Contains(id)) unlocked.Add(id);
        }

        /// <summary>List complete one-credit runs, preserving arrival order for equal scores.</summary>
        public CampaignStageClear[] Leaders(string difficulty) => clears
            .Where(c => c.ranked && c.stageId == "inside-the-prism" && c.difficulty == difficulty)
            .OrderByDescending(c => c.totalScore).Take(5).ToArray();

        /// <summary>Unranked clears still count toward personal stage records.</summary>
        public int? Best(string stage, string difficulty)
        {
            return clears.Where(c => c.stageId == stage && c.difficulty == difficulty).Max(c => (int?)c.score);
        }
    }
}
