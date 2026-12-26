using System.IO;
using System.Linq;
using System.Numerics;
using NUnit.Framework;

namespace SpaceGirl.Tests
{
    internal sealed class ShortGardenTests
    {
        private sealed class Pilot : IFlightInput
        {
            internal FlightCommand Command;

            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) => Command;
        }

        /// <summary>Checks speed and a single trigger at all Power tiers, including the committed burst after release.</summary>
        [TestCase(Heroine.GlamRock, 430, 1, 2, 3)]
        [TestCase(Heroine.DiscoQueen, 355, 3, 5, 7)]
        [TestCase(Heroine.SpaceRacer, 505, 3, 4, 8)]
        public void MovementAndVolley(Heroine heroine, int speed, int normal, int upgraded, int maximum)
        {
            foreach (int power in new[] { 1, 2, 3 })
            {
                var run = new GardenEncounter(new GardenStageData { minimumTicks = 100 },
                    StageEntry.Practice(power, PrismKind.Power), heroine: heroine);
                var pilot = new Pilot { Command = new FlightCommand(Vector2.UnitX, fire: true) };
                run.Step(pilot);
                Assert.That(run.Torso.X, Is.EqualTo(220 + speed / 60f).Within(.001));
                Assert.That(run.Shots.Count, Is.EqualTo(heroine == Heroine.SpaceRacer ? (power == 3 ? 2 : 1) :
                    power == 3 ? maximum : power == 1 ? normal : upgraded));
                pilot.Command = default;
                while (run.Tick < 12) run.Step(pilot);
                Assert.That(run.Shots.Count, Is.EqualTo(power == 3 ? maximum : power == 1 ? normal : upgraded));
                Assert.That(run.Result.Level.Accuracy.Value.fireFired, Is.EqualTo(1));
                if (heroine == Heroine.DiscoQueen)
                    Assert.That(run.Shots.Select(s => s.Velocity.Y).Distinct().Count(), Is.EqualTo(run.Shots.Count));
            }
        }

        /// <summary>Checks the vertical drop, forward arc and two diminishing rebounds.</summary>
        [TestCase(Heroine.GlamRock, 1)]
        [TestCase(Heroine.DiscoQueen, 3)]
        [TestCase(Heroine.SpaceRacer, 1)]
        public void BombTrajectory(Heroine heroine, int expectedLandings)
        {
            const int duration = 200;
            var run = new GardenEncounter(new GardenStageData { minimumTicks = duration }, StageEntry.Starter, heroine: heroine);
            var pilot = new Pilot { Command = new FlightCommand(Vector2.Zero, bomb: true) };
            run.Step(pilot);
            float forward = run.Shots.Single().Velocity.X;
            if (heroine == Heroine.SpaceRacer) Assert.That(forward, Is.Zero);
            else Assert.That(forward, Is.Positive);
            pilot.Command = default;
            int landings = 0;
            float lastRise = float.PositiveInfinity;
            for (int step = 1; step < duration && !run.Cleared; step++)
            {
                run.Step(pilot);
                foreach (var evt in run.Events)
                {
                    if (evt.Cue != Cue.Land) continue;
                    landings++;
                    if (landings >= expectedLandings) continue;
                    float rise = -run.Shots.Single().Velocity.Y;
                    Assert.That(rise, Is.Positive.And.LessThan(lastRise));
                    lastRise = rise;
                }
            }
            Assert.That(run.Cleared, Is.True);
            Assert.That(landings, Is.EqualTo(expectedLandings));
            Assert.That(run.Result.Level.Accuracy.Value.bombsFired, Is.EqualTo(1));
        }

        /// <summary>Plays the authored six waves with and without collecting the fixed green pickup.</summary>
        [TestCase(Heroine.GlamRock)]
        [TestCase(Heroine.DiscoQueen)]
        [TestCase(Heroine.SpaceRacer)]
        public void SixWaves(Heroine heroine)
        {
            var stage = UnityEngine.JsonUtility.FromJson<GardenStageData>(
                File.ReadAllText("Assets/_Game/Levels/MidnightGarden/MidnightGarden.json"));
            foreach (bool collect in new[] { true, false })
            {
                var run = new GardenEncounter(stage, StageEntry.Starter, heroine: heroine);
                var pilot = new Pilot();
                while (run.Tick < 2400 && run.Hearts > 0 && !run.Cleared)
                {
                    float lane = run.Tick < (collect ? 480 : 210) ? 360 : run.Tick < 705 ? 220 :
                        run.Tick < 915 ? 450 : run.Tick < 1090 ? 250 : 360;
                    var movement = System.Math.Abs(run.Torso.Y - lane) > 5 ?
                        Vector2.UnitY * System.Math.Sign(lane - run.Torso.Y) : Vector2.Zero;
                    pilot.Command = new FlightCommand(movement, fire: true, bomb: true);
                    run.Step(pilot);
                }
                Assert.That(run.Power, Is.EqualTo(collect ? 2 : 1));
                Assert.That(run.Cleared, Is.True, $"Stopped at {run.Tick} with {run.Hearts} hearts");
                Assert.That(run.Result.Level.Accuracy.Value.bombHits, Is.Positive);
            }
        }
    }
}
