using System;
using UnityEngine;

namespace SpaceGirl
{
    internal enum PracticeDifficulty { Easy, Normal, Hard }

    /// <summary>Stage-exclusive content selected by the campaign in play order.</summary>
    [CreateAssetMenu(menuName = "Space Girl/Campaign Stage")]
    internal sealed class CampaignStage : ScriptableObject
    {
        [Tooltip("Stable stage ID for authoring and replay receipts.")] public string stageId;
        [Tooltip("Stage name used by the HUD and results.")] public string title;
        [Tooltip("Square sleeve illustration for this level in Practice.")] public Sprite practiceCover;
        [Tooltip("Name displayed during the mid-stage encounter.")] public string midBossTitle;
        [Tooltip("Name displayed above the boss health bar.")] public string bossTitle;
        [Tooltip("Seeded section, wave, terrain and rescue tracks.")] public TextAsset timeline;
        [Tooltip("Music clips in playback order. The list repeats after the last clip. Leave empty for silence.")]
        public AudioClip[] musicPlaylist = Array.Empty<AudioClip>();
        [SerializeField, Range(0, 100), InspectorName("Playlist Level (%)"), Tooltip("Applies to all playlist tracks and album previews. Zero mutes this stage's playlist.")]
        internal int musicLevel = 100;
        [Tooltip("Loops from boss arrival. Leave empty to continue the stage playlist.")]
        public AudioClip bossMusic;
        [SerializeField, Range(0, 100), InspectorName("Boss Level (%)"), Tooltip("Applies only when Boss Music is assigned.")]
        internal int bossLevel = 100;
        [SerializeField, Range(1, GardenTuning.MaxPower), Tooltip("Regular weapon power on every Practice attempt.")]
        private int practicePower = 1;
        [SerializeField, Tooltip("One starting charge in Practice. Power means no stored charge.")]
        private PrismKind practicePrism;
        public StageArt scenery;

        internal StageEntry PracticeEntry => StageEntry.Practice(practicePower, practicePrism);

        /// <summary>Isolate the authored boss and its arena, with no approach waves, pickups or terrain.</summary>
        internal GardenStageData BossArena(bool midBoss = false)
        {
            var data = Load();
            var boss = Array.Find(data.waves, wave => midBoss ? wave.midBoss : wave.boss);
            var section = data.sections == null ? null : Array.FindLast(data.sections, s => s.tick <= boss.tick);
            if (section != null) section.tick = 0;
            var arena = data.cameraPath == null ? null : new ArenaCamera(data.cameraPath.PositionAt(boss.tick));
            boss.tick = 0;
            boss.lifetime = int.MaxValue;
            return new GardenStageData
            {
                seed = data.seed, campaignSlot = data.campaignSlot, cameraPath = arena, waves = new[] { boss },
                sections = section == null ? Array.Empty<GardenSection>() : new[] { section }
            };
        }

        private sealed class ArenaCamera : IStageCameraPath
        {
            private readonly System.Numerics.Vector2 center;

            /// <summary>Freeze the camera at the boss entrance instead of replaying the canyon descent.</summary>
            internal ArenaCamera(System.Numerics.Vector2 center) => this.center = center;

            /// <inheritdoc/>
            public System.Numerics.Vector2 PositionAt(int tick) => center;

            /// <inheritdoc/>
            public System.Numerics.Vector2 RailAt(int tick) => System.Numerics.Vector2.Zero;
        }

        /// <summary>Loads this stage's authored tracks into a fresh, scene-independent definition.</summary>
        internal GardenStageData Load()
        {
            var data = JsonUtility.FromJson<GardenStageData>(timeline.text);
            data.cameraPath = scenery?.cameraPath;
            if (stageId is "inside-the-prism" or "saturn-disco" or "sun-factory" or "midnight-garden")
            {
                data.enemyRadii = new();
                foreach (var row in scenery.enemyRows)
                {
                    // Use the central half of the sprite. The Sun Skate's long tail adds width without bulk.
                    int span = row.enemy == GardenPatrol.Skate ? row.size.y : row.size.x;
                    data.enemyRadii.Add(row.enemy, span / 4);
                }
            }
            return data;
        }
    }

    [Serializable]
    internal sealed class StageArt
    {
        /// <summary>One twelve-frame swim or flight cycle in the stage's pose sheet.</summary>
        [Serializable]
        internal struct EnemyPoseRow
        {
            [Tooltip("Enemy ID from the stage timeline.")] public string enemy;
            [Min(1), Tooltip("Duration of a complete cycle in simulation ticks.")] public int period;
            [Tooltip("Display width and height in playfield pixels.")] public Vector2Int size;
        }

        [Tooltip("Optional timed camera route with world-space scenery.")] public StageCameraPath cameraPath;
        [Tooltip("Backdrop and optional sky used behind complete panoramas.")] public Sprite landscape, sky;
        [Tooltip("Optional animated bands in the Garden sky and wind in its flower panoramas.")]
        public Shader gardenMotion;
        [Tooltip("Repeating far, middle, and ground scenery strips.")] public Sprite farHills, midCanopy, groundEdge;
        [Tooltip("Wide looping sky and horizon illustrations behind the stage landmarks.")]
        public Sprite skyDetails, skyline;
        [Tooltip("Overhead, lower and near-edge scenery. These frame the action without blocking shots.")]
        public Sprite overhead, foreground, nearEdge;
        [Tooltip("Solid obstacle and non-colliding section landmark.")] public Sprite island, distantPlanter;
        [Tooltip("Airborne enemy, attacking and resting turret, and boss sprites.")] public Sprite flyer, turret, turretRest, boss;
        [Tooltip("Light enemy that flies in staggered patrols and fires along its lane.")] public Sprite patrol;
        [Tooltip("Body, crown, attack, detail and supporting actor cells for the boss encounters.")]
        public Texture2D bossParts;
        [Tooltip("Five cels per expression. Four rows for the mid-boss, then four for the finale unless it has its own sheet.")]
        public Texture2D bossFaces;
        [Tooltip("Baron Bellows’ facial animation. Five poses per expression, ordered by increasing intensity.")]
        public Texture2D baronFaces;
        [Tooltip("Stage animation sheet with twelve poses per enemy row.")]
        public Texture2D enemyPoses;
        [Tooltip("Race obstacles, air currents, attack cues and scenic balloons in square cells.")]
        public Texture2D raceParts;
        [Tooltip("Chrome balls, table mechanisms, lamps and reel symbols in square cells.")]
        public Texture2D pinParts;
        [Tooltip("Drive-in signs, obstacles, lighting cues and projectiles in square cells.")]
        public Texture2D driveInParts;
        [Tooltip("Saturn’s meteor, satellite, speaker tower and ring divider in square cells.")]
        public Texture2D ringRoad;
        [Tooltip("Solar press, molten pour, vent, magnetic load, warning lamp, flame tail, burner, jet and cinder in square cells.")]
        public Texture2D factoryParts;
        [Tooltip("Factory projectiles, solar beams, impact sparks and pulsing skyline lights in square cells.")]
        public Texture2D solarLight;
        [Tooltip("Rotating disco ball facets followed by a light beam and two spotlight heads.")]
        public Texture2D mirrorTurn;
        [Tooltip("Flywheel behind the lower wire ramps in Pinball Paradise.")]
        public Sprite pinFlywheel;
        [Tooltip("Named rows from top to bottom. Garden lists its flyers only. Canyon uses fixed rows.")]
        public EnemyPoseRow[] enemyRows;
        [Tooltip("Split the backdrop into drifting spectral reflections in the Prism vault.")]
        public bool refraction;
        [Tooltip("One signature projectile per Prism act in the same order as the flight rows.")]
        public Texture2D prismShots;
        [Tooltip("Paired lightning shots from the Electric Eel.")] public Sprite electricSpark;
        [Tooltip("Slow fan fired from an open Giant Clam.")] public Sprite pearl;
        [Tooltip("Ribbon Worm, Flare Pod, four ground seeds and the launch petals from GardenParts.svg.")]
        public Texture2D gardenParts;
        [Tooltip("Chain Worm, Forge Pod, mechanical shots and launch plume from CanyonParts.svg.")]
        public Texture2D canyonParts;
        [Tooltip("Spotlight, marquee, bulbs, reflection and mirror ball from DiscoRig.svg.")]
        public Texture2D discoRig;
        [Tooltip("Seamless scenery along straight climbs and descents, painted along the sprite's X axis.")]
        public Sprite dropShaft;
        [Tooltip("Optional 1024-pixel strip of running lights along each edge of a diagonal turn.")]
        public Sprite runningLights;
        [Tooltip("Solid rotating barrier with its pivot at the center of the sprite.")]
        public Sprite turnstile;
        [Tooltip("Brackets that close around the first recorded Mix Tape position.")]
        public Sprite tapeCue;
        [Tooltip("One or more sets of passage panels, each ordered by rising, level and descending rim.")]
        public Texture2D pressWall;
        [Tooltip("Core, blade or warning arrow, nozzle, live beam and charge. Ocean adds a vent, bubble and squid.")]
        public Texture2D generators;
        [Tooltip("Patrol artwork size in playfield pixels. Leave zero for the standard 60 × 57 frame.")]
        public Vector2Int patrolSize;
        [Tooltip("Contact-only Garden formations that sweep in from above or below.")]
        public Sprite sunSkate, bellBloom;
        [Tooltip("Swooping record and armored 8-track enemies in the Garden.")] public Sprite vinylFly, tapeWasp;
        [Tooltip("Featured enemy that enters from above or below and fires the stage's signature pattern.")]
        public Sprite soloist;
        [Tooltip("Rotating record and stage lights behind the flight plane.")] public Sprite disc, ribbons;
        [Min(0), Tooltip("Light pulses per minute. Set this to your track tempo, or zero to disable the lights. Gameplay timing stays fixed.")]
        public float lightingBpm;
        [Range(0, .25f), Tooltip("Fraction to dim the skyline between music beats. Zero keeps it steady.")]
        public float skylinePulse;
        [Tooltip("Optional playback times in seconds for every 32nd beat, starting on a full beat. Clear when changing songs to use Lighting Bpm.")]
        public float[] skylineBeatTimes = Array.Empty<float>();
        [Tooltip("Optional boss sprite displayed at half health.")] public Sprite bossPhaseTwo;
        [Tooltip("Rotating rays behind Solar Bloom.")] public Sprite solarCorona;
        [Tooltip("Marks the opening in the next solar wave.")] public Sprite solarGate;
        [Tooltip("Optional ordered scenery panels indexed by section ID.")] public GardenPanorama[] panoramas;

        /// <summary>Follows gradual tempo changes between measured beats, extending the nearest tempo at either end.</summary>
        internal float SkylineBeat(float seconds)
        {
            if (skylineBeatTimes is not { Length: >= 2 }) return seconds * lightingBpm / 60f;
            int next = Array.BinarySearch(skylineBeatTimes, seconds);
            if (next < 0) next = ~next;
            next = Mathf.Clamp(next, 1, skylineBeatTimes.Length - 1);
            float start = skylineBeatTimes[next - 1];
            float length = skylineBeatTimes[next] - start;
            return length > 0 ? 32 * (next - 1 + (seconds - start) / length) : seconds * lightingBpm / 60f;
        }
    }
}
