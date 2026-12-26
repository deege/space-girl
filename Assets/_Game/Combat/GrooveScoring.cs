using System;

namespace SpaceGirl
{
    /// <summary>Campaign score rules shared by the simulation and checkpoint validation.</summary>
    internal static class GrooveScoring
    {
        internal const int Maximum = 64;

        /// <summary>Heart milestones start at 100,000 points. Each successive gap grows by 50,000 points.</summary>
        internal static long Threshold(int number) => 25000L * number * (number + 3);

        /// <summary>Counts spare hearts beyond the three active hearts.</summary>
        internal static int Capacity(PracticeDifficulty difficulty) =>
            difficulty == PracticeDifficulty.Easy ? int.MaxValue : difficulty == PracticeDifficulty.Normal ? 1 : 0;
    }

    internal sealed partial class GardenEncounter
    {
        private int milestone = 1;
        private int? bossEntered;
        public int Groove { get; private set; }
        public int Multiplier => Groove >= GrooveScoring.Maximum ? 5 : Groove >= 32 ? 3 : Groove >= 12 ? 2 : 1;
        public int Reserve { get; private set; }
        public PracticeDifficulty Difficulty { get; }

        /// <summary>Pay the current rate before building the streak. Each score threshold pays at most once.</summary>
        private int Award(int points, bool buildsGroove = false, bool fixedBonus = false)
        {
            int amount = Math.Min(int.MaxValue - Score, fixedBonus ? points : points * Multiplier);
            Score += amount;
            if (Hearts == 0) return amount;
            if (buildsGroove && Groove < GrooveScoring.Maximum)
            {
                int before = Multiplier;
                Groove++;
                Feats.maxGroove |= Groove == GrooveScoring.Maximum;
                if (before != Multiplier)
                    CueAt(Multiplier == 2 ? Cue.Double : Multiplier == 3 ? Cue.Triple : Cue.MaxGroove, Torso, "groove");
            }
            while (Score >= GrooveScoring.Threshold(milestone))
            {
                milestone++;
                if (Hearts < StageEntry.Starter.Hearts) Hearts++;
                else if (Reserve < GrooveScoring.Capacity(Difficulty)) Reserve++;
                else continue;
                CueAt(Cue.Extend, Torso, "heart");
            }
            return amount;
        }
    }
}
