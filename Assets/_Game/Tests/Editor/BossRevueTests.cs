using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using UnityEditor;

namespace SpaceGirl.Tests
{
    /// <summary>Run the real boss-only routes without powerups or changes to health and timing.</summary>
    internal sealed class BossRevueTests
    {
        private static readonly string[] Stages =
        {
            "MidnightGarden", "ChromeCanyon", "BalloonRace", "SkyOcean", "ElectricCity",
            "PinballParadise", "HauntedDriveIn", "SaturnDisco", "SunFactory", "InsideThePrism"
        };

        /// <summary>Recovery shortens on each side of the record without changing the finale's original safety window.</summary>
        [Test]
        public void RecoveryTapersAcrossTenSlots()
        {
            foreach (PracticeDifficulty level in Enum.GetValues(typeof(PracticeDifficulty)))
                for (int slot = 1; slot < 10; slot++)
                    Assert.That(GardenEncounter.RecoveryTicks(slot, level),
                        Is.GreaterThan(GardenEncounter.RecoveryTicks(slot + 1, level)));
            Assert.That(GardenEncounter.RecoveryTicks(10, PracticeDifficulty.Easy), Is.EqualTo(150));
            Assert.That(GardenEncounter.RecoveryTicks(10, PracticeDifficulty.Hard), Is.EqualTo(100));
        }

        /// <summary>Check sustained Power 3 fire against every act without letting a timer outlast a retreat.</summary>
        [Test]
        public void FullPowerFightsScaleWithDifficulty()
        {
            foreach (string name in Stages)
            {
                var stage = AssetDatabase.LoadAssetAtPath<CampaignStage>($"Assets/_Game/Levels/{name}/{name}.asset");
                int retreat = stage.Load().waves.Single(w => w.midBoss).lifetime - GardenTuning.Hz;
                foreach (bool mid in new[] { true, false })
                {
                    var arena = stage.BossArena(mid);
                    var wave = arena.waves.Single();
                    int previousTime = 0, previousHealth = 0;
                    foreach (PracticeDifficulty difficulty in Enum.GetValues(typeof(PracticeDifficulty)))
                    {
                        var run = new GardenEncounter(arena, StageEntry.Practice(3, PrismKind.Power), difficulty);
                        var pilot = new BossPilot(run, wave.enemy);
                        run.Step(pilot);
                        var actor = (Flower)run.Flowers.Single();
                        Assert.That(actor.MaxHealth, Is.GreaterThan(previousHealth), wave.enemy);
                        Assert.That(actor.MinFightTicks, Is.GreaterThan(previousTime), wave.enemy);
                        Assert.That(actor.MinFightTicks, Is.AtLeast((mid ? 6 : 14) * GardenTuning.Hz), wave.enemy);
                        if (mid) Assert.That(actor.MinFightTicks, Is.LessThan(retreat), wave.enemy);
                        previousTime = actor.MinFightTicks;
                        previousHealth = actor.MaxHealth;
                        while (run.Hearts > 0 && run.BossHealth > 0 && run.Tick < 3600) run.Step(pilot);
                        Assert.That(run.Result.Level.EnemiesDefeated, Is.EqualTo(1), wave.enemy);
                        Assert.That(run.Tick, Is.AtLeast(actor.MinFightTicks), wave.enemy);
                    }
                }
            }
        }

        /// <summary>Check each expression sheet once, allowing for the Baron's separate portraits.</summary>
        [Test]
        public void BossFacesHaveFiveColumnsAndTheExpectedRows()
        {
            foreach (var name in Stages)
            {
                var art = AssetDatabase.LoadAssetAtPath<CampaignStage>($"Assets/_Game/Levels/{name}/{name}.asset").scenery;
                var faces = art.bossFaces;
                Assert.That(faces, Is.Not.Null, name);
                int rows = art.baronFaces ? 4 : 8;
                Assert.That(faces.height * 5, Is.EqualTo(faces.width * rows), name);
            }
        }

        /// <summary>Check the difficulty curve and both score-independent encounters in every slot.</summary>
        [Test]
        public void StarterKitClearsBothEncounters([Values] PracticeDifficulty difficulty, [Values] Heroine heroine)
        {
            int cadence = int.MaxValue;
            for (int i = 0; i < Stages.Length; i++)
            {
                var name = Stages[i];
                var stage = AssetDatabase.LoadAssetAtPath<CampaignStage>($"Assets/_Game/Levels/{name}/{name}.asset");
                foreach (bool mid in new[] { true, false })
                {
                    var arena = stage.BossArena(mid);
                    Assert.That(arena.campaignSlot, Is.EqualTo(i + 1));
                    var wave = arena.waves.Single();
                    Assert.That(wave.midBoss, Is.EqualTo(mid));
                    Assert.That(wave.boss, Is.Not.EqualTo(mid));
                    var run = new GardenEncounter(arena, StageEntry.Starter, difficulty, heroine);
                    var pilot = new BossPilot(run, wave.enemy);
                    run.Step(pilot);
                    var actor = run.Flowers.Single();
                    if (!mid)
                    {
                        Assert.That(actor.Act.Cadence, Is.LessThan(cadence));
                        cadence = actor.Act.Cadence;
                    }
                    int phases = 0, explosions = 0;
                    bool sawHazard = false;
                    while (run.Hearts > 0 && !run.Cleared && run.Tick < 4500)
                    {
                        run.Step(pilot);
                        foreach (var evt in run.Events)
                        {
                            if (evt.Cue == Cue.BossPhase) phases++;
                            if (evt.Cue != Cue.Burst) continue;
                            explosions++;
                            Assert.That(evt.MidBoss, Is.EqualTo(mid), wave.enemy);
                            Assert.That(evt.Boss, Is.EqualTo(!mid), wave.enemy);
                        }
                        if (actor.Act == null || sawHazard) continue;
                        foreach (var part in actor.Act.Parts)
                        {
                            Assert.That(part.Touches(part.A, 0), Is.EqualTo(part.Live), wave.enemy);
                            sawHazard |= part.Live;
                        }
                    }
                    Assert.That(run.Cleared, Is.True, $"{wave.enemy} stopped at {run.Tick} with {run.BossHealth} HP");
                    Assert.That(run.Result.Level.EnemiesDefeated, Is.EqualTo(1), wave.enemy);
                    Assert.That(explosions, Is.EqualTo(1), wave.enemy);
                    if (!mid) Assert.That(sawHazard && phases == 2, Is.True, wave.enemy);
                }
            }
        }
    }

    /// <summary>Hold a firing lane and sidestep approaching projectiles using normal flight commands.</summary>
    internal sealed class BossPilot : IFlightInput
    {
        private readonly GardenEncounter run;
        private readonly int x, y;
        private readonly bool bomb;
        private int bank = 1;

        /// <summary>Leave room for the long sweeps and align with Corona and the pyramid's offset eye.</summary>
        internal BossPilot(GardenEncounter run, string enemy, bool bomb = true)
        {
            this.run = run;
            this.bomb = bomb;
            x = enemy is "IronMaestro" or "PrismPyramid" ? 90 : 220;
            y = enemy is "PrismPyramid" or "Tidekeeper" ? 385 : enemy == "SolarBloom" ? 290 :
                enemy == "ReelMonster" ? 411 : enemy == "MadameInkwell" ? 328 : enemy == "HollowSun" ? 445 : 360;
        }

        /// <inheritdoc/>
        public FlightCommand ReadTick(int tick)
        {
            var at = run.Torso;
            foreach (var shot in run.Shots)
            {
                if (shot.Kind != ShotKind.Seed || shot.Velocity.X >= 0) continue;
                float time = (at.X - shot.Position.X) / shot.Velocity.X;
                if (time < .02f || time > .21f) continue;
                float expected = shot.Position.Y + time * shot.Velocity.Y;
                if (Math.Abs(expected - (y + bank * 16)) >= 16) continue;
                bank = -bank;
                break;
            }
            var goal = new Vector2(x, y + bank * 16);
            // Follow the moving edge of Lady Sol’s plasma beam on its open side.
            foreach (var actor in run.Flowers)
            {
                if (actor.RailLaneY is float lane)
                    goal.Y = lane + (lane < y ? 38 : -38);
                if (actor.Enemy != "LadySol") continue;
                foreach (var part in actor.Act.Parts)
                {
                    if (part.B.X != 0 || !part.Live) continue;
                    float beam = part.B.Y + (part.A.Y - part.B.Y) * x / part.A.X;
                    if (at.Y < beam) goal.Y = Math.Min(goal.Y, beam - 52);
                    else goal.Y = Math.Max(goal.Y, beam + 52);
                }
            }
            var motion = Vector2.Clamp((goal - at) / (run.FlightSpeed / GardenTuning.Hz), -Vector2.One, Vector2.One);
            return new FlightCommand(motion, true, bomb);
        }
    }
}
