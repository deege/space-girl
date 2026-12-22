using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;

namespace SpaceGirl.Tests
{
    /// <summary>Exercise Flight School through the same commands and tick order as the tutorial host.</summary>
    internal sealed class FlightLessonTests : IFlightInput
    {
        private GardenEncounter run;
        private FlightCommand command;
        private readonly FlightCommand release = new FlightCommand(Vector2.Zero, release: true);
        private readonly FlightCommand fire = new FlightCommand(Vector2.Zero, fire: true);

        /// <inheritdoc/>
        public FlightCommand ReadTick(int tick) => command;

        /// <summary>A bolt from the opening Fire exercise must not cycle the next exercise's Prism.</summary>
        [Test]
        public void PrismRequiresANewShot()
        {
            ReachPrism(-Vector2.UnitX);
            Advance(4, ticks: 30);
            Assert.That(run.LessonStep, Is.EqualTo(4));
            Assert.That(run.PrismColor, Is.EqualTo(PrismKind.Power));
            Advance(4, fire);
            Assert.That(run.LessonStep, Is.EqualTo(5));
        }

        /// <summary>Flight School supplies a target on pickup and another chance after each missed pulse.</summary>
        [TestCase(0, 0)]
        [TestCase(0, 89)]
        [TestCase(2, 0)]
        public void FlightSchoolSunburstClearsBeforeGraze(int misses, int delay)
        {
            ReachPrism(-Vector2.UnitX);
            Advance(4, fire);
            Advance(5);
            for (int attempt = 0; attempt < misses; attempt++)
            {
                Advance(6, new FlightCommand(run.Torso.Y < 360 ? Vector2.UnitY : -Vector2.UnitY), 45);
                Advance(6, release, 1);
                Advance(6);
                Assert.That(run.LessonStep, Is.EqualTo(5));
                Assert.That(run.PrismColor, Is.EqualTo(PrismKind.Sunburst));
                Advance(5);
            }
            Advance(6, ticks: delay);
            Assert.That(run.Shots.Any(s => s.Kind == ShotKind.Seed), Is.True);
            Advance(6, release, 1);
            Advance(6);
            Assert.That(run.Shots.Any(s => s.Kind == ShotKind.Seed), Is.False);
            Advance(7);
            Assert.That(run.LessonStep, Is.EqualTo(8));
            Assert.That(run.Shots.Any(s => s.Kind == ShotKind.Seed), Is.False);
        }

        /// <summary>Repeated direct hits give feedback without ending the lesson or blocking a later graze.</summary>
        [Test]
        public void RepeatedHitsLeaveHeartsIntact()
        {
            ReachPrism(-Vector2.UnitX);
            Advance(4, fire);
            Advance(5);
            Advance(6, release);
            for (int hit = 0; hit < 4; hit++)
            {
                Advance(7, ticks: 80);
                Advance(7, new FlightCommand(run.Torso.Y < 360 ? Vector2.UnitY : -Vector2.UnitY), 3);
                Advance(7, ticks: 37);
            }
            Advance(7);
            Assert.That(run.Result.Level.HitsTaken, Is.EqualTo(4));
            Assert.That(run.Hearts, Is.EqualTo(StageEntry.Starter.Hearts));
            Assert.That(run.LessonStep, Is.EqualTo(8));
        }

        /// <summary>Miss each pickup near the right edge and recover without waiting for it to cross the screen.</summary>
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(8)]
        public void MissedPickupReturnsInTheNewLane(int step)
        {
            ReachPrism(Vector2.UnitX);
            if (step > 4) Advance(4, fire);
            if (step == 8)
            {
                Advance(5);
                Advance(6, release);
                Advance(7);
            }
            Advance(step, new FlightCommand(Vector2.UnitY), 15);
            Advance(step, ticks: 150);
            var pickup = step == 8 ? run.Records.Single().Position : run.Prism.Value;
            Assert.That(pickup.X, Is.GreaterThan(run.Torso.X));
            Assert.That(pickup.Y, Is.EqualTo(run.Torso.Y).Within(10));
            Advance(step, step == 4 ? fire : default);
            Assert.That(run.LessonStep, Is.EqualTo(step + 1));
        }

        /// <summary>Fly to one edge and complete the opening weapon exercises.</summary>
        private void ReachPrism(Vector2 direction)
        {
            run = new GardenEncounter(new GardenStageData { waves = Array.Empty<Wave>(), minimumTicks = int.MaxValue });
            run.BeginLesson();
            var move = new FlightCommand(direction);
            Advance(1, move);
            Advance(2, move, 130);
            Advance(2, fire);
            Advance(3, new FlightCommand(Vector2.Zero, bomb: true));
        }

        /// <summary>Apply a command until the exercise changes or the tick budget expires.</summary>
        private void Advance(int step, FlightCommand input = default, int ticks = 260)
        {
            Assert.That(run.LessonStep, Is.EqualTo(step));
            command = input;
            while (run.LessonStep == step && ticks-- > 0)
            {
                run.Step(this);
                run.Teach();
            }
        }
    }
}
