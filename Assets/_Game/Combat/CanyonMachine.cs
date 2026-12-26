using System;
using System.Numerics;

namespace SpaceGirl
{
    /// <summary>Geometry shared by the generator's moving hazard and its on-screen warning.</summary>
    internal sealed class CanyonMachine
    {
        // The foundry runs at 120 BPM even when decorative lights are disabled.
        private const int Beat = GardenTuning.Hz / 2;
        internal const int BladeRadius = 12, BeamRadius = 8;
        internal readonly bool Rotor;
        internal readonly int Span;
        internal Vector2 Reach { get; private set; }
        internal bool Live { get; private set; }
        internal float Charge { get; private set; }

        /// <summary>A signed span selects the sweep direction or the side the emitter faces.</summary>
        internal CanyonMachine(Wave wave)
        {
            Rotor = wave.attack == "rotor";
            Span = wave.span;
        }

        /// <summary>Rotates once in eight beats or marks a six-beat cycle with two full beats of warning.</summary>
        internal void Advance(int tick, int age)
        {
            if (Rotor)
            {
                double angle = tick * Math.PI / (4 * Beat) * Math.Sign(Span);
                Reach = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * Math.Abs(Span);
                Live = true;
                return;
            }

            Reach = new Vector2(0, Span);
            int phase = tick % (6 * Beat);
            // Skip any partial warning on entry so a gate never arrives already firing.
            bool armed = age >= (phase + 2 * Beat) % (6 * Beat);
            Live = armed && phase < 2 * Beat;
            Charge = armed && phase >= 4 * Beat ? (phase - 4 * Beat + 1f) / (2 * Beat) : 0;
        }

        /// <summary>Tests the torso against the visible segment. Friendly shots only hit the generator itself.</summary>
        internal bool Touches(Vector2 relative, float radius)
        {
            if (!Live || Span == 0) return false;
            return HitsSegment(relative, Reach, radius + (Rotor ? BladeRadius : BeamRadius), Rotor);
        }

        /// <summary>Tests a beam from the origin or a double-ended blade with round tips.</summary>
        internal static bool HitsSegment(Vector2 relative, Vector2 reach, float radius, bool bothEnds) =>
            Vector2.DistanceSquared(relative, NearestPoint(relative, reach, bothEnds)) <= radius * radius;

        /// <summary>Projects a point onto the arm in coordinates relative to its pivot.</summary>
        internal static Vector2 NearestPoint(Vector2 relative, Vector2 reach, bool bothEnds)
        {
            if (reach == Vector2.Zero) return Vector2.Zero;
            float projection = Vector2.Dot(relative, reach) / reach.LengthSquared();
            return reach * Math.Clamp(projection, bothEnds ? -1f : 0f, 1f);
        }
    }
}
