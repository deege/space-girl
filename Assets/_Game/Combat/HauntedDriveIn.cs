using System;
using System.Collections.Generic;
using System.Numerics;

namespace SpaceGirl
{
    /// <summary>Stage seven's 120 BPM projection clock. Zero ticks remaining means solid.</summary>
    internal static class HauntedDriveIn
    {
        internal const int Warning = 18, Charge = 90;
        internal static readonly Vector2 Lens = new Vector2(-66, 24);
        internal const int Fuse = 24;
        internal const int Listen = 60, Lunge = Listen + 42;
        private const int Beat = 30;
        internal const int BeamLength = 810, BeamWidth = 270;

        /// <summary>Sample every light before resolving the ghosts, independent of spawn order.</summary>
        internal static void Advance(List<Flower> cast, int tick, Vector2 torso)
        {
            foreach (var actor in cast)
            {
                var previous = actor.Position - actor.Detour;
                actor.Fly();
                actor.Act?.Advance(actor);
                if (actor.Enemy == "ScreamCrawler") Stalk(actor, previous, torso);
                else if (actor.Enemy == "GraveyardGreaser")
                {
                    float jump = Math.Clamp((actor.Age % 150 - 64) / 80f, 0, 1);
                    actor.Position.Y -= 580 * jump * (1 - jump);
                }
                else if (actor.Enemy == "PhantomCruiser")
                {
                    actor.SolidIn = Math.Max(0, Charge - actor.Age);
                    if (actor.Age >= Charge) actor.Position.X -= 6;
                }
                else if (actor.Enemy == "ReelMonster" && actor.Act != null)
                {
                    // The head flickers out more often as the print deteriorates.
                    int period = (6 - actor.Act.Phase) * Beat;
                    actor.SolidIn = Math.Max(0, actor.Act.Phase * 15 - actor.Age % period);
                }
            }
            foreach (var ghost in cast)
            {
                if (ghost.Enemy != "BooCrew") continue;
                int frame = (tick + (ghost.Attack == "negative" ? 2 * Beat : 0)) % (4 * Beat);
                int remaining = Math.Max(0, 2 * Beat - frame);
                if (remaining > 0 && Illuminated(ghost.Position, cast))
                    remaining = Math.Min(remaining, Math.Clamp(ghost.SolidIn - 1, 0, Warning));
                ghost.SolidIn = remaining;
            }
        }

        /// <summary>Stop, tremble for seven tenths of a second, then rush the marked bearing without steering.</summary>
        private static void Stalk(Flower actor, Vector2 previous, Vector2 torso)
        {
            if (actor.Age < Listen)
            {
                actor.Position.Y += 28 * MathF.Sin(actor.Age * MathF.PI / 30);
                return;
            }
            if (actor.Age == Listen)
            {
                var aim = torso - previous;
                actor.LungeDirection = aim.LengthSquared() < 1 ? -Vector2.UnitX : Vector2.Normalize(aim);
            }
            if (actor.Age < Lunge)
            {
                actor.Position.X = previous.X;
                actor.Position.Y += 4 * MathF.Sin(actor.Age * 1.5f);
                return;
            }
            actor.Position = previous + actor.LungeDirection * 11;
        }

        /// <summary>Unfold the two lenses into a vertical barrier over half a second.</summary>
        internal static float StereoReach(float ticks) => 128 * Math.Clamp(ticks / Beat, 0, 1);

        /// <summary>Vertical displacement along the film, shared by each frame and the collision ribbon.</summary>
        internal static float Curl(float x, int age) => 31 * MathF.Sin(x / 76 + age / 30f);

        /// <summary>Vector from the usher's lamp to the center of the far edge of its cone.</summary>
        internal static Vector2 Beam(int age)
        {
            float angle = .36f * MathF.Sin(age * MathF.PI / 120);
            return new Vector2(-MathF.Cos(angle), MathF.Sin(angle)) * BeamLength;
        }

        /// <summary>The beam widens from the flashlight to a 270-pixel pool. Projector rays also expose ghosts.</summary>
        private static bool Illuminated(Vector2 point, List<Flower> cast)
        {
            foreach (var source in cast)
            {
                if (source.Enemy == "Usher")
                {
                    var delta = point - source.Position;
                    var beam = Beam(source.Age);
                    float along = Vector2.Dot(delta, beam) / beam.LengthSquared();
                    float radius = BeamWidth * .5f * along;
                    if (along >= 0 && along <= 1 && (delta - beam * along).LengthSquared() <= radius * radius)
                        return true;
                }
                else if (source.Enemy == "SpectralProjector" && source.Act?.Touches(point, 22) == true) return true;
            }
            return false;
        }
    }

    internal sealed partial class GardenEncounter
    {
        /// <summary>Alternate film volleys under the beam. The monster follows its frames with fangs, then a claw.</summary>
        private void DriveInBossVolley(Flower actor)
        {
            bool projector = actor.Act.Support;
            int volley = actor.VolleyCount++;
            int phase = actor.Act.Phase;
            if (!projector && volley % 3 == 2)
            {
                actor.Act.WindUpClaw(volley / 3);
                actor.NextVolley = actor.Age + 104 + VolleyInterval(18);
                return;
            }

            actor.NextVolley = actor.Age + VolleyInterval((projector ? 105 : 92) - 7 * phase);
            var origin = actor.Position + (projector ? HauntedDriveIn.Lens : new Vector2(-135, 44));
            var aim = Torso - origin;
            float angle = MathF.Atan2(aim.Y, aim.X);
            if (!projector && volley % 3 == 1)
            {
                // Offset the fan on alternate roars, with the outer teeth trailing the center.
                int count = 5 + 2 * Density + phase;
                float offset = volley / 3 % 2 == 0 ? .052f : -.052f;
                for (int i = -count; i <= count; i++)
                    Seed(actor, angle + offset + i * .104f, 342 - 14 * Math.Abs(i), SeedPattern.Fang, origin);
                return;
            }

            if (projector)
                Seed(actor, angle, 290, SeedPattern.FilmFrame, origin);
            else
            {
                Seed(actor, angle - .07f, 310, SeedPattern.FilmFrame, origin);
                Seed(actor, angle + .07f, 310, SeedPattern.FilmFrame, origin);
            }
            int pairs = 3 + Density + phase;
            for (int i = 0; i < pairs; i++)
            {
                float spread = (projector ? .16f : .24f) + i * .103f;
                Seed(actor, angle - spread, 216 + 14 * i, SeedPattern.FilmSpark, origin);
                Seed(actor, angle + spread, 216 + 14 * i, SeedPattern.FilmSpark, origin);
            }
        }

        /// <summary>Stop on proximity, telegraph for 0.4 projectile seconds, then shed a ring with a horizontal gap.</summary>
        private bool BurstFrame(Shot frame, float rate)
        {
            if (frame.BurstIn <= 0)
            {
                if (Overlaps(frame.Position, Torso, 190))
                {
                    frame.Velocity = Vector2.Zero;
                    frame.BurstIn = HauntedDriveIn.Fuse;
                }
                return false;
            }
            frame.BurstIn -= rate;
            if (frame.BurstIn > 0) return false;
            int count = 8 + 2 * Density;
            for (int i = 0; i < count; i++)
            {
                float angle = (i + .5f) * 2 * MathF.PI / count;
                var velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 203;
                shots.Add(new Shot(ShotKind.Seed, frame.Position, velocity, 1, frame.Source)
                    { Pattern = SeedPattern.FilmSpark });
            }
            CueAt(Cue.Impact, frame.Position, frame.Source);
            return true;
        }

        /// <summary>Scatter kernels in ballistic arcs, lance a lane or take one aimed shot.</summary>
        private void DriveInVolley(Flower actor, float angle)
        {
            if (actor.Enemy == "PopcornPoltergeist")
            {
                // The middle kernel rises highest. The outer pair falls early, leaving gaps on the way down.
                for (int i = -2; i <= 2; i++)
                    shots.Add(new Shot(ShotKind.Seed, actor.Position, new Vector2(-230 + i * 75, -510 + Math.Abs(i) * 62),
                        1, actor.Wave.id) { Pattern = SeedPattern.Arc, GroundSource = actor.Enemy });
            }
            else if (actor.Enemy == "DoubleVision")
                Seed(actor, angle, 365, SeedPattern.Stereo);
            else if (actor.Enemy == "FlyingSaucer")
                shots.Add(new Shot(ShotKind.Seed, actor.Position, new Vector2(-350, 0), 1, actor.Wave.id)
                    { GroundSource = actor.Enemy });
            else Seed(actor, angle, 225);
        }
    }
}
