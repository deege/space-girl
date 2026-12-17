using System;
using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl
{
    /// <summary>Supplies camera travel in world units at an absolute encounter tick, with positive Y upward.</summary>
    internal interface IStageCameraPath
    {
        /// <summary>Samples the route, holding the destination after its last waypoint.</summary>
        Point PositionAt(int tick);

        /// <summary>Returns the offset from screen center to one of two parallel rails, or zero in open space.</summary>
        Point RailAt(int tick);
    }

    /// <summary>A stage-owned 2D camera route and the decorative landmarks placed along it.</summary>
    [CreateAssetMenu(menuName = "Space Girl/Stage Camera Path")]
    internal sealed class StageCameraPath : ScriptableObject, IStageCameraPath
    {
        [Serializable]
        internal struct Waypoint
        {
            public string label;
            [Min(0), Tooltip("Arrival on the stage clock, in ticks at 60 Hz.")] public int tick;
            [Tooltip("Camera center in Unity units, relative to the Boot camera. Positive Y is up.")] public Vector2 position;
            [Tooltip("Travel in a straight line at constant speed from the previous waypoint.")] public bool linear;
        }

        [Serializable]
        internal struct Landmark
        {
            public Sprite sprite;
            [Range(0, 2), Tooltip("Scenery draw order from back (0) to front (2).")] public int layer;
            [Tooltip("Center of the scenery in the same world coordinates as the waypoints.")] public Vector2 position;
            [Tooltip("Width and height in world units (100 playfield pixels per unit).")] public Vector2 size;
        }

        [Min(0), Tooltip("Distance in pixels from the center of a diagonal flight path to each running light strip. Zero disables rails.")]
        public int railOffset;

        /// <inheritdoc/>
        public Point RailAt(int tick)
        {
            if (railOffset == 0) return Point.Zero;
            for (int i = 1; i < waypoints.Length; i++)
            {
                var a = waypoints[i - 1];
                var b = waypoints[i];
                int elapsed = tick - a.tick;
                if (!b.linear || a.position.y == b.position.y || elapsed < -GardenTuning.Hz || tick >= b.tick) continue;
                var delta = b.position - a.position;
                var normal = Point.Normalize(new Point(delta.y, delta.x));
                // Begin beyond the furthest corner and sweep inward during the one-second lead-in.
                float t = Math.Clamp(-elapsed / (float)GardenTuning.Hz, 0, 1);
                return normal * (railOffset + (760 - railOffset) * t * t * (3 - 2 * t));
            }
            return Point.Zero;
        }

        [Tooltip("Camera centers in travel order. Drag the points in Scene view.")] public Waypoint[] waypoints = Array.Empty<Waypoint>();
        [Tooltip("Decorative sprites fixed in the route's world, drawn behind the combat plane.")] public Landmark[] landmarks = Array.Empty<Landmark>();

        /// <inheritdoc/>
        public Point PositionAt(int tick)
        {
            Vector2 position = Sample(tick);
            return new Point(position.x, position.y);
        }

        /// <summary>Interpolates authored straight legs or smooth curves and eases to rest at the final waypoint.</summary>
        internal Vector2 Sample(int tick)
        {
            if (waypoints.Length == 0) return Vector2.zero;
            for (int end = 1; end < waypoints.Length; end++)
            {
                var b = waypoints[end];
                if (tick > b.tick) continue;
                var a = waypoints[end - 1];
                float duration = b.tick - a.tick;
                float t = Mathf.Clamp01((tick - a.tick) / duration);
                if (b.linear) return Vector2.Lerp(a.position, b.position, t);
                float u = 1 - t;
                return (u * u * (1 + 2 * t)) * a.position + (t * t * (3 - 2 * t)) * b.position +
                    (duration * u * t) * (u * Tangent(end - 1) - t * Tangent(end));
            }
            return waypoints[waypoints.Length - 1].position;
        }

        /// <summary>Uses neighboring segment velocities, flattening each axis at a plateau or reversal to prevent overshoot.</summary>
        private Vector2 Tangent(int index)
        {
            if (index == waypoints.Length - 1) return Vector2.zero;
            var current = waypoints[index];
            var next = waypoints[index + 1];
            var outgoing = (next.position - current.position) / (next.tick - current.tick);
            if (index == 0) return outgoing;
            var previous = waypoints[index - 1];
            var incoming = (current.position - previous.position) / (current.tick - previous.tick);
            return new Vector2(Join(incoming.x, outgoing.x), Join(incoming.y, outgoing.y));
        }

        /// <summary>Computes a slope shared by both segments at one waypoint.</summary>
        private static float Join(float a, float b) => a * b <= 0 ? 0 : 2 * a * b / (a + b);

        /// <summary>Keeps authored times increasing when a waypoint is inserted or retimed in the Inspector.</summary>
        private void OnValidate()
        {
            int earliest = 0;
            for (int i = 0; i < waypoints.Length; i++)
            {
                waypoints[i].tick = Mathf.Max(earliest, waypoints[i].tick);
                earliest = waypoints[i].tick + 1;
            }
        }
    }
}
