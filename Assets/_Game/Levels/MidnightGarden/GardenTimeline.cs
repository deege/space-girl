using System;
using System.Collections.Generic;
using System.Linq;

namespace SpaceGirl
{
    [Serializable]
    internal sealed class GardenStageData
    {
        [NonSerialized] internal IStageCameraPath cameraPath;
        [NonSerialized] internal Dictionary<string, int> enemyRadii;
        /// <summary>Ticks between locked iris beams. Zero disables the vault hazard.</summary>
        public int irisInterval;
        public int seed, campaignSlot;
        public Wave[] waves;
        public RaceObstacle[] course;
        public PinFixture[] table;
        public GardenPatrol[] patrols;
        public GardenIslandData[] islands;
        public int[] bubbleVentTicks;
        public CanyonPassage passage;
        public GardenRescueData[] rescues;
        public GardenSection[] sections;
        public int kittenCap, kittenLossPerHit, kittenFireCadence;
        public int minimumTicks;

        /// <summary>Rescues use three slots when the stage has no positive capacity.</summary>
        internal int EffectiveKittenCap => kittenCap > 0 ? kittenCap : 3;

        /// <summary>Opens a fresh seeded timeline with independent cursors for this stage's tracks.</summary>
        internal IGardenTimeline OpenTimeline() => new GardenTimeline(this);
    }

    // Distances use Deck playfield pixels. Timings use 60 Hz simulation ticks.
    [Serializable]
    internal sealed class Wave
    {
        public string id, enemy, attack, phaseTitle;
        internal bool Fires => attack is not ("swoop" or "rotor" or "gate" or "contact");
        // Generator arm length or vertical beam length in playfield pixels, signed for direction.
        public int span;
        // Nonzero X places a record at this offset from the generator on entry.
        public int vinylX, vinylY;
        // A mounted enemy follows the named island instead of its own flight path.
        public string islandId;
        public bool boss, midBoss, rooted, soloist;
        public bool fixedPhase;
        public int tick, y, speed, sway, swayTicks, firstVolley, repeat, lifetime;
        public bool prism;
        public string prismColor;
        public string prismTarget;
        public bool prismLocked;
        public int health, holdX;
        // A timed boss exposes its full health pool gradually, even to simultaneous hits.
        public int minFightTicks;
        public int startX, risePixels, riseTicks;
    }

    /// <summary>A staggered flight of light enemies. Lanes use playfield pixels and spacing uses simulation ticks.</summary>
    [Serializable]
    internal sealed class GardenPatrol
    {
        internal const string Enemy = "Patrol";
        internal const string Vinyl = "VinylFly", Tape = "TapeWasp";
        internal const string Skate = "SunSkate", Bell = "BellBloom";
        public string id, enemy;
        public bool rooted, singleVolley;
        public int tick, spacing, speed, sway, swayTicks;
        // A signed offset brings the formation in from above or below its destination lanes.
        public int startX, risePixels, riseTicks;
        public string attack;
        public int[] lanes;

        /// <summary>Schedules one enemy per position. The music enemies get one volley per pass.</summary>
        internal IEnumerable<Wave> Members()
        {
            if (lanes == null) yield break;
            for (int index = 0; index < lanes.Length; index++)
                yield return new Wave
                {
                    id = $"{id}-{index + 1}", enemy = string.IsNullOrEmpty(enemy) ? Enemy : enemy,
                    rooted = rooted,
                    attack = string.IsNullOrEmpty(attack) ? "lane-shot" : attack,
                    tick = tick + index * spacing, y = lanes[index], speed = speed, sway = sway, swayTicks = swayTicks,
                    startX = startX, risePixels = risePixels, riseTicks = riseTicks,
                    // Fire the weave on approach, before the dive crosses the pilot's firing lane.
                    health = enemy == Tape || attack is "bass-ring" or "playback" ? 24 : 12,
                    firstVolley = attack is "lane-change" or "playback" ? 150 : enemy == Vinyl ? 48 : 95,
                    repeat = singleVolley || enemy is Tape or Vinyl or "BooCrew" or "FlyingSaucer" or "GraveyardGreaser" ||
                        attack is "lane-change" or "arc-link" or "bass-ring" or "playback" or "pin-pass"
                        ? 0 : attack == "pollen" ? 115 : 155,
                    lifetime = int.MaxValue
                };
        }
    }

    [Serializable]
    internal sealed class GardenIslandData
    {
        public string id;
        public string prop;
        public int tick, y, speed, width, height, bob, startX;
        // Signed ticks per revolution. Zero keeps the usual rectangular platform.
        public int spin;
        public bool anchoredToRoute;
        public bool vinyl, vinylBelow;
        internal int EntryX => startX > 0 ? startX : 1390;
    }

    [Serializable]
    internal sealed class GardenRescueData
    {
        public string id;
        public int tick, y, speed;
    }

    /// <summary>Read-only timing, music identity, and scenery values for one authored section.</summary>
    internal interface IGardenSection
    {
        string Id { get; }
        string Title { get; }
        float SkyRate { get; }
        int StartTick { get; }
        int LandmarkY { get; }
        int LandmarkSize { get; }
        float LandmarkRate { get; }
    }

    [Serializable]
    internal sealed class GardenSection : IGardenSection
    {
        public string id, title;
        public int tick, landmarkY, landmarkSize;
        public float skyRate, landmarkRate;

        string IGardenSection.Id => id;
        string IGardenSection.Title => title;
        float IGardenSection.SkyRate => skyRate;
        int IGardenSection.StartTick => tick;
        int IGardenSection.LandmarkY => landmarkY;
        int IGardenSection.LandmarkSize => landmarkSize;
        float IGardenSection.LandmarkRate => landmarkRate;
    }

    /// <summary>Accepts stage spawns into the encounter that will own their movement and collisions.</summary>
    internal interface IGardenSpawns
    {
        /// <summary>Admits a flower from its authored wave with a seeded movement phase in radians.</summary>
        void Spawn(Wave wave, float phase);

        /// <summary>Admits a solid island at its authored entry point.</summary>
        void Spawn(GardenIslandData island);

        /// <summary>Admits a kitten pickup on its authored flight lane.</summary>
        void Spawn(GardenRescueData rescue);
    }

    /// <summary>Tick-driven stage schedule consumed by an encounter.</summary>
    internal interface IGardenTimeline
    {
        bool Finished { get; }
        IGardenSection Section { get; }

        /// <summary>Dispatches all spawns and section changes due through the given simulation tick.</summary>
        void Advance(int tick, IGardenSpawns spawns);
    }

    internal sealed class GardenTimeline : IGardenTimeline
    {
        private readonly Wave[] waves, patrolMembers;
        private readonly GardenIslandData[] islands;
        private readonly GardenRescueData[] rescues;
        private readonly GardenSection[] sections;
        private readonly Random random;
        private int next, nextPatrolMember, nextIsland, nextRescue, nextSection;

        /// <summary>Starts independent cursors over the stage tracks and initializes seeded wave variation.</summary>
        internal GardenTimeline(GardenStageData stage)
        {
            waves = stage.waves ?? Array.Empty<Wave>();
            patrolMembers = stage.patrols == null ? Array.Empty<Wave>() :
                stage.patrols.SelectMany(patrol => patrol.Members()).OrderBy(member => member.tick).ToArray();
            islands = stage.islands ?? Array.Empty<GardenIslandData>();
            rescues = stage.rescues ?? Array.Empty<GardenRescueData>();
            sections = stage.sections ?? Array.Empty<GardenSection>();
            random = new Random(stage.seed);
        }

        public bool Finished => next == waves.Length && nextPatrolMember == patrolMembers.Length && nextIsland == islands.Length &&
            nextRescue == rescues.Length && nextSection == sections.Length;
        public IGardenSection Section { get; private set; }

        /// <inheritdoc/>
        public void Advance(int tick, IGardenSpawns spawns)
        {
            while (nextIsland < islands.Length && islands[nextIsland].tick <= tick)
                spawns.Spawn(islands[nextIsland++]);
            while (next < waves.Length && waves[next].tick <= tick)
            {
                var wave = waves[next++];
                spawns.Spawn(wave, wave.fixedPhase ? 0f : (float)(random.NextDouble() * Math.PI * 2));
            }
            // A common flight phase keeps patrol shapes readable and preserves the authored waves' random sequence.
            while (nextPatrolMember < patrolMembers.Length && patrolMembers[nextPatrolMember].tick <= tick)
                spawns.Spawn(patrolMembers[nextPatrolMember++], 0f);
            while (nextRescue < rescues.Length && rescues[nextRescue].tick <= tick)
                spawns.Spawn(rescues[nextRescue++]);
            while (nextSection < sections.Length && sections[nextSection].tick <= tick)
                Section = sections[nextSection++];
        }
    }
}
