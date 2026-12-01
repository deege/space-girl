using System;
using System.Collections.Generic;
using System.Numerics;

namespace SpaceGirl
{
    /// <summary>One seeded run. The simulation owns time, collisions and awards in playfield pixels.</summary>
    internal sealed class GardenEncounter : IGardenSpawns, IGardenReadout
    {
        internal const int Hz = 60;
        internal const int Ground = 673;
        internal const float TorsoRadius = 6.5f;
        private readonly GardenTimeline timeline;
        private readonly List<Flower> flowers = new List<Flower>();
        private readonly List<Shot> shots = new List<Shot>();
        private int nextFire, nextBomb, protectedUntil;

        internal GardenEncounter(GardenStageData stage) => timeline = new GardenTimeline(stage);
        internal IReadOnlyList<Flower> Flowers => flowers;
        internal IReadOnlyList<Shot> Shots => shots;
        internal List<GardenEvent> Events { get; } = new List<GardenEvent>();
        internal Vector2 Torso { get; private set; } = new Vector2(220, 360);
        internal Vector2? Prism { get; private set; }
        internal int Tick { get; private set; }
        internal bool Protected => Tick < protectedUntil;
        internal bool Cleared { get; private set; }
        public int Hearts { get; private set; } = 3;
        public int Power { get; private set; } = 1;
        public int Score { get; private set; }

        internal void Step(IFlightInput input)
        {
            Events.Clear();
            if (Hearts == 0 || Cleared) return;
            var command = input.ReadTick(Tick);
            timeline.Advance(Tick, this);
            Torso = Vector2.Clamp(Torso + command.Movement * (430f / Hz),
                new Vector2(64, 33), new Vector2(1237, 686));
            FireWeapons(command);
            MoveFlowers();
            MoveShots();
            MovePrism();
            Cleared = Hearts > 0 && timeline.Finished && flowers.Count == 0 && !shots.Exists(s => s.Kind == ShotKind.Seed) && !Prism.HasValue;
            Tick++;
        }

        void IGardenSpawns.Spawn(Wave wave, float phase) => flowers.Add(new Flower(wave, phase));

        private void FireWeapons(FlightCommand command)
        {
            var muzzle = Torso + new Vector2(50, -10);
            if (command.Fire && Tick >= nextFire)
            {
                nextFire = Tick + 9;
                if (Power == 1)
                    Bolt(muzzle, 12);
                else
                {
                    Bolt(muzzle - new Vector2(0, 5), 9);
                    Bolt(muzzle + new Vector2(0, 5), 9);
                }
                CueAt(Cue.Fire, muzzle, "hand");
            }
            if (command.Bomb && Tick >= nextBomb)
            {
                nextBomb = Tick + 28;
                shots.Add(new Shot(ShotKind.Bomb, muzzle, new Vector2(370, 110), 32, "ground-bomb"));
                CueAt(Cue.Bomb, muzzle, "ground-bomb");
            }
        }

        private void Bolt(Vector2 position, int damage) =>
            shots.Add(new Shot(ShotKind.Bolt, position, new Vector2(840, 0), damage, "forward-fire"));

        private void MoveFlowers()
        {
            foreach (var flower in flowers)
            {
                flower.Fly();
                if (Overlaps(flower.Position, Torso, flower.Radius + TorsoRadius))
                    Hurt(flower.Wave.id);
                if (flower.Age != flower.NextVolley) continue;
                flower.NextVolley += flower.Wave.repeat;
                var aim = Torso - flower.Position;
                if (aim.LengthSquared() < 1) aim = -Vector2.UnitX;
                float angle = (float)Math.Atan2(aim.Y, aim.X);
                if (flower.Wave.attack == "gap-ring")
                {
                    // Leave the lane aimed at the torso empty for a clearly navigable gap.
                    for (int ray = 1; ray < 16; ray++)
                        Seed(flower, angle + ray * (float)Math.PI / 8, 190);
                }
                else Seed(flower, angle, 245);
                CueAt(Cue.Volley, flower.Position, flower.Wave.id);
            }
            flowers.RemoveAll(f => f.Age >= f.Wave.lifetime || f.Position.X < -60);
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
                if (Hit(shot) || shot.Position.X < -20 || shot.Position.X > 1340 ||
                    shot.Position.Y < -16 || shot.Position.Y > 736)
                    shots.RemoveAt(i);
            }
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
                float radius = flower.Radius + (landed ? 55 : 5);
                if (!Overlaps(shot.Position, flower.Position, radius)) continue;
                Damage(flower, shot.Damage);
                if (flower.Health <= 0) flowers.RemoveAt(i);
                if (!landed) return true;
            }
            return landed;
        }

        private void Damage(Flower flower, int damage)
        {
            flower.Health -= damage;
            if (flower.Health > 0)
            {
                CueAt(Cue.Impact, flower.Position, flower.Wave.id);
                return;
            }
            Score += flower.Rooted ? 250 : 100;
            if (flower.Wave.prism && Power == 1) Prism = flower.Position;
            CueAt(Cue.Burst, flower.Position, flower.Wave.id);
        }

        private void MovePrism()
        {
            if (!Prism.HasValue) return;
            var position = Prism.Value - new Vector2(2.7f, 0);
            if (Overlaps(position, Torso, 27))
            {
                Power = 2;
                Prism = null;
                CueAt(Cue.Power, Torso, "green-power");
            }
            else Prism = position.X < -25 ? (Vector2?)null : position;
        }

        private void Hurt(string source)
        {
            if (Protected || Hearts == 0) return;
            Hearts--;
            protectedUntil = Tick + 100;
            CueAt(Cue.Hurt, Torso, source);
        }

        private static bool Overlaps(Vector2 a, Vector2 b, float radius) =>
            Vector2.DistanceSquared(a, b) <= radius * radius;

        private void CueAt(Cue cue, Vector2 position, string source) =>
            Events.Add(new GardenEvent(cue, position, source));
    }
}
