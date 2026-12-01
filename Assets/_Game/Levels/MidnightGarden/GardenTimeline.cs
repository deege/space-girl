using System;

namespace SpaceGirl
{
    [Serializable]
    internal sealed class GardenStageData
    {
        public int seed;
        public Wave[] waves;
        public GardenIslandData[] islands;
        public GardenRescueData[] rescues;
        public GardenSection[] sections;
        public int kittenCap, kittenLossPerHit, kittenFireCadence;
        public int minimumTicks;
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
        public int health, holdX;
    }

    [Serializable]
    internal sealed class GardenIslandData
    {
        public string id;
        public int tick, y, speed, width, height, bob, startX;
    }

    [Serializable]
    internal sealed class GardenRescueData
    {
        public string id;
        public int tick, y, speed;
    }

    [Serializable]
    internal sealed class GardenSection
    {
        public string id, title;
        public int tick, landmarkY, landmarkSize;
        public float skyRate, landmarkRate;
    }

    internal interface IGardenSpawns
    {
        void Spawn(Wave wave, float phase);
        void Spawn(GardenIslandData island);
        void Spawn(GardenRescueData rescue);
    }

    internal sealed class GardenTimeline
    {
        private readonly Wave[] waves;
        private readonly GardenIslandData[] islands;
        private readonly GardenRescueData[] rescues;
        private readonly GardenSection[] sections;
        private readonly Random random;
        private int next, nextIsland, nextRescue, nextSection;

        internal GardenTimeline(GardenStageData stage)
        {
            waves = stage.waves ?? Array.Empty<Wave>();
            islands = stage.islands ?? Array.Empty<GardenIslandData>();
            rescues = stage.rescues ?? Array.Empty<GardenRescueData>();
            sections = stage.sections ?? Array.Empty<GardenSection>();
            random = new Random(stage.seed);
        }

        internal bool Finished => next == waves.Length && nextIsland == islands.Length &&
            nextRescue == rescues.Length;
        internal GardenSection Section { get; private set; }

        internal void Advance(int tick, IGardenSpawns spawns)
        {
            while (next < waves.Length && waves[next].tick <= tick)
                spawns.Spawn(waves[next++], (float)(random.NextDouble() * Math.PI * 2));
            while (nextIsland < islands.Length && islands[nextIsland].tick <= tick)
                spawns.Spawn(islands[nextIsland++]);
            while (nextRescue < rescues.Length && rescues[nextRescue].tick <= tick)
                spawns.Spawn(rescues[nextRescue++]);
            while (nextSection < sections.Length && sections[nextSection].tick <= tick)
                Section = sections[nextSection++];
        }
    }
}
