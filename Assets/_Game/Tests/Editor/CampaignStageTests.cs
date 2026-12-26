using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl.Tests
{
    /// <summary>Runs the shipped stage definitions through the same pilot commands as the desktop playtest.</summary>
    internal sealed class CampaignStageTests
    {
        /// <summary>Loads the stage-owned timeline, boss name, and visual references used by Boot.</summary>
        private static CampaignStage Stage(string directory) => AssetDatabase.LoadAssetAtPath<CampaignStage>(
            $"Assets/_Game/Levels/{directory}/{directory}.asset");

        /// <summary>Loads tick-stamped movement and weapon inputs from the checked-in campaign route.</summary>
        private static FlightReplay Pilot() => JsonUtility.FromJson<FlightReplay>(
            File.ReadAllText("Tools/Playtests/Campaign.json"));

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

        /// <summary>Checks the authored descent, camera hold, and shared projection of a solid girder.</summary>
        [Test]
        public void CanyonRouteDescendsThroughFixedTerrainAndHoldsAtTheArena()
        {
            var data = Stage("ChromeCanyon").Load();
            var route = data.cameraPath;
            Assert.That(new GardenEncounter(data).CameraTravel, Is.EqualTo(route.PositionAt(0)));
            var lip = route.PositionAt(2350);
            var floor = route.PositionAt(3450);
            Assert.That(floor.X, Is.GreaterThan(lip.X));
            Assert.That(floor.Y, Is.LessThan(lip.Y - 5));
            int arena = data.waves.Single(wave => wave.boss).tick;
            var previous = route.PositionAt(0);
            for (int tick = 30; tick <= arena; tick += 30)
            {
                var current = route.PositionAt(tick);
                Assert.That(current.X, Is.GreaterThan(previous.X));
                if (tick <= 2350) Assert.That(current.Y, Is.Zero.Within(.001f));
                else if (tick >= 3450) Assert.That(current.Y, Is.EqualTo(-19f).Within(.001f));
                else Assert.That(lip.Y - current.Y, Is.EqualTo(current.X - lip.X).Within(.001f));
                previous = current;
            }
            Assert.That(route.PositionAt(arena + 1000), Is.EqualTo(route.PositionAt(arena)));
            var beam = data.islands.Single(island => island.id == "trestle-crossbeam");
            var start = route.PositionAt(beam.tick);
            var girder = new GardenIsland(beam, start);
            var next = route.PositionAt(3000);
            girder.Fly(next);
            Assert.That(girder.Position.X, Is.EqualTo(beam.startX - (next.X - start.X) * 100).Within(.01));
            Assert.That(girder.Position.Y, Is.EqualTo(beam.y + (next.Y - start.Y) * 100).Within(.01));
            Assert.That(girder.Position.Y, Is.InRange(0f, 720f));
        }

        /// <summary>Checks the actual shaft's tile geometry and confirms that the same lane cannot clear both bends.</summary>
        [Test]
        public void PressTunnelRequiresSteeringAndOpensAtBothEnds()
        {
            var stage = Stage("ChromeCanyon");
            var tunnel = stage.Load().passage;
            Assert.That(stage.scenery.pressWall.width, Is.EqualTo(CanyonPassage.Panel * 3));
            Assert.That(tunnel.ceiling.Length, Is.EqualTo(tunnel.floor.Length));
            for (int i = 1; i < tunnel.ceiling.Length; i++)
            {
                Assert.That(tunnel.floor[i] - tunnel.ceiling[i], Is.GreaterThanOrEqualTo(250));
                Assert.That(Mathf.Abs(tunnel.ceiling[i] - tunnel.ceiling[i - 1]), Is.EqualTo(0).Or.EqualTo(CanyonPassage.Panel));
                Assert.That(Mathf.Abs(tunnel.floor[i] - tunnel.floor[i - 1]), Is.EqualTo(0).Or.EqualTo(CanyonPassage.Panel));
            }
            Assert.That(tunnel.Opening(220, 2474).Y, Is.LessThan(tunnel.Opening(220, 2654).X));
            Assert.That(tunnel.Opening(220, 2549).X, Is.EqualTo(134).Within(.01f));
            var data = new GardenStageData { passage = tunnel, minimumTicks = 3800 };
            var idle = new StationaryPilot();
            var run = new GardenEncounter(data);
            while (run.Tick < 2300) run.Step(idle);
            Assert.That(run.Hearts, Is.EqualTo(3));
            while (run.Tick < 2640) run.Step(idle);
            Assert.That(run.Result.Level.HitsTaken, Is.EqualTo(2));
            Assert.That(run.Torso.Y, Is.GreaterThan(384));
            var pilot = Pilot().Open(stage.stageId);
            run = new GardenEncounter(data);
            while (run.Tick < 3750 && run.Hearts > 0) run.Step(pilot);
            Assert.That(run.Hearts, Is.EqualTo(3));
            Assert.That(run.Passage, Is.Null);
        }

        /// <summary>Holding into a wall stays inside for longer than damage protection. Steering away restores full control.</summary>
        [TestCase(-1), TestCase(1)]
        public void WallContactBlocksMovementAndCostsOneHeartPerScrape(int direction)
        {
            var tunnel = new CanyonPassage { ceiling = Enumerable.Repeat(200, 8).ToArray(),
                floor = Enumerable.Repeat(520, 8).ToArray() };
            var run = new GardenEncounter(new GardenStageData { passage = tunnel, minimumTicks = 400 });
            var steer = new WallPilot(direction);
            while (run.Tick < 185 && run.Hearts > 0) run.Step(steer);
            Assert.That(run.Hearts, Is.EqualTo(2));
            Assert.That(run.Torso.Y, Is.EqualTo(360 + direction * (160 - GardenEncounter.TorsoRadius)).Within(.01f));
            var back = new WallPilot(-direction);
            for (int i = 0; i < 10; i++) run.Step(back);
            Assert.That(run.Torso.Y, Is.InRange(265f, 455f));
            for (int i = 0; i < 15; i++) run.Step(steer);
            Assert.That(run.Hearts, Is.EqualTo(1));
        }

        /// <summary>Force four lanes onto the same rim and check the formation recovers inside the tunnel.</summary>
        [Test]
        public void CompressedFlightsSeparateAlongTheRim()
        {
            var passage = new CanyonPassage
            {
                ceiling = Enumerable.Repeat(240, 16).ToArray(), floor = Enumerable.Repeat(480, 16).ToArray()
            };
            var group = new GardenPatrol { enemy = "ScrapClaw", attack = "contact", speed = 200,
                lanes = new[] { 40, 100, 160, 200 } };
            var run = new GardenEncounter(new GardenStageData { passage = passage, patrols = new[] { group } });
            var idle = new StationaryPilot();
            while (run.Tick < 180)
            {
                run.Step(idle);
                if (run.Tick < 40) continue;
                foreach (var actor in run.Flowers)
                {
                    Assert.That(actor.Position.Y, Is.InRange(240f + actor.Radius, 480f - actor.Radius));
                    foreach (var other in run.Flowers)
                    {
                        if (other == actor) break;
                        Assert.That(System.Numerics.Vector2.Distance(actor.Position, other.Position),
                            Is.AtLeast(actor.Radius + other.Radius));
                    }
                }
            }
            Assert.That(run.Flowers.Count, Is.EqualTo(4));
        }

        /// <summary>Compare the same single shot after the opening lesson with and without other fire in view.</summary>
        [Test]
        public void WingPairsRespectVisiblePressureAndShooterSize()
        {
            int normal = CountWings(10, PracticeDifficulty.Normal, 1);
            Assert.That(normal, Is.GreaterThan(CountWings(1, PracticeDifficulty.Normal, 1)));
            Assert.That(normal, Is.GreaterThan(CountWings(10, PracticeDifficulty.Easy, 1)));
            Assert.That(normal, Is.LessThan(CountWings(10, PracticeDifficulty.Hard, 1)));
            Assert.That(CountWings(10, PracticeDifficulty.Normal, 20), Is.LessThan(20 * normal));
        }

        /// <summary>Fire identical volleys together and count the optional projectiles after launch.</summary>
        private static int CountWings(int slot, PracticeDifficulty level, int count)
        {
            var waves = Enumerable.Range(0, count).Select(i => new Wave
            {
                tick = 3600, id = $"flight-{i}", enemy = "Tripwing", attack = "aimed",
                y = 350, startX = 970, firstVolley = 10, lifetime = 200
            }).ToArray();
            var run = new GardenEncounter(new GardenStageData { campaignSlot = slot, waves = waves },
                StageEntry.Starter, level);
            var idle = new StationaryPilot();
            while (run.Tick < 3620) run.Step(idle);
            Assert.That(run.Shots.All(s => s.Emitter == "Tripwing" && s.SeedRadius == 4), Is.True);
            return run.Shots.Count(s => s.Pattern == SeedPattern.Wing);
        }
        /// <summary>Checks that a descending ceiling intercepts fire from both directions.</summary>
        [Test]
        public void PressWallsBlockBoltsAndEnemySeeds()
        {
            var tunnel = new CanyonPassage { ceiling = new[] { 100, 100, 200, 300, 400, 300, 200, 100, 100 },
                floor = Enumerable.Repeat(650, 9).ToArray() };
            var wave = new Wave { id = "caster", attack = "lane-shot", startX = 620, y = 360, firstVolley = 1, lifetime = 120 };
            var run = new GardenEncounter(new GardenStageData { passage = tunnel, waves = new[] { wave } });
            var pilot = new LanePilot(false);
            bool left = false, right = false;
            while (run.Tick < 100)
            {
                run.Step(pilot);
                foreach (var hit in run.Events.Where(e => e.Source == "shaft-wall"))
                {
                    left |= hit.Position.X < 400;
                    right |= hit.Position.X > 400;
                }
            }
            Assert.That(left && right, Is.True);
            Assert.That(run.Hearts, Is.EqualTo(3));
            Assert.That(run.Flowers, Has.Count.EqualTo(1));
        }

        private sealed class WallPilot : IFlightInput
        {
            private readonly int direction;

            /// <summary>Holds vertical movement toward one edge of the test passage.</summary>
            internal WallPilot(int direction) => this.direction = direction;

            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) => new FlightCommand(System.Numerics.Vector2.UnitY * direction);
        }

        /// <summary>Fly each record through the full finale using the equipment offered by Practice.</summary>
        [TestCase(Heroine.GlamRock)]
        [TestCase(Heroine.DiscoQueen)]
        [TestCase(Heroine.SpaceRacer)]
        public void PrismSoloClearsOnNormal(Heroine heroine)
        {
            var stage = Stage("InsideThePrism");
            var solos = JsonUtility.FromJson<FlightReplay>(File.ReadAllText("Tools/Playtests/PrismSolos.json"));
            var pilot = solos.Open(heroine.ToString());
            var run = new GardenEncounter(stage.Load(), stage.PracticeEntry, PracticeDifficulty.Normal, heroine);
            while (!run.Cleared && run.Hearts > 0 && run.Tick < 20000) run.Step(pilot);
            Assert.That(run.Cleared, Is.True, $"{heroine} at tick {run.Tick}, {run.Hearts} hearts, {run.BossHealth} HP.");
        }

        /// <summary>Both visible banks warn before they hurt and a portal leaves a traversable gap.</summary>
        [Test]
        public void ReflectionsShareTheirWarningAndStrikeGeometry()
        {
            var start = new System.Numerics.Vector2(1100, 360);
            var beam = new PrismBeam(start, "prism-skip", 1);
            var portal = new PrismBeam(start, "sleight", -1);
            Assert.That(beam.Path.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(beam.Path.Last().B.X, Is.Zero);
            for (int tick = 0; tick < PrismBeam.Warning; tick++)
            {
                Assert.That(beam.Touches(beam.Path[1].A, 8), Is.False);
                beam.Advance();
                portal.Advance();
            }
            foreach (var leg in beam.Path) Assert.That(beam.Touches((leg.A + leg.B) / 2, 8), Is.True);
            Assert.That(portal.Touches((portal.Path[0].B + portal.Path[1].A) / 2, 8), Is.False);
            for (int tick = 0; tick < PrismBeam.Duration; tick++) beam.Advance();
            Assert.That(beam.Touches(beam.Path[1].A, 8), Is.False);
        }

        /// <summary>Check both scripted waves and patrols, including enemies drawn from articulated strips.</summary>
        [Test]
        public void EveryCampaignEnemyHasStageArt()
        {
            foreach (var stage in Campaign())
            {
                var data = stage.Load();
                var art = stage.scenery;
                string id = stage.stageId;
                var patrols = (data.patrols ?? System.Array.Empty<GardenPatrol>()).SelectMany(p => p.Members());
                var roster = data.waves.Concat(patrols).Where(w => !w.boss && !w.midBoss)
                    .Select(w => w.enemy).Distinct();
                var metadata = art.enemyRows ?? System.Array.Empty<StageArt.EnemyPoseRow>();
                var animated = metadata.Select(row => row.enemy).ToList();
                if (id == "chrome-canyon")
                    animated.AddRange(new[] { GardenPatrol.Enemy, "ScrapClaw", "JackBoot", "BassCab",
                        "BoilerTrain", "RailBattery", "ArcCoil", "SpikePress" });

                int shots = animated.Count;
                if (id == "midnight-garden")
                    animated.AddRange(new[] { "VelvetSnaptrap", "EchoBud", "ThornCrown" });
                // The Snaptrap has separate resting and striking cycles.
                int rows = animated.Count + (id == "midnight-garden" ? 1 : 0);
                Assert.That(art.enemyPoses.height * 12, Is.EqualTo(art.enemyPoses.width * rows), id);
                Assert.That(metadata.All(row => row.period > 0), Is.True, id);
                if (id == "sun-factory") Assert.That(art.solarLight, Is.Not.Null, id);
                else Assert.That(art.prismShots.width, Is.EqualTo(art.prismShots.height * shots), id);

                if (id == "midnight-garden")
                {
                    Assert.That(art.gardenParts.width, Is.EqualTo(10 * art.gardenParts.height), id);
                    animated.AddRange(new[] { "RibbonWorm", "FlarePod" });
                }
                if (id == "chrome-canyon")
                {
                    Assert.That(art.canyonParts.width, Is.EqualTo(10 * art.canyonParts.height), id);
                    Assert.That(art.generators.width, Is.EqualTo(5 * art.generators.height), id);
                    animated.AddRange(new[] { "ChainWorm", "ForgePod", "Generator" });
                }
                if (id == "sky-ocean")
                {
                    Assert.That(art.generators.width, Is.EqualTo(8 * art.generators.height), id);
                    animated.AddRange(new[] { "VoltUrchin", "JetSquid" });
                }
                Assert.That(animated, Is.EquivalentTo(roster), id);
                Assert.That(art.bossParts.width, Is.EqualTo(5 * art.bossParts.height), id);
                Assert.That(art.bossFaces, Is.Not.Null, id);
            }
        }

        /// <summary>Keep the thirty flight cycles and signature projectiles in step with the actual chart.</summary>
        [Test]
        public void PrismRosterHasPlayablePosesAndWeapons()
        {
            var stage = Stage("InsideThePrism");
            var data = stage.Load();
            var art = stage.scenery;
            var actors = data.waves.Concat(data.patrols.SelectMany(p => p.Members()))
                .Where(w => !w.midBoss && !w.boss).ToArray();
            Assert.That(art.enemyRows.Length, Is.EqualTo(30));
            Assert.That(data.enemyRadii.Keys, Is.EquivalentTo(actors.Select(w => w.enemy).Distinct()));
            foreach (var row in art.enemyRows)
            {
                var actor = actors.First(w => w.enemy == row.enemy && w.attack != "echo" && w.attack != "pinwheel");
                actor.tick = 0;
                actor.islandId = null;
                actor.firstVolley = 12;
                actor.startX = 800;
                actor.risePixels = 0;
                var run = new GardenEncounter(new GardenStageData { campaignSlot = 10, waves = new[] { actor } });
                var pilot = new StationaryPilot();
                for (int i = 0; i < 16; i++) run.Step(pilot);
                Assert.That(run.Shots.Any(s => s.Emitter == row.enemy), Is.True, row.enemy);
                Assert.That(run.Shots.Select(s => s.SeedRadius).Distinct().Count(), Is.EqualTo(1), row.enemy);
            }
        }

        /// <summary>Checks each route's climbs, dives, scenery and featured enemy against its actual first volley.</summary>
        [TestCase("ChromeCanyon", SeedPattern.Comet, 2)]
        [TestCase("SkyOcean", SeedPattern.Wave, 2)]
        [TestCase("ElectricCity", SeedPattern.Ricochet, 2)]
        [TestCase("InsideThePrism", SeedPattern.Pinwheel, 6)]
        public void FeaturedVolleyFollowsVerticalEntry(string directory, SeedPattern pattern, int count)
        {
            var stage = Stage(directory);
            var art = stage.scenery;
            Assert.That(art.soloist && art.disc && art.ribbons, Is.True);
            var data = stage.Load();
            var route = art.cameraPath.waypoints;
            var slopes = route.Skip(1).Zip(route, (next, previous) => next.position.y - previous.position.y);
            if (directory == "ChromeCanyon")
            {
                Assert.That(art.enemyPoses && art.canyonParts && art.discoRig && art.dropShaft && art.generators, Is.True);
                Assert.That(data.waves.Count(w => !string.IsNullOrEmpty(w.islandId)), Is.GreaterThanOrEqualTo(10));
                Assert.That(data.waves.Single(w => w.enemy == "ChainWorm").health, Is.GreaterThanOrEqualTo(100));
                Assert.That(data.patrols.Select(p => p.enemy), Does.Contain("ScrapClaw").And.Contain("JackBoot"));
            }
            else
            {
                Assert.That(slopes.Max(), Is.GreaterThan(4));
                Assert.That(slopes.Min(), Is.LessThan(-4));
                Assert.That(route.Skip(1).Zip(route, (next, previous) => next.position.x < previous.position.x).Any(back => back), Is.True);
            }
            Assert.That(route.Last().tick, Is.EqualTo(data.waves.Single(w => w.boss).tick));
            Assert.That(data.patrols.Any(p => p.risePixels > 0) && data.patrols.Any(p => p.risePixels < 0), Is.True);

            var solo = data.waves.First(w => w.soloist);
            solo.tick = 0;
            var run = new GardenEncounter(new GardenStageData { seed = data.seed, waves = new[] { solo } });
            var pilot = new LanePilot(false);
            run.Step(pilot);
            Assert.That(run.Flowers.Single().Position.Y, Is.Not.InRange(0f, 720f));
            while (run.Tick < solo.firstVolley) run.Step(pilot);
            Assert.That(run.Flowers.Single().Position.Y, Is.InRange(0f, 720f));
            var volley = run.Shots.Where(s => s.Kind == ShotKind.Seed).ToArray();
            Assert.That(volley.Length, Is.EqualTo(count));
            Assert.That(volley.All(s => s.Pattern == pattern), Is.True);
            var velocities = volley.Select(s => s.Velocity).ToArray();
            while (run.Tick < solo.firstVolley + 100) run.Step(pilot);
            Assert.That(volley.Select(s => s.Velocity), Is.Not.EqualTo(velocities));
        }

        /// <summary>Moves a waypoint through Unity serialization and checks that the path sampler observes the edit.</summary>
        [Test]
        public void CameraWaypointIsEditableWithoutRebuildingTheTimeline()
        {
            var route = Object.Instantiate(Stage("ChromeCanyon").scenery.cameraPath);
            var inspector = UnityEditor.Editor.CreateEditor(route);
            try
            {
                Assert.That(inspector.GetType().Name, Is.EqualTo("StageCameraPathEditor"));
                using var editor = new SerializedObject(route);
                var point = editor.FindProperty("waypoints").GetArrayElementAtIndex(3);
                var position = point.FindPropertyRelative("position");
                var changed = position.vector2Value + Vector2.down;
                int tick = point.FindPropertyRelative("tick").intValue;
                position.vector2Value = changed;
                editor.ApplyModifiedProperties();
                Assert.That(route.Sample(tick), Is.EqualTo(changed));
            }
            finally
            {
                Object.DestroyImmediate(inspector);
                Object.DestroyImmediate(route);
            }
        }

        /// <summary>Verifies the authored kits and actual enemy volleys on each Practice difficulty.</summary>
        [TestCase(PracticeDifficulty.Easy, 100)]
        [TestCase(PracticeDifficulty.Normal, 80)]
        [TestCase(PracticeDifficulty.Hard, 64)]
        public void PracticeChangesVolleyTimingAndKeepsStageKit(PracticeDifficulty difficulty, int firstVolley)
        {
            var garden = Stage("MidnightGarden").PracticeEntry;
            Assert.That((garden.Hearts, garden.Power, garden.Charges), Is.EqualTo((3, 1, 0)));
            var canyon = Stage("ChromeCanyon").PracticeEntry;
            var wave = new Wave { id = "flower", firstVolley = 80, repeat = 80, lifetime = 500 };
            var data = new GardenStageData { waves = new[] { wave } };
            var run = new GardenEncounter(data, canyon, difficulty);
            Assert.That((run.Score, run.Hearts, run.Power, run.ChargeKind, run.Charges, run.Kittens),
                Is.EqualTo((0, 3, 2, (PrismKind?)PrismKind.Groundwave, 1, 0)));
            var volleys = new List<int>();
            var input = new LanePilot(false);
            while (run.Tick < firstVolley * 2)
            {
                run.Step(input);
                if (run.Events.Any(evt => evt.Cue == Cue.Volley)) volleys.Add(run.Tick);
            }
            Assert.That(volleys, Is.EqualTo(new[] { firstVolley, firstVolley * 2 }));
        }

        /// <summary>Clears the authored Canyon with the Practice kit and the controller route used in the desktop test.</summary>
        [Test]
        public void NormalPracticeCanyonClearsFromPreset()
        {
            var stage = Stage("ChromeCanyon");
            var run = new GardenEncounter(stage.Load(), stage.PracticeEntry);
            var input = Pilot().Open(stage.stageId);
            while (!run.Cleared && run.Hearts > 0 && run.Tick < 17000) run.Step(input);
            Assert.That(run.Cleared, Is.True, $"Stopped at tick {run.Tick} with {run.Hearts} hearts.");
        }

        /// <summary>Verify each isolated arena preserves the finale's ID and health without approach pickups or terrain.</summary>
        [Test]
        public void BossRushOpensEveryArena()
        {
            foreach (var stage in Campaign())
            {
                var arena = stage.BossArena();
                var authored = stage.Load().waves.Single(w => w.boss);
                Assert.That(arena.waves.Single().tick, Is.Zero);
                Assert.That(arena.waves[0].health, Is.EqualTo(authored.health));
                Assert.That(arena.waves[0].id, Is.EqualTo(authored.id));
                Assert.That(arena.cameraPath?.PositionAt(60), Is.EqualTo(stage.Load().cameraPath?.PositionAt(authored.tick)));
                var run = new GardenEncounter(arena);
                run.Step(new StationaryPilot());
                Assert.That(run.Flowers.Single().Boss, Is.True);
                Assert.That(run.Events.Count(e => e.Cue == Cue.BossEnter), Is.EqualTo(1));
                Assert.That(run.Records, Is.Empty);
                Assert.That(run.Islands, Is.Empty);
            }
        }

        /// <summary>Check each album's opening route and the first boss warning and attack on every setting.</summary>
        [Test]
        public void CampaignDifficultyChangesEveryBoss()
        {
            foreach (var stage in Campaign())
            {
                int previous = -1;
                foreach (PracticeDifficulty level in System.Enum.GetValues(typeof(PracticeDifficulty)))
                {
                    foreach (Heroine artist in System.Enum.GetValues(typeof(Heroine)))
                    {
                        var route = new GardenEncounter(stage.Load(), StageEntry.Fresh(level), level, artist);
                        var pilot = Pilot().Open(stage.stageId);
                        while (route.Tick < 1200 && route.Hearts > 0) route.Step(pilot);
                        Assert.That(route.Hearts, Is.Positive, $"{stage.title} {artist} {level}");
                    }
                    var run = new GardenEncounter(stage.BossArena(), StageEntry.Fresh(level), level);
                    var idle = new StationaryPilot();
                    int warning = -1;
                    while (run.Tick < 400 && !run.Events.Any(e => e.Cue == Cue.Volley))
                    {
                        run.Step(idle);
                        if (run.Events.Any(e => e.Cue == Cue.Warning)) warning = run.Tick;
                    }
                    Assert.That(run.Tick - warning, Is.EqualTo(3), stage.title);
                    Assert.That(run.Flowers.Single(f => f.Boss).WarningTicks, Is.EqualTo(level == PracticeDifficulty.Easy ? 42 :
                        level == PracticeDifficulty.Normal ? 30 : 24), stage.title);
                    Assert.That(run.Shots.Count, Is.GreaterThan(previous), $"{stage.title} {level}");
                    previous = run.Shots.Count;
                }
            }
        }

        /// <summary>Each transformed boss advertises the bank it uses and reverses it on release.</summary>
        [Test]
        public void TransformedBossesAlternateBanks()
        {
            foreach (var stage in Campaign())
                AssertAlternatingBanks(stage.BossArena(), stage.title);
        }

        /// <summary>Checks the phase-two gaps, rail warnings and currents on their authored mid-bosses.</summary>
        [TestCase("MidnightGarden", "solar-fan")]
        [TestCase("ChromeCanyon", "rail-salvo")]
        [TestCase("SkyOcean", "tide-wall")]
        public void TransformedMidBossesAlternateBanks(string directory, string attack)
        {
            var arena = Stage(directory).BossArena(true);
            Assert.That(arena.waves.Single().attack, Is.EqualTo(attack));
            AssertAlternatingBanks(arena, directory);
        }

        /// <summary>Forces phase two and checks the advertised bank before and after two releases.</summary>
        private static void AssertAlternatingBanks(GardenStageData arena, string stage)
        {
            var wave = arena.waves.Single();
            var run = new GardenEncounter(arena);
            var idle = new StationaryPilot();
            run.Step(idle);
            var boss = (Flower)run.Flowers.Single();
            boss.Health = boss.MaxHealth / 2;
            if (wave.attack == "solar-fan") Assert.That(boss.SolarGap, Is.EqualTo(246));
            foreach (int bank in new[] { -1, 1 })
            {
                Assert.That(boss.Bank, Is.EqualTo(bank), stage);
                // Reel Monster holds a ready volley until its flicker ends.
                for (int step = run.Tick; step < 500 && (boss.TicksUntilVolley > 1 || boss.SolidIn > 1); step++)
                    run.Step(idle);
                Assert.That(boss.TicksUntilVolley, Is.EqualTo(1), stage);
                if (wave.attack == "rail-salvo") Assert.That(boss.RailLaneY, Is.Not.Null);
                var previous = run.Shots.ToArray();
                run.Step(idle);
                Assert.That(boss.Bank, Is.EqualTo(-bank), stage);
                var volley = run.Shots.Except(previous).ToArray();
                Assert.That(volley, Is.Not.Empty, stage);
                if (wave.attack == "solar-fan")
                {
                    if (bank < 0) Assert.That(volley.All(s => System.Math.Abs(s.Position.Y - 246) > 153), Is.True);
                    else Assert.That(volley.Any(s => s.Velocity.Y != 0), Is.True);
                }
                else if (wave.attack == "rail-salvo")
                    Assert.That(volley.Average(s => s.Position.Y) - boss.Position.Y, Is.EqualTo(bank * 23).Within(.01f));
                else if (wave.attack == "tide-wall")
                    Assert.That(volley.Where(s => s.Pattern == SeedPattern.Straight).Select(s => s.Velocity.Y).Distinct(),
                        Is.EqualTo(new float[] { bank * 7 }));
                else AssertFinaleVolley(boss, run.Torso, volley, bank);
            }
            if (wave.attack == "solar-fan") Assert.That(boss.SolarGap, Is.EqualTo(474));
        }

        /// <summary>Check signature releases or the alternating direct shot in the standard fan.</summary>
        private static void AssertFinaleVolley(Flower boss, Point target, IShotView[] volley, int bank)
        {
            SeedPattern? pattern = boss.Enemy switch
            {
                "ReelMonster" => bank < 0 ? SeedPattern.FilmFrame : SeedPattern.Fang,
                "SaturnAscendant" => bank < 0 ? SeedPattern.Moon : SeedPattern.Stardust,
                "LadySol" => bank < 0 ? SeedPattern.Wave : SeedPattern.Kiss,
                "PrismPyramid" => bank < 0 ? SeedPattern.Comet : SeedPattern.BankBall,
                _ => null
            };
            if (pattern.HasValue)
            {
                Assert.That(volley.Select(s => s.Pattern), Does.Contain(pattern.Value), boss.Enemy);
                return;
            }
            var aim = Point.Normalize(target - boss.Position);
            int aimed = volley.Count(s => s.Pattern == SeedPattern.Straight &&
                Point.Dot(aim, Point.Normalize(s.Velocity)) > .9999f);
            Assert.That(aimed, Is.EqualTo(bank < 0 ? 1 : 0), boss.Enemy);
        }

        /// <summary>Bound each replay and report deaths separately from stalls. After a loss use the next Practice kit.</summary>
        [TestCase(PracticeDifficulty.Easy)]
        [TestCase(PracticeDifficulty.Normal)]
        [TestCase(PracticeDifficulty.Hard)]
        public void CampaignReplayFinishesOrLosesOnEveryRecord(PracticeDifficulty difficulty)
        {
            var stages = Campaign();
            var pilot = Pilot();
            foreach (Heroine heroine in System.Enum.GetValues(typeof(Heroine)))
            {
                StageEntry? next = StageEntry.Fresh(difficulty);
                foreach (var stage in stages)
                {
                    var data = stage.Load();
                    var entry = next ?? stage.PracticeEntry;
                    var run = new GardenEncounter(data, entry, difficulty, heroine);
                    var controls = pilot.Open(stage.stageId);
                    Assert.That(controls, Is.Not.Null, stage.stageId);
                    int mid = 0, boss = 0;
                    while (run.Tick < 20000 && !run.Cleared && run.Hearts > 0)
                    {
                        run.Step(controls);
                        foreach (var evt in run.Events)
                        {
                            if (evt.Cue == Cue.MidBossEnter) mid++;
                            if (evt.Cue == Cue.BossEnter) boss++;
                        }
                    }
                    var result = run.Result;
                    TestContext.WriteLine($"Route {difficulty} {heroine} {stage.stageId} {data.seed} {next.HasValue} " +
                        $"{run.Cleared} {run.Tick} {result.Level.HitsTaken} {result.ScoreEarned} {mid} {boss}");
                    Assert.That(run.Cleared || run.Hearts == 0, Is.True, $"{stage.stageId} stalled for {heroine}");
                    Assert.That(result.Exit.Heroine, Is.EqualTo(heroine));
                    Assert.That(result.Exit.Difficulty, Is.EqualTo(difficulty));
                    Assert.That(result.Exit.Score, Is.EqualTo(entry.Score + result.ScoreEarned));
                    if (run.Cleared) Assert.That((mid, boss), Is.EqualTo((1, 1)), stage.stageId);
                    next = run.Cleared ? result.Exit : null;
                }
            }
        }

        /// <summary>Checks all boss kills, per-level stats, and carryover at the actual campaign boundary.</summary>
        [Test]
        public void CampaignBossesClearWithCarryover()
        {
            var entry = StageEntry.Starter;
            var pilot = Pilot();
            var stages = Campaign();
            Assert.That(stages.Select(stage => stage.stageId), Is.EqualTo(new[] { "midnight-garden", "chrome-canyon", "balloon-race", "sky-ocean", "electric-city", "pinball-paradise", "haunted-drive-in", "saturn-disco", "sun-factory", "inside-the-prism" }));
            double previousShooterRate = 0;
            foreach (var stage in stages)
            {
                var data = stage.Load();
                var boss = data.waves.Single(wave => wave.boss);
                var run = new GardenEncounter(data, entry);
                var controls = pilot.Open(stage.stageId);
                Assert.That(controls, Is.Not.Null);
                Assert.That(run.Score, Is.EqualTo(entry.Score));
                Assert.That(run.Hearts, Is.EqualTo(entry.Hearts));
                Assert.That(run.Result.ScoreEarned, Is.Zero);
                var radii = new Dictionary<string, int>();
                int emptyTicks = 0, longestGap = 0, visibleTicks = 0;
                int kills = 0, sections = 0, hits = 0, bossKills = 0, phases = 0, fired = 0, bombed = 0;
                while (run.Tick < 20000 && !run.Cleared && run.Hearts > 0)
                {
                    float previousScroll = run.GroundScroll;
                    run.Step(controls);
                    CheckFlightSpeed(run, previousScroll, stage.title);
                    foreach (var shot in run.Shots)
                    {
                        if (shot.Kind != ShotKind.Seed || shot.BossShot || shot.Emitter == null) continue;
                        if (radii.TryGetValue(shot.Emitter, out int radius) && radius != shot.SeedRadius)
                            Assert.Fail($"{shot.Emitter} changed projectile radius in {stage.title}");
                        radii[shot.Emitter] = shot.SeedRadius;
                    }
                    if (run.Tick <= boss.tick)
                    {
                        bool visible = run.Flowers.Any(f => f.Position.X >= 0 && f.Position.X <= 1280);
                        if (visible) visibleTicks++;
                        emptyTicks = visible ? 0 : emptyTicks + 1;
                        longestGap = System.Math.Max(longestGap, emptyTicks);
                    }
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
                        if (evt.Cue == Cue.Fire) fired++;
                        if (evt.Cue == Cue.Bomb) bombed++;
                    }
                }
                Assert.That(radii.Values.Distinct().Count(), Is.GreaterThanOrEqualTo(3), stage.title);
                var stats = run.Result;
                var arrivals = data.waves.Concat(data.patrols.SelectMany(patrol => patrol.Members()))
                    .Where(wave => wave.tick < boss.tick).ToArray();
                // Garden's contact-only formations add targets without increasing the rate of incoming volleys.
                double shooterRate = arrivals.Count(wave => wave.Fires) * 60.0 * GardenTuning.Hz / boss.tick;
                TestContext.WriteLine($"{stage.title}: {arrivals.Length} enemies before the boss, {shooterRate:F1} shooters/min, " +
                    $"{100f * visibleTicks / boss.tick:F0}% occupied, longest empty stretch {longestGap / 60f:F1}s.");
                Assert.That(run.Cleared, Is.True, $"{stage.title}, tick {run.Tick}, hearts {run.Hearts}");
                Assert.That(shooterRate, Is.GreaterThan(previousShooterRate), stage.title);
                Assert.That(visibleTicks, Is.GreaterThanOrEqualTo(boss.tick * .7), stage.title);
                Assert.That(longestGap, Is.LessThanOrEqualTo(6 * GardenTuning.Hz), stage.title);
                previousShooterRate = shooterRate;
                Assert.That(bossKills, Is.EqualTo(1));
                Assert.That(phases, Is.EqualTo(2));
                Assert.That(sections, Is.EqualTo(data.sections.Length));
                Assert.That(stats.Level.EnemiesDefeated, Is.EqualTo(kills));
                Assert.That(stats.Level.HitsTaken, Is.EqualTo(hits));
                Assert.That(stats.ScoreEarned, Is.EqualTo(run.Score - entry.Score));
                Assert.That(stats.ScoreEarned, Is.Positive);
                Assert.That(stats.Level.Ticks, Is.EqualTo(run.Tick));
                var accuracy = stats.Level.Accuracy.Value;
                Assert.That(accuracy.IsValid(), Is.True);
                Assert.That((accuracy.fireFired, accuracy.bombsFired), Is.EqualTo(((long)fired, (long)bombed)));
                var retry = new GardenEncounter(data, entry);
                Assert.That(retry.Result.Level.Accuracy, Is.EqualTo(default(WeaponAccuracy)));
                Assert.That((retry.Score, retry.Hearts, retry.Result.Level.EnemiesDefeated, retry.Tick),
                    Is.EqualTo((entry.Score, entry.Hearts, 0L, 0)));
                var prior = entry.History.Value;
                var weapons = prior.Accuracy.Value;
                var expected = new FlightStats(prior.Ticks + stats.Level.Ticks,
                    prior.EnemiesDefeated + kills, prior.HitsTaken + hits, prior.Rescues + stats.Level.Rescues,
                    new WeaponAccuracy
                    {
                        fireFired = weapons.fireFired + fired, fireHits = weapons.fireHits + accuracy.fireHits,
                        bombsFired = weapons.bombsFired + bombed, bombHits = weapons.bombHits + accuracy.bombHits
                    }, prior.Grazes + stats.Level.Grazes, prior.RecordsCollected + stats.Level.RecordsCollected);
                Assert.That(stats.Exit.History.Value, Is.EqualTo(expected));
                Assert.That(retry.Result.Exit.History, Is.EqualTo(entry.History));
                Assert.That(StageEntry.TryRestore(stats.Exit.Checkpoint("next"), out entry), Is.True);
                Assert.That(entry.History.Value, Is.EqualTo(expected));
            }
        }

        /// <summary>Checks that earned equipment and allies survive a stage change and its subsequent retry.</summary>
        [Test]
        public void StageEntryPreservesEquipmentAndAllies()
        {
            var kit = new EquippedPilot();
            var entry = new StageEntry(kit, new FlightStats());
            var data = Stage("ChromeCanyon").Load();
            for (int attempt = 0; attempt < 2; attempt++)
            {
                var run = new GardenEncounter(data, entry);
                Assert.That((run.Power, run.ChargeKind, run.Charges, run.Kittens),
                    Is.EqualTo((kit.Power, kit.ChargeKind, kit.Charges, kit.Kittens)));
                Assert.That((run.Score, run.Hearts), Is.EqualTo((kit.Score, kit.Hearts)));
                run.Step(new Route(t => new FlightCommand(Point.Zero, release: true)));
                Assert.That(run.Charges, Is.EqualTo(kit.Charges - 1));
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
            var run = FlyStarterRoute(stage, data, bomb: true);
            Assert.That(run.Cleared, Is.True, $"Stopped at tick {run.Tick} with {run.Hearts} hearts and {run.BossHealth} boss health.");
            Assert.That((run.Power, run.Charges, run.Kittens), Is.EqualTo((1, 0, 0)));
        }

        /// <summary>Checks that the moving cutter holds the original aim through a hit, a graze and a clean dodge.</summary>
        [TestCase(0, 1, 0)]
        [TestCase(4, 0, 500)]
        [TestCase(10, 0, 0)]
        public void ChromeCutterHoldsItsMarkedPoint(int dodgeTicks, int expectedHits, int points)
        {
            var cutter = Stage("ChromeCanyon").Load().waves.First(w => w.attack == "chrome-cutter");
            cutter.tick = 0;
            var run = new GardenEncounter(new GardenStageData { waves = new[] { cutter } });
            var idle = new StationaryPilot();
            var climb = new WallPilot(-1);
            var target = run.Torso;
            int warning = 0, live = 0;
            while (run.Tick < cutter.firstVolley + GardenTuning.RailLiveTicks + 2)
            {
                run.Step(warning >= 10 && warning < 10 + dodgeTicks ? climb : idle);
                var emitter = run.Flowers.Single();
                if (emitter.RailLaneY.HasValue)
                {
                    var expected = System.Numerics.Vector2.Normalize(target - emitter.RailMuzzle);
                    Assert.That(emitter.RailDirection, Is.EqualTo(expected));
                    Assert.That(emitter.RailDirection.Y, Is.Negative);
                    if (emitter.RailLive) live++;
                    else warning++;
                }
                if (!emitter.RailLive) Assert.That(run.Events.Any(e => e.Cue == Cue.Hurt), Is.False);
                Assert.That(run.Shots, Is.Empty);
            }
            Assert.That((warning, live, 3 - run.Hearts), Is.EqualTo((48, 12, expectedHits)));
            Assert.That(run.Score, Is.EqualTo(points));
            Assert.That(run.Result.Level.Grazes, Is.EqualTo(points == 0 ? 0 : 1));
        }

        /// <summary>The fast center shot threatens a parked pilot but cannot steer after a dodge.</summary>
        [TestCase(0, 1)]
        [TestCase(10, 0)]
        public void BatteryFanCoversThePilotBetweenSlowerFlanks(int dodgeTicks, int expectedHits)
        {
            var tank = Stage("ChromeCanyon").Load().waves.Single(w => w.id == "brass-elevator-solo-6");
            tank.tick = 0;
            var run = new GardenEncounter(new GardenStageData { waves = new[] { tank } });
            var idle = new StationaryPilot();
            var climb = new WallPilot(-1);
            while (run.Tick < tank.firstVolley) run.Step(idle);
            Assert.That(run.Shots.Count, Is.EqualTo(3));
            Assert.That(run.Shots.All(s => s.GroundSource == tank.enemy && s.Velocity.Y < 0), Is.True);
            var center = run.Shots[1].Velocity;
            Assert.That(run.Shots[0].Velocity.Length(), Is.LessThan(center.Length()));
            Assert.That(run.Shots[2].Velocity.Length(), Is.LessThan(center.Length()));
            while (run.Tick < tank.firstVolley + tank.repeat - 1)
                run.Step(run.Tick < tank.firstVolley + dodgeTicks ? climb : idle);
            Assert.That(3 - run.Hearts, Is.EqualTo(expectedHits));
        }

        /// <summary>Checks the two ends, clear lane and quarter turn against the same arm used to draw the rotor.</summary>
        [TestCase(140), TestCase(-140)]
        public void RotorSweepsBothSidesAndLeavesAGap(int span)
        {
            var rotor = new CanyonMachine(new Wave { attack = "rotor", span = span });
            var side = new System.Numerics.Vector2(120, 0);
            var above = new System.Numerics.Vector2(0, -120);
            rotor.Advance(0, 0);
            Assert.That(rotor.Touches(side, GardenEncounter.TorsoRadius), Is.True);
            Assert.That(rotor.Touches(-side, GardenEncounter.TorsoRadius), Is.True);
            Assert.That(rotor.Touches(above, GardenEncounter.TorsoRadius), Is.False);
            rotor.Advance(30, 30);
            Assert.That(rotor.Touches(new Point(85, 85), GardenEncounter.TorsoRadius), Is.EqualTo(span > 0));
            rotor.Advance(60, 60);
            Assert.That(rotor.Touches(side, GardenEncounter.TorsoRadius), Is.False);
            Assert.That(rotor.Touches(above, GardenEncounter.TorsoRadius), Is.True);
            Assert.That(rotor.Touches(above * 1.5f, GardenEncounter.TorsoRadius), Is.False);
        }

        /// <summary>Checks both gate directions, the one-second warning and the safe route past the tip.</summary>
        [TestCase(90, 360, 1), TestCase(630, -360, 1), TestCase(90, 240, 0)]
        public void GateHurtsOnlyInsideItsLiveColumn(int y, int span, int hits)
        {
            var wave = new Wave { id = "gate", attack = "gate", enemy = "Generator", startX = 220,
                y = y, span = span, lifetime = 300 };
            var run = new GardenEncounter(new GardenStageData { waves = new[] { wave } });
            var idle = new StationaryPilot();
            while (run.Tick < 250)
            {
                run.Step(idle);
                var machine = run.Flowers.Single().Machine;
                Assert.That(machine.Charge > 0, Is.EqualTo(run.Tick >= 120 && run.Tick < 180));
                Assert.That(machine.Live, Is.EqualTo(run.Tick >= 180 && run.Tick < 240));
                if (run.Tick < 180) Assert.That(run.Hearts, Is.EqualTo(3));
            }
            Assert.That(3 - run.Hearts, Is.EqualTo(hits));
        }

        /// <summary>Holds position through the entire pass, including the warning and the live window.</summary>
        [TestCase("lane-shot", 440, 380, 0, 50, 3)]
        [TestCase("lane-shot", 440, 360, 0, 0, 2)]
        [TestCase("lane-shot", 440, 390, 0, 0, 3)]
        [TestCase("rotor", 385, 360, 140, 250, 3)]
        [TestCase("gate", 245, 90, 360, 500, 3)]
        [TestCase("gate", 220, 90, 360, 0, 2)]
        public void OnlyCleanPassesEarnOneGraze(string attack, int x, int y, int span, int points, int hearts)
        {
            var wave = new Wave { id = "test", attack = attack, enemy = "Generator", startX = x,
                y = y, span = span, firstVolley = 60, lifetime = 350 };
            var run = new GardenEncounter(new GardenStageData { waves = new[] { wave } });
            var idle = new StationaryPilot();
            int cues = 0;
            while (run.Tick < 300)
            {
                run.Step(idle);
                foreach (var pass in run.Events)
                {
                    if (pass.Cue != Cue.Graze) continue;
                    cues++;
                    if (attack != "lane-shot") continue;
                    Assert.That(pass.Position.Y, Is.EqualTo(y));
                    Assert.That(pass.Impulse.X, Is.Negative);
                }
                if (attack == "gate" && run.Tick < 240) Assert.That(run.Score, Is.Zero);
            }
            Assert.That(cues, Is.EqualTo(points == 0 ? 0 : 1));
            Assert.That(run.Hearts, Is.EqualTo(hearts));
            Assert.That(run.Score, Is.EqualTo(points));
            Assert.That(run.Result.Level.Grazes, Is.EqualTo(points == 0 ? 0 : 1));
        }

        /// <summary>Every shipped stage offers exactly one complete set, including records carried by machinery.</summary>
        [Test]
        public void CampaignOffersFiveRecordsPerLevel()
        {
            foreach (var stage in Campaign())
            {
                var data = stage.Load();
                int count = data.islands.Count(island => island.vinyl) + data.waves.Count(wave => wave.vinylX != 0);
                Assert.That(count, Is.EqualTo(5), stage.title);
            }
        }

        /// <summary>Cross a score milestone with a vinyl, restore the exit and absorb a direct hit.</summary>
        [TestCase(PracticeDifficulty.Easy, 2, 3, 3)]
        [TestCase(PracticeDifficulty.Normal, 0, 1, 3)]
        [TestCase(PracticeDifficulty.Normal, 1, 1, 3)]
        [TestCase(PracticeDifficulty.Hard, 0, 0, 2)]
        public void ReservesAndGrooveSurviveStageBoundary(PracticeDifficulty difficulty, int initial, int banked, int hearts)
        {
            var save = StageEntry.Starter.Checkpoint("midnight-garden");
            save.difficulty = difficulty.ToString();
            save.score = 99500;
            save.reserve = initial;
            save.groove = 11;
            Assert.That(StageEntry.TryRestore(save, out var entry), Is.True);
            var stage = new GardenStageData { islands = new[] { new GardenIslandData { id = "lp", startX = 200,
                y = 297, width = 80, height = 60, vinyl = true, vinylBelow = true } } };
            var run = new GardenEncounter(stage, entry, difficulty);
            var idle = new StationaryPilot();
            run.Step(idle);
            Assert.That((run.Score, run.Reserve, run.Multiplier), Is.EqualTo((100000, banked, 2)));
            Assert.That(run.Events.Any(e => e.Cue == Cue.Double), Is.True);
            Assert.That(StageEntry.TryRestore(run.Result.Exit.Checkpoint("chrome-canyon"), out var next), Is.True);
            Assert.That(next.Difficulty, Is.EqualTo(difficulty));
            var hit = new GardenStageData { waves = new[] { new Wave { id = "hit", startX = 220, y = 360,
                enemy = "Patrol", attack = "contact", lifetime = 60 } } };
            var resumed = new GardenEncounter(hit, next, next.Difficulty);
            resumed.Step(idle);
            Assert.That((resumed.Hearts, resumed.Reserve, resumed.Groove), Is.EqualTo((hearts, System.Math.Max(0, banked - 1), 0)));
            Assert.That(resumed.Events.Any(e => e.Cue == Cue.GrooveBreak), Is.True);
        }

        /// <summary>Checks the rates paid on both sides of each multiplier boundary and prevents repeated extends.</summary>
        [TestCase(11, 1, 2)]
        [TestCase(31, 2, 3)]
        [TestCase(63, 3, 5)]
        public void VinylPaysCurrentGrooveBeforeRaisingIt(int groove, int rate, int next)
        {
            var save = StageEntry.Starter.Checkpoint("midnight-garden");
            save.score = 100000;
            save.groove = groove;
            save.hearts = 2;
            Assert.That(StageEntry.TryRestore(save, out var entry), Is.True);
            var stage = new GardenStageData { islands = new[] { new GardenIslandData { id = "lp", startX = 200,
                y = 297, width = 80, height = 60, vinyl = true, vinylBelow = true } } };
            var run = new GardenEncounter(stage, entry);
            run.Step(new StationaryPilot());
            Assert.That((run.Score, run.Hearts, run.Multiplier), Is.EqualTo((100000 + 500 * rate, 2, next)));
            Assert.That(run.Feats.maxGroove, Is.EqualTo(next == 5));
        }

        /// <summary>Runs the same five platforms twice to check single collection, the final bonus and clean retry.</summary>
        [Test]
        public void FifthRecordCompletesAlbumOncePerAttempt()
        {
            var stage = new GardenStageData { minimumTicks = 40, islands = Enumerable.Range(0, 5)
                .Select(i => new GardenIslandData { id = $"record-{i}", tick = i * 5, startX = 200, y = 297,
                    width = 80, height = 60, vinyl = true, vinylBelow = true }).ToArray() };
            var pilot = new StationaryPilot();
            for (int attempt = 0; attempt < 2; attempt++)
            {
                var run = new GardenEncounter(stage);
                var numbers = new List<int>();
                while (run.Tick < 40 && !run.Cleared)
                {
                    run.Step(pilot);
                    foreach (var evt in run.Events)
                    {
                        if (evt.Cue != Cue.Record) continue;
                        numbers.Add(evt.RecordNumber);
                        Assert.That(evt.RecordNumber, Is.EqualTo(run.RecordsCollected));
                    }
                    if (run.Tick == 20) Assert.That(run.Score, Is.EqualTo(2000));
                }
                Assert.That(numbers, Is.EqualTo(Enumerable.Range(1, 5)));
                Assert.That(run.Result.Level.RecordsCollected, Is.EqualTo(5));
                Assert.That(run.Score, Is.EqualTo(12500));
                Assert.That(run.Records, Is.Empty);
                Assert.That(run.Hearts, Is.EqualTo(3));
            }
        }

        /// <summary>Proves the normal starter shot can disable a machine and expose its reward.</summary>
        [TestCase("gate"), TestCase("rotor")]
        public void DestroyingCoreClearsHazardAndDropsPrism(string attack)
        {
            var wave = Stage("ChromeCanyon").Load().waves.First(w => w.attack == attack);
            wave.tick = 0;
            wave.startX = 780;
            wave.y = 350;
            var run = new GardenEncounter(new GardenStageData { waves = new[] { wave } });
            var pilot = new LanePilot(false);
            for (int step = 0; step < 175 && !run.Prism.HasValue; step++) run.Step(pilot);
            Assert.That(run.Flowers, Is.Empty);
            Assert.That(run.Prism.HasValue, Is.True);
            Assert.That(run.Score, Is.EqualTo(500));
            Assert.That(run.Hearts, Is.EqualTo(3));
        }

        /// <summary>Each new echo covers the resting lane but leaves time to step clear after both shots launch.</summary>
        [TestCase("MidnightGarden")]
        [TestCase("ChromeCanyon")]
        [TestCase("SkyOcean")]
        [TestCase("ElectricCity")]
        [TestCase("InsideThePrism")]
        public void BackbeatsRewardALateSidestep(string directory)
        {
            var echoes = Stage(directory).Load().waves.Where(w => w.id.StartsWith("backbeat-")).ToArray();
            Assert.That(echoes, Is.Not.Empty);
            var idle = new StationaryPilot();
            var dodge = new WallPilot(1);
            foreach (var wave in echoes)
            {
                wave.tick = 0;
                var data = new GardenStageData { waves = new[] { wave }, minimumTicks = 300 };
                foreach (Heroine heroine in System.Enum.GetValues(typeof(Heroine)))
                {
                    var parked = new GardenEncounter(data, StageEntry.Starter, heroine: heroine);
                    var moving = new GardenEncounter(data, StageEntry.Starter, heroine: heroine);
                    while (moving.Tick < 280)
                    {
                        parked.Step(idle);
                        moving.Step(moving.Tick is >= 120 and < 130 ? dodge : idle);
                    }
                    Assert.That(parked.Hearts, Is.EqualTo(2), wave.id);
                    Assert.That(moving.Hearts, Is.EqualTo(3), $"{wave.id} {heroine}");
                }
            }
        }

        /// <summary>A patrol must get around a solid obstacle without losing health or crossing its face.</summary>
        [TestCase("island")]
        [TestCase("turnstile")]
        [TestCase("bumper")]
        [TestCase("mill")]
        public void SolidObstaclesDeflectEnemiesWithoutDamage(string obstacle)
        {
            var wave = new Wave { id = "flyer", y = 360, startX = 1160, speed = 240,
                health = 31, attack = "contact", lifetime = 500 };
            var stage = new GardenStageData { waves = new[] { wave } };
            if (obstacle == "bumper")
                stage.table = new[] { new PinFixture { kind = "bumper", y = 360, speed = 420 } };
            else if (obstacle == "mill")
                stage.course = new[] { new RaceObstacle { kind = "mill", y = 360, speed = 420, span = 1 } };
            else
                stage.islands = new[] { new GardenIslandData { y = 360, startX = 840, width = 160,
                    height = 80, speed = 48, spin = obstacle == "turnstile" ? 180 : 0 } };
            var run = new GardenEncounter(stage);
            var pilot = new StationaryPilot();
            bool deviated = false;
            for (int frame = 0; frame < 190; frame++)
            {
                run.Step(pilot);
                var actor = (Flower)run.Flowers.Single();
                deviated |= actor.Detour != System.Numerics.Vector2.Zero;
                Assert.That(actor.Health, Is.EqualTo(31));
                foreach (GardenIsland island in run.Islands)
                    Assert.That(island.Touches(actor.Position, actor.Radius), Is.False);
                foreach (var pin in run.Fixtures)
                    Assert.That(pin.Touches(actor.Position, actor.Radius), Is.False);
                foreach (var fixture in run.Course)
                    if (fixture.Visible(frame, out var pivot))
                        Assert.That(fixture.Touches(actor.Position - pivot, frame, actor.Radius), Is.False);
            }
            Assert.That(deviated, Is.True);
            Assert.That(run.Result.Level.EnemiesDefeated, Is.Zero);
        }

        /// <summary>Leaves the laser emitter alive throughout the warning and active beam.</summary>
        private sealed class StationaryPilot : IFlightInput
        {
            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) => default;
        }

        /// <summary>A parked pilot sees a stable warning lane for 48 ticks and takes one hit as each rail fires.</summary>
        [Test]
        public void WardenPunishesStayingInTheMarkedLane()
        {
            var arena = Stage("ChromeCanyon").BossArena(true);
            // Keep the smaller Warden alive through three full rail cycles.
            arena.waves.Single().health = 1450;
            var run = new GardenEncounter(arena);
            var controls = new LanePilot(bomb: false);
            int warned = 0, hits = 0;
            while (run.Tick < 1000 && run.Hearts > 0)
            {
                run.Step(controls);
                var warden = run.Flowers.Single();
                if (warden.RailLaneY.HasValue && !warden.RailLive)
                {
                    Assert.That(warden.RailLaneY, Is.EqualTo(360f));
                    warned++;
                }
                if (run.Events.Any(evt => evt.Cue == Cue.Hurt))
                {
                    Assert.That(warden.RailLive, Is.True);
                    Assert.That(warned, Is.EqualTo(48));
                    warned = 0;
                    hits++;
                }
            }
            Assert.That(hits, Is.EqualTo(3));
        }

        /// <summary>Collects the cyan courier's drop and spends one charge to clear both batteries in the foundry.</summary>
        [Test]
        public void CanyonGroundwaveClearsBothLowBatteries()
        {
            var data = Stage("ChromeCanyon").Load();
            int formation = data.waves.Single(w => w.id == "low-battery-b").tick;
            int courier = data.waves.Single(w => w.id == "cyan-courier").tick;
            var run = new GardenEncounter(data);
            var controls = Pilot().Open("chrome-canyon");
            var defeated = new List<string>();
            bool collected = false, released = false;
            while (run.Hearts > 0 && run.Tick < formation + 220)
            {
                run.Step(controls);
                foreach (var evt in run.Events)
                {
                    if (evt.Cue == Cue.Power && evt.Source == "Groundwave" && run.Tick > courier) collected = true;
                    if (evt.Cue == Cue.PrismRelease && evt.Source == "Groundwave") released = true;
                    if (released && evt.Cue == Cue.Burst && evt.Source.StartsWith("low-battery-"))
                    {
                        Assert.That(evt.MatchedPrism, Is.EqualTo(PrismKind.Groundwave));
                        Assert.That(evt.ScoreAwarded, Is.GreaterThanOrEqualTo(500));
                        defeated.Add(evt.Source);
                    }
                }
            }
            Assert.That(collected && released, Is.True);
            Assert.That(defeated, Is.EquivalentTo(new[] { "low-battery-a", "low-battery-b" }));
        }

        /// <summary>Uses the recorded descent and ordinary bomb input to destroy both low batteries without a charge.</summary>
        [Test]
        public void CanyonStarterBombsClearBothLowBatteries()
        {
            var stage = Stage("ChromeCanyon");
            var data = stage.Load();
            RemovePickups(data);
            var run = new GardenEncounter(data);
            var controls = new FoundryBombPilot(Pilot().Open(stage.stageId));
            var defeated = new List<string>();
            while (run.Hearts > 0 && run.Tick < 4250)
            {
                run.Step(controls);
                foreach (var evt in run.Events)
                    if (evt.Cue == Cue.Burst && evt.Source.StartsWith("low-battery-")) defeated.Add(evt.Source);
            }
            Assert.That(defeated, Is.EquivalentTo(new[] { "low-battery-a", "low-battery-b" }),
                $"Stopped at tick {run.Tick} with {run.Hearts} hearts.");
            Assert.That((run.Power, run.Charges, run.Kittens), Is.EqualTo((1, 0, 0)));
        }

        /// <summary>Checks horizontal travel on either side of the straight descent and its playable coral gap.</summary>
        [Test]
        public void PearlDiveSlopesDownBetweenSolidReefs()
        {
            var stage = Stage("SkyOcean");
            var data = stage.Load();
            var route = data.cameraPath;
            int start = data.sections.Single(s => s.id == "pearl-dive").tick;
            int end = start + 10 * GardenTuning.Hz;
            var lip = route.PositionAt(start);
            var bottom = route.PositionAt(end);
            Assert.That(route.PositionAt(start - 180).Y, Is.EqualTo(lip.Y).Within(.001f));
            Assert.That(route.PositionAt(end + 180).Y, Is.EqualTo(bottom.Y).Within(.001f));
            Assert.That(stage.scenery.dropShaft, Is.Not.Null);
            Assert.That(stage.scenery.pressWall.width, Is.EqualTo(5 * 3 * CanyonPassage.Panel));
            for (int tick = start; tick <= end; tick++)
            {
                var delta = route.PositionAt(tick) - lip;
                float distance = (tick - start) / (float)GardenTuning.Hz;
                Assert.That(delta.X, Is.EqualTo(distance).Within(.001f));
                Assert.That(delta.Y, Is.EqualTo(-distance).Within(.001f));
                Assert.That(data.passage.Top(tick), Is.EqualTo(delta.Y * 100).Within(.001f));
                var gap = data.passage.Opening(340, tick);
                Assert.That((gap.Y - gap.X) / Mathf.Sqrt(2), Is.InRange(350f, 450f));
            }
            int middle = (start + end) / 2;
            var slope = data.passage.Opening(700, middle) - data.passage.Opening(250, middle);
            Assert.That(slope.X, Is.EqualTo(450).Within(.01f));
            Assert.That(slope.Y, Is.EqualTo(450).Within(.01f));
        }

        /// <summary>Sliding into the lower corner must leave a way out and keep forward shots level.</summary>
        [Test]
        public void PearlDiveKeepsPilotOnScreenAndFiringHorizontally()
        {
            var tunnel = Stage("SkyOcean").Load().passage;
            var run = new GardenEncounter(new GardenStageData { passage = tunnel, minimumTicks = 3300 });
            var input = new FlightReplay { stages = new[] { new FlightReplay.Track
            {
                stageId = "dive",
                commands = new[]
                {
                    new FlightReplay.Command { x = 1 },
                    new FlightReplay.Command { tick = 2500, x = -1 },
                    new FlightReplay.Command { tick = 2538, x = -1, y = -1 },
                    new FlightReplay.Command { tick = 2601, fire = true }
                }
            } } }.Open("dive");
            while (run.Tick < 2500 && run.Hearts > 0)
            {
                run.Step(input);
                Assert.That(run.Torso.Y, Is.InRange(33f, 686f));
            }
            Assert.That(run.Hearts, Is.EqualTo(2));
            Assert.That(run.Torso.X, Is.InRange(800f, 1000f));
            while (run.Tick < 2602 && run.Hearts > 0) run.Step(input);
            Assert.That(run.Torso.X, Is.LessThan(650));
            Assert.That(run.Torso.Y, Is.LessThan(400));
            var shot = run.Shots.Single(s => s.Kind == ShotKind.Bolt);
            Assert.That(shot.Velocity.X, Is.Positive);
            Assert.That(shot.Velocity.Y, Is.Zero);
        }

        /// <summary>Measure actual movement after turns, terrain avoidance and formation spacing on the campaign route.</summary>
        private static void CheckFlightSpeed(GardenEncounter run, float previousScroll, string stage)
        {
            float scroll = System.Math.Abs(run.GroundScroll - previousScroll) * GardenTuning.Hz;
            if (scroll > GardenTuning.ScenerySpeed + .1f)
                Assert.Fail($"{stage} scenery reached {scroll} px/s at tick {run.Tick}");
            foreach (Flower actor in run.Flowers)
            {
                if (!actor.Mobile || actor.WindingUp || actor.Age == 0) continue;
                float speed = (actor.Position - actor.PreviousPosition).Length() * GardenTuning.Hz;
                if (speed <= scroll || speed < GardenTuning.MinimumFlightSpeed - .1f)
                    Assert.Fail($"{stage} {actor.Wave.id} moved at {speed} px/s at tick {run.Tick}");
            }
        }

        /// <summary>Keep the opening school and cucumber bed moving visibly past the closest reef layer.</summary>
        [Test]
        public void OceanOpeningOutswimsTheForeground()
        {
            var run = new GardenEncounter(Stage("SkyOcean").Load());
            var idle = new StationaryPilot();
            while (run.Tick < 180) run.Step(idle);
            var swimmers = run.Flowers.Where(f => f.Enemy is "Clownfish" or "SunAngelfish" or "SeaCucumber")
                .ToDictionary(f => f, f => f.Position.X);
            Assert.That(swimmers.Keys.Select(f => f.Enemy).Distinct().Count(), Is.EqualTo(3));
            float start = run.GroundScroll;
            for (int tick = 0; tick < GardenTuning.Hz; tick++) run.Step(idle);
            float foreground = run.GroundScroll - start;
            foreach (var (fish, x) in swimmers)
                Assert.That(x - fish.Position.X - foreground, Is.GreaterThan(100), fish.Enemy);
        }

        /// <summary>Checks the moving school leaders shoot and their followers leave room between volleys.</summary>
        [Test]
        public void OceanSchoolsMixFastAndSlowShootersWithContactFish()
        {
            var patrols = Stage("SkyOcean").Load().patrols;
            var pairs = patrols.Where(p => p.id.EndsWith("-pair")).ToArray();
            Assert.That(pairs.Max(p => p.speed), Is.GreaterThanOrEqualTo(2 * pairs.Min(p => p.speed)));
            Assert.That(pairs.Select(p => p.attack).Distinct().Count(), Is.GreaterThanOrEqualTo(4));
            foreach (var pair in pairs)
            {
                var school = patrols.Single(p => p.id == pair.id.Replace("-pair", "-school"));
                Assert.That(school.speed, Is.EqualTo(pair.speed));
                var followers = school.Members().ToArray();
                var leaders = pair.Members().ToArray();
                Assert.That(followers, Is.Not.Empty, school.id);
                Assert.That(leaders.Length, Is.EqualTo(2), pair.id);
                Assert.That(followers.All(fish => !fish.Fires), Is.True);
                Assert.That(leaders.All(fish => fish.Fires), Is.True);
            }
        }

        /// <summary>Checks the velocity and pattern of one fish's three-shot volley.</summary>
        [TestCase("Clownfish", "jet-stream")]
        [TestCase("ReefShark", "jet-stream")]
        [TestCase("SunAngelfish", "sun-ripple")]
        public void OceanFishFireThreeDistinctShots(string enemy, string attack)
        {
            var fish = Stage("SkyOcean").Load().patrols.First(p => p.enemy == enemy && p.attack == attack).Members().First();
            fish.tick = 0;
            var run = new GardenEncounter(new GardenStageData { waves = new[] { fish } });
            var pilot = new StationaryPilot();
            while (run.Tick < fish.firstVolley) run.Step(pilot);
            var shots = run.Shots.Where(s => s.Kind == ShotKind.Seed).ToArray();
            Assert.That(shots.Length, Is.EqualTo(3));
            Assert.That(shots.Select(s => s.Velocity).Distinct().Count(), Is.EqualTo(3));
            if (attack == "jet-stream")
                Assert.That(shots.All(s => s.Velocity.X < 0 && s.Velocity.Y == 0), Is.True);
            else
            {
                Assert.That(shots.Count(s => s.Pattern == SeedPattern.Wave), Is.EqualTo(2));
                Assert.That(shots.Count(s => s.Pattern == SeedPattern.Comet), Is.EqualTo(1));
            }
        }

        /// <summary>Tests the extended body independently of the lightning drawn above and below it.</summary>
        [Test]
        public void ElectricEelTailStaysHittableAfterTheHeadLeaves()
        {
            var eel = new Flower(new Wave { enemy = "ElectricEel", speed = 180, startX = 60, y = 340 }, 0, 95, null);
            for (int tick = 0; tick < 50; tick++) eel.Fly();
            Assert.That(eel.Departed, Is.False);
            Assert.That(eel.Touches(new System.Numerics.Vector2(40, 340), eel.Radius), Is.True);
            Assert.That(eel.Touches(new System.Numerics.Vector2(40, 370), eel.Radius), Is.False);
            for (int tick = 0; tick < 30; tick++) eel.Fly();
            Assert.That(eel.Departed, Is.True);
        }

        /// <summary>Verifies one violet charge pierces all three first-shoal rays along a single firing lane.</summary>
        [Test]
        public void StarLancePiercesTheFirstShoal()
        {
            var stage = Stage("SkyOcean");
            var run = new GardenEncounter(stage.Load());
            var pilot = Pilot().Open(stage.stageId);
            var defeated = new List<string>();
            bool collected = false;
            int releases = 0;
            while (run.Tick < 790 && run.Hearts > 0)
            {
                run.Step(pilot);
                foreach (var evt in run.Events)
                {
                    if (evt.Cue == Cue.Power && evt.Source == "StarLance") collected = true;
                    if (evt.Cue == Cue.PrismRelease && evt.Source == "StarLance") releases++;
                    if (evt.Cue == Cue.Burst && evt.Source.StartsWith("pearl-"))
                    {
                        Assert.That(evt.MatchedPrism, Is.EqualTo(PrismKind.StarLance));
                        defeated.Add(evt.Source);
                    }
                }
            }
            Assert.That(collected, Is.True);
            Assert.That(releases, Is.EqualTo(1));
            Assert.That(defeated, Is.EquivalentTo(new[] { "pearl-1", "pearl-2", "pearl-3" }));
        }

        /// <summary>Checks the number of shots and the Garden Eel's head travel relative to a bobbing shelf.</summary>
        [TestCase("SnapCrab", 2, 0)]
        [TestCase("GardenEel", 1, 44)]
        [TestCase("GiantClam", 5, 0)]
        public void ReefGuardOpensFiresAndSettles(string enemy, int count, int rise)
        {
            var stage = Stage("SkyOcean").Load();
            var guard = stage.waves.First(w => w.enemy == enemy && !string.IsNullOrEmpty(w.islandId));
            var shelf = stage.islands.Single(i => i.id == guard.islandId);
            shelf.tick = guard.tick = 0;
            var run = new GardenEncounter(new GardenStageData { islands = new[] { shelf }, waves = new[] { guard } });
            var idle = new StationaryPilot();
            run.Step(idle);
            float start = run.Flowers.Single().Position.Y - run.Islands.Single().Position.Y;
            while (run.Tick < guard.firstVolley) run.Step(idle);
            Assert.That(run.Flowers.Single().Position.Y - run.Islands.Single().Position.Y, Is.EqualTo(start - rise).Within(.01f));
            Assert.That(run.Shots.Count(s => s.GroundSource == enemy), Is.EqualTo(count));
            while (run.Tick < guard.firstVolley + 48) run.Step(idle);
            Assert.That(run.Flowers.Single().Position.Y - run.Islands.Single().Position.Y, Is.EqualTo(start).Within(.01f));
        }

        /// <summary>Ordinary fire bounces off the closed shell, then destroys the clam during its opening.</summary>
        [Test]
        public void ClamShieldsThePearlBetweenVolleys()
        {
            var clam = Stage("SkyOcean").Load().waves.First(w => w.enemy == "GiantClam");
            clam.tick = 0;
            var shelf = new GardenIslandData { id = clam.islandId, startX = 740, y = 425, width = 200, height = 74 };
            var run = new GardenEncounter(new GardenStageData { islands = new[] { shelf }, waves = new[] { clam } });
            var pilot = new LanePilot(false);
            while (run.Tick < clam.firstVolley - 20 && !run.Cleared) run.Step(pilot);
            Assert.That(run.Flowers.Single().TicksSinceHit, Is.EqualTo(int.MaxValue));
            while (run.Tick < clam.firstVolley + 45 && !run.Cleared) run.Step(pilot);
            Assert.That(run.Flowers, Is.Empty);
            Assert.That(run.Score, Is.EqualTo(250));
        }

        /// <summary>A drifting column lifts an idle pilot, lets even the slowest heroine steer down and leaves no residual drift.</summary>
        [Test]
        public void BubbleCurrentOnlyLiftsInsideTheColumn()
        {
            var ocean = Stage("SkyOcean");
            Assert.That(ocean.Load().bubbleVentTicks, Is.Not.Empty.And.Ordered);
            var data = new GardenStageData { bubbleVentTicks = new[] { 0 }, minimumTicks = 540 };
            var run = new GardenEncounter(data, StageEntry.Starter, heroine: Heroine.DiscoQueen);
            var pilot = new StationaryPilot();
            while (run.Tick < 420) run.Step(pilot);
            Assert.That(run.Torso.Y, Is.EqualTo(360));
            while (run.Tick < 444) run.Step(pilot);
            float midpoint = run.Torso.Y;
            Assert.That(midpoint, Is.EqualTo(252.5f).Within(.01f));
            run.Step(new WallPilot(1));
            Assert.That(run.Torso.Y, Is.GreaterThan(midpoint));
            while (run.Tick < 480) run.Step(pilot);
            var exit = run.Torso;
            while (run.Tick < 520) run.Step(pilot);
            Assert.That(run.Torso, Is.EqualTo(exit));
            Assert.That(run.Hearts, Is.EqualTo(3));
        }

        /// <summary>The warning marks the exact lane where the squid breaks upward through an idle pilot.</summary>
        [Test]
        public void JetSquidStopsBeforeLaunching()
        {
            var wave = Stage("SkyOcean").Load().waves.First(w => w.enemy == "JetSquid" && w.speed == 210);
            wave.tick = 0;
            var run = new GardenEncounter(new GardenStageData { waves = new[] { wave } });
            var pilot = new StationaryPilot();
            while (run.Tick < ReefPose.SquidStop) run.Step(pilot);
            var start = run.Flowers.Single().Position;
            while (run.Tick < ReefPose.SquidLaunch) run.Step(pilot);
            Assert.That(run.Flowers.Single().Position, Is.EqualTo(start));
            Assert.That(run.Hearts, Is.EqualTo(3));
            while (run.Tick < ReefPose.SquidLaunch + 30) run.Step(pilot);
            var end = run.Flowers.Single().Position;
            Assert.That(end.X, Is.EqualTo(start.X));
            Assert.That(end.Y, Is.LessThan(run.Torso.Y));
            Assert.That(run.Hearts, Is.EqualTo(2));
        }

        /// <summary>Bombing an urchin removes its rising arc before the live column reaches the pilot.</summary>
        [TestCase(false, 2)]
        [TestCase(true, 3)]
        public void VoltUrchinCanBeDisarmed(bool bomb, int hearts)
        {
            var wave = Stage("SkyOcean").Load().waves.First(w => w.enemy == "VoltUrchin" && w.span < -350);
            wave.tick = 0;
            wave.startX = 1120;
            var run = new GardenEncounter(new GardenStageData { waves = new[] { wave } });
            IFlightInput pilot = bomb ? new LanePilot(true) : new StationaryPilot();
            while (run.Tick < 400 && !run.Cleared) run.Step(pilot);
            Assert.That(run.Hearts, Is.EqualTo(hearts));
            Assert.That(run.Result.Level.EnemiesDefeated, Is.EqualTo(bomb ? 1 : 0));
        }

        /// <summary>Sea cucumbers are contact-only targets within reach of the starter ground bomb.</summary>
        [Test]
        public void GroundBombClearsACucumberBed()
        {
            var beds = Stage("SkyOcean").Load().patrols.Where(p => p.enemy == "SeaCucumber").ToArray();
            Assert.That(beds.Sum(b => b.lanes.Length), Is.GreaterThanOrEqualTo(100));
            Assert.That(beds.SelectMany(b => b.Members()).All(w => w.rooted && !w.Fires), Is.True);
            var bed = beds.First();
            bed.tick = 0;
            var run = new GardenEncounter(new GardenStageData { patrols = new[] { bed } });
            var pilot = new LanePilot(true);
            while (!run.Cleared && run.Tick < 720) run.Step(pilot);
            Assert.That(run.Result.Level.EnemiesDefeated, Is.EqualTo(bed.lanes.Length));
            Assert.That(run.Result.Level.Accuracy.Value.bombHits, Is.Positive);
        }

        /// <summary>Clears the Ocean with starter fire, missed pickups and no Prism release.</summary>
        [Test]
        public void SkyOceanCanClearWithoutPrisms()
        {
            var stage = Stage("SkyOcean");
            var data = stage.Load();
            var run = FlyStarterRoute(stage, data, bomb: false);
            Assert.That(run.Cleared, Is.True, $"Stopped at {run.Tick} with {run.BossHealth} boss health.");
            Assert.That((run.Power, run.Charges), Is.EqualTo((1, 0)));
        }

        /// <summary>Checks City patrol art coverage and keeps each silhouette tied to a consistent shot pattern.</summary>
        [Test]
        public void CityPatrolsHaveDistinctAnimatedAttackCues()
        {
            var stage = Stage("ElectricCity");
            var art = stage.scenery;
            var data = stage.Load();
            var patrols = data.patrols.SelectMany(p => p.Members())
                .Where(w => w.enemy != GardenPatrol.Enemy).GroupBy(w => w.enemy).ToArray();
            Assert.That(patrols.Length, Is.GreaterThanOrEqualTo(15));
            var waves = data.waves.Where(w => !w.boss && !w.midBoss).Select(w => w.enemy);
            Assert.That(art.enemyRows.Select(row => row.enemy), Is.EquivalentTo(patrols.Select(p => p.Key).Union(waves)));
            foreach (var patrol in patrols)
                Assert.That(patrol.Select(w => w.attack).Distinct().Count(), Is.EqualTo(1), patrol.Key);
            Assert.That(art.bossPhaseTwo, Is.Not.Null.And.Not.EqualTo(art.boss));
        }

        /// <summary>Isolates the authored attack and cadence from scrolling and neighboring patrols.</summary>
        private static GardenEncounter CityPatrol(string enemy, int x, params int[] lanes)
        {
            var patrol = Stage("ElectricCity").Load().patrols.First(p => p.enemy == enemy);
            patrol.tick = patrol.speed = patrol.sway = patrol.riseTicks = 0;
            patrol.startX = x;
            patrol.lanes = lanes;
            return new GardenEncounter(new GardenStageData { patrols = new[] { patrol } });
        }

        /// <summary>The cab holds its lane during the warning and fires once the turn is complete.</summary>
        [TestCase(180, 300)]
        [TestCase(520, 400)]
        public void TaxiChangesLaneBeforeFiring(int entry, int destination)
        {
            var run = CityPatrol("TaxiCab", 820, entry);
            var idle = new StationaryPilot();
            while (run.Tick < 126) run.Step(idle);
            Assert.That(run.Flowers.Single().Position.Y, Is.EqualTo(entry));
            Assert.That(run.Shots, Is.Empty);
            while (run.Tick < 150) run.Step(idle);
            Assert.That(run.Shots.Single().Position.Y, Is.EqualTo(destination));
        }

        /// <summary>The cable between two plugs becomes dangerous only after the charge completes.</summary>
        [Test]
        public void PlugWarningIsSafeUntilIgnition()
        {
            var run = CityPatrol("PowerPlug", 220, 240, 480);
            var idle = new StationaryPilot();
            while (run.Tick < 94) run.Step(idle);
            Assert.That(run.Hearts, Is.EqualTo(3));
            run.Step(idle);
            Assert.That(run.Hearts, Is.EqualTo(2));
        }

        /// <summary>Either destroyed endpoint breaks the circuit immediately.</summary>
        [TestCase(350, 520)]
        [TestCase(160, 350)]
        public void DestroyingEitherPlugCutsTheArc(int top, int bottom)
        {
            var run = CityPatrol("PowerPlug", 640, top, bottom);
            var pilot = new LanePilot(false);
            run.Step(pilot);
            Assert.That(run.Flowers.Count(f => f.LinkedPlug != null), Is.EqualTo(1));
            while (run.Tick < 100) run.Step(pilot);
            Assert.That(run.Flowers.Single().LinkedPlug, Is.Null);
        }

        /// <summary>Each speaker emits a single expanding ring with a gap facing the pilot's side.</summary>
        [Test]
        public void SpeakerLeavesAnOpening()
        {
            var run = CityPatrol("BoomBox", 800, 360);
            var idle = new StationaryPilot();
            while (run.Tick < 95) run.Step(idle);
            Assert.That(run.Shots.Count, Is.EqualTo(27));
            Assert.That(run.Shots.All(s => s.Velocity.Length() > 240 && s.Velocity.X > -210), Is.True);
        }

        /// <summary>Move away during the countdown and verify that playback follows the old positions in order.</summary>
        [Test]
        public void MixTapeReplaysOneSecondOfFlight()
        {
            var run = CityPatrol("MixTape", 820, 230);
            var idle = new StationaryPilot();
            var down = new WallPilot(1);
            var path = new List<System.Numerics.Vector2>();
            while (run.Tick < 149)
            {
                bool move = run.Tick is >= 50 and < 65 or >= 110 and < 125;
                run.Step(move ? down : idle);
                if (run.Tick is >= 42 and < 102) path.Add(run.Torso);
            }
            Assert.That(run.Shots, Is.Empty);
            foreach (var position in path)
            {
                run.Step(idle);
                Assert.That(run.Shots.Single().Position, Is.EqualTo(position));
            }
            run.Step(idle);
            Assert.That(run.Shots, Is.Empty);
            Assert.That(run.Hearts, Is.EqualTo(3));
        }

        /// <summary>A rotating arm sweeps into a stationary pilot even when the hub stays clear.</summary>
        [TestCase(120)]
        [TestCase(-120)]
        public void TurnstileSweepsBothWays(int period)
        {
            var barrier = new GardenIslandData { startX = 220, y = 260, width = 300, height = 60, spin = period };
            var run = new GardenEncounter(new GardenStageData { islands = new[] { barrier }, minimumTicks = 60 });
            var idle = new StationaryPilot();
            run.Step(idle);
            Assert.That(run.Hearts, Is.EqualTo(3));
            while (run.Tick < 30) run.Step(idle);
            Assert.That(run.Hearts, Is.EqualTo(2));
            Assert.That(run.Islands.Single().Arm.Y, Is.EqualTo(period > 0 ? 138 : -138).Within(.01f));
        }

        /// <summary>Neither friendly nor hostile projectiles destroy or pass through the locked hub.</summary>
        [Test]
        public void LockedTurnstileBlocksFireFromBothSides()
        {
            var barrier = new GardenIslandData { id = "lock", startX = 610, y = 360, width = 300, height = 60, spin = 180 };
            var wave = new Wave { enemy = "caster", attack = "lane-shot", startX = 960, y = 360, firstVolley = 1, lifetime = 200 };
            var run = new GardenEncounter(new GardenStageData { islands = new[] { barrier }, waves = new[] { wave } });
            var pilot = new LanePilot(false);
            bool left = false, right = false;
            while (run.Tick < 110)
            {
                run.Step(pilot);
                foreach (var hit in run.Events.Where(e => e.Source == "lock"))
                {
                    left |= hit.Position.X < 610;
                    right |= hit.Position.X > 610;
                }
            }
            Assert.That(left && right, Is.True);
            Assert.That(run.Islands.Count, Is.EqualTo(1));
            Assert.That(run.Result.Level.EnemiesDefeated, Is.Zero);
        }

        /// <summary>Checks the City soundtrack against measured beats near the opening, midpoint and boss entrance.</summary>
        [Test]
        public void CitySkylineFollowsTheMusic()
        {
            var stage = Stage("ElectricCity");
            Assert.That(stage.musicPlaylist.Single().name, Is.EqualTo(stage.title));
            Assert.That(stage.musicPlaylist[0].length, Is.EqualTo(240).Within(.1f));
            var scenery = stage.scenery;
            Assert.That(scenery.skylinePulse, Is.Positive);
            foreach (float seconds in new[] { .82694f, 118.04312f, 239.38267f })
            {
                float beat = scenery.SkylineBeat(seconds);
                Assert.That(beat, Is.EqualTo(Mathf.Round(beat)).Within(.03f));
            }
        }

        /// <summary>Press against either wall through every turn and verify that the lit edges contain the torso.</summary>
        [TestCase(-1)]
        [TestCase(1)]
        public void CityRailsGuideThePilotWithoutDamage(int direction)
        {
            var route = Stage("ElectricCity").Load().cameraPath;
            var run = new GardenEncounter(new GardenStageData { cameraPath = route, minimumTicks = 10000 });
            var pilot = new WallPilot(direction);
            int turns = 0;
            while (run.Tick < 10000)
            {
                int tick = run.Tick;
                var edge = route.RailAt(tick);
                run.Step(pilot);
                if (edge == System.Numerics.Vector2.Zero) continue;
                if (route.RailAt(tick - 1) == System.Numerics.Vector2.Zero) turns++;
                var offset = run.Torso - GardenEncounter.FieldCenter;
                float distance = Mathf.Abs(System.Numerics.Vector2.Dot(offset, System.Numerics.Vector2.Normalize(edge)));
                Assert.That(distance + GardenEncounter.TorsoRadius + GardenEncounter.RailStripWidth / 2f,
                    Is.LessThanOrEqualTo(edge.Length() + .001f), $"Tick {tick}");
            }
            Assert.That(turns, Is.EqualTo(4));
            Assert.That(run.Hearts, Is.EqualTo(3));
            Assert.That(run.Torso.Y, Is.EqualTo(direction < 0 ? 33 : 686));
        }

        /// <summary>Checks that each City turn follows the power lines at the same speed as Pearl Dive.</summary>
        [TestCase("penthouse-funk", 8)]
        [TestCase("neon-fire-escape", -10)]
        [TestCase("radio-freefall", -6)]
        [TestCase("electric-slide", 8)]
        public void CityFollowsDiagonalPowerLines(string section, int rise)
        {
            var stage = Stage("ElectricCity");
            var data = stage.Load();
            Assert.That(stage.scenery.dropShaft, Is.Not.Null);
            Assert.That(stage.scenery.runningLights, Is.Not.Null);
            int start = data.sections.Single(s => s.id == section).tick;
            var edge = data.cameraPath.RailAt(start);
            Assert.That(edge.Length(), Is.EqualTo(306).Within(.001f));
            Assert.That(edge.X, Is.EqualTo(Mathf.Sign(rise) * edge.Y).Within(.001f));
            Assert.That(data.cameraPath.RailAt(start - 30).Length(), Is.GreaterThan(edge.Length()));
            var origin = data.cameraPath.PositionAt(start);
            int duration = Mathf.Abs(rise) * GardenTuning.Hz;
            for (int tick = 1; tick <= duration; tick++)
            {
                var travel = data.cameraPath.PositionAt(start + tick) - origin;
                float distance = tick / (float)GardenTuning.Hz;
                Assert.That(travel.X, Is.EqualTo(distance).Within(.001f));
                Assert.That(travel.Y, Is.EqualTo(Mathf.Sign(rise) * distance).Within(.001f));
            }
        }

        /// <summary>Rescues the rooftop kitten and converts the authored crossfire with the collected obsidian Prism.</summary>
        [Test]
        public void CityIntroducesSpectrumBreakAndRescue()
        {
            var stage = Stage("ElectricCity");
            var run = new GardenEncounter(stage.Load());
            var route = Pilot().Open(stage.stageId);
            bool collected = false;
            int award = 0;
            while (run.Tick < 1650 && run.Hearts > 0)
            {
                run.Step(route);
                foreach (var evt in run.Events)
                {
                    if (evt.Cue == Cue.Power && evt.Source == "SpectrumBreak") collected = true;
                    if (evt.Cue == Cue.PrismRelease) award += evt.ScoreAwarded;
                }
            }
            Assert.That(collected, Is.True);
            Assert.That(run.Result.Level.Rescues, Is.EqualTo(1));
            Assert.That(award, Is.GreaterThanOrEqualTo(8 * GardenTuning.SpectrumBulletScore));
            Assert.That(run.Charges, Is.Zero);
        }

        /// <summary>Clears the Grid Conductor using baseline weapons without a kitten or Prism pickup.</summary>
        [Test]
        public void CityCanClearWithoutTheRareCharge()
        {
            var stage = Stage("ElectricCity");
            var data = stage.Load();
            var run = FlyStarterRoute(stage, data, bomb: true);
            Assert.That(run.Cleared, Is.True);
            Assert.That((run.Kittens, run.Charges, run.Power), Is.EqualTo((0, 0, 1)));
        }

        /// <summary>Clears all three finale phases with starter fire, no kitten and no Prism charges on every difficulty.</summary>
        [TestCase(PracticeDifficulty.Easy)]
        [TestCase(PracticeDifficulty.Normal)]
        [TestCase(PracticeDifficulty.Hard)]
        public void FinaleClearsWithStarterWeapons(PracticeDifficulty difficulty)
        {
            var stage = Stage("InsideThePrism");
            var data = stage.Load();
            foreach (var wave in data.waves) wave.prism = false;
            var run = new GardenEncounter(data, StageEntry.Starter, difficulty);
            var pilot = StarterRoute(stage, true);
            var headliner = data.waves.Single(wave => wave.boss);
            var finale = new BossPilot(run, headliner.enemy);
            var phases = new List<string>();
            while (!run.Cleared && run.Hearts > 0 && run.Tick < 20000)
            {
                run.Step(run.Tick >= headliner.tick ? finale : pilot);
                foreach (var evt in run.Events)
                    if (evt.Cue == Cue.BossPhase) phases.Add(evt.Source);
            }
            Assert.That(phases, Is.EqualTo(new[] { headliner.phaseTitle, "Final movement" }));
            Assert.That(run.Cleared, Is.True, $"Tick {run.Tick}, hearts {run.Hearts}, boss HP {run.BossHealth}.");
            Assert.That((run.Power, run.Charges, run.Kittens), Is.EqualTo((1, 0, 0)));
        }

        /// <summary>Disable upgrades and rescuable allies on a fresh copy of the route.</summary>
        private static void RemovePickups(GardenStageData data)
        {
            foreach (var wave in data.waves) wave.prism = false;
            data.rescues = System.Array.Empty<GardenRescueData>();
        }

        /// <summary>Hand the starter route to the arena pilot on the authored entrance tick.</summary>
        private static GardenEncounter FlyStarterRoute(CampaignStage stage, GardenStageData data, bool bomb)
        {
            RemovePickups(data);
            var run = new GardenEncounter(data);
            var controls = StarterRoute(stage, bomb);
            var headliner = data.waves.Single(wave => wave.boss);
            var finale = new BossPilot(run, headliner.enemy, bomb);
            while (!run.Cleared && run.Hearts > 0 && run.Tick < 20000)
                run.Step(run.Tick >= headliner.tick ? finale : controls);
            return run;
        }

        /// <summary>Use dedicated dodges for surviving enemies that a fully equipped campaign pilot would destroy.</summary>
        private static IFlightInput StarterRoute(CampaignStage stage, bool bomb)
        {
            var replay = JsonUtility.FromJson<FlightReplay>(File.ReadAllText("Tools/Playtests/StarterMovement.json"));
            foreach (var command in replay.stages.Single(track => track.stageId == stage.stageId).commands)
            {
                command.fire = true;
                command.bomb = bomb;
                command.release = false;
            }
            return replay.Open(stage.stageId);
        }

        private sealed class FoundryBombPilot : IFlightInput
        {
            private readonly IFlightInput approach;

            /// <summary>Preserves the recorded approach before the batteries arrive.</summary>
            internal FoundryBombPilot(IFlightInput approach) => this.approach = approach;

            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) => tick < 3500 ? approach.ReadTick(tick) :
                new FlightCommand(System.Numerics.Vector2.Zero, bomb: true);
        }

        private sealed class LanePilot : IFlightInput
        {
            private readonly bool bomb;

            /// <summary>Hold the starting lane with forward fire and optional bombs.</summary>
            internal LanePilot(bool bomb) => this.bomb = bomb;

            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) =>
                new FlightCommand(System.Numerics.Vector2.Zero, fire: tick >= 20, bomb: bomb && tick >= 20);
        }

        private sealed class EquippedPilot : IGardenReadout
        {
            public Heroine Heroine => Heroine.GlamRock;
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
