namespace SpaceGirl
{
    /// <summary>Flight time and confirmed combat counts for one level or a series of levels.</summary>
    internal readonly struct FlightStats
    {
        internal readonly long Ticks, EnemiesDefeated, HitsTaken, Rescues, Grazes, RecordsCollected;
        internal readonly WeaponAccuracy? Accuracy;

        /// <summary>Records the simulation counters at a level boundary.</summary>
        internal FlightStats(long ticks, long enemies, long hits, long rescues, WeaponAccuracy? accuracy = null,
            long grazes = 0, long recordsCollected = 0)
        {
            Ticks = ticks;
            EnemiesDefeated = enemies;
            HitsTaken = hits;
            Rescues = rescues;
            Grazes = grazes;
            RecordsCollected = recordsCollected;
            Accuracy = accuracy;
        }

        /// <summary>Combines a completed level with the totals recorded on entry.</summary>
        internal FlightStats Plus(FlightStats level) => new FlightStats(Ticks + level.Ticks,
            EnemiesDefeated + level.EnemiesDefeated, HitsTaken + level.HitsTaken, Rescues + level.Rescues,
            level.Accuracy is WeaponAccuracy accuracy ? Accuracy?.Plus(accuracy) : null, Grazes + level.Grazes, RecordsCollected + level.RecordsCollected);
    }

    /// <summary>Campaign state at a stage entrance. Retry reuses this value and Play starts a new one.</summary>
    internal readonly struct StageEntry
    {
        internal static StageEntry Starter => Fresh(PracticeDifficulty.Normal);

        /// <summary>Start every campaign at three hearts with a fresh score and history.</summary>
        internal static StageEntry Fresh(PracticeDifficulty difficulty) =>
            new StageEntry(0, 3, 1, null, 0, 0, new FlightStats(0, 0, 0, 0, default(WeaponAccuracy)), difficulty: difficulty);
        internal readonly int Score, Hearts, Power, Charges, Kittens, Reserve, Groove;
        internal readonly PracticeDifficulty Difficulty;
        internal readonly FlightStats? History;
        internal readonly PrismKind? ChargeKind;
        internal readonly Heroine Heroine;

        /// <summary>Records score, remaining hearts, equipment, and allies for a stage start.</summary>
        private StageEntry(int score, int hearts, int power, PrismKind? kind, int charges, int kittens, FlightStats? history,
            Heroine heroine = Heroine.GlamRock, PracticeDifficulty difficulty = PracticeDifficulty.Normal,
            int reserve = 0, int groove = 0)
        {
            Heroine = heroine;
            Difficulty = difficulty;
            Reserve = reserve;
            Groove = groove;
            History = history;
            Score = score;
            Hearts = hearts;
            Power = power;
            ChargeKind = kind;
            Charges = charges;
            Kittens = kittens;
        }

        /// <summary>Starts an isolated attempt with the authored equipment and no campaign history.</summary>
        internal static StageEntry Practice(int power, PrismKind prism) => new StageEntry(0, Starter.Hearts, power,
            prism == PrismKind.Power ? null : prism, prism == PrismKind.Power ? 0 : 1, 0, null);

        /// <summary>Creates the portable save record for the stage that follows this exit.</summary>
        internal RunCheckpoint Checkpoint(string nextStageId) => new RunCheckpoint
        {
            version = RunCheckpoint.CurrentVersion, stageId = nextStageId, heroine = Heroine.ToString(), score = Score, hearts = Hearts,
            difficulty = Difficulty.ToString(), reserve = Reserve, groove = Groove,
            power = Power, chargeKind = ChargeKind?.ToString(), charges = Charges, kittens = Kittens,
            missingHistory = !History.HasValue, ticks = History.GetValueOrDefault().Ticks,
            enemiesDefeated = History.GetValueOrDefault().EnemiesDefeated, hitsTaken = History.GetValueOrDefault().HitsTaken,
            rescues = History.GetValueOrDefault().Rescues,
            grazes = History.GetValueOrDefault().Grazes, recordsCollected = History.GetValueOrDefault().RecordsCollected,
            hasWeaponAccuracy = History?.Accuracy != null, accuracy = History?.Accuracy ?? default
        };

        /// <summary>Validates the saved loadout before allowing it into a new encounter.</summary>
        internal static bool TryRestore(RunCheckpoint save, out StageEntry entry)
        {
            entry = default;
            if (save == null || (save.version < 1 || save.version > RunCheckpoint.CurrentVersion) || string.IsNullOrEmpty(save.stageId) ||
                save.score < 0 || save.hearts < 1 || save.hearts > Starter.Hearts || save.power < 1 ||
                save.power > GardenTuning.MaxPower || save.charges < 0 || save.charges > GardenTuning.ChargeCap ||
                save.kittens < 0) return false;
            Heroine heroine = Heroine.GlamRock;
            if (save.version >= 5 && (!System.Enum.TryParse(save.heroine, out heroine) ||
                !System.Enum.IsDefined(typeof(Heroine), heroine) || heroine.ToString() != save.heroine)) return false;
            PrismKind? kind = null;
            if (save.charges > 0)
            {
                if (!System.Enum.TryParse<PrismKind>(save.chargeKind, out var parsed) || parsed == PrismKind.Power ||
                    !System.Enum.IsDefined(typeof(PrismKind), parsed) || parsed.ToString() != save.chargeKind) return false;
                kind = parsed;
            }
            else if (!string.IsNullOrEmpty(save.chargeKind)) return false;
            FlightStats? history = null;
            if (save.version >= 2 && !save.missingHistory)
            {
                if (save.ticks < 0 || save.enemiesDefeated < 0 || save.hitsTaken < 0 || save.rescues < 0 ||
                    save.grazes < 0 || save.recordsCollected < 0) return false;
                bool hasAccuracy = save.version >= 4 && save.hasWeaponAccuracy;
                if (hasAccuracy && !save.accuracy.IsValid()) return false;
                history = new FlightStats(save.ticks, save.enemiesDefeated, save.hitsTaken, save.rescues,
                    hasAccuracy ? save.accuracy : null, save.grazes, save.recordsCollected);
            }
            var difficulty = PracticeDifficulty.Normal;
            if (save.version >= 6 && (!System.Enum.TryParse(save.difficulty, out difficulty) ||
                difficulty.ToString() != save.difficulty || !System.Enum.IsDefined(typeof(PracticeDifficulty), difficulty) ||
                save.reserve < 0 || save.reserve > GrooveScoring.Capacity(difficulty) ||
                save.reserve > 0 && save.hearts != Starter.Hearts || save.groove is < 0 or > GrooveScoring.Maximum)) return false;
            entry = new StageEntry(save.score, save.hearts, save.power, kind, save.charges, save.kittens, history, heroine,
                difficulty, save.version >= 6 ? save.reserve : 0, save.version >= 6 ? save.groove : 0);
            return true;
        }

        /// <summary>Copies confirmed run values before discarding the outgoing encounter.</summary>
        internal StageEntry(IGardenReadout run, FlightStats? history)
            : this(run.Score, run.Hearts, run.Power, run.ChargeKind, run.Charges, run.Kittens, history, run.Heroine,
                (run as IGardenRun)?.Difficulty ?? PracticeDifficulty.Normal, (run as IGardenRun)?.Reserve ?? 0,
                (run as IGardenRun)?.Groove ?? 0) { }
    }

    /// <summary>Immutable stage totals shown between encounters and at the end of the campaign.</summary>
    internal readonly struct StageResult
    {
        internal readonly StageEntry Exit;
        internal readonly int ScoreEarned;
        internal readonly FlightStats Level;

        /// <summary>Captures this attempt and derives campaign totals from its immutable entrance.</summary>
        internal StageResult(IGardenReadout run, StageEntry entrance, FlightStats level)
        {
            Level = level;
            Exit = new StageEntry(run, entrance.History?.Plus(level));
            ScoreEarned = run.Score - entrance.Score;
        }
    }
}
