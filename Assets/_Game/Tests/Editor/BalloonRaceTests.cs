using System.Linq;
using System.Numerics;
using NUnit.Framework;
using UnityEditor;

namespace SpaceGirl.Tests
{
    /// <summary>Verify the race's collision clock, art rows and isolation from the two arena practices.</summary>
    internal sealed class BalloonRaceTests
    {
        /// <summary>Check racer cel dimensions, course hazards, steering rails and arena isolation.</summary>
        [Test]
        public void CourseAndCastMatchTheImportedArtwork()
        {
            var stage = AssetDatabase.LoadAssetAtPath<CampaignStage>("Assets/_Game/Levels/BalloonRace/BalloonRace.asset");
            var data = stage.Load();
            var art = stage.scenery;
            Assert.That(art.enemyPoses.width, Is.EqualTo(12 * 168));
            Assert.That(art.enemyPoses.height, Is.EqualTo(art.enemyRows.Length * 168));
            Assert.That(art.baronFaces, Is.Not.Null);
            Assert.That(art.baronFaces.width * 7, Is.EqualTo(art.baronFaces.height * 5));
            Assert.That(art.raceParts.width, Is.EqualTo(art.raceParts.height * 25));
            Assert.That(data.course.Select(c => c.tick), Is.Ordered);
            Assert.That(data.course.Select(c => c.kind).Distinct(), Is.EquivalentTo(
                new[] { "mill", "basket", "wind", "tether", "twister", "storm", "gate" }));
            Assert.That(data.cameraPath.RailAt(4400).Length(), Is.Positive);
            Assert.That(data.cameraPath.RailAt(9900).Length(), Is.Positive);
            Assert.That(data.cameraPath.RailAt(6800), Is.EqualTo(Vector2.Zero));
            Assert.That(new GardenEncounter(stage.BossArena()).Course, Is.Empty);
            Assert.That(new GardenEncounter(stage.BossArena(true)).Course, Is.Empty);
        }

        /// <summary>Splitting is a launch, so it cannot count as a kill or award points for the pilot.</summary>
        [Test]
        public void WeatherBalloonSplitsWithoutAwardingAKill()
        {
            var stage = AssetDatabase.LoadAssetAtPath<CampaignStage>("Assets/_Game/Levels/BalloonRace/BalloonRace.asset");
            var data = stage.Load();
            var balloon = data.waves.First(w => w.enemy == "WeatherBalloon");
            balloon.tick = 0;
            data.waves = new[] { balloon };
            data.patrols = System.Array.Empty<GardenPatrol>();
            var run = new GardenEncounter(data);
            var idle = new FlightReplay { stages = new[] { new FlightReplay.Track
                { stageId = stage.stageId, commands = new[] { new FlightReplay.Command() } } } }.Open(stage.stageId);
            while (run.Tick < balloon.firstVolley - 1) run.Step(idle);
            int before = run.Score;
            run.Step(idle);
            Assert.That(run.Score - before, Is.Zero);
            Assert.That(run.Flowers.Select(f => f.Enemy), Is.EqualTo(Enumerable.Repeat("BalloonBandit", 3)));
            Assert.That(run.Result.Level.EnemiesDefeated, Is.Zero);
            Assert.That(run.Events.Any(e => e.Cue == Cue.Burst), Is.False);
        }

        /// <summary>Moving hazards leave usable gaps between blades and above the swinging basket.</summary>
        [Test]
        public void WindmillAndBasketFollowTheirVisibleArms()
        {
            var mill = new RaceObstacle { kind = "mill", span = 1 };
            Assert.That(mill.Touches(new Vector2(160, 0), 0, 10), Is.True);
            Assert.That(mill.Touches(new Vector2(160, 0), 41, 10), Is.False);
            Assert.That(mill.Touches(mill.Arm(41), 41, 10), Is.True);
            var basket = new RaceObstacle { kind = "basket", span = 246 };
            var bottom = new Vector2(0, 246);
            var left = new Vector2(-200, 143);
            Assert.That(basket.Touches(bottom, 0, 10), Is.True);
            Assert.That(basket.Touches(bottom, 46, 10), Is.False);
            Assert.That(basket.Touches(left, 46, 10), Is.True);
            Assert.That(basket.Touches(left * .5f, 46, 10), Is.False);
            var gate = new RaceObstacle { kind = "gate" };
            Assert.That(gate.Touches(new Vector2(0, 114), 0, 10), Is.False);
            Assert.That(gate.Touches(new Vector2(0, -116), 0, 10), Is.True);
        }

        /// <summary>Crosswinds taper at the edges and the lightning guide stays safe for the full warning.</summary>
        [Test]
        public void WindAndStormRespectTheirBoundaries()
        {
            var wind = new RaceObstacle { kind = "wind", span = -2 };
            Assert.That(wind.Drift(Vector2.Zero).Y, Is.EqualTo(-2));
            Assert.That(wind.Drift(new Vector2(116, 0)), Is.EqualTo(Vector2.Zero));
            var twister = new RaceObstacle { kind = "twister" };
            Assert.That(twister.Drift(new Vector2(100, 0)).X, Is.Negative);
            var cloud = new RaceObstacle { kind = "storm", span = 420 };
            var point = new Vector2(0, 312);
            Assert.That(RaceObstacle.StrikeVisible(59), Is.False);
            Assert.That(RaceObstacle.StrikeVisible(60), Is.True);
            Assert.That(RaceObstacle.StrikeVisible(179), Is.True);
            Assert.That(RaceObstacle.StrikeVisible(180), Is.False);
            Assert.That(cloud.Touches(point, 119, 10), Is.False);
            Assert.That(cloud.Touches(point, 120, 10), Is.True);
            Assert.That(cloud.Touches(point, 180, 10), Is.False);
        }
    }
}
