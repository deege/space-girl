using System.Linq;
using System.Numerics;
using NUnit.Framework;
using UnityEditor;

namespace SpaceGirl.Tests
{
    /// <summary>Check the table independently of the campaign pilot and the boss-only arenas.</summary>
    internal sealed class PinballParadiseTests
    {
        /// <summary>Keep all switches and balls out of both the mid-boss and finale practices.</summary>
        [Test]
        public void CabinetBelongsToTheFullLevel()
        {
            var stage = AssetDatabase.LoadAssetAtPath<CampaignStage>("Assets/_Game/Levels/PinballParadise/PinballParadise.asset");
            var data = stage.Load();
            Assert.That(data.table.Select(pin => pin.tick), Is.Ordered);
            Assert.That(data.table.Select(pin => pin.kind).Distinct(), Is.EquivalentTo(new[]
                { "serve", "plunger", "bank", "flipper", "bumper", "multiball", "spinner", "rail", "return", "magnet" }));
            Assert.That(data.waves.Single(w => w.boss).tick, Is.EqualTo(240 * GardenTuning.Hz));
            Assert.That(stage.scenery.pinParts.width, Is.EqualTo(stage.scenery.pinParts.height * 24));
            Assert.That(stage.scenery.enemyRows.Select(row => row.enemy), Is.EquivalentTo(
                data.waves.Where(w => !w.midBoss && !w.boss).Select(w => w.enemy)
                    .Concat(data.patrols.Select(group => group.enemy)).Distinct()));
            Assert.That(stage.musicPlaylist.Single().length, Is.EqualTo(240).Within(.1f));
            foreach (bool mid in new[] { true, false })
                Assert.That(new GardenEncounter(stage.BossArena(mid)).Pinball, Is.False);
        }

        /// <summary>The repeating strips must span a full playfield and meet the moving reel lamps at native scale.</summary>
        [Test]
        public void CabinetSceneryCoversThePlayfield()
        {
            var art = AssetDatabase.LoadAssetAtPath<CampaignStage>("Assets/_Game/Levels/PinballParadise/PinballParadise.asset").scenery;
            foreach (var strip in new[] { art.skyDetails, art.skyline, art.foreground, art.overhead, art.nearEdge })
            {
                Assert.That(strip, Is.Not.Null);
                Assert.That(strip.rect.width, Is.GreaterThanOrEqualTo(1280));
            }
            Assert.That(art.skyDetails.rect.height, Is.GreaterThanOrEqualTo(724));
            Assert.That(art.skyline.rect.height, Is.GreaterThanOrEqualTo(728));
            Assert.That(art.foreground.rect.width, Is.EqualTo(3072));
            Assert.That(art.overhead.rect.width, Is.EqualTo(2560));
            Assert.That(art.pinFlywheel, Is.Not.Null);
            Assert.That(art.skylinePulse, Is.Positive);
        }

        /// <summary>Start the Ball Hog cue on the first tick that can attract a ball.</summary>
        [Test]
        public void BallHogPullIncludesTheFirstTick()
        {
            var hog = new Flower(new Wave { enemy = "BallHog" }, 0, 84, null);
            Assert.That(PinPose.Pulling(hog), Is.False);
            hog.Fly();
            Assert.That(PinPose.Pulling(hog), Is.True);
        }

        /// <summary>A full table and held fire must never silence or erase an announced rack.</summary>
        [TestCase(PracticeDifficulty.Easy, 5)]
        [TestCase(PracticeDifficulty.Normal, 6)]
        [TestCase(PracticeDifficulty.Hard, 7)]
        public void MultiballSurvivesTheCall(PracticeDifficulty difficulty, int count)
        {
            var data = new GardenStageData
            {
                table = Enumerable.Range(0, 8)
                    .Select(i => new PinFixture { kind = "serve", y = 70 + i * 78, speed = 250 })
                    .Append(new PinFixture { kind = "multiball", tick = 1, y = 360, speed = 263 }).ToArray(),
                minimumTicks = 300
            };
            var run = new GardenEncounter(data, StageEntry.Starter, difficulty);
            var pilot = new Pilot();
            run.Step(pilot);
            run.Step(pilot);
            Assert.That(run.Events.Count(e => e.Cue == Cue.Multiball), Is.EqualTo(1));
            var rack = run.Balls.Where(b => b.Multiball).ToArray();
            Assert.That(rack.Length, Is.EqualTo(count));
            for (int tick = 1; tick < PinBall.LaunchDuration; tick++) run.Step(pilot);
            Assert.That(run.Balls, Is.SupersetOf(rack));
            Assert.That(rack.All(b => b.LaunchTicks == 0 && b.Charged == 0 &&
                b.Position.X > 400 && b.Position.X < 900 && b.Position.Y > 48 && b.Position.Y < 672), Is.True);
            Assert.That(rack.Select(b => b.Position.Y).Distinct().Count(), Is.EqualTo(count));
        }

        /// <summary>Resolve penetration on the outward pass without reflecting a second time.</summary>
        [Test]
        public void RubberReflectsOnlyIncomingSteel()
        {
            var ball = new PinBall(new Vector2(60, 0), new Vector2(-320, 95), 0);
            Assert.That(ball.Bounce(Vector2.Zero, 41, 0), Is.True);
            Assert.That(ball.Position.X, Is.EqualTo(61));
            Assert.That(ball.Velocity, Is.EqualTo(new Vector2(320, 95)));
            Assert.That(ball.Bounce(Vector2.UnitX, 41, 0), Is.False);
            Assert.That(ball.Position, Is.EqualTo(new Vector2(62, 0)));
            Assert.That(ball.Velocity, Is.EqualTo(new Vector2(320, 95)));
            Assert.That(ball.Bounce(2 * Vector2.UnitX, 41, 64), Is.True);
            Assert.That(ball.Velocity, Is.EqualTo(new Vector2(384, 95)));
        }

        /// <summary>Fire from the starting lane and return a ball into a target that survives ordinary bolts.</summary>
        [Test]
        public void BoltReturnsBallIntoEnemy()
        {
            var run = new GardenEncounter(Table("serve"));
            var input = new Pilot();
            bool returned = false;
            while (run.Tick < 164 && run.Hearts > 0 && !run.Cleared)
            {
                run.Step(input);
                returned |= run.Balls.Any(ball => ball.Charged > 0 && ball.Velocity.X > 0);
                if (run.Events.Any(evt => evt.Cue == Cue.Jackpot)) break;
            }
            Assert.That(returned, Is.True);
            Assert.That(run.Events.Any(evt => evt.Cue == Cue.Jackpot), Is.True);
            Assert.That(run.Balls, Is.Empty);
        }

        /// <summary>Fire centered bolts through the middle paddle. A new attempt restores all three switches.</summary>
        [Test]
        public void TargetsResetAcrossAttempts()
        {
            var data = Table("bank");
            var run = new GardenEncounter(data);
            var input = new Pilot();
            while (run.Tick < 98 && run.Hearts > 0) run.Step(input);
            Assert.That(run.Fixtures.Single().Dropped, Is.EqualTo(2));
            Assert.That(data.table.Single().Dropped, Is.Zero);
            var fresh = new GardenEncounter(data);
            fresh.Step(input);
            Assert.That(fresh.Fixtures.Single().Dropped, Is.Zero);
        }

        /// <summary>Use fixed lanes and a stationary target to isolate the two contact paths.</summary>
        private static GardenStageData Table(string kind) => new GardenStageData
        {
            table = new[] { new PinFixture { kind = kind, speed = 300, y = 350 } },
            waves = new[] { new Wave { id = "target", enemy = "Jackpot", y = 350, speed = 0,
                startX = 1140, attack = "contact", health = 1000, lifetime = 600 } }
        };

        private sealed class Pilot : IFlightInput
        {
            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) => new FlightCommand(Vector2.Zero, true, false);
        }
    }
}
