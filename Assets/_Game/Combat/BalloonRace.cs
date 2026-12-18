using System;
using System.Collections.Generic;
using System.Numerics;

namespace SpaceGirl
{
    /// <summary>A race fixture sampled from the same clock by collision and presentation.</summary>
    [Serializable]
    internal sealed class RaceObstacle
    {
        public string kind;
        public int tick, y, speed, span;
        internal const int Blade = 195, GateHalf = 125, WindRadius = 116;

        /// <summary>Return the pivot in playfield pixels, including room for the tips at either edge.</summary>
        internal bool Visible(int frame, out Vector2 pivot)
        {
            int age = frame - tick;
            pivot = new Vector2(1510 - age * speed / 60f, y);
            return age >= 0 && pivot.X >= -235;
        }

        /// <summary>The sign of span selects spin direction, tether anchor or vertical air flow.</summary>
        internal Vector2 Arm(int age)
        {
            float angle = kind == "basket" ? MathF.PI / 2 + .95f * MathF.Sin(age * .034f) :
                Math.Sign(span) * age * MathF.PI / 166;
            return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (kind == "basket" ? span : Blade);
        }

        /// <summary>A two-second dark bank shows its lightning path for a full second before discharge.</summary>
        internal static bool Charged(int age) => age % 180 >= 120;

        /// <summary>Measure clearance to the moving blades, ropes, race pylons and storm column.</summary>
        internal bool Touches(Vector2 p, int age, float radius)
        {
            if (kind == "mill")
            {
                var arm = Arm(age);
                return CanyonMachine.HitsSegment(p, arm, radius + 14, true) ||
                    CanyonMachine.HitsSegment(p, new Vector2(-arm.Y, arm.X), radius + 14, true);
            }
            if (kind == "gate") return Math.Abs(p.X) <= 20 + radius && Math.Abs(p.Y) >= GateHalf - radius;
            if (kind == "basket") return Vector2.Distance(p, Arm(age)) <= 38 + radius;
            if (kind == "tether") return p.Length() <= 53 + radius ||
                CanyonMachine.HitsSegment(p, new Vector2(0, span), 5 + radius, false);
            return kind == "storm" && Charged(age) &&
                CanyonMachine.HitsSegment(p, new Vector2(0, span), 14 + radius, false);
        }

        /// <summary>Air currents influence steering without taking control away from the pilot.</summary>
        internal Vector2 Drift(Vector2 p)
        {
            if (kind == "wind" && Math.Abs(p.X) < WindRadius)
                return new Vector2(0, span * (1 - Math.Abs(p.X) / WindRadius));
            if (kind == "twister" && p.LengthSquared() < 260 * 260)
                return -p * .024f * (1 - p.Length() / 260);
            return Vector2.Zero;
        }
    }

    internal sealed partial class GardenEncounter
    {
        /// <inheritdoc/>
        public IReadOnlyList<RaceObstacle> Course => stage.course ?? Array.Empty<RaceObstacle>();
        private readonly List<Wave> launches = new();

        /// <summary>Apply local currents before constraining the pilot to the running lights.</summary>
        private void FlyCourse()
        {
            foreach (var fixture in Course)
            {
                if (fixture.tick > Tick) break;
                if (!fixture.Visible(Tick, out var pivot)) continue;
                Torso += fixture.Drift(Torso - pivot);
                if (fixture.Touches(Torso - pivot, Tick - fixture.tick, TorsoRadius)) Hurt(fixture.kind);
            }
            Torso = Vector2.Clamp(Torso, new Vector2(64, 33), new Vector2(1237, 686));
        }

        /// <summary>Animate the racers in simulation space so contact follows the painted pose.</summary>
        private void FlyRacer(Flower f)
        {
            var wave = f.Wave;
            int age = f.Age;
            float cycle = age % 144 / 144f;
            if (f.Enemy == "BalloonBandit")
                f.Position.Y = wave.y + wave.sway * MathF.Cos(cycle * (2 * MathF.PI));
            else if (wave.attack == "lane-shot" && f.Enemy is "FlyingAce" or "Barnstormer")
            {
                if (age >= wave.riseTicks)
                    f.Position.Y = wave.y + wave.risePixels * 1.6f * MathF.Sin((age - wave.riseTicks) * .033f);
            }
            else if (f.Enemy == "Barnstormer")
            {
                float arc = Math.Clamp((age - 48) / 108f, 0, 1) * (2 * MathF.PI);
                if (age < 156) f.Position.X -= 164 * MathF.Sin(arc);
                f.Position.Y = wave.y + wave.sway * (1 - MathF.Cos(arc));
            }
            else if (f.Enemy == "Skydiver")
            {
                f.Position.Y = age < 60 ? -52 + age * 6 :
                    308 + (age - 60) * (GardenTuning.MinimumFlightSpeed / GardenTuning.Hz);
                if (age >= 60) f.Position.X = wave.startX - age * wave.speed / 60f + 66 * MathF.Sin((age - 60) * .06f);
            }
            else if (f.Enemy == "PropellerPunk" && age > 104) f.Position.X -= 7;
            else if (f.Enemy == "Pinwheel") f.Position.X -= age * .016f;
            else if (f.Enemy == "RedBaroness")
                f.Position.X = -70 + Math.Max(0, age - 55) * 5;
            else if (f.Enemy == "FlyingCircus")
                f.Position.Y = wave.y - Math.Abs(MathF.Sin(age * MathF.PI / 96)) * 162;
            else if (f.Enemy == "Windbag" && Math.Abs(f.Position.Y - Torso.Y) < 110 && Torso.X < f.Position.X)
                Torso = new Vector2(Math.Clamp(Torso.X + (cycle < .55f ? 1.15f : -2.8f), 64, 1237), Torso.Y);
            else if (f.Enemy == "CloudNine" && f.TicksSinceVolley < 26 &&
                CanyonMachine.HitsSegment(Torso - f.Position, new Vector2(0, 435), TorsoRadius + 10, false))
                Hurt(wave.id);
        }

        /// <summary>Queue fresh actors for admission after the current formation has moved.</summary>
        private void LaunchRacers(Flower f, int count)
        {
            if (f.Position.X < 1) return;
            for (int i = 0; i < count; i++)
                launches.Add(new Wave
                {
                    id = $"{f.Wave.id}-{f.Age}-{i}", enemy = count == 1 ? "Barnstormer" : "BalloonBandit",
                    tick = Tick, startX = (int)f.Position.X, y = (int)f.Position.Y, health = 10, speed = 275,
                    sway = count == 1 ? 68 * f.Bank : (i - 1) * 94, attack = "contact", lifetime = 340
                });
            f.VolleyCount++;
        }
    }
}
