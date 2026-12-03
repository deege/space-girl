using System;
using System.Collections.Generic;

namespace SpaceGirl
{
    /// <summary>Confirmed totals for one completed campaign stage, keyed by run and authored stage ID.</summary>
    [Serializable]
    public sealed class CampaignStageClear
    {
        public string runId, stageId, difficulty;
        public int score;
        public long ticks, enemiesDefeated, hitsTaken, rescues;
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
                clear.score < 0 || clear.ticks <= 0 || clear.enemiesDefeated < 0 || clear.hitsTaken < 0 || clear.rescues < 0)
                throw new ArgumentException("Invalid campaign clear.", nameof(clear));
            if (clears.Exists(item => item.runId == clear.runId && item.stageId == clear.stageId)) return false;

            clears.Add(clear);
            if (clear.stageId != "midnight-garden" || unlocked.Contains(FirstLight)) return false;
            unlocked.Add(FirstLight);
            return true;
        }
    }
}
