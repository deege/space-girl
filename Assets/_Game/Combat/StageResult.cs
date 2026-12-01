namespace SpaceGirl
{
    /// <summary>Campaign state at a stage entrance. Retry reuses this value and Play starts a new one.</summary>
    internal readonly struct StageEntry
    {
        internal static StageEntry Starter => new StageEntry(0, 3, 1, null, 0, 0);
        internal readonly int Score, Hearts, Power, Charges, Kittens;
        internal readonly PrismKind? ChargeKind;

        /// <summary>Records score, remaining hearts, equipment, and allies for a stage start.</summary>
        private StageEntry(int score, int hearts, int power, PrismKind? kind, int charges, int kittens)
        {
            Score = score;
            Hearts = hearts;
            Power = power;
            ChargeKind = kind;
            Charges = charges;
            Kittens = kittens;
        }

        /// <summary>Copies confirmed run values before discarding the outgoing encounter.</summary>
        internal StageEntry(IGardenReadout run)
            : this(run.Score, run.Hearts, run.Power, run.ChargeKind, run.Charges, run.Kittens) { }
    }

    /// <summary>Immutable stage totals shown between encounters and at the end of the campaign.</summary>
    internal readonly struct StageResult
    {
        internal readonly StageEntry Exit;
        internal readonly int ScoreEarned, Ticks, EnemiesDefeated, HitsTaken, Rescues;

        /// <summary>Separates this stage's score and event counts from the carried campaign totals.</summary>
        internal StageResult(StageEntry exit, int entryScore, int ticks, int enemies, int hits, int rescues)
        {
            Exit = exit;
            ScoreEarned = exit.Score - entryScore;
            Ticks = ticks;
            EnemiesDefeated = enemies;
            HitsTaken = hits;
            Rescues = rescues;
        }
    }
}
