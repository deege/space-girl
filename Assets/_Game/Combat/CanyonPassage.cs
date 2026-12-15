using System;
using System.Numerics;

namespace SpaceGirl
{
    /// <summary>Paired solid rims sampled every 100 pixels. Heights are measured down from the top of the field.</summary>
    [Serializable]
    internal sealed class CanyonPassage
    {
        internal const int Panel = 100;
        public int tick, speed;
        public int diveTick, diveTicks;
        public int[] ceiling, floor;

        /// <summary>Projects the first joint. Its authored tick is when it crosses the left edge.</summary>
        internal float Left(int frame) => (tick - frame) * (speed / (float)GardenTuning.Hz);

        /// <summary>Scrolls the reef up by one pixel per pixel traveled right on a 45-degree dive.</summary>
        internal float Top(int frame) => -Math.Clamp(frame - diveTick, 0, diveTicks) * (speed / (float)GardenTuning.Hz);

        /// <summary>Samples the same straight or 45-degree panels used to render the two inner edges.</summary>
        internal Vector2 Opening(float x, int frame, float radius = 0)
        {
            float joint = (x - Left(frame)) / Panel;
            if (joint < 0 || joint >= ceiling.Length - 1) return new Vector2(-1000, 1720);
            int i = (int)joint;
            float fraction = joint - i;
            int top = ceiling[i + 1] - ceiling[i], bottom = floor[i + 1] - floor[i];
            // Convert normal clearance into vertical clearance on a slope.
            float offset = Top(frame);
            return new Vector2(offset + ceiling[i] + top * fraction + (top == 0 ? radius : radius * 1.414214f),
                offset + floor[i] + bottom * fraction - (bottom == 0 ? radius : radius * 1.414214f));
        }
    }
}
