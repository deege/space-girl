using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using UnityEditor;

namespace SpaceGirl.Tests
{
    internal sealed class SunFactoryTests
    {
        private static CampaignStage Stage => AssetDatabase.LoadAssetAtPath<CampaignStage>(
            "Assets/_Game/Levels/SunFactory/SunFactory.asset");

        /// <summary>Count every staggered arrival and confirm that each machine and flight has imported art.</summary>
        [Test]
        public void ShiftMeetsTheFourMinuteSchedule()
        {
            var stage = Stage;
            var data = stage.Load();
            var arrivals = data.patrols.SelectMany(group => group.Members()).Concat(data.waves.Where(w => !w.boss)).ToArray();
            int finale = data.waves.Single(w => w.boss).tick;
            Assert.That(finale, Is.EqualTo(240 * GardenTuning.Hz));
            Assert.That(arrivals.Single(w => w.midBoss).tick, Is.InRange(110 * GardenTuning.Hz, 120 * GardenTuning.Hz));
            Assert.That(arrivals.Max(w => w.tick), Is.LessThan(finale));
            Assert.That(arrivals.Length, Is.InRange(920, 980));
            var cast = arrivals.Where(w => !w.midBoss).Select(w => w.enemy).Distinct().ToArray();
            Assert.That(cast.Length, Is.InRange(22, 25));
            Assert.That(data.enemyRadii.Keys, Is.EquivalentTo(cast));
            var art = stage.scenery;
            Assert.That(art.factoryParts.width, Is.EqualTo(12 * art.factoryParts.height));
            Assert.That(art.solarLight.width, Is.EqualTo(16 * art.solarLight.height));
            Assert.That(art.pressWall.width % (3 * CanyonPassage.Panel), Is.Zero);
            Assert.That(art.turnstile, Is.Not.Null);
            Assert.That(data.islands.Select(i => i.prop).Distinct(),
                Is.EquivalentTo(new[] { "press", "pour", "vent", "wheel", "crane" }));
        }

        /// <summary>Follow a four-ship patrol through the first bend in the conveyor's frame of reference.</summary>
        [Test]
        public void ConveyorPatrolKeepsMovingAndSeparatesAtTheBend()
        {
            var data = Stage.Load();
            var group = data.patrols.Single(p => p.id == "FluxLoop-8338");
            var walls = data.passage;
            walls.tick -= group.tick;
            group.tick = 0;
            var run = new GardenEncounter(new GardenStageData
            {
                campaignSlot = data.campaignSlot, passage = walls, enemyRadii = data.enemyRadii,
                patrols = new[] { group }, waves = System.Array.Empty<Wave>()
            });
            var pilot = new Pilot(Vector2.Zero);
            var paths = new Dictionary<IFlowerView, List<Vector2>>();
            int overlaps = 0;
            for (int tick = 0; tick < 250; tick++)
            {
                run.Step(pilot);
                foreach (var ship in run.Flowers)
                {
                    if (ship.Position.X > 1280) continue;
                    if (!paths.TryGetValue(ship, out var path)) paths[ship] = path = new List<Vector2>();
                    path.Add(ship.Position - new Vector2(walls.Left(tick), 0));
                    foreach (var other in run.Flowers)
                    {
                        if (other == ship) break;
                        if (Vector2.Distance(ship.Position, other.Position) < ship.Radius + other.Radius) overlaps++;
                    }
                }
            }
            Assert.That(paths.Count, Is.EqualTo(group.lanes.Length));
            Assert.That(overlaps, Is.LessThan(GardenTuning.Hz / 2));
            foreach (var path in paths.Values)
            {
                Assert.That(path.Max(p => p.X) - path.Min(p => p.X), Is.GreaterThan(40));
                Assert.That(path.Max(p => p.Y) - path.Min(p => p.Y), Is.GreaterThan(30));
            }
        }

        /// <summary>Even sustained Power 3 fire should leave time for three flare and sweep cycles.</summary>
        [Test]
        public void LadySolPlaysThreeCyclesAtFullPower()
        {
            var run = new GardenEncounter(Stage.BossArena(), StageEntry.Practice(3, PrismKind.Power));
            var pilot = new BossPilot(run, "LadySol");
            int defeat = 0, previous = 0;
            var starts = new List<int>();
            while (run.Tick < 3600 && run.Hearts > 0 && !run.Cleared)
            {
                run.Step(pilot);
                if (run.Events.Any(e => e.Cue == Cue.Burst && e.Boss)) defeat = run.Tick;
                var parts = run.Flowers.SingleOrDefault()?.Act.Parts;
                int live = parts?.FirstOrDefault(part => part.Live).Ink ?? 0;
                if (live == BossPart.FlareTip) live = BossPart.Heat;
                if (live != 0 && live != previous) starts.Add(live);
                previous = live;
            }
            Assert.That(run.Cleared, Is.True);
            Assert.That(defeat, Is.AtLeast(28 * GardenTuning.Hz));
            Assert.That(starts, Is.EqualTo(Enumerable.Repeat(new[] { BossPart.Heat, BossPart.Plasma }, 3)
                .SelectMany(cycle => cycle)));
        }

        /// <summary>Track the new attacks through a live fight, including the split and both shower directions.</summary>
        [Test]
        public void LadySolWeavesDartsSplitsDiscsAndReversesRain()
        {
            var run = new GardenEncounter(Stage.BossArena());
            var pilot = new BossPilot(run, "LadySol");
            int darts = 0, discs = 0, crescents = 0;
            var edges = new HashSet<int>();
            IShotView[] pair = null, eclipses = null;
            bool crossed = false, returned = false, split = false;
            while (run.Tick < 1800 && run.Hearts > 0 && !run.Cleared)
            {
                run.Step(pilot);
                darts = System.Math.Max(darts, run.Shots.Count(s => s.Pattern == SeedPattern.Sunbow));
                discs = System.Math.Max(discs, run.Shots.Count(s => s.Pattern == SeedPattern.Eclipse));
                crescents = System.Math.Max(crescents, run.Shots.Count(s => s.Pattern == SeedPattern.Crescent));
                if (pair == null && darts == 2)
                    pair = run.Shots.Where(s => s.Pattern == SeedPattern.Sunbow).OrderBy(s => s.Position.Y).ToArray();
                if (pair != null && pair.All(run.Shots.Contains))
                {
                    crossed |= pair[0].Position.Y > pair[1].Position.Y;
                    returned |= crossed && pair[0].Position.Y < pair[1].Position.Y;
                }
                if (eclipses == null && discs == 2)
                    eclipses = run.Shots.Where(s => s.Pattern == SeedPattern.Eclipse).ToArray();
                if (!split && eclipses != null && !eclipses.All(run.Shots.Contains))
                {
                    foreach (var disc in eclipses)
                    {
                        Assert.That(run.Shots.Contains(disc), Is.False);
                        Assert.That(run.Shots.Count(s => s.Pattern == SeedPattern.Crescent && s.Position == disc.Position),
                            Is.EqualTo(7));
                    }
                    split = true;
                }
                foreach (var star in run.Shots)
                    if (star.Pattern == SeedPattern.SunRain && star.TravelTicks == 1)
                        edges.Add(System.Math.Sign(star.Velocity.Y));
            }
            Assert.That(returned, Is.True, "The opening dart pair must cross and return.");
            Assert.That(split, Is.True);
            Assert.That(darts, Is.EqualTo(14));
            Assert.That(discs, Is.EqualTo(2));
            Assert.That(crescents, Is.EqualTo(14));
            Assert.That(edges, Is.EquivalentTo(new[] { -1, 1 }));
        }

        /// <summary>Keep the same solid body for each type wherever it appears in the shift.</summary>
        [Test]
        public void ScoutsAndHeavyMachinesHaveDistinctSizes()
        {
            var stage = Stage;
            var data = stage.Load();
            var rows = stage.scenery.enemyRows;
            Assert.That(rows.Select(row => row.size.x).Distinct().Count(), Is.EqualTo(rows.Length));
            Assert.That(rows.Max(row => row.size.x), Is.GreaterThan(2 * rows.Min(row => row.size.x)));
            foreach (var row in rows)
            {
                Assert.That(row.size.x, Is.EqualTo(row.size.y), row.enemy);
                Assert.That(data.enemyRadii[row.enemy] * 4, Is.EqualTo(row.size.x), row.enemy);
            }
        }

        /// <summary>Verify the dome locks onto the torso and that even the slowest heroine can dodge after the lock.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void ObservatoryTelegraphsItsGroundRay(bool dodge)
        {
            var data = Stage.Load();
            var dome = data.waves.First(w => w.enemy == "DKIST");
            dome.tick = 0;
            var run = new GardenEncounter(new GardenStageData
            {
                waves = new[] { dome }, enemyRadii = data.enemyRadii
            }, StageEntry.Starter, heroine: Heroine.DiscoQueen);
            var idle = new Pilot(Vector2.Zero);
            var move = new Pilot(-Vector2.UnitY);
            do run.Step(idle);
            while (!run.Flowers.Single().RailLaneY.HasValue && run.Tick < dome.firstVolley);
            var source = run.Flowers.Single();
            Assert.That(source.Rooted, Is.True);
            Assert.That(source.RailLaneY, Is.EqualTo(run.Torso.Y));
            Assert.That(source.TicksUntilVolley, Is.EqualTo(48));
            Assert.That(source.RailLive, Is.False);
            while (run.Tick < dome.firstVolley) run.Step(dodge ? move : idle);
            Assert.That(source.RailLive, Is.True);
            Assert.That(source.Position.Y, Is.EqualTo(dome.y));
            Assert.That(run.Hearts, Is.EqualTo(dodge ? 3 : 2));
        }

        /// <summary>Follow a floor fireball out of the vent, over its apex and back toward the conveyor.</summary>
        [Test]
        public void VentLaunchesAnArcAfterItsWarning()
        {
            var vent = Stage.Load().islands.First(i => i.prop == "vent");
            vent.tick = 0;
            var run = new GardenEncounter(new GardenStageData
            {
                islands = new[] { vent }, waves = System.Array.Empty<Wave>(), minimumTicks = 360
            });
            var pilot = new Pilot(Vector2.Zero);
            while (run.Tick < 95) run.Step(pilot);
            Assert.That(GardenIsland.FactoryWarning(run.Islands.Single().Age), Is.True);
            Assert.That(run.Shots, Is.Empty);
            run.Step(pilot);
            var ball = run.Shots.Single();
            Assert.That(ball.Position.Y, Is.GreaterThan(680));
            Assert.That(ball.Velocity.Y, Is.Negative);
            while (run.Tick < 200) run.Step(pilot);
            Assert.That(ball.Position.Y, Is.LessThan(220));
            Assert.That(ball.Velocity.Y, Is.Positive);
            while (run.Tick < 285) run.Step(pilot);
            Assert.That(run.Shots, Does.Contain(ball));
            Assert.That(ball.Position.Y, Is.GreaterThan(500));
        }

        /// <summary>Check actual volleys, including second shots and different patterns from the same enemy.</summary>
        [Test]
        public void ProjectilesKeepTheirEmittersSize()
        {
            var data = Stage.Load();
            var shooters = data.patrols.Where(group => group.attack != "contact")
                .Select(group => group.Members().First()).GroupBy(wave => (wave.enemy, wave.attack));
            var sizes = new Dictionary<string, int>();
            var idle = new Pilot(Vector2.Zero);
            foreach (var group in shooters)
            {
                var wave = group.First();
                wave.tick = 0;
                var run = new GardenEncounter(new GardenStageData { campaignSlot = 9, waves = new[] { wave } });
                while (run.Tick < wave.firstVolley + 25) run.Step(idle);
                Assert.That(run.Shots, Is.Not.Empty, wave.id);
                foreach (var shot in run.Shots)
                {
                    Assert.That(shot.Emitter, Is.EqualTo(wave.enemy), wave.id);
                    if (sizes.TryGetValue(wave.enemy, out int radius))
                        Assert.That(shot.SeedRadius, Is.EqualTo(radius), wave.id);
                    sizes[wave.enemy] = shot.SeedRadius;
                }
            }
            Assert.That(sizes.Values.Distinct().Count(), Is.GreaterThanOrEqualTo(5));
        }

        /// <summary>Follow each flare front and verify that the remaining warning cannot hurt the pilot.</summary>
        [TestCase(false, 194, 2)]
        [TestCase(true, 165, 1)]
        public void FlaresExtendAlongTheWarning(bool support, int start, int arcs)
        {
            var run = new GardenEncounter(Stage.BossArena(support));
            var idle = new Pilot(Vector2.Zero);
            while (run.Tick < start) run.Step(idle);
            var act = run.Flowers.Single().Act;
            float previousX = 1000;
            foreach (int tick in new[] { start, start + 18, start + 36 })
            {
                while (run.Tick < tick) run.Step(idle);
                Assert.That(act.SolarImpactTicks, Is.Zero);
                var tips = act.Parts.Where(part => part.Ink == BossPart.FlareTip).ToArray();
                Assert.That(tips.Length, Is.EqualTo(arcs));
                Assert.That(tips.All(tip => tip.B.X == tips[0].B.X), Is.True);
                Assert.That(tips[0].B.X, Is.LessThan(previousX));
                previousX = tips[0].B.X;
                foreach (var tip in tips) Assert.That(act.Touches(tip.B, 0), Is.True);
                var end = act.Parts.Last();
                Assert.That(end.Ink, Is.EqualTo(BossPart.Warning));
                Assert.That(act.Touches(end.B, GardenEncounter.TorsoRadius), Is.False);
            }
            while (run.Tick < start + 60) run.Step(idle);
            Assert.That(act.SolarImpactTicks, Is.Positive);
            Assert.That(act.Parts.Count(part => part.B.X == 0), Is.EqualTo(arcs));
            Assert.That(act.Parts.Count, Is.EqualTo(18 * arcs));
            Assert.That(act.Parts.All(part => part.Live), Is.True);
        }

        /// <summary>Each edge picks four separate burners. Every warning stays put through its full stroke.</summary>
        [Test]
        public void FurnacePassesShuffleAndLockEachBurner()
        {
            var wave = Stage.BossArena(true).waves.Single();
            var imp = new Flower(wave, 0, wave.firstVolley, null);
            var act = new BossAct(wave, 9, 0, 1971);
            var warnings = new Dictionary<Vector2, int>();
            var eruptions = new Dictionary<Vector2, int>();
            while (imp.Age < 1220)
            {
                imp.Fly(null);
                act.Advance(imp);
                foreach (var jet in act.Parts.Where(p => p.Ink == BossPart.Furnace))
                {
                    if (!jet.Live) warnings.TryAdd(jet.A, imp.Age);
                    else if (eruptions.TryAdd(jet.A, imp.Age))
                    {
                        Assert.That(warnings.ContainsKey(jet.A), Is.True);
                        Assert.That(imp.Age - warnings[jet.A], Is.GreaterThanOrEqualTo(GardenTuning.Hz));
                    }
                    Assert.That(Vector2.Distance(jet.A, jet.B), Is.LessThanOrEqualTo(392));
                }
            }
            Assert.That(eruptions.Count, Is.EqualTo(8));
            Assert.That(eruptions.Values.Distinct().Count(), Is.EqualTo(8));
            var floor = eruptions.Keys.Where(p => p.Y == 720).Select(p => p.X).OrderBy(x => x).ToArray();
            var ceiling = eruptions.Keys.Where(p => p.Y == 0).Select(p => p.X).OrderBy(x => x).ToArray();
            Assert.That(floor, Is.Not.EqualTo(ceiling));
            foreach (var row in new[] { floor, ceiling })
            {
                Assert.That(row.Length, Is.EqualTo(4));
                for (int i = 1; i < row.Length; i++)
                    Assert.That(row[i] - row[i - 1], Is.GreaterThanOrEqualTo(118));
            }
        }

        /// <summary>A hit consumes the kiss. A miss must leave a symmetrical, hollow, passable outline.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void OnlyAMissedKissOpensIntoAHeart(bool intercept)
        {
            var run = new GardenEncounter(Stage.BossArena(false));
            var idle = new Pilot(Vector2.Zero);
            var approach = new Pilot(Vector2.UnitX);
            while (run.Tick < 400 && !run.Shots.Any(s => s.Pattern == SeedPattern.Kiss)) run.Step(idle);
            var heart = run.Shots.Single(s => s.Pattern == SeedPattern.Kiss);
            var lips = run.Flowers.Single().Position + BossAct.SolLips;
            Assert.That(Vector2.Distance(heart.Position, lips), Is.LessThan(7));
            while (run.Tick < 500 && run.Shots.Contains(heart))
                run.Step(intercept && run.Torso.X < 534 ? approach : idle);
            var ring = run.Shots.Where(s => s.Pattern == SeedPattern.Heart).ToArray();
            if (intercept)
            {
                Assert.That(heart.TravelTicks, Is.LessThan(135));
                Assert.That(run.Hearts, Is.EqualTo(2));
                Assert.That(Vector2.Distance(run.Torso, heart.Position),
                    Is.LessThanOrEqualTo(GardenEncounter.TorsoRadius + heart.SeedRadius));
                Assert.That(ring, Is.Empty);
                return;
            }
            Assert.That(heart.TravelTicks, Is.EqualTo(135));
            Assert.That(ring.Length, Is.EqualTo(18));
            Assert.That(ring.All(s => s.Position == heart.Position), Is.True);
            for (int tick = 0; tick < GardenTuning.Hz; tick++) run.Step(idle);
            var center = heart.Position - new Vector2(128, 0);
            var points = ring.Select(s => s.Position - center).ToArray();
            foreach (var point in points)
            {
                var mirror = new Vector2(-point.X, point.Y);
                Assert.That(points.Any(p => Vector2.Distance(p, mirror) < .1f), Is.True);
                Assert.That(point.Length(), Is.GreaterThan(60));
                Assert.That(System.Math.Abs(point.Y), Is.GreaterThan(20));
            }
            Assert.That(points.Count(p => p.Y < -110), Is.EqualTo(2));
            Assert.That(points.Count(p => p.Y > 130), Is.EqualTo(1));
        }

        private sealed class Pilot : IFlightInput
        {
            private readonly Vector2 movement;

            /// <summary>Hold one direction without firing.</summary>
            internal Pilot(Vector2 movement) => this.movement = movement;

            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) => new FlightCommand(movement);
        }

        /// <summary>Check both strokes of every pair, including the warning, full extension and safe lane.</summary>
        [Test]
        public void OpposedPressesWarnBeforeClosingAndLeaveAnOpening()
        {
            var data = Stage.Load();
            foreach (var pair in data.islands.Where(i => i.prop == "press").GroupBy(i => i.tick))
            {
                var top = new GardenIsland(pair.Single(p => p.y == 0), null);
                var bottom = new GardenIsland(pair.Single(p => p.y == 720), null);
                int warning = 0;
                for (int tick = 1; tick <= 480; tick++)
                {
                    top.Fly(null);
                    bottom.Fly(null);
                    Assert.That(top.Position.X, Is.EqualTo(bottom.Position.X));
                    if (GardenIsland.FactoryWarning(tick))
                    {
                        warning++;
                        Assert.That(top.Touches(new Vector2(top.Position.X, 33), GardenEncounter.TorsoRadius), Is.False);
                        Assert.That(bottom.Touches(new Vector2(top.Position.X, 686), GardenEncounter.TorsoRadius), Is.False);
                    }
                    float gap = bottom.Position.Y - top.Position.Y - (top.Height + bottom.Height) * .5f;
                    Assert.That(gap, Is.GreaterThanOrEqualTo(180));
                    if (tick % 240 == 150)
                    {
                        Assert.That(warning, Is.EqualTo(GardenTuning.Hz));
                        warning = 0;
                        Assert.That(gap, Is.EqualTo(720 - top.Height - bottom.Height));
                    }
                }
            }
        }
    }
}
