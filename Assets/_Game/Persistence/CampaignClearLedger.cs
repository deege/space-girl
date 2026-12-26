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

    /// <summary>Stage totals saved for clears and used transiently to award achievements on unfinished attempts.</summary>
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

    /// <summary>Evidence from the live attempt. Older clear records lack these observations.</summary>
    public sealed class CampaignFeats
    {
        // One bit per PrismKind in the persisted order: Power, amber, cyan, violet, obsidian.
        internal const int Obsidian = 1 << 4, FullSpectrum = (Obsidian << 1) - 1;
        public int prismMask, peakKittens, finalKittens, consecutive;
        public bool maxPower, remix, amplified, maxGroove, usedSpecial, bossNoSpecial, bossNoHit;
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
        public List<string> perfectStages = new();

        /// <summary>Ordered stage IDs shared with the platform leaderboard catalog.</summary>
        public static IReadOnlyList<string> StageIds => Array.AsReadOnly(Stages);

        private const string Finale = "inside-the-prism";
        private static readonly string[] Stages =
        {
            "midnight-garden", "chrome-canyon", "balloon-race", "sky-ocean", "electric-city",
            "pinball-paradise", "haunted-drive-in", "saturn-disco", "sun-factory", Finale
        };

        /// <summary>Stable menu order. The first ten IDs correspond to the campaign stages.</summary>
        public static readonly IReadOnlyList<string> Awards = Array.AsReadOnly(new[]
        {
            FirstLight, "heavy-metal", "up-and-away", HighTide, "electric-avenue", "pinball-wizard",
            "thriller", "saturday-night", "here-comes-the-sun", Campaign, "sold-out", "stadium-rock",
            "glam-rock", "disco-queen", "space-racer", "turn-it-up", "remix", "amplified", "black-magic",
            "full-spectrum", "gold-record", "million-seller", "groove", "close-call", "pussycat",
            "harmony", "band", "first-pressing", Album, "discography", "acoustic", "no-bass", "solo",
            "extended-mix", "b-side", "untouchable", "scratch-free", OneCredit, "live-uncut", "platinum"
        });

        /// <summary>Keep the first score per stage but let a retry satisfy new challenges.</summary>
        public bool Record(CampaignStageClear clear, CampaignFeats feats = null)
        {
            if (clear == null || !Guid.TryParseExact(clear.runId, "N", out _) ||
                string.IsNullOrEmpty(clear.stageId) || string.IsNullOrEmpty(clear.difficulty) ||
                clear.totalScore < 0 || clear.score < 0 || clear.ticks <= 0 || clear.enemiesDefeated < 0 || clear.hitsTaken < 0 || clear.rescues < 0 ||
                clear.grazes < 0 || clear.recordsCollected < 0 ||
                (clear.hasWeaponAccuracy && !clear.accuracy.IsValid()))
                throw new ArgumentException("Invalid campaign clear.", nameof(clear));

            if (!clears.Exists(item => item.runId == clear.runId && item.stageId == clear.stageId))
                clears.Add(clear);
            bool first = !unlocked.Contains(FirstLight);
            Recognize(clear, feats);
            if (feats != null)
            {
                if (feats.finalKittens == 3) Unlock("band");
                if (!feats.usedSpecial) Unlock("acoustic");
                if (feats.peakKittens == 0) Unlock("solo");
                if (feats.consecutive >= 3) Unlock("extended-mix");
            }
            return first && unlocked.Contains(FirstLight);
        }

        /// <summary>Credit events even when the player later loses or leaves the stage.</summary>
        internal void RecognizeAttempt(CampaignStageClear attempt, CampaignFeats feats)
        {
            if (attempt.totalScore >= 100000) Unlock("gold-record");
            if (attempt.totalScore >= 1000000) Unlock("million-seller");
            if (attempt.grazes >= 50) Unlock("close-call");
            if (attempt.rescues > 0) Unlock("pussycat");
            if (attempt.recordsCollected > 0) Unlock("first-pressing");
            if (feats == null) return;
            if (feats.maxPower) Unlock("turn-it-up");
            if (feats.remix) Unlock("remix");
            if (feats.amplified) Unlock("amplified");
            if ((feats.prismMask & CampaignFeats.Obsidian) != 0) Unlock("black-magic");
            if (feats.prismMask == CampaignFeats.FullSpectrum) Unlock("full-spectrum");
            if (feats.maxGroove) Unlock("groove");
            if (feats.peakKittens == 3) Unlock("harmony");
            if (feats.bossNoSpecial) Unlock("b-side");
            if (feats.bossNoHit) Unlock("untouchable");
        }

        /// <summary>Backfill only milestones supported by saved clear history.</summary>
        internal void RestoreAwards()
        {
            perfectStages ??= new List<string>();
            foreach (var clear in clears) Recognize(clear);
        }

        /// <summary>Count distinct albums across campaigns and stack difficulty and heroine awards.</summary>
        private void Recognize(CampaignStageClear clear, CampaignFeats feats = null)
        {
            int index = Array.IndexOf(Stages, clear.stageId);
            if (index < 0) return;
            Unlock(Awards[index]);
            RecognizeAttempt(clear, feats);
            if (clear.recordsCollected == 5)
            {
                Unlock(Album);
                if (!perfectStages.Contains(clear.stageId)) perfectStages.Add(clear.stageId);
                if (Stages.All(perfectStages.Contains)) Unlock("discography");
            }
            if (clear.hitsTaken == 0) Unlock("scratch-free");
            if (clear.hasWeaponAccuracy && clear.accuracy.bombsFired == 0) Unlock("no-bass");
            if (clear.stageId != Finale) return;
            if (clear.difficulty is "Normal" or "Hard") Unlock("sold-out");
            if (clear.difficulty == "Hard") Unlock("stadium-rock");
            if (clear.heroine == "GlamRock") Unlock("glam-rock");
            if (clear.heroine == "DiscoQueen") Unlock("disco-queen");
            if (clear.heroine == "SpaceRacer") Unlock("space-racer");
            if (!clear.ranked) return;
            Unlock(OneCredit);
            Unlock("extended-mix");
            if (clear.difficulty == "Hard") Unlock("live-uncut");
        }

        /// <summary>Ignore unknown legacy IDs when checking completion.</summary>
        private void Unlock(string id)
        {
            if (unlocked.Contains(id)) return;
            unlocked.Add(id);
            if (unlocked.Count >= Awards.Count - 1 && !unlocked.Contains("platinum") &&
                Awards.Take(Awards.Count - 1).All(unlocked.Contains)) unlocked.Add("platinum");
        }

        /// <summary>List complete one-credit runs, preserving arrival order for equal scores.</summary>
        public CampaignStageClear[] Leaders(string difficulty) => clears
            .Where(c => c.ranked && c.stageId == Finale && c.difficulty == difficulty)
            .OrderByDescending(c => c.totalScore).Take(5).ToArray();

        /// <summary>Unranked clears still count toward personal stage records.</summary>
        public int? Best(string stage, string difficulty)
        {
            return clears.Where(c => c.stageId == stage && c.difficulty == difficulty).Max(c => (int?)c.score);
        }
    }
}
