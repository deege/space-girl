using System;
using System.Collections.Generic;
using System.Numerics;

namespace SpaceGirl
{
    /// <summary>Fixed simulation rate and prototype weapon values used by the Garden run.</summary>
    internal static class GardenTuning
    {
        internal const int Hz = 60;
        internal const float ScenerySpeed = 100, MinimumFlightSpeed = 120;
        internal const float VentLiftPerSecond = 268.75f;
        internal const int AlbumSize = 5, AlbumBonus = 10_000, GrazeWidth = 16;
        internal const int RailLiveTicks = 12, RailHalfHeight = 11;
        internal const int MaxPower = 3, ChargeCap = 3;
        internal const int FireCadence = 9, BombCadence = 28, GroundwaveCadence = 14;
        internal const int Power1Damage = 12, Power2BoltDamage = 8;
        internal const int Power3CenterDamage = 14, Power3SideDamage = 5;
        internal const int BombDamage = 32, GroundwaveDamage = 62, LanceDamage = 75;
        internal const int SpectrumBulletScore = 10;
        internal const int SunburstStartRadius = 25, SunburstGrowth = 11, SunburstMaxRadius = 220;

        /// <summary>Rails lock on 18 ticks before the difficulty-adjusted warning window.</summary>
        internal static int RailChargeTicks(IFlowerView source) => source.WarningTicks + 18;
    }

    /// <summary>Stable pilot IDs, in album and sprite sheet order.</summary>
    internal enum Heroine { GlamRock, DiscoQueen, SpaceRacer }

    /// <summary>One seeded run. The simulation owns time, collisions and awards in playfield pixels.</summary>
    internal sealed partial class GardenEncounter : IGardenSpawns, IGardenRun, IGardenWorldView
    {
        internal const int Ground = 673;
        internal static readonly Vector2 HandOffset = new Vector2(50, -10);
        private static readonly Vector2 PilotSpawn = new Vector2(220, 360);
        private static readonly Vector2 PilotMin = new Vector2(64, 33);
        private static readonly Vector2 PilotMax = new Vector2(1237, 686);
        internal const float TorsoRadius = 6.5f;
        internal const int RailStripWidth = 32;
        internal static readonly Vector2 FieldCenter = new Vector2(640, 360);
        internal const int KittenOrbitTicks = GardenTuning.Hz * 3;
        private const float MaxGroundStep = GardenTuning.ScenerySpeed / GardenTuning.Hz;
        private readonly IGardenTimeline timeline;
        private readonly GardenStageData stage;
        private readonly List<Flower> flowers = new List<Flower>();
        private readonly List<Shot> shots = new List<Shot>();
        private readonly List<GardenIsland> islands = new List<GardenIsland>();
        private readonly List<GardenRescue> rescues = new List<GardenRescue>();
        private readonly List<GardenEvent> events = new List<GardenEvent>();
        private readonly HashSet<int> successfulDischarges = new();
        private readonly StageEntry entrance;
        private readonly float volleyIntervalScale;
        private int defeated, hitsTaken, collectedRescues;
        private int dischargeCount;
        private int grazes;
        internal readonly CampaignFeats Feats = new();
        private int prismCycles, releases, bossReleases, bossHits;
        private bool touchingWall;
        public PrismBeam Iris { get; private set; }
        public CanyonPassage Passage { get; private set; }
        public IReadOnlyList<int> BubbleVentTicks => stage.bubbleVentTicks ?? Array.Empty<int>();
        public int RecordsCollected { get; private set; }
        public IReadOnlyList<IGardenActorView> Records { get; }
        private readonly List<GardenRecord> records = new();
        private WeaponAccuracy accuracy;
        public Heroine Heroine { get; }
        private readonly HashSet<int> prismContacts = new();
        private bool twinBurst;
        private int burstRemaining, nextBurstTick, burstId;
        private int nextFire, nextBomb, nextKittenFire, protectedUntil;
        private int lastPrismCycleTick = -1;
        private int pulseStarted = -1, pulseLimit;
        private Vector2 pulseOrigin;
        private bool pulseClearedSeed;
        private float middleRate, groundStep = MaxGroundStep;

        /// <summary>Starts a fresh encounter using the stage seed, spawn schedule, and initial scroll rate.</summary>
        internal GardenEncounter(GardenStageData stage) : this(stage, StageEntry.Starter) { }

        /// <summary>Starts a fresh simulation from the campaign loadout captured at this stage entrance.</summary>
        internal GardenEncounter(GardenStageData stage, StageEntry entry, PracticeDifficulty difficulty = PracticeDifficulty.Normal,
            Heroine? heroine = null)
        {
            Heroine = heroine ?? entry.Heroine;
            volleyIntervalScale = difficulty switch
            {
                PracticeDifficulty.Easy => 1.25f,
                PracticeDifficulty.Hard => .8f,
                _ => 1f
            };
            entrance = entry;
            Difficulty = difficulty;
            Reserve = entry.Reserve;
            Groove = entry.Groove;
            while (GrooveScoring.Threshold(milestone) <= entry.Score) milestone++;
            Score = entry.Score;
            Hearts = entry.Hearts;
            Power = entry.Power;
            Charges = entry.Charges;
            ChargeKind = entry.ChargeKind;
            Kittens = entry.Kittens;
            Feats.peakKittens = Kittens;
            this.stage = stage;
            CameraTravel = stage.cameraPath?.PositionAt(0);
            Events = events.AsReadOnly();
            Flowers = flowers.AsReadOnly();
            Shots = shots.AsReadOnly();
            Powers = powers.AsReadOnly();
            Islands = islands.AsReadOnly();
            Rescues = rescues.AsReadOnly();
            Records = records.AsReadOnly();
            timeline = stage.OpenTimeline();
            middleRate = Math.Max(.35f, stage.sections is { Length: > 0 } ? stage.sections[0].landmarkRate : .4f);
        }

        public StageResult Result => new StageResult(this, entrance, new FlightStats(Tick, defeated, hitsTaken, collectedRescues, accuracy, grazes, RecordsCollected));
        public IGardenWorldView World => this;
        public IReadOnlyList<IFlowerView> Flowers { get; }
        public IReadOnlyList<IShotView> Shots { get; }
        public IReadOnlyList<IIslandView> Islands { get; }
        public IReadOnlyList<IGardenActorView> Rescues { get; }
        public IGardenSection Section => timeline.Section;
        private Flower Boss => flowers.Find(f => f.Boss);
        public IReadOnlyList<GardenEvent> Events { get; }
        public Vector2 Torso { get; private set; } = PilotSpawn;
        public Vector2? Prism { get; private set; }
        public PrismKind PrismColor { get; private set; } = PrismKind.Power;
        internal bool PrismCanCycle { get; private set; }
        public float PulseRadius { get; private set; }
        public Vector2 PulseOrigin => pulseOrigin;
        public int Tick { get; private set; }
        public Vector2? CameraTravel { get; private set; }
        public float FarScroll { get; private set; }
        public float MiddleScroll { get; private set; }
        public float GroundScroll { get; private set; }
        public float SkyPhase { get; private set; }
        public bool Protected => Tick < protectedUntil;
        public bool Cleared { get; private set; }
        public int Hearts { get; private set; }
        public int Power { get; private set; }
        public int Score { get; private set; }
        public PrismKind? ChargeKind { get; private set; }
        public int Charges { get; private set; }
        public int Kittens { get; private set; }
        public (int tick, int count) KittenVolley { get; private set; }
        public int BossHealth => Boss?.Health ?? 0;
        public int BossMaxHealth => Boss?.MaxHealth ?? 0;

#if UNITY_EDITOR || DEBUG
        /// <summary>Changes the range's live loadout while leaving the pilot and in-flight projectiles in place.</summary>
        internal void SetPreviewLoadout(int power, PrismKind? kind, int charges, int kittens)
        {
            Power = Math.Clamp(power, 1, GardenTuning.MaxPower);
            ChargeKind = kind.HasValue && kind != PrismKind.Power && charges > 0 ? kind : null;
            Charges = ChargeKind.HasValue ? Math.Min(charges, GardenTuning.ChargeCap) : 0;
            Kittens = Math.Clamp(kittens, 0, stage.kittenCap);
        }

        /// <summary>Places near and far hostile seeds on screen so both defensive charges have targets to clear.</summary>
        internal void SpawnPreviewVolley()
        {
            float side = Torso.X < 640 ? 1 : -1;
            for (int lane = -2; lane <= 2; lane++)
            {
                var near = new Vector2(Torso.X + side * 112, Math.Clamp(Torso.Y + lane * 42, 26, 696));
                var far = new Vector2(Torso.X + side * 380, Math.Clamp(Torso.Y + lane * 70, 26, 696));
                shots.Add(new Shot(ShotKind.Seed, near, Vector2.Normalize(Torso - near) * 135, 1, "test-volley"));
                shots.Add(new Shot(ShotKind.Seed, far, Vector2.Normalize(Torso - far) * 135, 1, "test-volley"));
            }
        }
#endif

        /// <inheritdoc/>
        public Vector2 KittenPosition(int index) => KittenPositionAt(index, Tick);

        /// <summary>Places each companion on its own part of a clockwise orbit around the pilot’s torso.</summary>
        private Vector2 KittenPositionAt(int index, int tick)
        {
            int slots = Math.Max(3, stage.kittenCap);
            double turn = (tick % KittenOrbitTicks) / (double)KittenOrbitTicks + index / (double)slots;
            double angle = Math.PI * (1 + 2 * turn);
            return Torso + new Vector2(94 * (float)Math.Cos(angle), 55 * (float)Math.Sin(angle));
        }

        /// <inheritdoc/>
        public void Step(IFlightInput input)
        {
            events.Clear();
            if (Hearts == 0 || Cleared) return;
            var command = input.ReadTick(Tick);
            var previousSection = timeline.Section;
            var previousCamera = CameraTravel;
            CameraTravel = stage.cameraPath?.PositionAt(Tick);
            timeline.Advance(Tick, this);
            if (timeline.Section != previousSection && timeline.Section != null)
                CueAt(Cue.Section, Torso, timeline.Section.Title);
            AdvanceScenery(previousCamera);
            Torso = Vector2.Clamp(Torso + command.Movement * (FlightSpeed / GardenTuning.Hz), PilotMin, PilotMax);
            foreach (int start in BubbleVentTicks)
            {
                if (start > Tick) break;
                float offset = Torso.X - ReefPose.VentX(Tick - start);
                if (Torso.Y > ReefPose.VentTop && offset >= -ReefPose.VentRadius && offset < ReefPose.VentRadius)
                    Torso = new Vector2(Torso.X, Math.Max(ReefPose.VentTop, Torso.Y - GardenTuning.VentLiftPerSecond / GardenTuning.Hz));
            }
            if (Course.Count > 0) FlyCourse();
            if (Pinball) PlayTable();
            Passage = stage.passage?.ceiling is { Length: > 1 } path &&
                stage.passage.Left(Tick) <= 1400 && stage.passage.Left(Tick) + (path.Length - 1) * CanyonPassage.Panel >= -100
                ? stage.passage : null;
            if (Passage != null) ConstrainPilot();
            if (stage.cameraPath != null) ConstrainToRails(stage.cameraPath.RailAt(Tick));
            FireWeapons(command);
            MoveIslands();
            MoveFlowers();
            if (stage.irisInterval > 0) AdvanceIris();
            if (Pinball) RollBalls();
            ExpandPulse();
            AdvancePowers();
            MoveShots();
            MovePrism();
            MoveRescues();
            MoveRecords();
            Cleared = Hearts > 0 && Tick >= stage.minimumTicks - 1 && timeline.Finished && flowers.Count == 0 &&
                !shots.Exists(s => s.Kind == ShotKind.Seed) && !Prism.HasValue && !powers.Exists(p => p.Star);
            Tick++;
        }

        /// <summary>Accumulates visual travel and changes layer speeds gradually across stage markers.</summary>
        private void AdvanceScenery(Vector2? previousCamera)
        {
            float targetRate = Math.Max(.35f, timeline.Section?.LandmarkRate ?? .4f);
            middleRate += Math.Clamp(targetRate - middleRate, -.002f, .002f);
            FarScroll += 2.5f * Math.Max(.15f, middleRate * .45f);
            MiddleScroll += 2.5f * middleRate;
            SkyPhase += (timeline.Section?.SkyRate ?? .02f) / 7f;

            if (previousCamera.HasValue && CameraTravel.HasValue)
            {
                GroundScroll += RouteScrollStep(previousCamera.Value.X, CameraTravel.Value.X);
                return;
            }
            float targetGroundStep = Boss != null ? .35f : MaxGroundStep;
            groundStep += Math.Clamp(targetGroundStep - groundStep, -.04f, .04f);
            GroundScroll += groundStep;
        }

        /// <summary>Caps signed scenery travel in pixels per tick while solid terrain follows the full route.</summary>
        internal static float RouteScrollStep(float previousX, float currentX) =>
            Math.Clamp((currentX - previousX) * 100, -MaxGroundStep, MaxGroundStep);

        /// <summary>Reports actual admission, including enemies defeated during their first tick.</summary>
        internal event Action<Flower> WaveSpawned;

        /// <inheritdoc/>
        void IGardenSpawns.Spawn(Wave wave, float phase)
        {
            GardenIsland perch = null;
            if (!string.IsNullOrEmpty(wave.islandId))
                perch = islands.Find(island => island.Data.id == wave.islandId)
                    ?? throw new InvalidOperationException($"Missing island {wave.islandId} for {wave.id}.");
            var flower = new Flower(wave, phase, VolleyInterval(wave.firstVolley), perch, Density)
            {
                WarningTicks = Difficulty == PracticeDifficulty.Easy ? 42 : Difficulty == PracticeDifficulty.Hard ? 24 : 30
            };
            if (stage.enemyRadii != null && stage.enemyRadii.TryGetValue(wave.enemy, out int radius))
                flower.CoreRadius = radius;
            if (wave.attack == "feature") flower.Act = new BossAct(wave, stage.campaignSlot, Density, stage.seed);
            if (wave.attack == "arc-link")
            {
                // Only the second endpoint owns the circuit. Paired plugs enter on the same tick.
                foreach (var other in flowers)
                    if (other.Attack == "arc-link" && other.Wave.tick == wave.tick)
                        flower.Partner = other;
            }
            flowers.Add(flower);
            if (wave.midBoss) CueAt(Cue.MidBossEnter, flower.Position, wave.id);
            else if (flower.Boss)
            {
                bossEntered = Tick;
                bossReleases = releases;
                bossHits = hitsTaken;
                CueAt(Cue.BossEnter, flower.Position, wave.id);
            }
            if (wave.vinylX != 0) records.Add(new GardenRecord(wave, flower.Position));
            WaveSpawned?.Invoke(flower);
        }

        /// <summary>Scales enemy firing intervals in simulation ticks, preserving authored timing on Normal.</summary>
        private int VolleyInterval(int ticks) => (int)Math.Round(ticks * volleyIntervalScale);

        /// <inheritdoc/>
        void IGardenSpawns.Spawn(GardenIslandData island)
        {
            var platform = new GardenIsland(island, CameraTravel);
            islands.Add(platform);
            if (island.vinyl) records.Add(new GardenRecord(platform));
        }

        /// <inheritdoc/>
        void IGardenSpawns.Spawn(GardenRescueData rescue) => rescues.Add(new GardenRescue(rescue));

        internal float FlightSpeed => Heroine == Heroine.DiscoQueen ? 355f :
            Heroine == Heroine.SpaceRacer ? 505f : 430f;

        /// <summary>Fires ready weapons from their current muzzles and spends a requested Prism charge.</summary>
        private void FireWeapons(FlightCommand command)
        {
            var muzzle = Torso + HandOffset;
            if (command.Fire && Tick >= nextFire) BeginVolley(muzzle);
            if (burstRemaining > 0 && Tick >= nextBurstTick)
            {
                burstRemaining--;
                nextBurstTick = Tick + 3;
                BurstRound(muzzle, false);
                CueAt(Cue.Fire, muzzle, "hand");
            }
            if (command.Bomb && Tick >= nextBomb) DropBomb(muzzle);
            if (command.Fire && Kittens > 0 && Tick >= nextKittenFire)
            {
                KittenVolley = (Tick + 1, Kittens);
                nextKittenFire = Tick + (stage.kittenFireCadence > 0 ? stage.kittenFireCadence : 30);
                for (int index = 0; index < Kittens; index++)
                {
                    // The frame presented after this step shows the orbit at Tick + 1.
                    var origin = KittenPositionAt(index, Tick + 1);
                    shots.Add(new Shot(ShotKind.KittenBolt, origin, new Vector2(760, 0), 4, "kitten"));
                }
            }
            if (command.Release && Charges > 0)
                ReleaseCharge(muzzle);
        }

        /// <summary>Fires the first shot immediately and counts a whole fan or burst as one attempt.</summary>
        private void BeginVolley(Vector2 muzzle)
        {
            nextFire = Tick + (Heroine == Heroine.DiscoQueen ? 14 :
                Heroine == Heroine.SpaceRacer ? 21 : GardenTuning.FireCadence);
            int discharge = ++dischargeCount;
            accuracy.fireFired++;
            if (Heroine == Heroine.DiscoQueen)
            {
                Bolt(muzzle, 16, discharge);
                Bolt(muzzle, 6, discharge, -180);
                Bolt(muzzle, 6, discharge, 180);
                if (Power >= 2)
                {
                    Bolt(muzzle, 5, discharge, -350);
                    Bolt(muzzle, 5, discharge, 350);
                }
                if (Power == 3)
                {
                    Bolt(muzzle, 5, discharge, -530);
                    Bolt(muzzle, 5, discharge, 530);
                }
            }
            else if (Heroine == Heroine.SpaceRacer)
            {
                // Commit the burst on press, with one accuracy attempt for the entire series.
                burstId = discharge;
                burstRemaining = Power == 1 ? 2 : 3;
                nextBurstTick = Tick + 3;
                twinBurst = Power == 3;
                BurstRound(muzzle, true);
            }
            else if (Power == 1)
                Bolt(muzzle, GardenTuning.Power1Damage, discharge);
            else if (Power == 2)
            {
                Bolt(muzzle - new Vector2(0, 5), GardenTuning.Power2BoltDamage, discharge);
                Bolt(muzzle + new Vector2(0, 5), GardenTuning.Power2BoltDamage, discharge);
            }
            else
            {
                Bolt(muzzle, GardenTuning.Power3CenterDamage, discharge);
                Bolt(muzzle - new Vector2(0, 7), GardenTuning.Power3SideDamage, discharge, -105);
                Bolt(muzzle + new Vector2(0, 7), GardenTuning.Power3SideDamage, discharge, 105);
            }
            CueAt(Cue.Fire, muzzle, "hand");
        }

        /// <summary>Chooses the drop point and trajectory independently of the animated firing layer.</summary>
        private void DropBomb(Vector2 muzzle)
        {
            nextBomb = Tick + GardenTuning.BombCadence;
            accuracy.bombsFired++;
            var origin = Heroine == Heroine.SpaceRacer ? Torso : muzzle;
            var velocity = Heroine == Heroine.SpaceRacer ? new Vector2(0, 620) :
                Heroine == Heroine.DiscoQueen ? new Vector2(430, 180) : new Vector2(370, 110);
            shots.Add(new Shot(ShotKind.Bomb, origin, velocity, GardenTuning.BombDamage, "ground-bomb", ++dischargeCount));
            CueAt(Cue.Bomb, origin, "ground-bomb");
        }

        /// <summary>Emits a forward bolt with the damage and spread for the current Power tier.</summary>
        private void Bolt(Vector2 position, int damage, int discharge, float verticalSpeed = 0) =>
            shots.Add(new Shot(ShotKind.Bolt, position, new Vector2(840, verticalSpeed), damage, "forward-fire", discharge));

        /// <summary>Fires one round using the tier committed at the start of the burst.</summary>
        private void BurstRound(Vector2 muzzle, bool first)
        {
            if (!twinBurst) Bolt(muzzle, first ? 12 : 10, burstId);
            else
            {
                Bolt(muzzle - new Vector2(0, 5), 8, burstId);
                Bolt(muzzle + new Vector2(0, 5), 8, burstId);
            }
        }

        /// <summary>Limits emergency clears to hostile shots in the playfield.</summary>
        internal static bool VisibleHostile(IShotView shot) => shot.Kind == ShotKind.Seed && InPlayfield(shot.Position);

        /// <summary>Checks the center of an actor against both edges of each playfield axis.</summary>
        private static bool InPlayfield(Vector2 position) =>
            position.X >= 0 && position.X <= 1280 && position.Y >= 0 && position.Y <= 720;

        /// <summary>Consumes one stored charge and applies its effect at the firing position.</summary>
        private void ReleaseCharge(Vector2 muzzle)
        {
            var kind = ChargeKind.Value;
            int level = Charges--;
            releases++;
            Feats.usedSpecial = true;
            Feats.amplified |= level == GardenTuning.ChargeCap;
            Feats.prismMask |= 1 << (int)kind;
            if (Charges == 0) ChargeKind = null;
            int award = 0;
            if (Heroine != Heroine.GlamRock) ReleaseSpecial(kind, muzzle, level);
            else switch (kind)
            {
                case PrismKind.Sunburst:
                    pulseLimit = GardenTuning.SunburstMaxRadius + (level - 1) * 140;
                    pulseStarted = Tick;
                    pulseOrigin = muzzle;
                    break;
                case PrismKind.Groundwave:
                    for (int i = 0; i < level; i++)
                        groundWaves.Add((Tick + i * GardenTuning.GroundwaveCadence, muzzle.X, level));
                    break;
                case PrismKind.StarLance:
                    if (level == 3)
                        powers.Add(new PowerTrace(kind, Tick + 90, muzzle, muzzle, level));
                    else
                    {
                        int spread = level == 2 ? 72 : 0;
                        for (int y = -spread; y <= spread; y += 72)
                            shots.Add(new Shot(ShotKind.Lance, muzzle + new Vector2(0, y),
                                new Vector2(1000, 0), GardenTuning.LanceDamage, "star-lance"));
                    }
                    break;
                case PrismKind.SpectrumBreak:
                    award = shots.RemoveAll(VisibleHostile) * GardenTuning.SpectrumBulletScore * level;
                    award = Award(award);
                    break;
            }
            events.Add(new GardenEvent(Cue.PrismRelease, muzzle, kind.ToString(), award, prismLevel: level));
        }

        /// <summary>Clears hostile seeds reached by the expanding Sunburst and retires it at full radius.</summary>
        private void ExpandPulse()
        {
            PulseRadius = pulseStarted < 0 ? 0 : Math.Min(pulseLimit,
                GardenTuning.SunburstStartRadius + (Tick - pulseStarted) * GardenTuning.SunburstGrowth);
            pulseClearedSeed = false;
            if (PulseRadius == 0) return;
            pulseClearedSeed = shots.RemoveAll(s => s.Kind == ShotKind.Seed && Overlaps(s.Position, pulseOrigin, PulseRadius)) > 0;
            if (PulseRadius >= pulseLimit) pulseStarted = -1;
        }

        /// <summary>Advances enemy movement, contact damage, telegraphed volleys, and ordinary despawns.</summary>
        private void MoveFlowers()
        {
            bool driveIn = stage.campaignSlot == 7;
            var rink = stage.campaignSlot is 8 or 9 ? stage.passage : null;
            if (driveIn) HauntedDriveIn.Advance(flowers, Tick, Torso);
            foreach (var flower in flowers)
            {
                if (!driveIn) flower.Fly(rink, stage.campaignSlot == 9);
                if (Course.Count > 0 && !flower.Boss) FlyRacer(flower);
                if (Pinball && !flower.Boss) MovePinEnemy(flower);
                ClearTerrain(flower);
                if (flower.Mobile && !flower.WindingUp) KeepPace(flower);
                if (flower.Act is BossAct act)
                {
                    if (!driveIn) act.Advance(flower);
                    Torso = new Vector2(Math.Clamp(Torso.X + act.Wind, PilotMin.X, PilotMax.X), Torso.Y);
                    if (act.Touches(Torso, TorsoRadius)) Hurt(flower.Wave.id);
                }
                if (flower.Beam is PrismBeam beam)
                {
                    if (!beam.Advance()) flower.Beam = null;
                    else if (beam.Touches(Torso, TorsoRadius)) Hurt(flower.Wave.id);
                }
                flower.Recording?.Record(Torso, flower.TicksUntilVolley);
                if (flower.Touches(Torso, flower.Radius + TorsoRadius) ||
                    (flower.Enemy == "DoubleTrouble" &&
                        Overlaps(Torso, flower.Position + PinPose.Link(flower.Age), PinPose.RiderRadius + TorsoRadius)) ||
                    flower.Machine?.Touches(Torso - flower.Position, TorsoRadius) == true)
                    Hurt(flower.Wave.id);
                if (flower.Machine is CanyonMachine machine)
                    Graze(ref flower.Graze, machine.Touches(Torso - flower.Position, TorsoRadius + GardenTuning.GrazeWidth),
                        machine.Rotor ? 250 : 500, flower.Wave.id);
                // Arcane Alert peaks 58 ms into the clip, during the first frame of the release flash.
                const int alertLeadTicks = 3;
                if (flower.Boss && flower.TicksUntilVolley == alertLeadTicks)
                    CueAt(Cue.Warning, flower.Position, flower.Wave.id);
                bool cutter = flower.Wave.attack == "chrome-cutter";
                bool rail = cutter || flower.Wave.attack == "rail-salvo";
                if (rail && flower.TicksUntilVolley == GardenTuning.RailChargeTicks(flower))
                    flower.RailTarget = Torso;
                if (rail && flower.TicksSinceVolley == GardenTuning.RailLiveTicks)
                {
                    Graze(ref flower.Graze, false, 500, flower.Wave.id);
                    flower.Graze = default;
                    flower.RailTarget = null;
                }
                if (flower.Enemy == "LadySol" && flower.VolleyCount > 0 &&
                    flower.TicksSinceVolley % 9 == 0 && flower.TicksSinceVolley <= (6 + Density) * 9 &&
                    BossAct.SolarVolley(flower.VolleyCount - 1) == SeedPattern.Sunbow)
                    SunbowPair(flower);
                if (flower.Wave.attack == "pollen" && flower.TicksSinceVolley == 22)
                    PollenComets(flower);
                // Repeat the original bearing so one deliberate dodge clears both beats.
                if (flower.TicksSinceVolley == flower.EchoDelay)
                    Seed(flower, flower.EchoAngle, 295);
                if (flower.SolidIn > 0 && flower.TicksUntilVolley == 0)
                    flower.NextVolley++;
                if (flower.TicksUntilVolley != 0)
                {
                    if (flower.RailLive) HitRail(flower);
                    continue;
                }
                flower.LastVolleyAge = flower.Age;
                int interval = flower.Act?.Cadence ?? (flower.Boss && !flower.Solar
                    ? (flower.InSecondPhase ? 95 : 135) : flower.Wave.repeat);
                flower.NextVolley = interval > 0 ? flower.Age + VolleyInterval(interval) : int.MaxValue;
                var aim = Torso - flower.Position;
                if (aim.LengthSquared() < 1) aim = -Vector2.UnitX;
                float angle = (float)Math.Atan2(aim.Y, aim.X);
                if (flower.Act != null && driveIn) DriveInBossVolley(flower);
                else if (flower.Enemy == "SaturnAscendant") SaturnVolley(flower);
                else if (flower.Enemy == "KilnImp")
                {
                    var grate = flower.Position + BossAct.KilnGrate;
                    RicochetVolley(flower, grate);
                    WingPairs(flower, grate, Vector2.Normalize(aim), 3 + Density);
                    if (flower.Bank < 0)
                    {
                        var target = Torso - grate;
                        Seed(flower, MathF.Atan2(target.Y, target.X), 310, origin: grate);
                    }
                    flower.VolleyCount++;
                }
                else if (flower.Enemy == "PrismPyramid") HollowSunVolley(flower, angle);
                else if (flower.Enemy == "LadySol") LadySolVolley(flower);
                else if (flower.Act != null)
                {
                    // On alternate volleys, aim the first shot at the pilot's current position.
                    if (flower.Bank < 0) Seed(flower, angle, 248 + 6 * stage.campaignSlot);
                    BossWreath(flower, Vector2.Normalize(aim));
                    int pairs = 2 + Density + flower.Act.Phase;
                    for (int i = 1; i <= pairs; i++)
                    {
                        float spread = .15f + .105f * (i - 1);
                        int speed = 181 + stage.campaignSlot * 7 + i * 8;
                        Seed(flower, angle + spread, speed);
                        Seed(flower, angle - spread, speed);
                    }
                    flower.VolleyCount++;
                }
                else if (stage.campaignSlot == 10 && !flower.Boss && flower.Attack is not ("pinwheel" or "echo"))
                    PrismVolley(flower, angle);
                else if (driveIn) DriveInVolley(flower, angle);
                else if (Pinball) PinVolley(flower, angle);
                else if (flower.Enemy == "WeatherBalloon")
                {
                    LaunchRacers(flower, 3);
                    CueAt(Cue.Impact, flower.Position, flower.Wave.id);
                    flower.Position.X = -200;
                    continue;
                }
                else if (flower.Enemy == "Zeppelin") LaunchRacers(flower, 1);
                else if (flower.Enemy == "Bombardier")
                    shots.Add(new Shot(flower, flower.Position, new Vector2(-88, 52))
                        { Pattern = SeedPattern.Sandbag });
                else if (flower.Enemy == "FlyingCircus") Seed(flower, angle, 268, SeedPattern.Hoop);
                else if (flower.Enemy == "CloudNine") CueAt(Cue.Warning, flower.Position, flower.Wave.id);
                else if (rail)
                {
                    HitRail(flower);
                    int lanes = cutter ? 0 : (flower.InSecondPhase ? 3 : 1) + Density;
                    for (int lane = -lanes; lane <= lanes; lane++)
                    {
                        if (lane == 0) continue;
                        var origin = flower.Position + new Vector2(-35, lane * 46 + (flower.InSecondPhase ? flower.Bank * 23 : 0));
                        shots.Add(new Shot(flower, origin, new Vector2(-265, 0)));
                    }
                    flower.VolleyCount++;
                }
                else if (flower.Attack == "bass-ring") BassRing(flower);
                else if (flower.Recording is { Count: > 0 } tape)
                    shots.Add(new Shot(flower, tape[0], Vector2.Zero) { Playback = tape });
                else if (flower.Wave.attack == "tide-wall") TideVolley(flower);
                else if (flower.Wave.attack == "pearl-fan")
                {
                    for (int pearl = -2; pearl <= 2; pearl++)
                        Seed(flower, angle + pearl * .26f, 170);
                }
                else if (flower.Wave.attack == "diamond-bloom") DiamondVolley(flower);
                else if (flower.Wave.attack == "split-coil") CoilVolley(flower);
                else if (flower.Wave.attack == "comet") CometVolley(flower, angle);
                else if (flower.Wave.attack == "sun-ripple")
                {
                    RippleVolley(flower, -Vector2.UnitX);
                    Seed(flower, (float)Math.PI, 144, SeedPattern.Comet);
                }
                else if (flower.Wave.attack == "ripple") RippleVolley(flower, -Vector2.UnitX);
                else if (flower.Wave.attack == "weave") RippleVolley(flower, Vector2.Normalize(aim));
                else if (flower.Wave.attack == "ricochet") RicochetVolley(flower);
                else if (flower.Wave.attack == "pinwheel") PinwheelVolley(flower);
                else if (flower.Solar) SolarVolley(flower);
                else if (flower.Wave.attack == "pollen")
                    PollenFan(flower);
                else if (flower.Boss)
                {
                    int rays = flower.Health <= flower.MaxHealth / 2 ? 4 : 2;
                    float spacing = flower.Health <= flower.MaxHealth / 2 ? .19f : .25f;
                    for (int ray = -rays; ray <= rays; ray++)
                        if (ray != 0) Seed(flower, angle + ray * spacing, 215);
                }
                else if (flower.Wave.attack == "battery-fan")
                {
                    var muzzle = flower.RailMuzzle;
                    var target = Torso - muzzle;
                    float bearing = (float)Math.Atan2(target.Y, target.X);
                    for (int ray = -1; ray <= 1; ray++)
                        Seed(flower, bearing + ray * .16f, ray == 0 ? 355 : 305, origin: muzzle);
                }
                else if (flower.Wave.attack == "gap-ring")
                {
                    // Leave the lane aimed at the torso empty for a clearly navigable gap.
                    for (int ray = 1; ray < 16; ray++)
                        Seed(flower, angle + ray * (float)Math.PI / 8, 190);
                }
                else if (flower.Wave.attack == "jet-stream")
                {
                    // Separate in flight without filling the gaps between shark lanes.
                    for (int speed = 215; speed <= 355; speed += 70)
                        shots.Add(new Shot(flower, flower.Position, new Vector2(-speed, 0)));
                }
                else if (flower.Wave.attack is "lane-shot" or "lane-change" or "arc-link")
                    shots.Add(new Shot(flower, flower.Position, new Vector2(-285, 0)));
                else if (flower.Wave.attack == "rivet") Seed(flower, angle, 350);
                else if (flower.Wave.attack == "echo")
                {
                    flower.EchoAngle = angle;
                    Seed(flower, angle, 295);
                    if (Difficulty == PracticeDifficulty.Hard) Seed(flower, angle, 260);
                }
                else if (flower.Wave.attack == "flare-arc")
                {
                    var mouth = flower.Position - new Vector2(12, 36);
                    for (int lane = -1; lane <= 1; lane++)
                        shots.Add(new Shot(flower, mouth, new Vector2(-264 + lane * 92, -520))
                            { Pattern = SeedPattern.Arc, GroundSource = flower.Enemy });
                }
                else if (flower.Wave.attack == "thorn-fan")
                {
                    Seed(flower, angle - .22f, 255);
                    Seed(flower, angle, 144, SeedPattern.Comet);
                    Seed(flower, angle + .22f, 255);
                }
                else if (flower.Wave.attack == "fork")
                {
                    Seed(flower, angle - .31f, 205);
                    Seed(flower, angle + .31f, 205);
                }
                else Seed(flower, angle, 245);
                if (!flower.Boss) AddWings(flower, aim);
                CueAt(Cue.Volley, flower.Position, flower.Wave.id);
            }
            foreach (var wave in launches)
            {
                ((IGardenSpawns)this).Spawn(wave, 0);
                ClearTerrain(flowers[^1]);
            }
            launches.Clear();
            // Both endpoints have moved before testing the cable, even on the ignition tick.
            foreach (var plug in flowers)
                if (plug.LastVolleyAge.HasValue && plug.LinkedPlug is IFlowerView other &&
                    CanyonMachine.HitsSegment(Torso - plug.Position, other.Position - plug.Position, TorsoRadius + 6, false))
                    Hurt(plug.Wave.id);
            // Boss waves end on defeat. Ordinary flowers may leave the encounter alive.
            flowers.RemoveAll(f => f.Wave.midBoss ? f.Age >= f.Wave.lifetime :
                !f.Boss && (f.Age >= f.Wave.lifetime || f.Departed));
        }

        /// <summary>Measure the perpendicular distance to the same ray shown during the warning.</summary>
        private void HitRail(Flower emitter)
        {
            if (!emitter.RailLive || emitter.RailMuzzle.X <= 0) return;
            var offset = Torso - emitter.RailMuzzle;
            var direction = emitter.RailDirection;
            bool inFront = Vector2.Dot(offset, direction) >= -TorsoRadius;
            float distance = Math.Abs(offset.X * direction.Y - offset.Y * direction.X);
            float clearance = distance - GardenTuning.RailHalfHeight - TorsoRadius;
            if (inFront && clearance <= 0) Hurt(emitter.Wave.id);
            Graze(ref emitter.Graze, inFront && clearance <= GardenTuning.GrazeWidth, 500, emitter.Wave.id);
        }

        /// <summary>Remove only the component outside the inner light edge so input along the slope still slides.</summary>
        private void ConstrainToRails(Vector2 edge)
        {
            if (edge == Vector2.Zero) return;
            float distance = edge.Length();
            var normal = edge / distance;
            float offset = Vector2.Dot(Torso - FieldCenter, normal);
            float limit = Math.Max(0, distance - RailStripWidth / 2f - TorsoRadius);
            Torso -= normal * (offset - Math.Clamp(offset, -limit, limit));
        }

        /// <summary>Keep steering available along the wall, even during protection. Charge once per continuous scrape.</summary>
        private void ConstrainPilot()
        {
            var gap = Passage.Opening(Torso.X, Tick, TorsoRadius);
            // At the bottom of the screen, slide left along the 45-degree ceiling instead of leaving the field.
            float back = Math.Max(0, gap.X - PilotMax.Y);
            float y = Math.Clamp(Torso.Y, gap.X, gap.Y);
            if (Torso.Y != y || back > 0)
            {
                Torso = new Vector2(Torso.X - back, y - back);
                if (!touchingWall) Hurt(y == gap.X ? "shaft-ceiling" : "shaft-floor");
                touchingWall = true;
            }
            else if (y > gap.X + 3 && y < gap.Y - 3) touchingWall = false;
        }

        /// <summary>Advances islands and applies damage on entry into a continuous torso overlap.</summary>
        private void MoveIslands()
        {
            foreach (var island in islands)
            {
                island.Fly(CameraTravel);
                if (island.LaunchFireball)
                {
                    // Cast into the field from each side. The second eruption falls behind the moving vent.
                    var mouth = new Vector2(island.Position.X, 708);
                    var velocity = new Vector2(mouth.X > 640 ? -282 : 195, -612);
                    shots.Add(new Shot(ShotKind.Seed, mouth, velocity, 1, island.Data.id)
                        { Pattern = SeedPattern.Arc, GroundSource = island.Prop });
                    CueAt(Cue.Volley, mouth, island.Data.id);
                }
                bool touching = island.Touches(Torso, TorsoRadius);
                if (touching && !island.Touching) Hurt(island.Data.id);
                island.Touching = touching;
            }
            islands.RemoveAll(island => island.Position.X < -island.Data.width);
        }

        /// <summary>Award each record once. Completing the five-record set adds the Perfect Album bonus.</summary>
        private void MoveRecords()
        {
            for (int i = records.Count - 1; i >= 0; i--)
            {
                var record = records[i];
                record.Fly();
                if (Hearts > 0 && Overlaps(record.Position, Torso, 21))
                {
                    int award = Award(500, true);
                    if (++RecordsCollected == GardenTuning.AlbumSize) award += Award(GardenTuning.AlbumBonus, fixedBonus: true);
                    events.Add(new GardenEvent(Cue.Record, record.Position, record.Source, award, recordNumber: RecordsCollected));
                    records.RemoveAt(i);
                }
                else if (record.Position.X < -40) records.RemoveAt(i);
            }
        }

        /// <summary>Moves kitten pickups, awards collected rescues, and removes passing pickups.</summary>
        private void MoveRescues()
        {
            for (int index = rescues.Count - 1; index >= 0; index--)
            {
                var rescue = rescues[index];
                rescue.Fly();
                if (Passage != null)
                {
                    var gap = Passage.Opening(rescue.Position.X, Tick, 24);
                    rescue.Position.Y = Math.Clamp(rescue.Data.y, gap.X, gap.Y);
                }
                if (Overlaps(rescue.Position, Torso, 31))
                {
                    int award = 0;
                    if (Kittens < stage.EffectiveKittenCap) Kittens++;
                    else award = 100;
                    award = Award(award);
                    Feats.peakKittens = Math.Max(Feats.peakKittens, Kittens);
                    collectedRescues++;
                    events.Add(new GardenEvent(Cue.Rescue, Torso, rescue.Data.id, award));
                    rescues.RemoveAt(index);
                }
                else if (rescue.Position.X < -30) rescues.RemoveAt(index);
            }
        }

        private int Density => Difficulty == PracticeDifficulty.Easy ? -1 : Difficulty == PracticeDifficulty.Hard ? 1 : 0;

        /// <summary>Frame a light volley with curved wings. Leave space for the original shot and a lane either side.</summary>
        private void AddWings(Flower flower, Vector2 aim)
        {
            int slot = stage.campaignSlot;
            int elapsed = Tick / GardenTuning.Hz - 20;
            if (slot < 1 || elapsed < 0 || flower.Rooted || !InPlayfield(flower.Position) || aim.X > -300 ||
                flower.Attack is not ("lane-shot" or "aim" or "aimed" or "echo" or "rivet" or "fork" or
                    "pin-pass" or "positive" or "negative" or "ray" or "ripple" or "ricochet")) return;

            // Budget only the optional pairs. Never cut an authored pattern in half or fill a telegraphed gap.
            int room = (12 + 5 * slot) * (4 + Density) / 4;
            if (Passage != null) room = room * 2 / 3;
            foreach (var shot in shots)
                if (VisibleHostile(shot) && --room < 2) return;
            int pairs = Math.Min(room / 2, 1 + slot / 3 + Density);
            // Introduce the extra rows one pair at a time as the opening formations pass.
            pairs = Math.Min(pairs, 1 + elapsed / 8);
            WingPairs(flower, flower.Position, Vector2.Normalize(aim), pairs);
        }

        /// <summary>Fan outward then level off at different speeds, tracing two hooked rows around the launch bearing.</summary>
        private void WingPairs(Flower flower, Vector2 origin, Vector2 heading, int pairs)
        {
            var normal = new Vector2(-heading.Y, heading.X);
            for (int i = 0; i < pairs; i++)
            {
                var drift = heading * (242 - 21 * i);
                var swing = normal * (158 + 62 * i);
                for (int side = -1; side <= 1; side += 2)
                    shots.Add(new Shot(flower, origin, drift + swing * side)
                        { Pattern = SeedPattern.Wing, WaveDrift = drift, WaveSwing = swing * side });
            }
        }

        /// <summary>Roll two hollow rosettes down the shoulders of the aimed fan without sealing its central lane.</summary>
        private void BossWreath(Flower boss, Vector2 heading)
        {
            int petals = (boss.Wave.midBoss ? 4 : 6) + Density + boss.Act.Phase;
            var across = new Vector2(-heading.Y, heading.X);
            for (int side = -1; side <= 1; side += 2)
            {
                var drift = heading * 195 + across * (side * 44);
                var origin = boss.Position + across * (side * (boss.Wave.midBoss ? 66 : 112));
                for (int i = 0; i < petals; i++)
                {
                    float angle = 2 * MathF.PI * i / petals + boss.VolleyCount * .42f;
                    var spoke = heading * MathF.Cos(angle) + across * (side * MathF.Sin(angle));
                    shots.Add(new Shot(boss, origin, drift + spoke * 74)
                        { Pattern = SeedPattern.Wing, WaveDrift = drift, WaveSwing = spoke * 74 });
                }
            }
        }

        /// <summary>Sends two hollow diamonds past the core. The broken corona doubles the base facet count.</summary>
        private void DiamondVolley(Flower sun)
        {
            if (sun.VolleyCount % 3 == 1)
                PrismOrbits(sun, 160, 246);
            else if (sun.InSecondPhase)
                PinwheelVolley(sun);
            sun.VolleyCount++;
            int facets = (sun.InSecondPhase ? 8 : 4) + 2 * Density;
            float separation = 224 - 7 * Density;
            for (int bank = -1; bank <= 1; bank += 2)
            {
                var center = sun.Position + new Vector2(-54, bank * separation);
                for (int facet = 0; facet < facets; facet++)
                {
                    double angle = 2 * Math.PI * facet / facets;
                    var offset = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
                    offset /= Math.Abs(offset.X) + Math.Abs(offset.Y);
                    var origin = center + new Vector2(46 * offset.X, 39 * offset.Y);
                    shots.Add(new Shot(sun, origin, new Vector2(-265, bank * 7)));
                }
            }
        }

        /// <summary>Vary the projectile rhythm independently of the continuous flare and beam clock.</summary>
        private void LadySolVolley(Flower sol)
        {
            var pattern = BossAct.SolarVolley(sol.VolleyCount);
            if (pattern == SeedPattern.Sunbow) SunbowPair(sol);
            else if (pattern == SeedPattern.Eclipse)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var start = sol.Position + new Vector2(-135, side * 94);
                    shots.Add(new Shot(sol, start, new Vector2(-236, side * 56))
                        { Pattern = SeedPattern.Eclipse, BurstIn = 76 });
                }
            }
            else if (pattern == SeedPattern.SunRain)
            {
                // Alternate the hot edge. The stagger leaves diagonal corridors between the meteors.
                int side = sol.Bank;
                for (int i = 0; i < sol.Act.SunRainCount; i++)
                {
                    var start = sol.Act.SunRainOrigin(i, side);
                    shots.Add(new Shot(sol, start, new Vector2(-192, side * (68 + i % 3 * 74)))
                        { Pattern = SeedPattern.SunRain });
                }
            }
            else if (pattern == SeedPattern.Kiss)
            {
                const int fuse = 135;
                var lips = sol.Position + BossAct.SolLips;
                var target = new Vector2(502, Math.Clamp(Torso.Y, 245, 475));
                shots.Add(new Shot(sol, lips, (target - lips) * (GardenTuning.Hz / (float)fuse))
                    { Pattern = SeedPattern.Kiss, BurstIn = fuse });
                // Give the heart a full second to open before the next volley.
                sol.NextVolley = sol.Age + fuse + GardenTuning.Hz;
            }
            else
            {
                int count = 12 + 2 * (Density + sol.Act.Phase);
                for (int ray = 0; ray < count; ray++)
                {
                    float angle = (ray + .5f) * 2 * MathF.PI / count;
                    var radial = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                    var drift = radial * 108 - new Vector2(BossAct.CoronaSpeed, 0);
                    var curl = new Vector2(-radial.Y, radial.X) * 80;
                    shots.Add(new Shot(sol, sol.Position + radial * 54, drift)
                        { Pattern = SeedPattern.Wave, WaveDrift = drift, WaveSwing = curl });
                }
            }
            sol.VolleyCount++;
        }

        /// <summary>Weave mirrored dart streams from the crown. Every pair follows the same two curves.</summary>
        private void SunbowPair(Flower sol)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var start = sol.Position + new Vector2(-166, side * 148);
                shots.Add(new Shot(sol, start, new Vector2(-270, 0))
                    { Pattern = SeedPattern.Sunbow, WaveSwing = new Vector2(0, -side * 386) });
            }
        }

        /// <summary>Split each surviving disc into a crescent fan, leaving an opening between the two banks.</summary>
        private bool SplitEclipse(Shot disc)
        {
            if (disc.TravelTicks < disc.BurstIn) return false;
            int rays = 3 + Density;
            for (int i = -rays; i <= rays; i++)
            {
                float angle = Math.Sign(disc.Velocity.Y) * .18f + i * .48f / rays;
                var velocity = new Vector2(-MathF.Cos(angle), MathF.Sin(angle)) * 268;
                shots.Add(new Shot(disc, velocity)
                    { Pattern = SeedPattern.Crescent });
            }
            CueAt(Cue.Volley, disc.Position, disc.Source);
            return true;
        }

        // Expansion speeds along one lobe, from the notch to the point. Mirror only the interior
        // samples so the two halves share their tips and leave a gap at the leading edge.
        private static readonly Vector2[] HeartLobe =
        {
            new(0, -64), new(31, -102), new(76, -116), new(119, -99), new(142, -62),
            new(142, -23), new(121, 24), new(85, 62), new(43, 99), new(0, 140)
        };

        /// <summary>Only a surviving kiss can open. Each spark expands for 1.5 seconds, then drifts with the outline.</summary>
        private bool OpenKiss(Shot heart)
        {
            if (heart.TravelTicks < heart.BurstIn) return false;
            var drift = new Vector2(-128, 0);
            foreach (var point in HeartLobe)
            {
                shots.Add(new Shot(heart, drift + point)
                    { Pattern = SeedPattern.Heart, WaveDrift = drift });
                if (point.X > 0)
                    shots.Add(new Shot(heart, drift + new Vector2(-point.X, point.Y))
                        { Pattern = SeedPattern.Heart, WaveDrift = drift });
            }
            CueAt(Cue.Volley, heart.Position, heart.Source);
            return true;
        }

        /// <summary>Alternate ballistic moons with a dust fan whose central gap stays on the pilot’s launch lane.</summary>
        private void SaturnVolley(Flower saturn)
        {
            var origin = saturn.Position + BossAct.SaturnMuzzle;
            int phase = saturn.Act.Phase;
            if (saturn.Bank < 0)
            {
                // Stagger the apices while keeping every arc below the ceiling.
                int count = 3 + Density + phase;
                for (int i = 0; i < count; i++)
                {
                    float rise = 292 + 190f * i / (count - 1);
                    shots.Add(new Shot(saturn, origin, new Vector2(-316, -rise))
                        { Pattern = SeedPattern.Moon });
                }
            }
            else
            {
                var target = Torso - origin;
                float aim = MathF.Atan2(target.Y, target.X);
                int pairs = 3 + Density + phase;
                for (int i = 0; i < pairs; i++)
                {
                    float offset = .13f + i * .116f;
                    Seed(saturn, aim + offset, 270 + 8 * i, SeedPattern.Stardust, origin);
                    Seed(saturn, aim - offset, 270 + 8 * i, SeedPattern.Stardust, origin);
                }
            }
            saturn.VolleyCount++;
        }

        /// <summary>Leaves the initial aim line open between two accelerating flares.</summary>
        private void CometVolley(Flower flower, float angle)
        {
            for (int side = -1; side <= 1; side += 2)
                Seed(flower, angle + side * .18f, 144, SeedPattern.Comet);
        }

        /// <summary>Weaves a mirrored pair across a fixed heading, leaving the pilot free to dodge after launch.</summary>
        private void RippleVolley(Flower flower, Vector2 heading)
        {
            var drift = heading * 248;
            var swing = new Vector2(heading.Y, -heading.X) * 148;
            var pattern = flower.Enemy == "ElectricEel" ? SeedPattern.Spark : SeedPattern.Wave;
            for (int side = -1; side <= 1; side += 2)
                shots.Add(new Shot(flower, flower.Position, drift)
                    { Pattern = pattern, WaveDrift = drift, WaveSwing = swing * side });
        }

        /// <summary>Banks a pair off opposite rims of the playfield, once each.</summary>
        private void RicochetVolley(Flower flower, Vector2? origin = null)
        {
            for (int side = -1; side <= 1; side += 2)
                shots.Add(new Shot(flower, origin ?? flower.Position, new Vector2(-234, side * 182))
                    { Pattern = SeedPattern.Ricochet });
        }

        /// <summary>Turns a six-point wheel for one second before releasing its spokes on tangents.</summary>
        private void PinwheelVolley(Flower flower)
        {
            for (int ray = 0; ray < 6; ray++)
            {
                double angle = ray * Math.PI / 3 + flower.Age * .012;
                var radial = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
                shots.Add(new Shot(flower, flower.Position, radial * 100 - new Vector2(248, 0))
                    { Pattern = SeedPattern.Pinwheel });
            }
        }

        /// <summary>Fires from the high coil, alternating the dominant bank at half health.</summary>
        private void CoilVolley(Flower conductor)
        {
            if (conductor.InSecondPhase && conductor.Bank < 0) RicochetVolley(conductor);
            for (int bank = -1; bank <= (conductor.InSecondPhase ? 1 : -1); bank += 2)
            {
                var origin = conductor.Position + new Vector2(-55, bank * 49);
                int width = (conductor.InSecondPhase ? (bank == conductor.Bank ? 3 : 1) : 2) + Density;
                for (int ray = -width; ray <= width; ray++)
                    shots.Add(new Shot(conductor, origin, new Vector2(-250, bank * (32 + ray * 36))));
            }
            if (conductor.InSecondPhase) conductor.VolleyCount++;
        }

        /// <summary>Opens five steady lanes before the faster second beat.</summary>
        private void PollenFan(Flower flower)
        {
            if (flower.Position.X < 0) return;
            for (int lane = -2; lane <= 2; lane++)
                shots.Add(new Shot(flower, flower.Position, new Vector2(-236, lane * 45)));
        }

        /// <summary>Launches three flares that accelerate into the spaces inside the first fan.</summary>
        private void PollenComets(Flower flower)
        {
            if (flower.Position.X < 0) return;
            int bend = flower.Position.Y < 360 ? 13 : -13;
            for (int lane = -1; lane <= 1; lane++)
                shots.Add(new Shot(flower, flower.Position, new Vector2(-144, lane * 27 + bend))
                    { Pattern = SeedPattern.Comet });
        }

        /// <summary>Alternates scalloped waves with expanding rosettes above and below the center lane.</summary>
        private void SolarVolley(Flower bloom)
        {
            float x = bloom.Position.X - 110;
            if (bloom.SolarGap is int gap)
            {
                int halfGap = 153 - 22 * Density;
                for (int y = 8; y < 720; y += 22)
                {
                    if (Math.Abs(y - gap) <= halfGap) continue;
                    float curl = 32 * (float)Math.Cos((y - gap) * Math.PI / 110);
                    shots.Add(new Shot(bloom, new Vector2(x + curl, y),
                        new Vector2(-228, 0)));
                }
            }
            else
            {
                int petals = (bloom.InSecondPhase ? 28 : 18) + 4 * Density;
                for (int side = -1; side <= 1; side += 2)
                {
                    var origin = new Vector2(x, bloom.Wave.y + side * 156);
                    for (int petal = 0; petal < petals; petal++)
                    {
                        double angle = petal * Math.PI * 2 / petals + side * bloom.VolleyCount * .29;
                        float radius = bloom.InSecondPhase ? 65 + 18 * (float)Math.Cos(5 * angle) : 60;
                        var drift = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * radius;
                        shots.Add(new Shot(bloom, origin, drift - new Vector2(228, 0))
                        {
                            // Stop the petals spreading before they close the center lane at the left edge.
                            SpreadTicks = 86
                        });
                    }
                }
            }
            bloom.VolleyCount++;
        }

        /// <summary>Sends a curtain of seeds with an opening that shifts between volleys and narrows in phase two.</summary>
        private void TideVolley(Flower ray)
        {
            float current = ray.InSecondPhase ? ray.Bank * 7 : 0;
            if (ray.InSecondPhase && ray.VolleyCount++ % 2 == 0) RippleVolley(ray, -Vector2.UnitX);
            float gapY = ray.Position.Y + 80 * (float)Math.Sin(ray.Age / 95f);
            float halfGap = (ray.InSecondPhase ? 73 : 76) - 24 * Density;
            for (int y = 24; y < 720; y += 32)
            {
                if (Math.Abs(y - gapY) <= halfGap) continue;
                shots.Add(new Shot(ray, new Vector2(ray.Position.X - 40, y),
                    new Vector2(-255, current)));
            }
        }

        /// <summary>Expands one speaker pulse as interceptable seeds with a clear opening facing left.</summary>
        private void BassRing(Flower speaker)
        {
            const int spokes = 32;
            for (int i = -13; i <= 13; i++)
                Seed(speaker, i * (2 * (float)Math.PI / spokes), 245);
        }

        /// <summary>Emits one hostile seed from a flower at the given angle in radians and speed in pixels per second.</summary>
        private void Seed(Flower flower, float angle, int speed, SeedPattern pattern = SeedPattern.Straight, Vector2? origin = null)
        {
            var direction = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
            shots.Add(new Shot(flower, origin ?? flower.Position, direction * speed)
            {
                Pattern = pattern, GroundSource = flower.Rooted ? flower.Enemy : null,
                LaunchIsland = direction.Y > 0 ? flower.Perch : null
            });
        }

        /// <summary>Integrates projectile travel and removes shots consumed by collisions or the playfield edges.</summary>
        private void MoveShots()
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var shot = shots[i];
                if (shot.Kind == ShotKind.Bomb) shot.Velocity.Y += 650f / GardenTuning.Hz;
                float rate = shot.Kind == ShotKind.Seed && Tick < slowUntil ? slowRate : 1f;
                int banks = shot.Bounces;
                if (shot.Pattern != SeedPattern.Straight || shot.GroundSource != null || shot.Kind == ShotKind.Groundwave)
                    shot.Bend(rate);
                if (shot.Pattern == SeedPattern.BankBall && shot.Bounces != banks)
                    CueAt(Cue.Impact, shot.Position, shot.Source);
                var step = shot.Velocity * rate / GardenTuning.Hz;
                if (shot.Playback != null)
                {
                    if (!shot.PlaySample(rate))
                    {
                        shots.RemoveAt(i);
                        continue;
                    }
                }
                else if (shot.LaunchIsland != null) shot.LeavePlatform(step);
                else shot.Position += step;
                if (shot.SpreadTicks > 0 && --shot.SpreadTicks == 0) shot.Velocity = new Vector2(-228, 0);
                if (Heroine == Heroine.DiscoQueen && shot.Kind == ShotKind.Bomb &&
                    shot.Position.Y >= Ground && shot.Bounces < 2)
                {
                    shot.Position.Y = Ground - 1;
                    shot.Velocity.Y = -310 + 60 * shot.Bounces++;
                    CueAt(Cue.Land, shot.Position, shot.Source);
                }
                if (Shielded(shot) || CyclePrism(shot) || HitIsland(shot) || Hit(shot) ||
                    (shot.Pattern is SeedPattern.Bloom or SeedPattern.Card && OpenPrismShot(shot)) ||
                    (shot.Pattern == SeedPattern.Kiss && OpenKiss(shot)) ||
                    (shot.Pattern == SeedPattern.Eclipse && SplitEclipse(shot)) ||
                    (shot.Pattern == SeedPattern.FilmFrame && BurstFrame(shot, rate)) ||
                    shot.Position.X < -20 || shot.Position.X > 1340 ||
                    Math.Abs(shot.Position.Y - FieldCenter.Y) > 376 + shot.StereoReach)
                    shots.RemoveAt(i);
            }
        }

        /// <summary>Returns whether solid terrain intercepted the shot and emits the corresponding impact cue.</summary>
        private bool HitIsland(Shot shot)
        {
            if (shot.Kind == ShotKind.Groundwave) return false;
            float radius = shot.Kind == ShotKind.Bomb ? 8 : shot.Kind == ShotKind.Seed ? shot.SeedRadius : 5;
            if (Passage != null)
            {
                var gap = Passage.Opening(shot.Position.X, Tick, radius);
                if (shot.Position.Y < gap.X || shot.Position.Y > gap.Y)
                {
                    CueAt(shot.Kind == ShotKind.Bomb ? Cue.Land : Cue.Terrain, shot.Position, "shaft-wall");
                    return true;
                }
            }
            foreach (var island in islands)
            {
                // The rising fireball can pass through its own jet, but other machinery blocks it.
                if (shot.GroundSource == "vent" && shot.Source == island.Data.id) continue;
                if (!island.Touches(shot.Position, radius)) continue;
                CueAt(shot.Kind == ShotKind.Bomb ? Cue.Land : Cue.Terrain, shot.Position, island.Data.id);
                return true;
            }
            return false;
        }

        /// <summary>Consumes forward bolts that touch a Prism and cycles an eligible face once per tick.</summary>
        private bool CyclePrism(Shot shot)
        {
            if (shot.Kind != ShotKind.Bolt || !Prism.HasValue ||
                !Overlaps(shot.Position, Prism.Value, 23)) return false;
            if (PrismCanCycle && PrismColor != PrismKind.SpectrumBreak && prismContacts.Add(shot.DischargeId) &&
                lastPrismCycleTick != Tick)
            {
                PrismColor = PrismColor == PrismKind.Power ? PrismKind.Sunburst :
                    PrismColor == PrismKind.Sunburst ? PrismKind.Groundwave :
                    PrismColor == PrismKind.Groundwave ? PrismKind.StarLance : PrismKind.Power;
                prismCycles++;
                lastPrismCycleTick = Tick;
                CueAt(Cue.PrismCycle, Prism.Value, PrismColor.ToString());
            }
            return true;
        }

        /// <summary>Resolves a projectile against the torso, ground, or flowers and reports whether to consume it.</summary>
        private bool Hit(Shot shot)
        {
            if (shot.Kind == ShotKind.Seed)
            {
                float radius = TorsoRadius + shot.SeedRadius;
                var contact = shot.Position;
                if (shot.Pattern == SeedPattern.Stereo)
                {
                    float reach = shot.StereoReach;
                    contact.Y += Math.Clamp(Torso.Y - contact.Y, -reach, reach);
                }
                if (!Overlaps(contact, Torso, radius))
                {
                    bool close = Overlaps(contact, Torso, radius + GardenTuning.GrazeWidth);
                    if (close) shot.Graze.Track(contact, shot.Velocity, Vector2.Distance(contact, Torso) - radius);
                    Graze(ref shot.Graze, close, 50, shot.Source);
                    return false;
                }
                Hurt(shot.Source);
                return true;
            }

            if (Pinball && HitTable(shot)) return true;
            bool bomb = shot.Kind == ShotKind.Bomb;
            bool landed = bomb && shot.Position.Y >= Ground;
            if (landed)
            {
                shot.Position.Y = Ground;
                CueAt(Cue.Land, shot.Position, shot.Source);
            }
            for (int i = flowers.Count - 1; i >= 0; i--)
            {
                var flower = flowers[i];
                if (shot.Kind == ShotKind.Groundwave && !flower.Rooted) continue;
                if (shot.HitTargets?.Contains(flower) == true) continue;
                float radius = flower.Radius + (landed ? 55 : 5);
                if (shot.Kind == ShotKind.Groundwave) radius += 26;
                if (!flower.Touches(shot.Position, radius)) continue;
                if (flower.Enemy == "Pinwheel" && shot.Kind is ShotKind.Bolt or ShotKind.KittenBolt &&
                    shot.Position.X < flower.Position.X && RacePose.Shielded(flower.Age))
                {
                    CueAt(Cue.Terrain, shot.Position, flower.Wave.id);
                    return true;
                }
                if (flower.Enemy == "GiantClam" && ReefPose.Opening(flower) < .5f &&
                    shot.Kind is ShotKind.Bolt or ShotKind.KittenBolt)
                {
                    CueAt(Cue.Terrain, shot.Position, flower.Wave.id);
                    return true;
                }
                Damage(flower, shot.Damage, landed ? flower.Position : shot.Position,
                    shot.Kind == ShotKind.Lance ? PrismKind.StarLance :
                    shot.Kind == ShotKind.Groundwave ? PrismKind.Groundwave : null,
                    bomb ? -Vector2.UnitY : shot.Velocity);
                if (shot.DischargeId != 0 && successfulDischarges.Add(shot.DischargeId))
                {
                    if (bomb) accuracy.bombHits++;
                    else accuracy.fireHits++;
                }
                if (flower.Health <= 0) flowers.RemoveAt(i);
                if (shot.HitTargets != null)
                    shot.HitTargets.Add(flower);
                else if (!landed) return true;
            }
            return landed;
        }

        /// <summary>Applies flower damage, emits phase or defeat cues, and grants the score and authored drop.</summary>
        private void Damage(Flower flower, int damage, Vector2? contact = null, PrismKind? prism = null,
            Vector2 impulse = default)
        {
            int phase = BossAct.PhaseAt(flower.Health, flower.MaxHealth);
            int duration = flower.MinFightTicks;
            if (flower.Age < duration)
            {
                // Limit cumulative damage across all weapons. Missed shots leave room for later bursts.
                int floor = flower.MaxHealth - flower.MaxHealth * flower.Age / duration;
                if (flower.Health >= floor) damage = Math.Min(damage, flower.Health - floor);
            }
            flower.Health -= damage;
            if (flower.Health > 0)
            {
                flower.LastHitAge = flower.Age;
                if (flower.Enemy == "PopStar" && flower.TicksSinceVolley > 48)
                    flower.NextVolley = Math.Min(flower.NextVolley, flower.Age + 14);
                if (flower.Act != null && !flower.Wave.midBoss &&
                    phase != BossAct.PhaseAt(flower.Health, flower.MaxHealth))
                    CueAt(Cue.BossPhase, flower.Position, phase == 0 ? flower.Wave.phaseTitle : "Final movement");
                else if (flower.Boss && flower.Act == null && !flower.Wave.midBoss &&
                    flower.Health <= flower.MaxHealth / 2 && flower.Health + damage > flower.MaxHealth / 2)
                    CueAt(Cue.BossPhase, flower.Position, flower.Wave.phaseTitle ?? "Solar Bloom opens");
                CueAt(Cue.Impact, contact ?? flower.Position, flower.Wave.id);
                return;
            }
            if (flower.Enemy == "EightBall")
            {
                Serve(flower.Position, new Vector2(-268, -181), 1);
                Serve(flower.Position, new Vector2(-293, 192), 2);
            }
            if (flower.Boss && !flower.Wave.midBoss)
            {
                Feats.bossNoSpecial |= releases == bossReleases;
                Feats.bossNoHit |= hitsTaken == bossHits;
            }
            defeated++;
            int rate = Multiplier;
            int killPoints = Award(flower.Wave.midBoss ? 1500 : flower.Boss ? 5000 : flower.Tail.Count > 0 || flower.Machine != null ? 500 : flower.Rooted ? 250 : 100, true);
            int match = prism.HasValue && flower.PrismTarget == prism.Value.ToString() ? Award(500) : 0;
            // Optional machinery rewards must never replace an uncollected courier Prism.
            if (flower.Wave.prism && (flower.Machine == null || !Prism.HasValue))
            {
                Prism = flower.Position;
                PrismColor = Enum.TryParse(flower.Wave.prismColor, true, out PrismKind kind)
                    ? kind : PrismKind.Power;
                PrismCanCycle = !flower.Wave.prismLocked;
                prismCycles = 0;
                prismContacts.Clear();
                lastPrismCycleTick = -1;
            }
            events.Add(new GardenEvent(Cue.Burst, flower.Position, flower.Wave.id, match,
                enemy: flower.Enemy, boss: flower.Boss && !flower.Wave.midBoss, tail: flower.Tail,
                midBoss: flower.Wave.midBoss, killPoints: killPoints, matchedPrism: match > 0 ? prism : null,
                defeated: flower, multiplier: rate, impulse: impulse == Vector2.Zero ? default : Vector2.Normalize(impulse)));
        }

        /// <summary>Drifts the current Prism and awards its visible face on contact with the torso.</summary>
        private void MovePrism()
        {
            if (!Prism.HasValue) return;
            var position = Prism.Value - new Vector2(2.7f, 0);
            if (Passage != null)
            {
                var gap = Passage.Opening(position.X, Tick, 24);
                position.Y = Math.Clamp(position.Y, gap.X, gap.Y);
            }
            if (Overlaps(position, Torso, 27))
            {
                // The starting face plus three actual changes visits all four standard colors.
                Feats.remix |= prismCycles >= 3;
                bool atCap = PrismColor == PrismKind.Power ? Power >= GardenTuning.MaxPower :
                    ChargeKind == PrismColor && Charges >= GardenTuning.ChargeCap;
                if (PrismColor == PrismKind.Power)
                {
                    if (Power < GardenTuning.MaxPower) Power++;
                    else Award(100);
                    Feats.prismMask |= 1 << (int)PrismKind.Power;
                    Feats.maxPower |= Power == GardenTuning.MaxPower;
                }
                else if (ChargeKind == PrismColor)
                    Charges = Math.Min(GardenTuning.ChargeCap, Charges + 1);
                else
                {
                    ChargeKind = PrismColor;
                    Charges = 1;
                }
                Prism = null;
                events.Add(new GardenEvent(Cue.Power, Torso, PrismColor == PrismKind.Power ? "green-power" : PrismColor.ToString(),
                    prismLevel: PrismColor == PrismKind.Power ? 0 : Charges, atCap: atCap));
            }
            else Prism = position.X < -25 ? (Vector2?)null : position;
        }

        /// <summary>Taper early-stage protection without shifting authored dodge windows. Unranked fixtures retain their base values.</summary>
        internal static int RecoveryTicks(int slot, PracticeDifficulty level)
        {
            int remaining = slot is >= 1 and <= 10 ? 10 - slot : 0;
            return level switch
            {
                PracticeDifficulty.Easy => 150 + remaining * 3,
                PracticeDifficulty.Hard => 100 + remaining,
                _ => 100 + remaining * 2
            };
        }

        /// <summary>Apply hit feedback and recovery in every mode. Flight School keeps the pilot's health intact.</summary>
        private void Hurt(string source)
        {
            if (Protected || Hearts == 0) return;
            hitsTaken++;
            if (Groove > 0) CueAt(Cue.GrooveBreak, Torso, source);
            Groove = 0;
            if (LessonStep == 0)
            {
                if (Reserve > 0) Reserve--;
                else Hearts--;
            }
            Kittens = Math.Max(0, Kittens - stage.kittenLossPerHit);
            protectedUntil = Tick + RecoveryTicks(stage.campaignSlot, Difficulty);
            CueAt(Cue.Hurt, Torso, source);
        }

        /// <summary>Resolve a single safe pass after leaving the near-miss band or when a live beam ends.</summary>
        private void Graze(ref GrazePass pass, bool close, int award, string source)
        {
            if (!pass.ExitedSafely(close, Protected || Hearts == 0)) return;
            if (bossEntered.HasValue && Tick - bossEntered.Value >= 30 * GardenTuning.Hz) return;
            grazes++;
            award = Award(award, true);
            var point = pass.Direction == Vector2.Zero ? Torso : pass.Contact;
            events.Add(new GardenEvent(Cue.Graze, point, source, award, impulse: pass.Direction, tightGraze: pass.Tight));
        }

        /// <summary>Tests circular contact against an inclusive combined radius in playfield pixels.</summary>
        private static bool Overlaps(Vector2 a, Vector2 b, float radius) =>
            Vector2.DistanceSquared(a, b) <= radius * radius;

        /// <summary>Appends a confirmed outcome to the current tick’s event buffer.</summary>
        private void CueAt(Cue cue, Vector2 position, string source) =>
            events.Add(new GardenEvent(cue, position, source));
    }
}
