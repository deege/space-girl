using System.Linq;
using System.Numerics;
using NUnit.Framework;
using UnityEditor;

namespace SpaceGirl.Tests
{
    internal sealed class HauntedDriveInTests
    {
        private sealed class Pilot : IFlightInput
        {
            internal bool firing;
            internal Vector2 motion;
            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) => new FlightCommand(motion, fire: firing);
        }

        /// <summary>Stationary actors isolate the projection clock from motion and difficulty.</summary>
        private static Wave Actor(string enemy, int x, string attack = "contact") => new Wave
        {
            id = enemy, enemy = enemy, attack = attack, startX = x, y = 350, health = 12,
            firstVolley = 9, lifetime = 500
        };

        /// <summary>A bolt reaches the saucer behind a ghost, then the next solid window admits damage.</summary>
        [Test]
        public void BoltsPassThroughUntilTheGhostCanShoot()
        {
            var run = new GardenEncounter(new GardenStageData { campaignSlot = 7,
                waves = new[] { Actor("BooCrew", 417, "positive"), Actor("FlyingSaucer", 560) } });
            var pilot = new Pilot { firing = true };
            while (run.Tick < 60) run.Step(pilot);
            Assert.That(run.Flowers.Single().Enemy, Is.EqualTo("BooCrew"));
            Assert.That(run.Shots.Any(s => s.Kind == ShotKind.Seed), Is.False);
            run.Step(pilot);
            Assert.That(run.Shots.Count(s => s.Kind == ShotKind.Seed), Is.EqualTo(1));
            while (run.Tick < 80) run.Step(pilot);
            Assert.That(run.Flowers, Is.Empty);
        }

        /// <summary>Overlapping an outline is safe until the eyes finish their warning.</summary>
        [TestCase(false, 60)]
        [TestCase(true, 18)]
        public void LightAdvancesContactWithWarning(bool usher, int safeTicks)
        {
            var ghost = Actor("BooCrew", 220);
            var lamp = Actor("Usher", 400);
            lamp.y = 334;
            var run = new GardenEncounter(new GardenStageData { campaignSlot = 7,
                waves = usher ? new[] { ghost, lamp } : new[] { ghost } });
            var pilot = new Pilot();
            while (run.Tick < safeTicks) run.Step(pilot);
            Assert.That(run.Hearts, Is.EqualTo(3));
            run.Step(pilot);
            Assert.That(run.Hearts, Is.EqualTo(2));
        }

        /// <summary>Destroying the light source returns the exposed ghost to its original beat.</summary>
        [Test]
        public void CuttingTheBeamRestoresTheOutline()
        {
            var cast = new System.Collections.Generic.List<Flower>
            {
                new Flower(Actor("BooCrew", 220), 0, 95, null),
                new Flower(Actor("Usher", 520), 0, 95, null)
            };
            cast[1].Wave.y = 315;
            for (int tick = 0; tick <= HauntedDriveIn.Warning; tick++) HauntedDriveIn.Advance(cast, tick, Vector2.Zero);
            Assert.That(cast[0].SolidIn, Is.Zero);
            cast.RemoveAt(1);
            HauntedDriveIn.Advance(cast, 19, Vector2.Zero);
            Assert.That(cast[0].SolidIn, Is.Positive);
            Assert.That(cast[0].Touches(cast[0].Position, 30), Is.False);
        }

        /// <summary>The solid band follows the curl instead of leaving an invisible straight barrier.</summary>
        [Test]
        public void FilmBlocksShotsOnlyAlongTheCurl()
        {
            var strip = new GardenIsland(new GardenIslandData
                { prop = "film", y = 360, startX = 500, width = 302, height = 58 }, null);
            Assert.That(strip.Touches(new Vector2(615, 391), 5), Is.True);
            Assert.That(strip.Touches(new Vector2(615, 350), 5), Is.False);
            Assert.That(strip.Touches(new Vector2(385, 329), 5), Is.True);
        }

        /// <summary>Even at full reach, the wrist must block the bottom of the playfield.</summary>
        [Test]
        public void RisingHandsStayAnchored()
        {
            var stage = AssetDatabase.LoadAssetAtPath<CampaignStage>("Assets/_Game/Levels/HauntedDriveIn/HauntedDriveIn.asset");
            var hands = stage.Load().islands.Where(prop => prop.prop == "hand").ToArray();
            Assert.That(hands, Is.Not.Empty);
            foreach (var hand in hands)
            {
                var island = new GardenIsland(hand, null);
                island.Position.Y = hand.y - System.Math.Abs(hand.bob);
                Assert.That(island.Touches(new Vector2(island.Position.X, 720), 0), Is.True, hand.id);
            }
        }

        /// <summary>The bucket throws five separate arcs, with the center kernel climbing highest.</summary>
        [Test]
        public void PopcornFansOutAtThreeHeights()
        {
            var run = new GardenEncounter(new GardenStageData { campaignSlot = 7,
                waves = new[] { Actor("PopcornPoltergeist", 860, "pop") } });
            var pilot = new Pilot();
            while (run.Tick < 12) run.Step(pilot);
            var kernels = run.Shots.Where(s => s.GroundSource == "PopcornPoltergeist")
                .OrderBy(s => s.Velocity.X).ToArray();
            Assert.That(kernels.Select(s => s.Velocity.X).Distinct().Count(), Is.EqualTo(5));
            Assert.That(kernels.Select(s => s.Velocity.Y).Distinct().Count(), Is.EqualTo(3));
            Assert.That(kernels[2].Velocity.Y, Is.EqualTo(kernels.Min(s => s.Velocity.Y)));
        }

        /// <summary>Both bends force a lane change and use the same 45-degree joints as the marquee art.</summary>
        [Test]
        public void DeadMansCurveClimbsAndDives()
        {
            var stage = AssetDatabase.LoadAssetAtPath<CampaignStage>("Assets/_Game/Levels/HauntedDriveIn/HauntedDriveIn.asset");
            var path = stage.Load().passage;
            Assert.That(stage.scenery.pressWall.width, Is.EqualTo(6 * CanyonPassage.Panel));
            Assert.That(path.floor.Length, Is.EqualTo(path.ceiling.Length));
            Assert.That(path.floor.Min(), Is.LessThan(path.ceiling.Max()));
            for (int i = 1; i < path.floor.Length; i++)
            {
                Assert.That(path.floor[i] - path.ceiling[i], Is.GreaterThanOrEqualTo(240));
                foreach (var edge in new[] { path.ceiling, path.floor })
                    Assert.That(System.Math.Abs(edge[i] - edge[i - 1]), Is.EqualTo(0).Or.EqualTo(CanyonPassage.Panel));
            }
        }

        /// <summary>Neither ambush can chase a pilot who leaves the lane after the attack commits.</summary>
        [TestCase("ScreamCrawler", "contact", HauntedDriveIn.Listen)]
        [TestCase("DoubleVision", "split", 10)]
        public void AmbushesPunishHoveringAndAllowADodge(string enemy, string attack, int lockTick)
        {
            foreach (int travel in new[] { 0, 12, 30 })
            {
                var run = new GardenEncounter(new GardenStageData { campaignSlot = 7,
                    waves = new[] { Actor(enemy, 860, attack) } });
                var pilot = new Pilot();
                while (run.Tick < 175)
                {
                    pilot.motion = run.Tick >= lockTick && run.Tick < lockTick + travel ? Vector2.UnitY : Vector2.Zero;
                    run.Step(pilot);
                }
                bool hit = travel == 0 || (enemy == "DoubleVision" && travel == 12);
                Assert.That(run.Hearts, Is.EqualTo(hit ? 2 : 3), $"{enemy} after moving for {travel} ticks");
            }
        }

        /// <summary>Use the same boss-only timeline as practice.</summary>
        private static GardenEncounter Arena(bool support)
        {
            var stage = AssetDatabase.LoadAssetAtPath<CampaignStage>("Assets/_Game/Levels/HauntedDriveIn/HauntedDriveIn.asset");
            return new GardenEncounter(stage.BossArena(support));
        }

        /// <summary>Frames stop near the pilot, wait out the visible fuse and break into radial sparks.</summary>
        [Test]
        public void ProjectorFrameWaitsBeforeBursting()
        {
            var run = Arena(true);
            var pilot = new Pilot();
            while (run.Tick < 400 && !run.Shots.Any(s => s.BurstIn > 0)) run.Step(pilot);
            var frame = run.Shots.Single(s => s.Pattern == SeedPattern.FilmFrame && s.BurstIn > 0);
            var origin = frame.Position;
            Assert.That(Vector2.Distance(origin, run.Torso), Is.InRange(180f, 190f));
            Assert.That(frame.Velocity, Is.EqualTo(Vector2.Zero));
            for (int tick = 1; tick < HauntedDriveIn.Fuse; tick++) run.Step(pilot);
            Assert.That(run.Shots.Contains(frame), Is.True);
            Assert.That(frame.Position, Is.EqualTo(origin));
            run.Step(pilot);
            Assert.That(run.Shots.Contains(frame), Is.False);
            Assert.That(run.Shots.Count(s => s.Position == origin && s.Pattern == SeedPattern.FilmSpark), Is.EqualTo(8));
        }

        /// <summary>The first two volleys precede the warning, physical strike and safe withdrawal.</summary>
        [Test]
        public void MonsterUsesClawThird()
        {
            var run = Arena(false);
            var pilot = new Pilot();
            int attacks = 0;
            bool warned = false, struck = false;
            while (run.Tick < 500)
            {
                run.Step(pilot);
                if (run.Events.Any(e => e.Cue == Cue.Volley))
                {
                    attacks++;
                    if (attacks == 1) Assert.That(run.Shots.Count(s => s.Pattern == SeedPattern.FilmFrame), Is.EqualTo(2));
                    if (attacks == 2) Assert.That(run.Shots.Count(s => s.Pattern == SeedPattern.Fang), Is.EqualTo(11));
                }
                foreach (var part in run.Flowers.Single().Act.Parts)
                {
                    Assert.That(attacks, Is.EqualTo(3));
                    if (part.Ink == BossPart.Warning) warned = true;
                    if (part.Ink != BossPart.Arm) continue;
                    Assert.That(warned, Is.True);
                    if (part.Live) struck = true;
                    else
                    {
                        Assert.That(struck, Is.True);
                        Assert.That(part.Touches(part.B, 0), Is.False);
                        return;
                    }
                }
            }
            Assert.Fail("The monster never withdrew its claw.");
        }

        /// <summary>Keep every sprite row and the two opposing exposures on the shipped timeline.</summary>
        [Test]
        public void DoubleFeatureAlternatesBanks()
        {
            var stage = AssetDatabase.LoadAssetAtPath<CampaignStage>("Assets/_Game/Levels/HauntedDriveIn/HauntedDriveIn.asset");
            var data = stage.Load();
            var art = stage.scenery;
            Assert.That(art.enemyPoses.height * 12, Is.EqualTo(art.enemyPoses.width * art.enemyRows.Length));
            Assert.That(art.driveInParts.width, Is.EqualTo(21 * art.driveInParts.height));
            Assert.That(art.enemyRows.Select(r => r.enemy), Is.EquivalentTo(data.waves.Where(w => !w.boss && !w.midBoss)
                .Select(w => w.enemy).Concat(data.patrols.Select(p => p.enemy)).Distinct()));
            var track = stage.musicPlaylist.Single();
            Assert.That(track.name, Is.EqualTo(stage.title));
            Assert.That(track.loadType, Is.EqualTo(UnityEngine.AudioClipLoadType.Streaming));
            Assert.That(track.length, Is.EqualTo(318.8f).Within(.2f));
            int start = data.sections.Single(section => section.id == "double").tick;
            var banks = data.patrols.Where(p => p.tick == start).SelectMany(p => p.Members())
                .Select(w => new Flower(w, 0, 95, null)).ToList();
            Assert.That(banks.Count, Is.EqualTo(8));
            HauntedDriveIn.Advance(banks, start, Vector2.Zero);
            var solid = banks.Where(f => f.SolidIn == 0).ToArray();
            Assert.That(solid.Length, Is.EqualTo(4));
            HauntedDriveIn.Advance(banks, start + 60, Vector2.Zero);
            Assert.That(banks.Where(f => f.SolidIn > 0), Is.EquivalentTo(solid));
        }
    }
}
