using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using UnityEditor;

namespace SpaceGirl.Tests
{
    internal sealed class SaturnDiscoTests
    {
        private static CampaignStage Stage => AssetDatabase.LoadAssetAtPath<CampaignStage>(
            "Assets/_Game/Levels/SaturnDisco/SaturnDisco.asset");

        /// <summary>Count arrivals, including every staggered member, up to Saturn Ascendant.</summary>
        [Test]
        public void EveryFlightHasArtAndTheRouteMeetsItsDensityBudget()
        {
            var stage = Stage;
            var data = stage.Load();
            int finale = data.waves.Single(wave => wave.boss).tick;
            var arrivals = data.patrols.SelectMany(group => group.Members())
                .Concat(data.waves.Where(wave => !wave.boss)).ToArray();
            Assert.That(arrivals.All(wave => wave.tick < finale), Is.True);
            Assert.That(arrivals.Length * 60f * GardenTuning.Hz / finale, Is.InRange(210f, 225f));
            var cast = arrivals.Where(wave => !wave.midBoss).Select(wave => wave.enemy).Distinct().ToArray();
            Assert.That(cast.Length, Is.GreaterThanOrEqualTo(20));
            var art = stage.scenery;
            Assert.That(art.ringRoad.width, Is.EqualTo(4 * art.ringRoad.height));
            Assert.That(art.mirrorTurn.width, Is.EqualTo(27 * art.mirrorTurn.height));
            Assert.That(data.islands.Select(i => i.prop).Distinct(),
                Is.EquivalentTo(new[] { "divider", "meteor", "pulsar", "satellite", "tower" }));
        }

        /// <summary>Repeat a type in a patrol and on its own. Both should use the same solid core.</summary>
        [Test]
        public void EachEnemyTypeUsesOneSizeAcrossFormations()
        {
            var stage = Stage;
            var data = stage.Load();
            var rows = stage.scenery.enemyRows;
            Assert.That(rows.Max(row => row.size.x), Is.GreaterThan(rows.Min(row => row.size.x) * 1.5f));
            foreach (var row in rows)
            {
                Assert.That(row.size.x, Is.GreaterThanOrEqualTo(76), row.enemy);
                Assert.That(row.size.y, Is.EqualTo(row.size.x), row.enemy);
                var patrol = new GardenPatrol { enemy = row.enemy, lanes = new[] { 72, 216 } };
                var solo = new Wave { enemy = row.enemy, y = 504, attack = "contact", lifetime = 60 };
                var run = new GardenEncounter(new GardenStageData
                {
                    enemyRadii = data.enemyRadii, patrols = new[] { patrol }, waves = new[] { solo }
                });
                run.Step(new IdlePilot());
                Assert.That(run.Flowers.Count, Is.EqualTo(3), row.enemy);
                Assert.That(run.Flowers.All(actor => actor.Radius == row.size.x / 4), Is.True, row.enemy);
            }
        }

        /// <summary>Even a patrol matching the speed of the rink must visibly change height after its entrance.</summary>
        [Test]
        public void EveryRegularEnemySkatesAcrossItsLane()
        {
            var data = Stage.Load();
            var flights = data.patrols.SelectMany(group => group.Members())
                .Concat(data.waves.Where(wave => !wave.midBoss && !wave.boss));
            foreach (var wave in flights)
            {
                var skater = new Flower(wave, 0, wave.firstVolley, null);
                float top = float.MaxValue, bottom = float.MinValue;
                while (skater.Age < 200)
                {
                    skater.Fly();
                    if (skater.Age < wave.riseTicks) continue;
                    top = Math.Min(top, skater.Position.Y);
                    bottom = Math.Max(bottom, skater.Position.Y);
                }
                Assert.That(bottom - top, Is.GreaterThanOrEqualTo(28), wave.id);
            }
        }

        /// <summary>Measure each speed-matched skater against its own moving panel after wall constraints.</summary>
        [Test]
        public void TunnelSkatersMoveRelativeToTheWalls()
        {
            var data = Stage.Load();
            var walls = data.passage;
            int entrance = walls.tick;
            var flights = data.patrols.SelectMany(group => group.Members()).Concat(data.waves)
                .Where(wave => wave.speed == walls.speed).ToArray();
            Assert.That(flights, Is.Not.Empty);
            var pilot = new IdlePilot();
            foreach (var wave in flights)
            {
                // Start the encounter at this flight's entrance, retaining the original wall geometry.
                walls.tick = entrance - wave.tick;
                wave.tick = 0;
                var run = new GardenEncounter(new GardenStageData
                {
                    campaignSlot = data.campaignSlot, passage = walls, enemyRadii = data.enemyRadii,
                    waves = new[] { wave }
                });
                var low = new Vector2(float.MaxValue);
                var high = new Vector2(float.MinValue);
                for (int frame = 0; frame < 180; frame++)
                {
                    run.Step(pilot);
                    var position = run.Flowers[0].Position;
                    if (position.X > 1280) continue;
                    position.X -= walls.Left(frame);
                    low = Vector2.Min(low, position);
                    high = Vector2.Max(high, position);
                }
                Assert.That(high.X - low.X, Is.GreaterThan(50), wave.id);
                Assert.That(high.Y - low.Y, Is.GreaterThan(30), wave.id);
            }
        }

        /// <summary>Isolate the moving walls and take all three forks on each side at Disco Queen speed.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void DiscoQueenCanFollowBothRoutesWithoutScraping(bool wide)
        {
            var data = Stage.Load();
            var forks = data.islands.Where(i => i.prop == "divider").ToArray();
            Assert.That(forks.Select(i => i.y), Is.EqualTo(new[] { 300, 420, 300 }));
            data.islands = forks;
            data.waves = data.waves.Where(wave => wave.boss).ToArray();
            data.patrols = Array.Empty<GardenPatrol>();
            var run = new GardenEncounter(data, StageEntry.Starter, heroine: Heroine.DiscoQueen);
            var pilot = new RingPilot(run, data.passage, wide);
            int last = data.passage.tick + data.passage.ceiling.Length * CanyonPassage.Panel *
                GardenTuning.Hz / data.passage.speed;
            while (run.Tick < last && run.Hearts == 3 && !run.Cleared) run.Step(pilot);
            Assert.That(run.Hearts, Is.EqualTo(3), $"Contact at tick {run.Tick}");
            Assert.That(run.Tick, Is.EqualTo(last));
        }

        /// <summary>Even stacked Star Lances must leave time for Rocket Skate's passes before the retreat.</summary>
        [TestCase(Heroine.GlamRock)]
        [TestCase(Heroine.DiscoQueen)]
        [TestCase(Heroine.SpaceRacer)]
        public void RocketSkateLastsFifteenSecondsAtFullPower(Heroine heroine)
        {
            var data = Stage.Load();
            var skate = data.waves.Single(w => w.midBoss);
            skate.tick = 0;
            var run = new GardenEncounter(new GardenStageData
            {
                seed = data.seed, campaignSlot = data.campaignSlot, waves = new[] { skate },
                kittenCap = data.kittenCap, kittenFireCadence = data.kittenFireCadence
            }, StageEntry.Starter, heroine: heroine);
            run.SetPreviewLoadout(GardenTuning.MaxPower, PrismKind.StarLance, GardenTuning.ChargeCap, data.kittenCap);
            var pilot = new FullPowerPilot(new BossPilot(run, skate.enemy));
            var levels = new List<int>();
            do
            {
                run.Step(pilot);
                foreach (var evt in run.Events)
                    if (evt.Cue == Cue.PrismRelease && evt.Source == "StarLance") levels.Add(evt.PrismLevel);
            }
            while (run.Hearts > 0 && run.BossHealth > 0 && run.Tick < skate.lifetime);
            Assert.That(levels, Is.EqualTo(new[] { 3, 2, 1 }));
            Assert.That(run.Result.Level.EnemiesDefeated, Is.EqualTo(1));
            Assert.That(run.Tick, Is.InRange(15 * GardenTuning.Hz, skate.lifetime - GardenTuning.Hz));
        }

        private sealed class FullPowerPilot : IFlightInput
        {
            private readonly BossPilot pilot;

            /// <summary>Follow the arena pilot's dodge route while spending the complete charge stack.</summary>
            internal FullPowerPilot(BossPilot pilot) => this.pilot = pilot;

            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) =>
                new FlightCommand(pilot.ReadTick(tick).Movement, true, true, tick is 40 or 132 or 155);
        }

        /// <summary>Check the rise and fall of the first salvo and project the next fan onto the pilot's lane.</summary>
        [Test]
        public void SaturnLobsMoonsThenLeavesAGapInTheStardust()
        {
            var boss = Stage.Load().waves.Single(w => w.boss);
            boss.tick = 0;
            var run = new GardenEncounter(new GardenStageData { campaignSlot = 8, waves = new[] { boss } });
            var pilot = new IdlePilot();
            while (run.Tick < 200 && run.Shots.Count == 0) run.Step(pilot);
            var moons = run.Shots.ToArray();
            Assert.That(moons.Length, Is.EqualTo(3));
            Assert.That(moons.All(s => s.Pattern == SeedPattern.Moon && s.Velocity.Y < 0), Is.True);
            while (run.Tick < 330 && !run.Shots.Any(s => s.Pattern == SeedPattern.Stardust)) run.Step(pilot);
            Assert.That(moons.All(s => s.Velocity.Y > 0), Is.True);
            var offsets = run.Shots.Where(s => s.Pattern == SeedPattern.Stardust)
                .Select(s => s.Position.Y + (run.Torso.X - s.Position.X) * s.Velocity.Y / s.Velocity.X - run.Torso.Y)
                .ToArray();
            Assert.That(offsets.Count(y => y < -60), Is.EqualTo(3));
            Assert.That(offsets.Count(y => y > 60), Is.EqualTo(3));
            Assert.That(offsets.Length, Is.EqualTo(6));
        }

        private sealed class IdlePilot : IFlightInput
        {
            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) => default;
        }

        private sealed class RingPilot : IFlightInput
        {
            private readonly GardenEncounter run;
            private readonly CanyonPassage walls;
            private readonly bool wide;

            /// <summary>Keep the same route preference as the dividers alternate sides.</summary>
            internal RingPilot(GardenEncounter run, CanyonPassage walls, bool wide)
            {
                this.run = run;
                this.walls = walls;
                this.wide = wide;
            }

            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick)
            {
                var gap = walls.Opening(run.Torso.X, tick);
                float y = (gap.X + gap.Y) / 2;
                foreach (var fork in run.Islands)
                {
                    float ahead = fork.Position.X - run.Torso.X;
                    if (ahead < -fork.Width / 2 || ahead > fork.Width / 2 + 180) continue;
                    bool below = (fork.Position.Y < 360) == wide;
                    y = (fork.Position.Y + (below ? gap.Y + fork.Height / 2 : gap.X - fork.Height / 2)) / 2;
                }
                return new FlightCommand(new Vector2(0, (y - run.Torso.Y) / 6));
            }
        }
    }
}
