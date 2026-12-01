using System;
using System.Collections.Generic;
using System.Numerics;

namespace SpaceGirl
{
    /// <summary>Prototype weapon values kept together until playtest balance is approved.</summary>
    internal static class GardenTuning
    {
        internal const int MaxPower = 3, ChargeCap = 2;
        internal const int FireCadence = 9, BombCadence = 28;
        internal const int Power1Damage = 12, Power2BoltDamage = 8;
        internal const int Power3CenterDamage = 14, Power3SideDamage = 5;
        internal const int BombDamage = 32, GroundwaveDamage = 62, LanceDamage = 75;
        internal const int SpectrumBulletScore = 10;
        internal const int SunburstStartRadius = 25, SunburstGrowth = 11, SunburstMaxRadius = 220;
    }

    /// <summary>One seeded run. The simulation owns time, collisions and awards in playfield pixels.</summary>
    internal sealed class GardenEncounter : IGardenSpawns, IGardenReadout
    {
        internal const int Hz = 60;
        internal const int Ground = 673;
        internal const float TorsoRadius = 6.5f;
        private readonly GardenTimeline timeline;
        private readonly GardenStageData stage;
        private readonly List<Flower> flowers = new List<Flower>();
        private readonly List<Shot> shots = new List<Shot>();
        private readonly List<GardenIsland> islands = new List<GardenIsland>();
        private readonly List<GardenRescue> rescues = new List<GardenRescue>();
        private int nextFire, nextBomb, nextKittenFire, protectedUntil;
        private int lastPrismCycleTick = -1;
        private int pulseStarted = -1;
        private Vector2 pulseOrigin;
        private float middleRate, groundStep = 2.5f;

        internal GardenEncounter(GardenStageData stage)
        {
            this.stage = stage;
            timeline = new GardenTimeline(stage);
            middleRate = Math.Max(.35f, stage.sections is { Length: > 0 } ? stage.sections[0].landmarkRate : .4f);
        }
        internal IReadOnlyList<Flower> Flowers => flowers;
        internal IReadOnlyList<Shot> Shots => shots;
        internal IReadOnlyList<GardenIsland> Islands => islands;
        internal IReadOnlyList<GardenRescue> Rescues => rescues;
        internal GardenSection Section => timeline.Section;
        internal Flower Boss => flowers.Find(f => f.Boss);
        internal Vector2 KittenPosition(int index) => Torso + new Vector2(-58 - index * 29, 34 + index * 17);
        internal List<GardenEvent> Events { get; } = new List<GardenEvent>();
        internal Vector2 Torso { get; private set; } = new Vector2(220, 360);
        internal Vector2? Prism { get; private set; }
        internal PrismKind PrismColor { get; private set; } = PrismKind.Power;
        internal bool PrismCanCycle { get; private set; }
        internal float PulseRadius => pulseStarted < 0 ? 0 : Math.Min(GardenTuning.SunburstMaxRadius,
            GardenTuning.SunburstStartRadius + (Tick - pulseStarted) * GardenTuning.SunburstGrowth);
        internal Vector2 PulseOrigin => pulseOrigin;
        internal int Tick { get; private set; }
        internal float FarScroll { get; private set; }
        internal float MiddleScroll { get; private set; }
        internal float GroundScroll { get; private set; }
        internal float SkyPhase { get; private set; }
        internal bool Protected => Tick < protectedUntil;
        internal bool Cleared { get; private set; }
        public int Hearts { get; private set; } = 3;
        public int Power { get; private set; } = 1;
        public int Score { get; private set; }
        public PrismKind? ChargeKind { get; private set; }
        public int Charges { get; private set; }
        public int Kittens { get; private set; }
        public int BossHealth => Boss?.Health ?? 0;
        public int BossMaxHealth => Boss?.MaxHealth ?? 0;

        internal void Step(IFlightInput input)
        {
            Events.Clear();
            if (Hearts == 0 || Cleared) return;
            var command = input.ReadTick(Tick);
            var previousSection = timeline.Section;
            timeline.Advance(Tick, this);
            if (timeline.Section != previousSection && timeline.Section != null)
                CueAt(Cue.Section, Torso, timeline.Section.title);
            AdvanceScenery();
            Torso = Vector2.Clamp(Torso + command.Movement * (430f / Hz),
                new Vector2(64, 33), new Vector2(1237, 686));
            FireWeapons(command);
            MoveFlowers();
            MoveIslands();
            ExpandPulse();
            MoveShots();
            MovePrism();
            MoveRescues();
            Cleared = Hearts > 0 && Tick >= stage.minimumTicks - 1 && timeline.Finished && flowers.Count == 0 &&
                !shots.Exists(s => s.Kind == ShotKind.Seed) && !Prism.HasValue;
            Tick++;
        }

        /// <summary>Accumulates visual travel and changes layer speeds gradually across stage markers.</summary>
        private void AdvanceScenery()
        {
            float targetRate = Math.Max(.35f, timeline.Section?.landmarkRate ?? .4f);
            middleRate += Math.Clamp(targetRate - middleRate, -.002f, .002f);
            FarScroll += 2.5f * Math.Max(.15f, middleRate * .45f);
            MiddleScroll += 2.5f * middleRate;
            SkyPhase += (timeline.Section?.skyRate ?? .02f) / 7f;

            float targetGroundStep = Boss != null ? .35f : 2.5f;
            groundStep += Math.Clamp(targetGroundStep - groundStep, -.04f, .04f);
            GroundScroll += groundStep;
        }

        void IGardenSpawns.Spawn(Wave wave, float phase) => flowers.Add(new Flower(wave, phase));
        void IGardenSpawns.Spawn(GardenIslandData island) => islands.Add(new GardenIsland(island));
        void IGardenSpawns.Spawn(GardenRescueData rescue) => rescues.Add(new GardenRescue(rescue));

        private void FireWeapons(FlightCommand command)
        {
            var muzzle = Torso + new Vector2(50, -10);
            if (command.Fire && Tick >= nextFire)
            {
                nextFire = Tick + GardenTuning.FireCadence;
                if (Power == 1)
                    Bolt(muzzle, GardenTuning.Power1Damage);
                else if (Power == 2)
                {
                    Bolt(muzzle - new Vector2(0, 5), GardenTuning.Power2BoltDamage);
                    Bolt(muzzle + new Vector2(0, 5), GardenTuning.Power2BoltDamage);
                }
                else
                {
                    Bolt(muzzle, GardenTuning.Power3CenterDamage);
                    Bolt(muzzle - new Vector2(0, 7), GardenTuning.Power3SideDamage, -105);
                    Bolt(muzzle + new Vector2(0, 7), GardenTuning.Power3SideDamage, 105);
                }
                CueAt(Cue.Fire, muzzle, "hand");
            }
            if (command.Bomb && Tick >= nextBomb)
            {
                nextBomb = Tick + GardenTuning.BombCadence;
                shots.Add(new Shot(ShotKind.Bomb, muzzle, new Vector2(370, 110), GardenTuning.BombDamage, "ground-bomb"));
                CueAt(Cue.Bomb, muzzle, "ground-bomb");
            }
            if (command.Fire && Kittens > 0 && Tick >= nextKittenFire)
            {
                nextKittenFire = Tick + (stage.kittenFireCadence > 0 ? stage.kittenFireCadence : 30);
                for (int index = 0; index < Kittens; index++)
                {
                    var origin = KittenPosition(index);
                    shots.Add(new Shot(ShotKind.KittenBolt, origin, new Vector2(760, 0), 4, "kitten"));
                }
            }
            if (command.Release && Charges > 0)
                ReleaseCharge(muzzle);
        }

        private void Bolt(Vector2 position, int damage, float verticalSpeed = 0) =>
            shots.Add(new Shot(ShotKind.Bolt, position, new Vector2(840, verticalSpeed), damage, "forward-fire"));

        private void ReleaseCharge(Vector2 muzzle)
        {
            var kind = ChargeKind.Value;
            Charges--;
            if (Charges == 0) ChargeKind = null;
            switch (kind)
            {
                case PrismKind.Sunburst:
                    pulseStarted = Tick;
                    pulseOrigin = muzzle;
                    break;
                case PrismKind.Groundwave:
                    shots.Add(new Shot(ShotKind.Groundwave, new Vector2(muzzle.X, Ground),
                        new Vector2(620, 0), GardenTuning.GroundwaveDamage, "groundwave"));
                    break;
                case PrismKind.StarLance:
                    shots.Add(new Shot(ShotKind.Lance, muzzle, new Vector2(1000, 0), GardenTuning.LanceDamage, "star-lance"));
                    break;
                case PrismKind.SpectrumBreak:
                    int cleared = shots.RemoveAll(s => s.Kind == ShotKind.Seed);
                    Score += cleared * GardenTuning.SpectrumBulletScore;
                    break;
            }
            CueAt(Cue.PrismRelease, muzzle, kind.ToString());
        }

        private void ExpandPulse()
        {
            if (pulseStarted < 0) return;
            float radius = PulseRadius;
            shots.RemoveAll(s => s.Kind == ShotKind.Seed && Overlaps(s.Position, pulseOrigin, radius));
            if (radius >= GardenTuning.SunburstMaxRadius) pulseStarted = -1;
        }

        private void MoveFlowers()
        {
            foreach (var flower in flowers)
            {
                flower.Fly();
                if (Overlaps(flower.Position, Torso, flower.Radius + TorsoRadius))
                    Hurt(flower.Wave.id);
                if (flower.Age != flower.NextVolley) continue;
                flower.NextVolley += flower.Boss ? flower.Health <= flower.MaxHealth / 2 ? 95 : 135 :
                    flower.Wave.repeat;
                var aim = Torso - flower.Position;
                if (aim.LengthSquared() < 1) aim = -Vector2.UnitX;
                float angle = (float)Math.Atan2(aim.Y, aim.X);
                if (flower.Boss)
                {
                    int rays = flower.Health <= flower.MaxHealth / 2 ? 4 : 2;
                    float spacing = flower.Health <= flower.MaxHealth / 2 ? .19f : .25f;
                    for (int ray = -rays; ray <= rays; ray++)
                        if (ray != 0) Seed(flower, angle + ray * spacing, 215);
                }
                else if (flower.Wave.attack == "gap-ring")
                {
                    // Leave the lane aimed at the torso empty for a clearly navigable gap.
                    for (int ray = 1; ray < 16; ray++)
                        Seed(flower, angle + ray * (float)Math.PI / 8, 190);
                }
                else if (flower.Wave.attack == "fork")
                {
                    Seed(flower, angle - .31f, 205);
                    Seed(flower, angle + .31f, 205);
                }
                else Seed(flower, angle, 245);
                CueAt(Cue.Volley, flower.Position, flower.Wave.id);
            }
            flowers.RemoveAll(f => f.Age >= f.Wave.lifetime || f.Position.X < -60);
        }

        private void MoveIslands()
        {
            foreach (var island in islands)
            {
                island.Fly();
                bool touching = Math.Abs(island.Position.X - Torso.X) < island.Data.width / 2f - 10 + TorsoRadius &&
                    Math.Abs(island.Position.Y - Torso.Y) < island.Data.height / 2f - 10 + TorsoRadius;
                if (touching && !island.Touching) Hurt(island.Data.id);
                island.Touching = touching;
            }
            islands.RemoveAll(island => island.Position.X < -island.Data.width);
        }

        private void MoveRescues()
        {
            for (int index = rescues.Count - 1; index >= 0; index--)
            {
                var rescue = rescues[index];
                rescue.Fly();
                if (Overlaps(rescue.Position, Torso, 31))
                {
                    if (Kittens < (stage.kittenCap > 0 ? stage.kittenCap : 3)) Kittens++;
                    else Score += 100;
                    CueAt(Cue.Rescue, Torso, rescue.Data.id);
                    rescues.RemoveAt(index);
                }
                else if (rescue.Position.X < -30) rescues.RemoveAt(index);
            }
        }

        private void Seed(Flower flower, float angle, int speed)
        {
            var direction = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
            shots.Add(new Shot(ShotKind.Seed, flower.Position, direction * speed, 1, flower.Wave.id));
        }

        private void MoveShots()
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var shot = shots[i];
                if (shot.Kind == ShotKind.Bomb) shot.Velocity.Y += 650f / Hz;
                shot.Position += shot.Velocity / Hz;
                if (CyclePrism(shot) || HitIsland(shot) || Hit(shot) || shot.Position.X < -20 || shot.Position.X > 1340 ||
                    shot.Position.Y < -16 || shot.Position.Y > 736)
                    shots.RemoveAt(i);
            }
        }

        private bool HitIsland(Shot shot)
        {
            if (shot.Kind == ShotKind.Groundwave) return false;
            float radius = shot.Kind == ShotKind.Bomb ? 8 : shot.Kind == ShotKind.Seed ? 6 : 5;
            foreach (var island in islands)
            {
                if (Math.Abs(island.Position.X - shot.Position.X) >= island.Data.width / 2f - 10 + radius ||
                    Math.Abs(island.Position.Y - shot.Position.Y) >= island.Data.height / 2f - 10 + radius)
                    continue;
                CueAt(shot.Kind == ShotKind.Bomb ? Cue.Land : Cue.Terrain, shot.Position, island.Data.id);
                return true;
            }
            return false;
        }

        private bool CyclePrism(Shot shot)
        {
            if (shot.Kind != ShotKind.Bolt || !Prism.HasValue ||
                !Overlaps(shot.Position, Prism.Value, 23)) return false;
            if (PrismCanCycle && PrismColor != PrismKind.SpectrumBreak && lastPrismCycleTick != Tick)
            {
                PrismColor = PrismColor == PrismKind.Power ? PrismKind.Sunburst :
                    PrismColor == PrismKind.Sunburst ? PrismKind.Groundwave :
                    PrismColor == PrismKind.Groundwave ? PrismKind.StarLance : PrismKind.Power;
                lastPrismCycleTick = Tick;
                CueAt(Cue.PrismCycle, Prism.Value, PrismColor.ToString());
            }
            return true;
        }

        private bool Hit(Shot shot)
        {
            if (shot.Kind == ShotKind.Seed)
            {
                if (!Overlaps(shot.Position, Torso, TorsoRadius + 6)) return false;
                Hurt(shot.Source);
                return true;
            }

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
                if (shot.HitTargets.Contains(flower)) continue;
                float radius = flower.Radius + (landed ? 55 : 5);
                if (shot.Kind == ShotKind.Groundwave) radius += 26;
                if (!Overlaps(shot.Position, flower.Position, radius)) continue;
                Damage(flower, shot.Damage);
                if (flower.Health <= 0) flowers.RemoveAt(i);
                if (shot.Kind == ShotKind.Lance || shot.Kind == ShotKind.Groundwave)
                    shot.HitTargets.Add(flower);
                else if (!landed) return true;
            }
            return landed;
        }

        private void Damage(Flower flower, int damage)
        {
            bool phaseOne = flower.Boss && flower.Health > flower.MaxHealth / 2;
            flower.Health -= damage;
            if (flower.Health > 0)
            {
                if (phaseOne && flower.Health <= flower.MaxHealth / 2)
                    CueAt(Cue.BossPhase, flower.Position, "Solar Bloom opens");
                CueAt(Cue.Impact, flower.Position, flower.Wave.id);
                return;
            }
            Score += flower.Boss ? 5000 : flower.Rooted ? 250 : 100;
            if (flower.Wave.prism)
            {
                Prism = flower.Position;
                PrismColor = Enum.TryParse(flower.Wave.prismColor, true, out PrismKind kind)
                    ? kind : PrismKind.Power;
                PrismCanCycle = !flower.Wave.prismLocked;
                lastPrismCycleTick = -1;
            }
            CueAt(Cue.Burst, flower.Position, flower.Wave.id);
        }

        private void MovePrism()
        {
            if (!Prism.HasValue) return;
            var position = Prism.Value - new Vector2(2.7f, 0);
            if (Overlaps(position, Torso, 27))
            {
                if (PrismColor == PrismKind.Power)
                {
                    if (Power < GardenTuning.MaxPower) Power++;
                    else Score += 100;
                }
                else if (ChargeKind == PrismColor)
                    Charges = Math.Min(GardenTuning.ChargeCap, Charges + 1);
                else
                {
                    ChargeKind = PrismColor;
                    Charges = 1;
                }
                Prism = null;
                CueAt(Cue.Power, Torso, PrismColor == PrismKind.Power ? "green-power" : PrismColor.ToString());
            }
            else Prism = position.X < -25 ? (Vector2?)null : position;
        }

        private void Hurt(string source)
        {
            if (Protected || Hearts == 0) return;
            Hearts--;
            Kittens = Math.Max(0, Kittens - stage.kittenLossPerHit);
            protectedUntil = Tick + 100;
            CueAt(Cue.Hurt, Torso, source);
        }

        private static bool Overlaps(Vector2 a, Vector2 b, float radius) =>
            Vector2.DistanceSquared(a, b) <= radius * radius;

        private void CueAt(Cue cue, Vector2 position, string source) =>
            Events.Add(new GardenEvent(cue, position, source));
    }
}
