using System;

namespace SpaceGirl
{
    [Serializable]
    internal sealed class GardenStageData
    {
        public int seed;
        public Wave[] waves;
    }

    // Distances use Deck playfield pixels. Timings use 60 Hz simulation ticks.
    [Serializable]
    internal sealed class Wave
    {
        public string id, enemy, attack;
        public int tick, y, speed, sway, firstVolley, repeat, lifetime;
        public bool prism;
        public string prismColor;
        public bool prismLocked;
    }

    internal interface IGardenSpawns
    {
        void Spawn(Wave wave, float phase);
    }

    internal sealed class GardenTimeline
    {
        private readonly Wave[] waves;
        private readonly Random random;
        private int next;

        internal GardenTimeline(GardenStageData stage)
        {
            waves = stage.waves;
            random = new Random(stage.seed);
        }

        internal bool Finished => next == waves.Length;

        internal void Advance(int tick, IGardenSpawns spawns)
        {
            while (!Finished && waves[next].tick <= tick)
                spawns.Spawn(waves[next++], (float)(random.NextDouble() * Math.PI * 2));
        }
    }
}
