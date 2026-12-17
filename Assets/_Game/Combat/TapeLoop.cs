using System.Numerics;

namespace SpaceGirl
{
    /// <summary>A Mix Tape stores one second of flight, then leaves the path visible before playback.</summary>
    internal sealed class TapeLoop
    {
        internal const int Warning = 48;
        private readonly Vector2[] samples = new Vector2[GardenTuning.Hz];
        internal int Count { get; private set; }
        internal Vector2 this[int index] => samples[index];

        /// <summary>Sample before the warning, keeping the same duration on every difficulty.</summary>
        internal void Record(Vector2 torso, int remaining)
        {
            if (remaining > Warning && remaining <= Warning + samples.Length)
                samples[Count++] = torso;
        }
    }
}
