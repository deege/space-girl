using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using UnityEditor;

namespace SpaceGirl.Tests
{
    /// <summary>Seeded player-command checks for the authored full Garden route.</summary>
    internal sealed class GardenFullStageTests
    {
        private sealed class Route : IFlightInput
        {
            private readonly Func<int, FlightCommand> command;

            /// <summary>Binds a scripted command sequence to the normal flight input contract.</summary>
            internal Route(Func<int, FlightCommand> command) => this.command = command;

            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) => command(tick);
        }

        /// <summary>Loads the timeline and sprite-derived collision radii used by Play.</summary>
        private static GardenStageData FullStage() => AssetDatabase.LoadAssetAtPath<CampaignStage>(
            "Assets/_Game/Levels/MidnightGarden/MidnightGarden.asset").Load();

        /// <summary>A reversal banks past its target, trails the cape and settles even with skipped renders.</summary>
        [Test]
        public void BankFollowsThroughWithoutRenderRateDrift()
        {
            var bank = new FlightBank();
            bank.Advance(9, 40);
            var batched = bank;
            for (int tick = 0; tick < 8; tick++) bank.Advance(-12, 1);
            batched.Advance(-12, 8);
            Assert.That(bank.Pitch, Is.EqualTo(batched.Pitch).And.LessThan(-12));
            Assert.That(bank.Cape, Is.GreaterThan(bank.Pitch));
            bank.Advance(-12, 24);
            Assert.That(bank.Pitch, Is.EqualTo(-12).Within(.03));
        }

        /// <summary>Solos and formations share one solid core, independent of the current pose.</summary>
        [TestCase(GardenPatrol.Enemy, 18)]
        [TestCase(GardenPatrol.Skate, 13)]
        [TestCase(GardenPatrol.Bell, 24)]
        [TestCase(GardenPatrol.Tape, 32)]
        [TestCase(GardenPatrol.Vinyl, 27)]
        [TestCase("PetalPunk", 19)]
        public void GardenFlyerCoresFollowTheirArt(string enemy, int radius)
        {
            var run = new GardenEncounter(new GardenStageData
            {
                enemyRadii = FullStage().enemyRadii,
                patrols = new[] { new GardenPatrol { enemy = enemy, lanes = new[] { 120, 240 } } },
                waves = new[] { new Wave { enemy = enemy, y = 500, attack = "contact", lifetime = 60 } }
            });
            run.Step(new Route(_ => default));
            Assert.That(run.Flowers.Count, Is.EqualTo(3));
            foreach (Flower flyer in run.Flowers)
            {
                Assert.That(flyer.Radius, Is.EqualTo(radius));
                Assert.That(flyer.Touches(flyer.Position + Vector2.UnitY * radius, flyer.Radius), Is.True);
                Assert.That(flyer.Touches(flyer.Position + Vector2.UnitY * (radius + 1), flyer.Radius), Is.False);
            }
        }

        /// <summary>Damage shows at each quarter boundary, even for bosses with different phase schedules.</summary>
        [Test]
        public void BossWearFollowsHealthQuarters()
        {
            var health = new[] { 1f, .76f, .75f, .51f, .50f, .26f, .25f, .01f };
            Assert.That(health.Select(GardenField.DamageTier), Is.EqualTo(new[] { 0, 0, 1, 1, 2, 2, 3, 3 }));
        }

        /// <summary>Checks that an undefeated boss stays in range after its wave lifetime and clears only on a kill.</summary>
        [TestCase(0)]
        [TestCase(900)]
        public void BossRemainsUntilDefeated(int holdX)
        {
            var wave = new Wave { id = "boss", enemy = "SolarBloom", y = 360, speed = 600,
                holdX = holdX, health = 12, firstVolley = 999, lifetime = 2 };
            var run = new GardenEncounter(new GardenStageData { waves = new[] { wave } });
            var idle = new Route(t => default);
            for (int tick = 0; tick < 180; tick++) run.Step(idle);

            Assert.That(run.Cleared, Is.False);
            Assert.That(run.BossHealth, Is.EqualTo(wave.health));
            Assert.That(run.World.Flowers.Single().Position.X, Is.EqualTo(holdX > 0 ? holdX : 1050));
            var fire = new Route(t => new FlightCommand(Vector2.Zero, fire: true));
            while (run.Tick < 300 && !run.Cleared) run.Step(fire);
            Assert.That(run.Cleared, Is.True);
            Assert.That(run.Events.Single(e => e.Cue == Cue.Burst && e.Source == wave.id).KillPoints, Is.EqualTo(5000));
            Assert.That(run.Score, Is.EqualTo(5000));
            Assert.That(run.Feats.bossNoSpecial && run.Feats.bossNoHit, Is.True);
        }

        /// <summary>Only a confirmed release between boss entry and defeat disqualifies B-Side.</summary>
        [TestCase(0, true)]
        [TestCase(60, false)]
        public void BSideCountsOnlyReleasesDuringTheBossFight(int releaseTick, bool earned)
        {
            var boss = new Wave { id = "boss", enemy = "SolarBloom", tick = 30, y = 360, speed = 600,
                health = 12, firstVolley = 999, lifetime = 2 };
            var run = new GardenEncounter(new GardenStageData { waves = new[] { boss } },
                StageEntry.Practice(1, PrismKind.Sunburst));
            var pilot = new Route(t => new FlightCommand(Vector2.Zero, fire: t >= 180, release: t == releaseTick));
            while (run.Tick < 320 && !run.Cleared) run.Step(pilot);
            Assert.That(run.Cleared, Is.True);
            Assert.That(run.Feats.usedSpecial, Is.True);
            Assert.That(run.Feats.bossNoSpecial, Is.EqualTo(earned));
        }

        /// <summary>Checks that an empty combat track waits for its final authored section before clearing.</summary>
        [Test]
        public void ClearWaitsForLastSection()
        {
            var section = new GardenSection { id = "clearing", title = "Clearing", tick = 2 };
            var run = new GardenEncounter(new GardenStageData { sections = new[] { section } });
            var idle = new Route(t => default);
            run.Step(idle);
            run.Step(idle);
            Assert.That(run.Cleared, Is.False);
            run.Step(idle);
            Assert.That(run.Events.Single().Source, Is.EqualTo(section.title));
            Assert.That(run.Cleared, Is.True);
        }

        /// <summary>Checks the five ordered sections, obstacles, rescues, and final boss in the authored stage.</summary>
        [Test]
        public void FullScoreHasFiveDifferentJobsAndAReadableBoss()
        {
            var stage = FullStage();
            CollectionAssert.AreEqual(new[] { "seedbeds", "planters", "canopy", "fissure", "clearing" },
                stage.sections.Select(section => section.id));
            Assert.That(stage.islands.Length, Is.GreaterThanOrEqualTo(13));
            Assert.That(stage.waves.Count(w => !string.IsNullOrEmpty(w.islandId)), Is.EqualTo(7));
            foreach (var ledge in stage.islands.Where(i => i.vinyl && !i.vinylBelow))
                Assert.That(stage.waves.Any(w => w.islandId == ledge.id && w.tick == ledge.tick && w.Fires), Is.True, ledge.id);
            Assert.That(stage.rescues.Length, Is.EqualTo(2));
            Assert.That(stage.waves.Last().enemy, Is.EqualTo("SolarEmpress"));
            Assert.That(stage.waves.Last().tick, Is.InRange(13200, 14400));
            Assert.That(stage.waves.Last().health, Is.GreaterThan(1000));
            Assert.That(stage.patrols.Where(p => p.attack == "pollen").Sum(p => p.lanes.Length), Is.EqualTo(38));
            Assert.That(stage.patrols.Where(p => p.enemy == GardenPatrol.Vinyl).Sum(p => p.lanes.Length), Is.EqualTo(18));
            Assert.That(stage.patrols.Where(p => p.enemy == GardenPatrol.Tape).Sum(p => p.lanes.Length), Is.EqualTo(12));
        }

        /// <summary>Checks that the new trios cross the field without adding volleys to the Garden patterns.</summary>
        [TestCase(GardenPatrol.Skate, 54)]
        [TestCase(GardenPatrol.Bell, 45)]
        public void SwoopingPatrolsCrossWithoutFiring(string enemy, int count)
        {
            var groups = FullStage().patrols.Where(p => p.enemy == enemy).ToArray();
            var members = groups.SelectMany(p => p.Members()).ToArray();
            Assert.That(members.Length, Is.EqualTo(count));
            Assert.That(members.All(m => !m.Fires && m.riseTicks > 0), Is.True);
            var group = groups.First();
            group.tick = 0;
            var run = new GardenEncounter(new GardenStageData { patrols = new[] { group } });
            var idle = new Route(t => default);
            int peak = 0;
            while (!run.Cleared && run.Tick < 600)
            {
                run.Step(idle);
                peak = Math.Max(peak, run.Flowers.Count(f => f.Position.X > 0 && f.Position.X < 1280));
                Assert.That(run.Shots, Is.Empty);
            }
            Assert.That(peak, Is.EqualTo(3));
            Assert.That(run.Cleared, Is.True);
        }

        /// <summary>Counts eight starter hits on one target and checks the breakup retains the last pose.</summary>
        [Test]
        public void RibbonWormSharesHealthAcrossItsLength()
        {
            var worm = FullStage().waves.Single(w => w.enemy == "RibbonWorm");
            worm.tick = 0;
            worm.y = 350;
            worm.sway = 0;
            var run = new GardenEncounter(new GardenStageData { waves = new[] { worm } });
            var fire = new Route(t => new FlightCommand(Vector2.Zero, fire: true));
            int impacts = 0;
            while (run.Tick < 250 && !run.Cleared)
            {
                run.Step(fire);
                impacts += run.Events.Count(e => e.Cue == Cue.Impact);
            }
            Assert.That(impacts, Is.EqualTo(7));
            var burst = run.Events.Single(e => e.Cue == Cue.Burst);
            Assert.That(burst.Tail.Count, Is.EqualTo(9));
            Assert.That(burst.Impulse, Is.EqualTo(Vector2.UnitX));
            Assert.That(burst.Defeated.Enemy, Is.EqualTo("RibbonWorm"));
            Assert.That(run.Flowers, Is.Empty);
            Assert.That(run.Result.Level.EnemiesDefeated, Is.EqualTo(1));
            Assert.That(run.Score, Is.EqualTo(500));
        }

        /// <summary>Checks curved links can be hit separately from the head and leave only after the tail clears.</summary>
        [Test]
        public void RibbonWormTailStaysSolidAfterHeadExits()
        {
            var worm = FullStage().waves.Single(w => w.enemy == "RibbonWorm");
            worm.tick = 0;
            var run = new GardenEncounter(new GardenStageData { waves = new[] { worm } });
            var idle = new Route(t => default);
            while (run.Tick < 450 && !run.Cleared) run.Step(idle);
            var flower = (Flower)run.Flowers.Single();
            Assert.That(flower.Position.X, Is.LessThan(-60));
            Assert.That(flower.Tail.Last().X, Is.Positive);
            Assert.That(flower.Touches(flower.Tail.Last(), flower.Radius), Is.True);
            Assert.That(flower.Touches(flower.Tail.Last() + new Vector2(0, 70), flower.Radius), Is.False);
            while (run.Tick < 535 && !run.Cleared) run.Step(idle);
            Assert.That(run.Cleared, Is.True);
        }

        /// <summary>Confirms the first pod visibly charges before three seeds rise, spread and fall.</summary>
        [Test]
        public void FlarePodShowsItsVolleyInTheOpening()
        {
            var pod = FullStage().waves.Single(w => w.id == "seedbed-flare");
            var run = new GardenEncounter(new GardenStageData { waves = new[] { pod } });
            var idle = new Route(t => default);
            int launch = pod.tick + pod.firstVolley;
            Assert.That(launch, Is.LessThan(8 * GardenTuning.Hz));
            while (run.Tick < launch - 30) run.Step(idle);
            var plant = run.Flowers.Single();
            Assert.That(plant.Rooted && plant.Position.X < 1230, Is.True);
            Assert.That(plant.TicksUntilVolley, Is.EqualTo(30));
            Assert.That(run.Shots, Is.Empty);
            while (run.Tick < launch) run.Step(idle);
            var seeds = run.Shots.ToArray();
            Assert.That(seeds.Length, Is.EqualTo(3));
            Assert.That(seeds.All(s => s.Pattern == SeedPattern.Arc && s.Velocity.Y < 0), Is.True);
            Assert.That(seeds.Select(s => s.Velocity.X).Distinct().Count(), Is.EqualTo(3));
            while (run.Tick < launch + 110) run.Step(idle);
            Assert.That(seeds.All(s => s.Position.Y < 300 && s.Velocity.Y > 0), Is.True);
        }

        /// <summary>Both new ground attacks punish hovering in the opening that a Snaptrap leaves clear.</summary>
        [TestCase("seedbed-echo", 2)]
        [TestCase("planter-thorns", 3)]
        public void GroundVolleyReachesStationaryPilot(string id, int seeds)
        {
            var wave = FullStage().waves.Single(w => w.id == id);
            wave.tick = 0;
            var run = new GardenEncounter(new GardenStageData { waves = new[] { wave } });
            var idle = new Route(t => default);
            while (run.Tick < wave.firstVolley + 24 && !run.Cleared) run.Step(idle);
            Assert.That(run.Shots.Count, Is.EqualTo(seeds));
            if (wave.enemy == "ThornCrown")
                Assert.That(run.Shots.Single(s => s.Pattern == SeedPattern.Comet).Velocity.Length(), Is.LessThan(255));
            while (run.Tick < wave.firstVolley + wave.repeat && run.Hearts == 3 && !run.Cleared) run.Step(idle);
            Assert.That(run.Hearts, Is.EqualTo(2));
        }

        /// <summary>Checks that the visible echo schedule matches the shots released on each difficulty.</summary>
        [TestCase(PracticeDifficulty.Easy, null, 1)]
        [TestCase(PracticeDifficulty.Normal, 24, 2)]
        [TestCase(PracticeDifficulty.Hard, 24, 3)]
        public void EchoScheduleMatchesFire(PracticeDifficulty difficulty, int? delay, int shots)
        {
            var wave = FullStage().waves.Single(w => w.id == "seedbed-echo");
            wave.tick = 0;
            wave.firstVolley = 1;
            wave.startX = 900;
            var run = new GardenEncounter(new GardenStageData { waves = new[] { wave } }, StageEntry.Starter, difficulty);
            var idle = new Route(t => default);
            for (int step = 0; step < 24; step++) run.Step(idle);
            Assert.That(run.Flowers.Single().EchoDelay, Is.EqualTo(delay));
            Assert.That(run.Shots.Count, Is.EqualTo(delay.HasValue ? shots - 1 : shots));
            run.Step(idle);
            Assert.That(run.Shots.Count, Is.EqualTo(shots));
        }

        /// <summary>Checks that every flight pattern remembers the plant even after the firing actor departs.</summary>
        [TestCase("seedbed-flare", 3)]
        [TestCase("first-roots", 15)]
        [TestCase("seedbed-echo", 2)]
        [TestCase("planter-thorns", 3)]
        public void GroundSeedsKeepTheirSource(string id, int count)
        {
            var wave = FullStage().waves.Single(w => w.id == id);
            wave.tick = 0;
            wave.firstVolley = 1;
            wave.startX = 900;
            wave.lifetime = 26;
            var run = new GardenEncounter(new GardenStageData { waves = new[] { wave } });
            var idle = new Route(t => default);
            while (run.Tick < 26 && !run.Cleared) run.Step(idle);
            Assert.That(run.Flowers, Is.Empty);
            Assert.That(run.Shots.Count, Is.EqualTo(count));
            Assert.That(run.Shots.All(s => s.GroundSource == wave.enemy && s.TravelTicks > 0), Is.True);
        }

        /// <summary>Fires down from a fast bobbing ledge, including a comet slower than its own platform.</summary>
        [TestCase("EchoBud", "echo", 2)]
        [TestCase("SpikePress", "thorn-fan", 3)]
        public void PerchedShotsClearTheirMovingLedge(string enemy, string attack, int count)
        {
            var island = new GardenIslandData { id = "ledge", startX = 780, y = 185, width = 200, height = 80, speed = 170, bob = 14 };
            var guard = new Wave
            {
                id = "guard", islandId = island.id, enemy = enemy, attack = attack,
                firstVolley = 1, repeat = 500, lifetime = 500
            };
            var run = new GardenEncounter(new GardenStageData { islands = new[] { island }, waves = new[] { guard } });
            var idle = new Route(t => default);
            while (run.Tick < 95)
            {
                run.Step(idle);
                Assert.That(run.Events.Any(e => e.Cue == Cue.Terrain), Is.False);
            }
            Assert.That(run.Shots.Count, Is.EqualTo(count));
            Assert.That(run.Shots.All(s => s.Position.X < run.Islands[0].Position.X - island.width / 2), Is.True);
            Assert.That(run.Shots.Any(s => s.Position.Y > run.Islands[0].Position.Y), Is.True);
        }

        /// <summary>Leaving the firing platform provides no exemption from another island's solid terrain.</summary>
        [Test]
        public void PerchedShotsStillHitOtherIslands()
        {
            var perch = new GardenIslandData { id = "ledge", startX = 780, y = 185, width = 200, height = 80 };
            var wall = new GardenIslandData { id = "wall", startX = 510, y = 210, width = 100, height = 250 };
            var guard = new Wave { id = "guard", islandId = perch.id, enemy = "ArcCoil", attack = "echo", firstVolley = 1, repeat = 500, lifetime = 500 };
            var run = new GardenEncounter(new GardenStageData { islands = new[] { perch, wall }, waves = new[] { guard } });
            var idle = new Route(t => default);
            int blocked = 0;
            while (run.Tick < 100)
            {
                run.Step(idle);
                blocked += run.Events.Count(e => e.Cue == Cue.Terrain && e.Source == wall.id);
            }
            Assert.That(blocked, Is.EqualTo(2));
        }

        /// <summary>Checks that a perched plant bobs with its island and leaves a reachable reward over solid terrain.</summary>
        [TestCase("planter-guard", 10, PrismKind.Groundwave)]
        [TestCase("mint-guard", 0, PrismKind.Sunburst)]
        public void DefeatingGuardLeavesIslandAndPrism(string id, int diveTicks, PrismKind reward)
        {
            var stage = FullStage();
            var guard = stage.waves.Single(w => w.id == id);
            var island = stage.islands.Single(i => i.id == guard.islandId);
            Assert.That(guard.tick, Is.EqualTo(island.tick));
            guard.tick = island.tick = 0;
            var run = new GardenEncounter(new GardenStageData { waves = new[] { guard }, islands = new[] { island } });
            var input = new Route(t => new FlightCommand(t < diveTicks ? Vector2.UnitY : Vector2.Zero,
                fire: t >= diveTicks && t < diveTicks + 45));
            run.Step(input);
            var offset = run.Flowers.Single().Position - run.Islands.Single().Position;
            Assert.That(run.Flowers.Single().Rooted, Is.True);
            Assert.That(offset.Y, Is.LessThan(-island.height / 2f));
            while (run.Tick < 60 && !run.Cleared) run.Step(input);
            Assert.That(Vector2.Distance(run.Flowers.Single().Position - run.Islands.Single().Position, offset),
                Is.LessThan(.01f));
            while (run.Tick < 500 && !run.Cleared && run.Hearts > 0) run.Step(input);
            Assert.That(run.Flowers, Is.Empty);
            Assert.That(run.Islands.Count, Is.EqualTo(1));
            Assert.That(run.ChargeKind, Is.EqualTo(reward));
            Assert.That(run.Hearts, Is.EqualTo(3));
        }

        /// <summary>One starter shot wounds the armored tape, a second finishes it without awarding a second kill.</summary>
        [Test]
        public void TwoHitsBreakTheTape()
        {
            var tape = new GardenPatrol { id = "tape", enemy = GardenPatrol.Tape, attack = "echo", lanes = new[] { 350 },
                startX = 560, speed = 120 };
            var run = new GardenEncounter(new GardenStageData { patrols = new[] { tape } });
            var input = new Route(t => new FlightCommand(Vector2.Zero, fire: t == 0 || t == 30));
            while (run.Tick < 25 && !run.Events.Any(e => e.Cue == Cue.Impact)) run.Step(input);
            var target = run.Flowers.Single();
            Assert.That(target.TicksSinceHit, Is.Zero);
            Assert.That(run.Score, Is.Zero);
            while (run.Tick < 36) run.Step(input);
            Assert.That(target.TicksSinceHit, Is.GreaterThan(12));
            Assert.That(run.Flowers.Single(), Is.SameAs(target));
            while (run.Tick < 60 && !run.Cleared) run.Step(input);
            Assert.That(run.Cleared, Is.True);
            Assert.That(run.Result.Level.EnemiesDefeated, Is.EqualTo(1));
        }

        /// <summary>Dodging the first shot also evades the echo, even after moving away from the locked bearing.</summary>
        [Test]
        public void EchoRepeatsItsBearingOnce()
        {
            var tape = FullStage().patrols.First(p => p.enemy == GardenPatrol.Tape);
            tape.tick = 0;
            var run = new GardenEncounter(new GardenStageData { patrols = new[] { tape } });
            var input = new Route(t => new FlightCommand(t >= 95 && t < 114 ? -Vector2.UnitY : Vector2.Zero));
            while (run.Tick < 118) run.Step(input);
            Assert.That(run.Shots.Count, Is.EqualTo(1));
            run.Step(input);
            Assert.That(run.Shots.Count, Is.EqualTo(2));
            Assert.That(run.Shots[1].Velocity, Is.EqualTo(run.Shots[0].Velocity));
            while (run.Tick < 290) run.Step(input);
            Assert.That(run.Hearts, Is.EqualTo(3));
            Assert.That(run.Flowers.Single().TicksUntilVolley, Is.GreaterThan(500));
        }

        /// <summary>Checks that the two Vinyl shots split, cross and stay centered on the original aim after a dodge.</summary>
        [Test]
        public void VinylPairCrossesTheOriginalAim()
        {
            var fly = FullStage().patrols.First(p => p.enemy == GardenPatrol.Vinyl).Members().First();
            fly.tick = 0;
            var run = new GardenEncounter(new GardenStageData { waves = new[] { fly } });
            var input = new Route(t => new FlightCommand(t < fly.firstVolley ? Vector2.Zero : -Vector2.UnitY));
            while (run.Tick < fly.firstVolley) run.Step(input);
            Assert.That(run.Shots.Count, Is.EqualTo(2));
            var a = run.Shots[0];
            var b = run.Shots[1];
            var origin = run.Flowers.Single().Position;
            var aim = Vector2.Normalize(run.Torso - origin);
            while (run.Tick < fly.firstVolley + 32) run.Step(input);
            var split = a.Position - b.Position;
            Assert.That(split.Length(), Is.GreaterThan(90));
            while (run.Tick < fly.firstVolley + 95) run.Step(input);
            Assert.That(Vector2.Dot(split, a.Position - b.Position), Is.Negative);
            var center = (a.Position + b.Position) * .5f;
            Assert.That(Vector2.Dot(Vector2.Normalize(center - origin), aim), Is.GreaterThan(.999f));
        }

        /// <summary>Checks that the delayed pollen flares start behind the fan and overtake it in flight.</summary>
        [Test]
        public void PollenHasTwoDistinctSpeeds()
        {
            var pollen = FullStage().patrols.Where(p => p.attack == "pollen").ToArray();
            var midge = pollen.First().Members().First();
            Assert.That(midge.repeat, Is.Zero);
            Assert.That(pollen.Last().Members().First().repeat, Is.Positive);
            midge.tick = 0;
            var run = new GardenEncounter(new GardenStageData { waves = new[] { midge } });
            var idle = new Route(t => default);
            while (run.Tick < midge.firstVolley + 21) run.Step(idle);
            Assert.That(run.Shots.Count, Is.EqualTo(5));
            run.Step(idle);
            var flares = run.Shots.Where(s => s.Pattern == SeedPattern.Comet).ToArray();
            Assert.That(flares.Length, Is.EqualTo(3));
            Assert.That(run.Shots.All(s => s.GroundSource == null), Is.True);
            var seed = run.Shots.First(s => s.Pattern == SeedPattern.Straight && s.Velocity.Y == 0);
            Assert.That(flares.All(s => s.Position.X > seed.Position.X), Is.True);
            while (run.Tick < midge.firstVolley + 130) run.Step(idle);
            Assert.That(flares.All(s => s.Position.X < seed.Position.X), Is.True);
        }

        /// <summary>Checks the advertised opening, intervening rosettes and change of lane on the next wall.</summary>
        [Test]
        public void SolarWavesLeaveTheMarkedGapOpen()
        {
            var wave = FullStage().waves.Single(w => w.midBoss);
            wave.tick = 0;
            var run = new GardenEncounter(new GardenStageData { waves = new[] { wave } });
            var idle = new Route(t => default);
            run.Step(idle);
            var boss = run.Flowers.Single();
            Assert.That(boss.Radius, Is.EqualTo(96));
            Assert.That(boss.SolarGap, Is.EqualTo(274));
            while (run.Tick < wave.firstVolley) run.Step(idle);
            Assert.That(run.Shots.Count, Is.GreaterThanOrEqualTo(16));
            Assert.That(run.Shots.All(s => Math.Abs(s.Position.Y - 274) > 153), Is.True);
            Assert.That(boss.SolarGap, Is.Null);
            while (run.Tick < wave.firstVolley + wave.repeat) run.Step(idle);
            Assert.That(run.Shots.Count(s => s.Velocity.Y != 0), Is.EqualTo(36));
            Assert.That(boss.SolarGap, Is.EqualTo(446));
        }

        /// <summary>Compares an island collision with an open-lane route and checks for a single contact hit.</summary>
        [Test]
        public void IslandHasAnOpenLaneAndOneContactPerOverlap()
        {
            var data = new GardenIslandData { id = "test-island", tick = 0, y = 360,
                speed = 120, width = 180, height = 100 };
            var stage = new GardenStageData { seed = 1971, islands = new[] { data },
                waves = new[] { new Wave { id = "keep-alive", tick = 2000, enemy = "PetalPunk",
                    y = 620, speed = 120, firstVolley = 999, repeat = 999, lifetime = 500 } } };
            var contact = new GardenEncounter(stage);
            var gap = new GardenEncounter(stage);
            while (contact.Tick < 750)
            {
                contact.Step(new Route(t => default));
                gap.Step(new Route(t => new FlightCommand(t < 30 ? -Vector2.UnitY : Vector2.Zero)));
            }
            Assert.That(contact.Hearts, Is.EqualTo(2));
            Assert.That(gap.Hearts, Is.EqualTo(3));
            Assert.That(contact.Islands.Single().Position.X, Is.LessThan(contact.Torso.X));
        }

        /// <summary>Verifies that a solid island intercepts forward bolts and ground bombs.</summary>
        [Test]
        public void BoltsAndBombsImpactSolidIsland()
        {
            var stage = new GardenStageData { seed = 1971,
                islands = new[] { new GardenIslandData { id = "solid", tick = 0, y = 360,
                    speed = 0, width = 180, height = 100 } },
                waves = new[] { new Wave { id = "keep-alive", tick = 2000, enemy = "PetalPunk",
                    y = 620, speed = 120, firstVolley = 999, repeat = 999, lifetime = 500 } } };
            var run = new GardenEncounter(stage);
            const int endTick = 170;
            var right = new Route(t => new FlightCommand(Vector2.UnitX));
            for (int step = 0; step < endTick && run.Torso.X < 1237; step++) run.Step(right);
            Assert.That(run.Torso.X, Is.EqualTo(1237));
            Assert.That(run.Hearts, Is.EqualTo(3));
            var impacts = new List<Cue>();
            run.Step(new Route(t => new FlightCommand(Vector2.Zero, fire: true, bomb: true)));
            for (int step = run.Tick; step < endTick; step++)
            {
                foreach (var evt in run.Events)
                    if (evt.Source == "solid") impacts.Add(evt.Cue);
                run.Step(new Route(t => default));
            }
            Assert.That(impacts, Does.Contain(Cue.Terrain));
            Assert.That(impacts, Does.Contain(Cue.Land));
            Assert.That(run.Shots.Any(s => s.Kind == ShotKind.Bolt || s.Kind == ShotKind.Bomb), Is.False);
            var accuracy = run.Result.Level.Accuracy.Value;
            Assert.That((accuracy.fireFired, accuracy.fireHits, accuracy.bombsFired, accuracy.bombHits),
                Is.EqualTo((1L, 0L, 1L, 0L)));
        }

        /// <summary>Verifies that an island between the torso and an enemy intercepts its hostile seed.</summary>
        [Test]
        public void SolidIslandAlsoBlocksHostileSeedsAsCover()
        {
            var stage = new GardenStageData { seed = 1971,
                islands = new[] { new GardenIslandData { id = "cover", tick = 0, startX = 700,
                    y = 360, speed = 0, width = 180, height = 100 } },
                waves = new[] { new Wave { id = "seed-thrower", tick = 0, enemy = "PetalPunk",
                    attack = "aimed", y = 360, speed = 0, firstVolley = 1,
                    repeat = 999, lifetime = 600 } } };
            var run = new GardenEncounter(stage);
            bool blocked = false;
            while (run.Tick < 200)
            {
                run.Step(new Route(t => default));
                blocked |= run.Events.Any(evt => evt.Cue == Cue.Terrain && evt.Source == "cover");
            }
            Assert.That(blocked, Is.True);
            Assert.That(run.Shots.Any(shot => shot.Kind == ShotKind.Seed), Is.False);
            Assert.That(run.Hearts, Is.EqualTo(3));
        }

        /// <summary>A slow flight must gain ground over a full second without pulling a mounted gun along with it.</summary>
        [Test]
        public void SlowFlyerPassesSceneryWhileGunKeepsItsPace()
        {
            var flyer = new Wave { id = "flyer", enemy = "TapeWasp", startX = 960, y = 180, speed = 30, lifetime = 120 };
            var gun = new Wave { id = "gun", enemy = "FlarePod", startX = 960, y = 640, speed = 30, rooted = true, lifetime = 120 };
            var run = new GardenEncounter(new GardenStageData { waves = new[] { flyer, gun } });
            var idle = new Route(t => default);
            while (run.Tick < GardenTuning.Hz) run.Step(idle);
            float travel = flyer.startX - run.Flowers.Single(f => f.Enemy == flyer.enemy).Position.X;
            Assert.That(travel, Is.EqualTo(GardenTuning.MinimumFlightSpeed).Within(.01f));
            Assert.That(travel, Is.GreaterThan(run.GroundScroll));
            Assert.That(run.Flowers.Single(f => f.Enemy == gun.enemy).Position.X, Is.EqualTo(gun.startX - gun.speed));
        }

        /// <summary>Checks continuous scroll distance and bounded speed changes across authored section markers.</summary>
        [Test]
        public void ParallaxRunsForManyScreensWithoutJumpingAtSectionChanges()
        {
            var stage = new GardenStageData { seed = 1971, sections = FullStage().sections,
                waves = new[] { new Wave { id = "keep-alive", tick = 18000, enemy = "PetalPunk",
                    y = 620, speed = 120, firstVolley = 999, repeat = 999, lifetime = 500 } } };
            var run = new GardenEncounter(stage);
            float previous = 0, speed = 0, skyPhase = 0;
            var input = new Route(t => default);
            while (run.Tick < 16800)
            {
                run.Step(input);
                float step = run.MiddleScroll - previous;
                Assert.That(step, Is.InRange(.8f, 1.3f));
                if (run.Tick > 1) Assert.That(Math.Abs(step - speed), Is.LessThan(.008f));
                Assert.That(run.SkyPhase - skyPhase, Is.InRange(.001f, .006f));
                speed = step;
                skyPhase = run.SkyPhase;
                previous = run.MiddleScroll;
            }
            Assert.That(run.GroundScroll, Is.EqualTo(280 * GardenTuning.ScenerySpeed).Within(5));
            Assert.That(run.FarScroll, Is.LessThan(run.MiddleScroll));
            Assert.That(run.MiddleScroll, Is.LessThan(run.GroundScroll));
        }

        /// <summary>Checks that the final panorama eases to a stop before the artwork ends.</summary>
        [Test]
        public void CompletePanoramaSettlesBeforeItRunsOutOfArtwork()
        {
            const int panels = 30;
            const float edge = 17920;
            float before = GardenField.PanoramaTravel(edge - 640, panels);
            float middle = GardenField.PanoramaTravel(edge, panels);
            Assert.That(before, Is.EqualTo(edge - 640));
            Assert.That(middle, Is.InRange(before, edge - 1));
            Assert.That(GardenField.PanoramaTravel(edge + 640, panels), Is.EqualTo(edge));
            Assert.That(GardenField.PanoramaTravel(edge + 12000, panels), Is.EqualTo(edge));
        }

        /// <summary>Checks a full orbit around a steering pilot and a separate, stable position for each companion.</summary>
        [TestCase(1)]
        [TestCase(3)]
        public void KittensOrbitThePilot(int count)
        {
            var save = StageEntry.Starter.Checkpoint("sky-ocean");
            save.kittens = count;
            Assert.That(StageEntry.TryRestore(save, out var entry), Is.True);
            var run = new GardenEncounter(new GardenStageData { minimumTicks = 240, kittenCap = 3 }, entry);
            var controls = new Route(t => new FlightCommand(t < 30 ? Vector2.UnitX : Vector2.Zero));
            var offsets = new List<Vector2>();
            for (int tick = 0; tick <= GardenEncounter.KittenOrbitTicks; tick++)
            {
                var first = run.KittenPosition(0) - run.Torso;
                if (tick % (GardenEncounter.KittenOrbitTicks / 4) == 0) offsets.Add(first);
                for (int index = 1; index < count; index++)
                    Assert.That(Vector2.Distance(run.KittenPosition(index), run.KittenPosition(index - 1)), Is.GreaterThan(38));
                run.Step(controls);
            }
            Assert.That(offsets[0].X, Is.LessThan(-50));
            Assert.That(offsets[1].Y, Is.LessThan(-40));
            Assert.That(offsets[2].X, Is.GreaterThan(50));
            Assert.That(offsets[3].Y, Is.GreaterThan(40));
            Assert.That(Vector2.Distance(offsets[0], offsets[4]), Is.LessThan(.01f));
        }

        /// <summary>Only a rescue beyond the last open slot awards points and reports them to the HUD.</summary>
        [TestCase(2, 0)]
        [TestCase(3, 100)]
        public void RescueReportsItsBonus(int kittens, int award)
        {
            var stage = new GardenStageData { kittenCap = 3, minimumTicks = 500,
                rescues = new[] { new GardenRescueData { id = "cream", y = 360, speed = 150 } } };
            var run = new GardenEncounter(stage);
            run.SetPreviewLoadout(1, null, 0, kittens);
            var idle = new Route(t => default);
            while (run.Tick < 500 && !run.Events.Any(e => e.Cue == Cue.Rescue)) run.Step(idle);
            Assert.That(run.Events.Single(e => e.Cue == Cue.Rescue).ScoreAwarded, Is.EqualTo(award));
            Assert.That(run.Score, Is.EqualTo(award));
            Assert.That(run.Kittens, Is.EqualTo(3));
            Assert.That(run.Result.Level.Rescues, Is.EqualTo(1));
        }

        /// <summary>Checks follower fire against its moving muzzle and the configured loss on damage.</summary>
        [Test]
        public void RescueFiresFromItsOwnMovingOriginAndLosesOneOnDamage()
        {
            var stage = new GardenStageData { seed = 1971, kittenCap = 3, kittenLossPerHit = 1,
                kittenFireCadence = 18,
                rescues = new[] { new GardenRescueData { id = "cream", tick = 0, y = 360, speed = 100 } },
                islands = new[] { new GardenIslandData { id = "damage", tick = 150, y = 360,
                    speed = 120, width = 180, height = 100 } },
                waves = new[] { new Wave { id = "keep-alive", tick = 2000, enemy = "PetalPunk",
                    y = 620, speed = 120, firstVolley = 999, repeat = 999, lifetime = 500 } } };
            var run = new GardenEncounter(stage);
            while (run.Kittens == 0 && run.Tick < 800) run.Step(new Route(t => default));
            Assert.That(run.Kittens, Is.EqualTo(1));
            var origins = new List<Vector2>();
            var seen = new HashSet<IShotView>();
            while (run.Tick < 735 && run.Hearts == 3)
            {
                run.Step(new Route(t => new FlightCommand(t % 24 < 12 ? Vector2.UnitX :
                    -Vector2.UnitX, fire: true)));
                foreach (var shot in run.Shots.Where(s => s.Kind == ShotKind.KittenBolt && seen.Add(s)))
                {
                    Assert.That(run.World.KittenVolley, Is.EqualTo((run.Tick, 1)));
                    var origin = shot.Position - shot.Velocity / GardenTuning.Hz;
                    Assert.That(Vector2.Distance(origin, run.KittenPosition(0)), Is.LessThan(.01f));
                    origins.Add(origin);
                }
            }
            Assert.That(origins.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(origins.Max(origin => origin.X) - origins.Min(origin => origin.X), Is.GreaterThan(2));
            while (run.Tick < 900 && run.Hearts == 3) run.Step(new Route(t => default));
            Assert.That(run.Hearts, Is.EqualTo(2));
            Assert.That(run.Kittens, Is.Zero);
        }

        /// <summary>Replays a starter-loadout clear through all five sections and two boss phase changes.</summary>
        [TestCase(Heroine.GlamRock)]
        [TestCase(Heroine.DiscoQueen)]
        [TestCase(Heroine.SpaceRacer)]
        public void StarterKitCanClearSolarBloomWithoutRescuesOrPrisms(Heroine heroine)
        {
            var stage = FullStage();
            stage.rescues = Array.Empty<GardenRescueData>();
            foreach (var wave in stage.waves) wave.prism = false;
            var run = new GardenEncounter(stage, StageEntry.Starter, heroine: heroine);
            var sections = new List<string>();
            var hits = new List<int>();
            int bossPhase = 0;
            // Full-stick legs in ticks. Positive vertical durations fly down, negative ones fly up.
            // Extra sidesteps take priority when a wing crosses a longer leg.
            var (advance, legs) = heroine switch
            {
                Heroine.DiscoQueen => (66, new[]
                {
                    (120, -24), (1094, 16), (1184, -16), (1819, -10), (1909, 10), (2667, 10),
                    (2763, -10), (3308, 10), (3341, 34), (3398, -10), (3925, -10), (4015, 10),
                    (4168, 22), (4258, -22), (4735, -10), (4825, 10), (6900, -16), (7480, 16),
                    (7537, 16), (7627, -16), (8695, -10), (8785, 10), (8804, 10), (8894, -10),
                    (10341, -28), (11048, -10), (11162, 10), (11375, -10), (11465, 10), (12938, -10),
                    (13028, 10), (13800, 4),
                    (3263, -35), (3385, 35), (4599, -12), (4794, 12), (5610, 6), (5862, -6),
                    (6779, 35), (7031, -35), (7383, 6), (7418, -6), (12341, -12), (12423, 12),
                    (13797, -3)
                }),
                Heroine.SpaceRacer => (41, new[]
                {
                    (120, -12), (1203, -10), (1293, 10), (1485, 34), (1845, 16), (1929, -16),
                    (2137, 10), (2227, -10), (2291, -10), (2411, 10), (3672, -16), (3762, 16),
                    (4352, -34), (4604, 16), (4694, -16), (4798, -10), (4888, 10), (5311, 10),
                    (5401, -10), (5963, 22), (6030, 10), (6053, -22), (6190, -10), (6650, 10),
                    (6740, -10), (6860, -10), (6950, 10), (7440, 22), (7530, -22), (7961, -10),
                    (8051, 10), (8242, -16), (8362, 16), (8703, -10), (8714, 16), (8793, 10),
                    (8804, -16), (8885, 14), (9284, -10), (9374, 10), (9414, 10), (9504, -10),
                    (9637, -14), (10117, -10), (10207, 10), (10741, 10), (10831, -10), (11057, -10),
                    (11212, 10), (11385, -12), (11475, 10), (11887, -10), (11977, 10), (12111, -10),
                    (12201, 10), (12912, -16), (13002, 16), (13030, 14), (13800, -12),
                    (3663, -6), (3858, 6), (4628, 35), (4880, -35), (5995, 18), (6077, -18),
                    (7388, 12), (7423, -12), (8869, -35), (8904, 35), (10002, -25), (10037, 25),
                    (12982, 12), (13017, -12)
                }),
                _ => (51, new[]
                {
                    (120, -24), (1209, -10), (1299, 10), (1511, 50), (2057, -16), (2133, -10),
                    (2147, 16), (2223, 10), (2291, 16), (2381, -16), (3653, -10), (3667, -10),
                    (3743, 10), (3757, 10), (4346, -40), (4600, -10), (4690, 10), (5305, 10),
                    (5395, -10), (5954, -16), (6079, 10), (6114, 16), (6239, -10), (6652, -16),
                    (6742, 16), (6845, 10), (6935, -10), (7319, -2), (7436, 10), (7556, -10),
                    (7975, -10), (8065, 10), (8261, 10), (8351, -10), (8711, 22), (8777, -16),
                    (8801, -22), (8867, 16), (9262, 10), (9352, -10), (9413, -10), (9439, 10),
                    (9503, 10), (9559, -10), (10112, -10), (10202, 10), (11036, 10), (11078, 10),
                    (11126, -10), (11073, -10), (11382, -10), (11472, 10), (11885, -10), (11975, 10),
                    (12109, -10), (12199, 10), (12944, -10), (13034, 10), (13800, 4),
                    (7383, 18), (7465, -18), (8257, 6), (8379, -6), (13190, 6), (13225, -6)
                })
            };
            // Sidestep each aimed pair, returning once the echo has passed. Longer route changes take priority.
            int sidestep = heroine == Heroine.SpaceRacer ? 142 : 152;
            int returnDelay = heroine == Heroine.DiscoQueen ? 48 : heroine == Heroine.SpaceRacer ? 69 : 79;
            var dodges = stage.patrols.Where(p => p.enemy == GardenPatrol.Tape)
                .Select(p => p.tick + sidestep).ToArray();
            var backbeats = stage.waves.Where(w => w.id.StartsWith("backbeat-")).Select(w => w.tick + 105).ToArray();
            var headliner = stage.waves.Single(wave => wave.boss);
            var finale = new BossPilot(run, headliner.enemy);
            var route = new Route(t =>
            {
                if (t >= headliner.tick) return finale.ReadTick(t);
                if (t < 25) return default;
                var move = t < 25 + advance ? Vector2.UnitX : Vector2.Zero;
                foreach (int start in dodges)
                {
                    if (t - start is >= 0 and < 10) move = Vector2.UnitY;
                    if (t - start - returnDelay is >= 0 and < 10) move = -Vector2.UnitY;
                }
                foreach (int start in backbeats)
                {
                    if (t - start is >= 0 and < 10) move = Vector2.UnitY;
                    if (t - start is >= 103 and < 113) move = -Vector2.UnitY;
                }
                foreach (var (start, duration) in legs)
                    if (t >= start && t < start + Math.Abs(duration)) move = Math.Sign(duration) * Vector2.UnitY;
                return new FlightCommand(move, fire: true, bomb: true);
            });
            while (run.Tick < 19000 && run.Hearts > 0 && !run.Cleared)
            {
                run.Step(route);
                foreach (var evt in run.Events)
                {
                    if (evt.Cue == Cue.Section) sections.Add(evt.Source);
                    if (evt.Cue == Cue.BossPhase) bossPhase++;
                    if (evt.Cue == Cue.Hurt) hits.Add(run.Tick - 1);
                }
            }
            Assert.That(run.Cleared, Is.True, $"Stopped at tick {run.Tick}, hearts {run.Hearts}, boss {run.BossHealth}, hits {string.Join(",", hits)}");
            Assert.That(run.Power, Is.EqualTo(1));
            Assert.That(run.Kittens, Is.Zero);
            Assert.That(run.Charges, Is.Zero);
            Assert.That(run.Tick, Is.InRange(13800, 18000));
            Assert.That(sections.Count, Is.EqualTo(5));
            Assert.That(bossPhase, Is.EqualTo(2));
            TestContext.WriteLine($"Starter clear at tick {run.Tick}; damage ticks {string.Join(",", hits)}.");
        }
    }
}
