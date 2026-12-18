using System;
using System.Collections.Generic;
using System.Numerics;

namespace SpaceGirl
{
    /// <summary>Shared geometry for the pilot collision check and the matching stage artwork.</summary>
    internal readonly struct BossPart
    {
        internal readonly Vector2 A, B;
        internal readonly int Width, Ink;
        internal readonly bool Live;
        internal const int Warning = -1, Bolt = -2, Arm = -3, Rope = -4, Heat = -5, Plasma = -6, FlareTip = -7, Furnace = -8, Spectrum = 10;

        /// <summary>Endpoints coincide for a round prop. Negative ink values identify drawn strokes.</summary>
        internal BossPart(Vector2 a, Vector2 b, int width, int ink, bool live)
        {
            A = a;
            B = b;
            Width = width;
            Ink = ink;
            Live = live;
        }

        /// <summary>Test the same capsule used to draw this part, including its ends.</summary>
        internal bool Touches(Vector2 point, float padding) => Live &&
            CanyonMachine.HitsSegment(point - A, B - A, Width * .5f + padding, false);
    }

    /// <summary>One act per actor. Choreography is sampled once per combat tick, including during replays.</summary>
    internal sealed class BossAct
    {
        private readonly Action perform;
        private readonly List<BossPart> parts = new(48);
        private readonly int period;
        private readonly Random furnaceRandom;
        private readonly int[] burners;
        // The opening teaches the corona and kiss. Later passes change what precedes each kiss.
        private static readonly SeedPattern[] SolScore =
        {
            SeedPattern.Wave, SeedPattern.Kiss, SeedPattern.Sunbow, SeedPattern.Eclipse,
            SeedPattern.SunRain, SeedPattern.Kiss, SeedPattern.Wave, SeedPattern.SunRain,
            SeedPattern.Eclipse, SeedPattern.Kiss, SeedPattern.Sunbow, SeedPattern.SunRain
        };

        /// <summary>Share the next release with the portrait and the trailing shots of a volley.</summary>
        internal static SeedPattern SolarVolley(int index) => SolScore[index % SolScore.Length];

        internal int SunRainCount { get; }

        /// <summary>Use identical entry points for the edge warning and the falling stars.</summary>
        internal Vector2 SunRainOrigin(int index, int bank) =>
            new(370 + index * 870f / (SunRainCount - 1), 360 - bank * 360);

        internal const int CoronaSpeed = 278;
        internal static readonly Vector2 KilnGrate = new(-34, 47);
        internal static readonly Vector2 SolLips = new(-18, 80);
        internal static readonly Vector2 SaturnMuzzle = new(-160, 44);
        internal bool Support { get; }
        private Vector2 center;
        private int age, side;
        private float beat;
        internal IReadOnlyList<BossPart> Parts => parts;
        internal int Phase { get; private set; }
        internal int SolarImpactTicks { get; private set; }
        internal float Wind { get; private set; }
        internal int Radius { get; }
        internal int Cadence => period / 2 - 10 * Phase;

        /// <summary>Later slots compress the reset between gestures. Easy gives more time to cross a lane.</summary>
        internal BossAct(Wave wave, int slot, int density, int seed)
        {
            Support = wave.midBoss;
            SunRainCount = 8 + density;
            if (wave.enemy == "KilnImp")
            {
                furnaceRandom = new Random(seed);
                burners = new int[6];
            }
            period = 338 - 8 * slot - 34 * density + (Support ? 25 : 0);
            Radius = Support ? 89 : wave.enemy is "PrismPyramid" or "MadameInkwell" ? 163 : 198;
            perform = wave.enemy switch
            {
                "SolarEmpress" => Dandelions,
                "IronMaestro" => Press,
                "GaleGuppy" or "BaronBellows" => Headwind,
                "MadameInkwell" => Tentacles,
                "Thunderhead" => Lightning,
                "KingBumper" or "LuckySevens" => Pinball,
                "SpectralProjector" or "ReelMonster" => Projection,
                "RocketSkate" or "SaturnAscendant" => Orbit,
                "KilnImp" or "LadySol" => Flares,
                "PrismPyramid" => Spectrum,
                _ => throw new ArgumentException($"No choreography for {wave.enemy}")
            };
        }

        /// <summary>Keep the gesture clock continuous across phase changes so a warning always precedes contact.</summary>
        internal void Advance(Flower actor)
        {
            parts.Clear();
            Wind = 0;
            Phase = PhaseAt(actor.Health, actor.MaxHealth);
            center = actor.Position;
            age = actor.Age - (Support ? 78 : 112);
            if (age < 0) return;
            beat = age % period / (float)period;
            side = age / period % 2 == 0 ? -1 : 1;
            perform();
        }

        /// <summary>Split life into three acts independently of the pilot's firepower.</summary>
        internal static int PhaseAt(int health, int max) => health * 3 > max * 2 ? 0 : health * 3 > max ? 1 : 2;

        /// <summary>Test the pilot against live pieces only.</summary>
        internal bool Touches(Vector2 point, float padding)
        {
            foreach (var part in parts)
                if (part.Touches(point, padding)) return true;
            return false;
        }

        /// <summary>Interpolate a stroke or extension over part of a cycle.</summary>
        private float Ramp(float start, float length) => Math.Clamp((beat - start) / length, 0, 1);

        /// <summary>Add a circular hazard or non-contact light at its current center.</summary>
        private void Orb(Vector2 at, int size, int ink = 2, bool live = true) =>
            parts.Add(new BossPart(at, at, size, ink, live));

        /// <summary>Draw a capsule or the dashed path the next attack will follow.</summary>
        private void Line(Vector2 a, Vector2 b, int width, int ink, bool live = true) =>
            parts.Add(new BossPart(a, b, width, ink, live));

        /// <summary>Float opposing seed rows on a sinusoidal breeze through a cloud of pollen.</summary>
        private void Dandelions()
        {
            int count = 3 + Phase;
            for (int i = 0; i < count; i++)
            {
                float t = (beat - i * .09f + 1) % 1;
                float drift = 42 * MathF.Sin(t * 9 + i);
                Orb(center + new Vector2(-1160 * t, (i % 2 == 0 ? side : -side) * (94 + 36 * i) + drift), 49);
            }
        }

        /// <summary>Telegraph the parked arm, then sweep its toothed end across the middle of the arena.</summary>
        private void Press()
        {
            float tilt = side * (.36f - .72f * Ramp(.27f, .58f));
            var pivot = center + new Vector2(0, 33);
            var end = pivot + new Vector2(-MathF.Cos(tilt), MathF.Sin(tilt)) * (704 + 33 * Phase);
            bool active = beat > .23f && beat < .92f;
            if (!active) Line(pivot, end, 6, BossPart.Warning, false);
            else
            {
                Line(pivot, end, 39, BossPart.Arm);
                Orb(end, 116, 1);
            }
        }

        /// <summary>Teach alternating wind before adding the Baron's swinging basket.</summary>
        private void Headwind()
        {
            Wind = MathF.Sin(beat * 6.28f) * (Support ? 1.15f : 1.95f);
            for (int i = 0; i < 5; i++)
            {
                float x = 500 + i * 72 - 270 * MathF.Cos(beat * 6.28f);
                Orb(new Vector2(x, 134 + i * 110), 26, 2, false);
            }
            if (Support) return;
            var hinge = center + new Vector2(0, 115);
            float angle = 1.74f * MathF.Sin(beat * MathF.PI);
            var end = hinge + new Vector2(-MathF.Sin(angle) * 588, MathF.Cos(angle) * 156);
            Line(hinge, end, 4, BossPart.Rope, false);
            Line(end - new Vector2(65, 0), end + new Vector2(65, 0), 63, 1);
        }

        /// <summary>Uncurl a striking arm along the dotted lane while a separate ink drop spreads.</summary>
        private void Tentacles()
        {
            float reach = Ramp(.26f, .18f) - Ramp(.62f, .25f);
            // The second arm curls along the opposite edge before the lead arm strikes.
            var basePoint = center + new Vector2(24, 45);
            var link = basePoint;
            for (int joint = 1; joint <= 14; joint++)
            {
                float t = joint / 14f;
                var next = basePoint + new Vector2(-t * (424 + 75 * MathF.Sin(age * .038f)),
                    -side * (134 * t + 60 * MathF.Sin(6 * t + beat * 6.28f)));
                Line(link, next, 51 - joint * 2, BossPart.Arm);
                Orb(next, 13, 4, false);
                link = next;
            }
            var start = center + new Vector2(-70, 45);
            var tip = new Vector2(72, 360 + side * (Phase == 2 ? 45 : 126));
            if (beat < .26f) Line(start, tip, 5, BossPart.Warning, false);
            var last = start;
            for (int i = 1; i <= 16; i++)
            {
                float t = i / 16f;
                var joint = Vector2.Lerp(start, tip, t * (.23f + .77f * reach));
                joint.Y += MathF.Sin(t * 6.28f) * (72 - 57 * reach);
                Line(last, joint, 53 - i, BossPart.Arm);
                Orb(joint, 14, 4, false);
                last = joint;
            }
            Orb(center + new Vector2(-1140 * beat, -side * (126 + 57 * MathF.Sin(9 * beat))), 37 + (int)(60 * beat));
        }

        /// <summary>Two rails charge from the coils. The third phase locks an additional lane.</summary>
        private void Lightning()
        {
            if (beat > .82f) return;
            bool live = beat > .32f;
            for (int i = 0; i < 2 + (Phase == 2 ? 1 : 0); i++)
            {
                var a = center + new Vector2(-152, (i == 0 ? -1 : 1) * 265);
                float height = i == 2 ? 358 : 360 + (i == 0 ? -1 : 1) * 178 + side * 63;
                Line(a, new Vector2(8, height), live ? 19 : 4, live ? BossPart.Bolt : BossPart.Warning, live);
            }
        }

        /// <summary>Reflect the ball at the rails, then add the two flippers to the full table.</summary>
        private void Pinball()
        {
            float t = .5f - MathF.Abs(beat - .5f);
            float bounce = MathF.Abs((beat * (2 + Phase) + .25f) % 1 - .5f);
            Orb(new Vector2(941 - 1700 * t, 360 + side * (1120 * bounce - 280)), 53);
            if (Support) return;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var basePoint = center + new Vector2(-137, sign * 197);
                var tip = basePoint + new Vector2(-231, -sign * (59 + 115 * MathF.Sin(12.57f * beat)));
                Line(basePoint, tip, 41, BossPart.Arm);
                Orb(new Vector2(412 + sign * 83, 360 + sign * 233), 82, 1);
            }
        }

        private int clawStart = -1000;
        private float clawHeight;

        /// <summary>Lock the reach lane on the third attack, even if the monster changes phase mid-swing.</summary>
        internal void WindUpClaw(int cycle)
        {
            clawStart = age;
            clawHeight = 360 + (cycle % 2 == 0 ? -1 : 1) * (Phase == 2 ? 68 : 135);
        }

        /// <summary>The beam follows the lens. The monster alternates its upper and lower arms.</summary>
        private void Projection()
        {
            if (Support)
            {
                var lens = center + HauntedDriveIn.Lens;
                var target = new Vector2(0, 360 + side * 150);
                if (beat < .29f) Line(lens, target, 4, BossPart.Warning, false);
                else if (beat < .84f) Line(lens, target, 22, BossPart.Bolt);
                return;
            }

            int swing = age - clawStart;
            if (swing >= 104) return;
            var shoulder = new Vector2(center.X + 148, clawHeight);
            var end = new Vector2(112, clawHeight);
            if (swing < 32) Line(shoulder, end, 4, BossPart.Warning, false);
            float reach = Math.Clamp((swing - 32) / 23f, 0, 1) - Math.Clamp((swing - 74) / 30f, 0, 1);
            var wrist = Vector2.Lerp(shoulder, end, reach);
            bool solid = swing < 74;
            if (reach > 0) Line(shoulder, wrist, 66, BossPart.Arm, solid);
            Orb(wrist, 83, live: solid);
        }

        /// <summary>The skate traces a comet pass. Saturn surrounds it with counter-orbiting moons.</summary>
        private void Orbit()
        {
            float angle = age * MathF.PI / period;
            if (!Support)
                for (int i = 0; i < 3 + Phase; i++)
                {
                    float a = angle + i * 2.4f;
                    Orb(new Vector2(666 + 488 * MathF.Cos(a), 360 + 265 * MathF.Sin(a)), 58);
                }
            Orb(new Vector2(1090 - 1240 * beat, 360 + side * (155 + 102 * MathF.Cos(beat * 6.28f))), 50, 3);
        }

        /// <summary>Trace a pair of rising and falling flare arcs with a shifting cool lane.</summary>
        private void Flares()
        {
            if (beat > .89f)
            {
                SolarImpactTicks = 0;
                return;
            }
            if (age / period % 2 == 1)
            {
                int bank = age / period % 4 == 1 ? 1 : -1;
                if (Support) FurnaceJets(bank);
                else
                {
                    float reach = Ramp(.25f, .52f);
                    bool firing = beat >= .25f;
                    if (firing) SolarImpactTicks++;
                    var target = new Vector2(0, 360 + bank * (346 - 434 * reach));
                    Line(center, target, firing ? 38 : 6, BossPart.Plasma, firing);
                }
                return;
            }
            // Kiln Imp pours one arc from the grate. Sol traces two at once.
            const int segments = 18;
            float front = segments * Ramp(.28f, .20f);
            if (front >= segments) SolarImpactTicks++;
            for (int sign = -1; sign <= (Support ? -1 : 1); sign += 2)
            {
                Vector2 start = center + (Support ? KilnGrate : new Vector2(-92, sign * side * 87));
                Vector2 last = start;
                for (int i = 1; i <= segments; i++)
                {
                    float t = i / (float)segments;
                    float offset = (96 + 126 * MathF.Sin(t * 3.14f)) * sign + Phase * 47 * t;
                    float y = center.Y + side * offset;
                    if (Support) y -= (96 - KilnGrate.Y) * (1 - t);
                    var next = new Vector2(start.X * (1 - t), y);
                    if (front >= i) Line(last, next, 34, BossPart.Heat);
                    else
                    {
                        if (front > i - 1)
                        {
                            var tip = Vector2.Lerp(last, next, front - (i - 1));
                            Line(last, tip, 34, BossPart.FlareTip);
                            last = tip;
                        }
                        Line(last, next, 4, BossPart.Warning, false);
                    }
                    last = next;
                }
            }
        }

        /// <summary>Shuffle six spaced sockets once per pass. Keep each warning and eruption on the same coordinate.</summary>
        private void FurnaceJets(int bank)
        {
            if (age % period == 0)
            {
                for (int i = 0; i < burners.Length; i++)
                {
                    burners[i] = 92 + i * 154 + furnaceRandom.Next(-18, 19);
                    int swap = furnaceRandom.Next(i + 1);
                    (burners[i], burners[swap]) = (burners[swap], burners[i]);
                }
            }
            for (int column = 0; column < 4; column++)
            {
                var mouth = new Vector2(burners[column], bank > 0 ? 720 : 0);
                float start = .25f + column * .09f;
                float elapsed = beat - start;
                if (elapsed < -.25f || elapsed >= .37f) continue;
                bool live = elapsed > 0;
                float depth = live ? Ramp(start, .15f) * (1 - Ramp(start + .26f, .11f)) : 1;
                var tip = mouth - new Vector2(0, bank * depth * 392);
                Line(mouth, tip, live ? 68 : 5, BossPart.Furnace, live);
            }
        }

        /// <summary>Seven facets split around a dark wedge. Its center moves while the fan is open.</summary>
        private void Spectrum()
        {
            if (beat > .88f) return;
            float sweep = Ramp(.26f, .62f);
            float tilt = side * (.035f + Phase * .035f) * MathF.Sin(6.28f * sweep);
            float spread = .144f + .034f * MathF.Sin(sweep * MathF.PI * 2) * MathF.Sin(sweep * MathF.PI * 2);
            bool reverse = age / period % 2 == 1;
            var eye = center + new Vector2(-48, 24);
            for (int i = 0; i < 7; i++)
            {
                float angle = (i < 3 ? i - 3 : i - 2) * spread + tilt;
                if (reverse) angle = -angle;
                bool live = beat > .26f;
                Line(eye, eye + new Vector2(-1080, 1080 * angle), live ? 15 : 4,
                    live ? BossPart.Spectrum + i : BossPart.Warning, live);
            }
        }
    }
}
