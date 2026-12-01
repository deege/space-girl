using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.Serialization.Json;
using NUnit.Framework;

namespace SpaceGirl.Tests
{
    /// <summary>Normal-input routes against the same authored score used by the player.</summary>
    [TestFixture]
    internal sealed class GardenReplayTests
    {
        private GardenStageData stage;

        [SetUp]
        public void LoadScore()
        {
            using var stream = File.OpenRead("Assets/_Game/Levels/MidnightGarden/MidnightGarden.json");
            stage = (GardenStageData)new DataContractJsonSerializer(typeof(GardenStageData)).ReadObject(stream);
        }

        private sealed class Route : IFlightInput
        {
            private readonly Func<int, FlightCommand> command;
            internal Route(Func<int, FlightCommand> command) => this.command = command;
            public FlightCommand ReadTick(int tick) => command(tick);
        }

        [TestCase(0, 2)]
        [TestCase(2, 3)]
        [TestCase(15, 3)]
        public void FirstAimedSeedRepeatsAfterTwoResets(int upwardTicks, int hearts)
        {
            // Two ticks moves the 13 px torso just outside the 12.5 px combined contact radius.
            var input = new Route(t => new FlightCommand(t >= 207 && t < 207 + upwardTicks
                ? -Vector2.UnitY : Vector2.Zero));
            List<string> first = null;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                var run = new GardenEncounter(stage);
                var events = Advance(run, input, 401);
                Assert.That(run.Hearts, Is.EqualTo(hearts));
                Assert.That(events.Contains("371:Hurt:first-bloom"), Is.EqualTo(upwardTicks == 0));
                if (first != null) CollectionAssert.AreEqual(first, events);
                first = events;
            }
        }

        [Test]
        public void PickupUpgradesBothBoltsAndReadoutOnce()
        {
            var run = new GardenEncounter(stage);
            var input = new Route(t => new FlightCommand(Vector2.Zero, true));
            var events = Advance(run, input, 451);
            Assert.That(events.Count(e => e.Contains(":Power:green-power")), Is.EqualTo(1));
            Assert.That(((IGardenReadout)run).Power, Is.EqualTo(2));
            var bolts = run.Shots.Where(s => s.Kind == ShotKind.Bolt && s.Position.X < run.Torso.X + 80).ToArray();
            Assert.That(bolts.Length, Is.EqualTo(2));
            Assert.That(Math.Abs(bolts[0].Position.Y - bolts[1].Position.Y), Is.EqualTo(10));
        }

        [Test]
        public void StarterBombCanDestroySnaptrapBeforeItsFirstRing()
        {
            stage.waves = stage.waves.Where(w => w.id == "roots").ToArray();
            var run = new GardenEncounter(stage);
            var input = new Route(t => new FlightCommand(t < 88 ? Vector2.UnitX :
                t < 107 ? Vector2.UnitY : Vector2.Zero, bomb: true));
            var events = Advance(run, input, 1470);
            Assert.That(events, Has.Some.EndsWith(":Burst:roots"));
            Assert.That(events.Any(e => e.Contains(":Volley:")), Is.False);
            Assert.That(run.Cleared, Is.True);
        }

        [Test]
        public void AimedGapIsSafeOnStarterKit()
        {
            stage.waves = stage.waves.Where(w => w.id == "roots").ToArray();
            var run = new GardenEncounter(stage);
            var events = Advance(run, new Route(t => default), 1500);
            Assert.That(events, Does.Contain("664:Volley:roots"));
            Assert.That(run.Hearts, Is.EqualTo(3));
            Assert.That(run.Cleared, Is.True);
        }

        [Test]
        public void CompleteRouteStartsCleanAndRepeats()
        {
            var input = new Route(t => new FlightCommand(
                t >= 437 && t < 483 ? -Vector2.UnitY :
                t >= 850 && t < 864 ? Vector2.UnitY : Vector2.Zero, true, true));
            List<string> first = null;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                var run = new GardenEncounter(stage);
                Assert.That((run.Tick, run.Score, run.Hearts, run.Power), Is.EqualTo((0, 0, 3, 1)));
                Assert.That(run.Shots, Is.Empty);
                Assert.That(run.Flowers, Is.Empty);
                Assert.That(run.Prism, Is.Null);
                var events = Advance(run, input, 2400);
                Assert.That(run.Cleared, Is.True);
                Assert.That(run.Power, Is.EqualTo(2));
                if (first != null) CollectionAssert.AreEqual(first, events);
                first = events;
            }
        }

        [Test]
        public void WeaponsRepeatSeparatelyAndStopOnRelease()
        {
            var run = new GardenEncounter(stage);
            var events = Advance(run, new Route(t => new FlightCommand(Vector2.Zero, t < 31, t < 31)), 60);
            CollectionAssert.AreEqual(new[] { "0:Fire:hand", "9:Fire:hand", "18:Fire:hand", "27:Fire:hand" },
                events.Where(e => e.Contains(":Fire:")));
            CollectionAssert.AreEqual(new[] { "0:Bomb:ground-bomb", "28:Bomb:ground-bomb" },
                events.Where(e => e.Contains(":Bomb:")));
        }

        [Test]
        public void FlightStopsReversesAndClampsDiagonals()
        {
            var run = new GardenEncounter(stage);
            var start = run.Torso;
            run.Step(new Route(t => new FlightCommand(Vector2.One)));
            var moved = run.Torso;
            Assert.That(Vector2.Distance(start, moved), Is.EqualTo(430f / 60).Within(.001f));
            run.Step(new Route(t => default));
            Assert.That(run.Torso, Is.EqualTo(moved));
            run.Step(new Route(t => new FlightCommand(-Vector2.One)));
            Assert.That(Vector2.Distance(start, run.Torso), Is.LessThan(.001f));
            Advance(run, new Route(t => new FlightCommand(-Vector2.One)), 100);
            Assert.That(run.Torso, Is.EqualTo(new Vector2(64, 33)));
        }

        private static List<string> Advance(GardenEncounter run, IFlightInput input, int until)
        {
            var events = new List<string>();
            while (run.Tick < until && run.Hearts > 0 && !run.Cleared)
            {
                run.Step(input);
                foreach (var evt in run.Events)
                    events.Add($"{run.Tick - 1}:{evt.Cue}:{evt.Source}");
            }
            return events;
        }
    }
}
