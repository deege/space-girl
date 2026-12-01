using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpaceGirl.Tests
{
    /// <summary>Runs both shipped stage definitions through the same pilot commands as the desktop playtest.</summary>
    internal sealed class CampaignStageTests
    {
        /// <summary>Loads the stage-owned timeline, boss name, and visual references used by Boot.</summary>
        private static CampaignStage Stage(string directory) => AssetDatabase.LoadAssetAtPath<CampaignStage>(
            $"Assets/_Game/Levels/{directory}/{directory}.asset");

        /// <summary>Loads tick-stamped movement and weapon inputs from the checked-in campaign route.</summary>
        private static FlightReplay Pilot() => JsonUtility.FromJson<FlightReplay>(
            File.ReadAllText("Tools/Playtests/TwoStageCampaign.json"));

        /// <summary>Reads the campaign order from the enabled player entry scene without changing the open editor scene.</summary>
        private static CampaignStage[] Campaign()
        {
            string entryPath = EditorBuildSettings.scenes.First(scene => scene.enabled).path;
            var preview = EditorSceneManager.OpenPreviewScene(entryPath);
            try
            {
                var game = preview.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<GardenGame>()).Single();
                using var host = new SerializedObject(game);
                var stages = host.FindProperty("campaign");
                return Enumerable.Range(0, stages.arraySize)
                    .Select(i => (CampaignStage)stages.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        /// <summary>Checks both boss kills, per-level stats, and carryover at the actual campaign boundary.</summary>
        [Test]
        public void BothStageBossesClearWithOneCarryover()
        {
            var entry = StageEntry.Starter;
            var pilot = Pilot();
            var stages = Campaign();
            Assert.That(stages.Select(stage => stage.stageId), Is.EqualTo(new[] { "midnight-garden", "chrome-canyon" }));
            foreach (var stage in stages)
            {
                var data = stage.Load();
                var boss = data.waves.Last();
                var run = new GardenEncounter(data, entry);
                var controls = pilot.Open(stage.stageId);
                Assert.That(controls, Is.Not.Null);
                Assert.That(run.Score, Is.EqualTo(entry.Score));
                Assert.That(run.Hearts, Is.EqualTo(entry.Hearts));
                Assert.That(run.Result.ScoreEarned, Is.Zero);
                int kills = 0, sections = 0, hits = 0, bossKills = 0, phases = 0;
                while (run.Tick < 20000 && !run.Cleared && run.Hearts > 0)
                {
                    run.Step(controls);
                    foreach (var evt in run.Events)
                    {
                        if (evt.Cue == Cue.Burst) kills++;
                        if (evt.Cue == Cue.Burst && evt.Source == boss.id) bossKills++;
                        if (evt.Cue == Cue.BossPhase)
                        {
                            phases++;
                            Assert.That(evt.Source, Is.Not.Null.And.Not.Empty);
                        }
                        if (evt.Cue == Cue.Hurt) hits++;
                        if (evt.Cue == Cue.Section) sections++;
                    }
                }
                var stats = run.Result;
                Assert.That(run.Cleared, Is.True, stage.title);
                Assert.That(bossKills, Is.EqualTo(1));
                Assert.That(phases, Is.EqualTo(1));
                Assert.That(sections, Is.EqualTo(data.sections.Length));
                Assert.That(stats.EnemiesDefeated, Is.EqualTo(kills));
                Assert.That(stats.HitsTaken, Is.EqualTo(hits));
                Assert.That(stats.ScoreEarned, Is.EqualTo(run.Score - entry.Score));
                Assert.That(stats.ScoreEarned, Is.Positive);
                Assert.That(stats.Ticks, Is.EqualTo(run.Tick));
                var retry = new GardenEncounter(data, entry);
                Assert.That((retry.Score, retry.Hearts, retry.Result.EnemiesDefeated, retry.Tick),
                    Is.EqualTo((entry.Score, entry.Hearts, 0, 0)));
                entry = stats.Exit;
            }
        }

        /// <summary>Checks that earned equipment and allies survive a stage change and its subsequent retry.</summary>
        [Test]
        public void StageEntryPreservesEquipmentAndAllies()
        {
            var kit = new EquippedPilot();
            var entry = new StageEntry(kit);
            var data = Stage("ChromeCanyon").Load();
            foreach (var run in new[] { new GardenEncounter(data, entry), new GardenEncounter(data, entry) })
            {
                Assert.That((run.Power, run.ChargeKind, run.Charges, run.Kittens),
                    Is.EqualTo((kit.Power, kit.ChargeKind, kit.Charges, kit.Kittens)));
                Assert.That((run.Score, run.Hearts), Is.EqualTo((kit.Score, kit.Hearts)));
            }
        }

        /// <summary>Checks Canyon's promised pickups, ground formation, and boss are reachable with a fresh pilot.</summary>
        [Test]
        public void CanyonTeachesGroundwaveAndClearsFromStarterKit()
        {
            var stage = Stage("ChromeCanyon");
            var data = stage.Load();
            var cyan = data.waves.Single(w => w.prism && w.prismColor == "Groundwave");
            Assert.That(data.waves.Count(w => w.rooted && w.tick > cyan.tick), Is.GreaterThanOrEqualTo(2));
            Assert.That(data.waves.Any(w => w.prism && w.prismColor == "Sunburst"), Is.True);
            Assert.That(data.rescues, Is.Not.Empty);
            foreach (var wave in data.waves) wave.prism = false;
            data.rescues = System.Array.Empty<GardenRescueData>();
            var run = new GardenEncounter(data);
            var controls = new LanePilot(bomb: true);
            while (!run.Cleared && run.Hearts > 0 && run.Tick < 12000) run.Step(controls);
            Assert.That(run.Cleared, Is.True, $"Stopped at tick {run.Tick} with {run.Hearts} hearts and {run.BossHealth} boss health.");
            Assert.That((run.Power, run.Charges, run.Kittens), Is.EqualTo((1, 0, 0)));
        }

        /// <summary>Collects the cyan courier's drop and spends one charge to clear both batteries in the foundry.</summary>
        [Test]
        public void CanyonGroundwaveClearsBothLowBatteries()
        {
            var data = Stage("ChromeCanyon").Load();
            int formation = data.waves.Single(w => w.id == "low-battery-b").tick;
            int courier = data.waves.Single(w => w.id == "cyan-courier").tick;
            var run = new GardenEncounter(data);
            var controls = new LanePilot(bomb: false, releaseTick: formation + 30);
            var defeated = new List<string>();
            bool collected = false, released = false;
            while (run.Hearts > 0 && run.Tick < formation + 160)
            {
                run.Step(controls);
                foreach (var evt in run.Events)
                {
                    if (evt.Cue == Cue.Power && evt.Source == "Groundwave" && run.Tick > courier) collected = true;
                    if (evt.Cue == Cue.PrismRelease && evt.Source == "Groundwave") released = true;
                    if (released && evt.Cue == Cue.Burst) defeated.Add(evt.Source);
                }
            }
            Assert.That(collected, Is.True);
            Assert.That(defeated, Is.EquivalentTo(new[] { "low-battery-a", "low-battery-b" }));
        }

        private sealed class LanePilot : IFlightInput
        {
            private readonly bool bomb;
            private readonly int releaseTick;

            /// <summary>Holds the entry lane with a chosen secondary weapon and optional single Prism release.</summary>
            internal LanePilot(bool bomb, int releaseTick = -1)
            {
                this.bomb = bomb;
                this.releaseTick = releaseTick;
            }

            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) =>
                new FlightCommand(default, fire: tick >= 20, bomb: bomb && tick >= 20, release: tick == releaseTick);
        }

        private sealed class EquippedPilot : IGardenReadout
        {
            public int Hearts => 2;
            public int Power => 3;
            public int Score => 9100;
            public PrismKind? ChargeKind => PrismKind.Groundwave;
            public int Charges => 2;
            public int Kittens => 1;
            public int BossHealth => 0;
            public int BossMaxHealth => 0;
        }
    }
}
