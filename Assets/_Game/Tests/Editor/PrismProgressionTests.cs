using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;

namespace SpaceGirl.Tests
{
    /// <summary>Uses ordinary tick commands to exercise Prism decisions in the Garden playfield.</summary>
    internal sealed class PrismProgressionTests
    {
        private sealed class Route : IFlightInput
        {
            private readonly Func<int, FlightCommand> command;

            /// <summary>Binds a scripted command sequence to the normal flight input contract.</summary>
            internal Route(Func<int, FlightCommand> command) => this.command = command;

            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) => command(tick);
        }

        /// <summary>Counts three damaging Power 3 bolts as one hit, a missed volley as zero, and a blocked repeat as no shot.</summary>
        [Test]
        public void SpreadAccuracyCountsEachDischargeOnce()
        {
            var run = new GardenEncounter(Stage(
                AccuracyTarget(100, 420, 350), AccuracyTarget(100, 420, 323), AccuracyTarget(100, 420, 377)),
                StageEntry.Practice(3, PrismKind.Power));
            var route = new Route(t => new FlightCommand(Vector2.Zero, fire: t < 2 || t == 200));
            while (run.Tick < 260 && !run.Cleared) run.Step(route);
            Assert.That(run.Cleared, Is.True);
            Assert.That(run.Result.Level.EnemiesDefeated, Is.EqualTo(3));
            var accuracy = run.Result.Level.Accuracy.Value;
            Assert.That((accuracy.fireFired, accuracy.fireHits, accuracy.bombsFired), Is.EqualTo((2L, 1L, 0L)));
        }

        /// <summary>Counts a bomb splash against both grounded targets once and treats an empty landing as a miss.</summary>
        [Test]
        public void BombAccuracyCountsSplashOnceAndKeepsMissedLanding()
        {
            var run = new GardenEncounter(Stage(AccuracyTarget(100, 640, 660, true), AccuracyTarget(100, 650, 640, true)));
            var route = new Route(t => new FlightCommand(Vector2.Zero, bomb: t < 2 || t == 200));
            int landings = 0;
            while (run.Tick < 270 && !run.Cleared)
            {
                run.Step(route);
                landings += run.Events.Count(evt => evt.Cue == Cue.Land);
            }
            Assert.That(run.Cleared, Is.True);
            Assert.That(landings, Is.EqualTo(2));
            Assert.That(run.Result.Level.EnemiesDefeated, Is.EqualTo(2));
            var accuracy = run.Result.Level.Accuracy.Value;
            Assert.That((accuracy.bombsFired, accuracy.bombHits, accuracy.fireFired), Is.EqualTo((2L, 1L, 0L)));
        }

        /// <summary>Checks that a kitten can defeat a target the player's only Fire discharge misses.</summary>
        [Test]
        public void KittenKillDoesNotCountAsAForwardHit()
        {
            var checkpoint = StageEntry.Starter.Checkpoint("midnight-garden");
            checkpoint.kittens = 1;
            Assert.That(StageEntry.TryRestore(checkpoint, out var entry), Is.True);
            var run = new GardenEncounter(Stage(AccuracyTarget(0, 400, 380)), entry);
            var route = new Route(t => new FlightCommand(Vector2.Zero, fire: t == 0));
            while (run.Tick < 100 && !run.Cleared) run.Step(route);
            Assert.That(run.Cleared, Is.True);
            Assert.That(run.Result.Level.EnemiesDefeated, Is.EqualTo(1));
            var accuracy = run.Result.Level.Accuracy.Value;
            Assert.That((accuracy.fireFired, accuracy.fireHits, accuracy.bombsFired), Is.EqualTo((1L, 0L, 0L)));
        }

        /// <summary>Collects two fixed green drops and checks the center and spread bolts at maximum Power.</summary>
        [Test]
        public void TwoLockedGreenDropsReachPowerThreeWithAThreeBoltMuzzle()
        {
            var run = new GardenEncounter(Stage(
                PrizeWave(0, true), PrizeWave(650, true), QuietWave(1400)));
            var route = new Route(t => new FlightCommand(Vector2.Zero,
                fire: !run.Prism.HasValue && run.Power < 3));
            while (run.Tick < 1600 && run.Power < 3 && run.Hearts > 0) run.Step(route);
            Assert.That(run.Power, Is.EqualTo(3));
            Assert.That(run.Feats.maxPower && run.Feats.prismMask == 1, Is.True);
            bool fired = false;
            for (int i = 0; i < 20 && !fired; i++)
            {
                run.Step(new Route(t => new FlightCommand(Vector2.Zero, fire: true)));
                fired = run.Events.Any(e => e.Cue == Cue.Fire);
            }
            Assert.That(fired, Is.True);
            var muzzle = run.Shots.Where(s => s.Kind == ShotKind.Bolt && s.Position.X < run.Torso.X + 80).ToArray();
            Assert.That(muzzle.Length, Is.EqualTo(3));
            Assert.That(muzzle.Count(s => s.Velocity.Y == 0), Is.EqualTo(1));
            Assert.That(muzzle.Count(s => s.Velocity.Y != 0), Is.EqualTo(2));
        }

        /// <summary>Flies through locked drops to check stacking, the cap, green independence and replacement.</summary>
        [Test]
        public void MatchingPrismsStackUntilAnotherSpecialReplacesThem()
        {
            var colors = new[] { "Sunburst", "Sunburst", "Power", "Sunburst", "Sunburst", "StarLance" };
            var waves = colors.Select((color, i) =>
            {
                var wave = PrizeWave(i * 100, true);
                wave.startX = wave.holdX = 405;
                wave.health = 4;
                wave.prismColor = color;
                return wave;
            }).Append(QuietWave(900)).ToArray();
            var run = new GardenEncounter(Stage(waves));
            var route = new Route(t => new FlightCommand(Vector2.Zero, fire: t % 100 == 0));
            foreach (var (expected, capped) in new[] { (1, false), (2, false), (2, false), (3, false), (3, true), (1, false) })
            {
                int end = run.Tick + 100;
                bool? atCap = null;
                while (run.Tick < end)
                {
                    run.Step(route);
                    foreach (var evt in run.Events)
                        if (evt.Cue == Cue.Power) atCap = evt.AtCap;
                }
                Assert.That(atCap, Is.EqualTo(capped));
                Assert.That(run.Charges, Is.EqualTo(expected));
            }
            Assert.That(run.ChargeKind, Is.EqualTo(PrismKind.StarLance));
            Assert.That(run.Power, Is.EqualTo(2));
        }

        /// <summary>Collects the requested face and checks that one release spends the charge at the moving muzzle.</summary>
        [TestCase(PrismKind.Sunburst)]
        [TestCase(PrismKind.Groundwave)]
        [TestCase(PrismKind.StarLance)]
        [TestCase(PrismKind.SpectrumBreak)]
        public void PickupStoresAVisibleChargeAndReleaseSpendsOne(PrismKind target)
        {
            var wave = PrizeWave(0, false);
            if (target == PrismKind.SpectrumBreak) wave.prismColor = target.ToString();
            var run = new GardenEncounter(Stage(wave, QuietWave(900)));
            var route = new Route(t => new FlightCommand(Vector2.Zero,
                fire: !run.Prism.HasValue || run.Prism.Value.X < 410 &&
                    run.Prism.Value.X > 285 &&
                    (target == PrismKind.SpectrumBreak || run.PrismColor != target)));
            bool cycledBlack = false;
            while (run.Tick < 1000 && run.Charges == 0 && run.Hearts > 0)
            {
                run.Step(route);
                cycledBlack |= run.Events.Any(e => e.Cue == Cue.PrismCycle && target == PrismKind.SpectrumBreak);
            }
            Assert.That(run.ChargeKind, Is.EqualTo(target));
            Assert.That(run.Charges, Is.EqualTo(1));
            Assert.That(cycledBlack, Is.False);
            Assert.That(run.Feats.usedSpecial, Is.False);
            var before = run.Torso;
            run.Step(new Route(t => new FlightCommand(Vector2.UnitY, release: true)));
            Assert.That(run.Charges, Is.Zero);
            Assert.That(run.Feats.usedSpecial, Is.True);
            Assert.That(run.Feats.prismMask, Is.EqualTo(1 << (int)target));
            var release = run.Events.Single(e => e.Cue == Cue.PrismRelease && e.Source == target.ToString());
            Assert.That(Vector2.Distance(release.Position, run.Torso + new Vector2(50, -10)),
                Is.LessThan(.001f));
            if (target == PrismKind.Groundwave)
                Assert.That(run.Shots.Any(s => s.Kind == ShotKind.Groundwave && s.Position.Y == GardenEncounter.Ground &&
                    Math.Abs(s.Position.X - (run.Torso.X + 50 + 620f / 60)) < .01f), Is.True);
            if (target == PrismKind.StarLance)
                Assert.That(run.Shots.Any(s => s.Kind == ShotKind.Lance &&
                    Math.Abs(s.Position.Y - (before.Y - 10 + 430f / 60)) < .01f &&
                    Math.Abs(s.Position.X - (run.Torso.X + 50 + 1000f / 60)) < .01f), Is.True);
        }

        /// <summary>Checks forward-fire origins against the torso on both sides of a steering reversal.</summary>
        [Test]
        public void FireOriginFollowsTheTorsoThroughAReversal()
        {
            var run = new GardenEncounter(Stage(QuietWave(1000)));
            var origins = new System.Collections.Generic.List<Vector2>();
            for (int tick = 0; tick < 28; tick++)
            {
                run.Step(new Route(t => new FlightCommand(t < 12 ? Vector2.UnitX :
                    t < 24 ? -Vector2.UnitX : Vector2.Zero, fire: t < 27)));
                foreach (var evt in run.Events.Where(e => e.Cue == Cue.Fire))
                {
                    Assert.That(Vector2.Distance(evt.Position, run.Torso + new Vector2(50, -10)),
                        Is.LessThan(.001f));
                    origins.Add(evt.Position);
                }
            }
            Assert.That(origins.Count, Is.EqualTo(3));
            Assert.That(origins[1].X, Is.GreaterThan(origins[0].X));
            Assert.That(origins[2].X, Is.LessThan(origins[1].X));
        }

        /// <summary>Checks each repeated ground bomb against the hand position on its firing tick.</summary>
        [Test]
        public void RepeatingBombResamplesTheMovingHandAfterAReversal()
        {
            var run = new GardenEncounter(Stage(QuietWave(1000)));
            var origins = new System.Collections.Generic.List<Vector2>();
            for (int tick = 0; tick < 85; tick++)
            {
                run.Step(new Route(t => new FlightCommand(t < 30 ? Vector2.UnitX :
                    t < 60 ? -Vector2.UnitX : Vector2.UnitX, bomb: true)));
                foreach (var evt in run.Events.Where(e => e.Cue == Cue.Bomb))
                {
                    Assert.That(Vector2.Distance(evt.Position, run.Torso + new Vector2(50, -10)),
                        Is.LessThan(.001f));
                    origins.Add(evt.Position);
                }
            }
            Assert.That(origins.Count, Is.EqualTo(4));
            Assert.That(origins[1].X, Is.GreaterThan(origins[0].X));
            Assert.That(origins[2].X, Is.LessThan(origins[1].X));
            Assert.That(origins[3].X, Is.GreaterThan(origins[2].X));
        }

        /// <summary>Verifies a charge destroys its intended enemy and awards that enemy’s score.</summary>
        [TestCase(PrismKind.Groundwave, "VelvetSnaptrap", 621, 250)]
        [TestCase(PrismKind.StarLance, "PetalPunk", 360, 100)]
        public void OffensiveChargesDestroyTheirIntendedTargets(PrismKind kind,
            string enemy, int y, int award)
        {
            var target = TargetWave(enemy, y);
            var run = Acquire(kind, target);
            var accuracy = run.Result.Level.Accuracy;
            run.Step(new Route(t => new FlightCommand(Vector2.Zero, release: true)));
            bool destroyed = run.Events.Any(e => e.Cue == Cue.Burst && e.Source == target.id);
            while (!destroyed && run.Tick < 610 && run.Hearts > 0)
            {
                run.Step(new Route(t => default));
                destroyed = run.Events.Any(e => e.Cue == Cue.Burst && e.Source == target.id);
            }
            Assert.That(destroyed, Is.True);
            Assert.That(run.Score, Is.GreaterThanOrEqualTo(100 + award));
            Assert.That(run.Result.Level.Accuracy, Is.EqualTo(accuracy));
        }

        /// <summary>Checks that Spectrum Break removes hostile seeds and awards the per-seed score.</summary>
        [Test]
        public void SpectrumBreakScoresOnlyForClearedHostileSeeds()
        {
            var run = Acquire(PrismKind.SpectrumBreak, TargetWave("PetalPunk", 360));
            int seeds = run.Shots.Count(s => s.Kind == ShotKind.Seed);
            Assert.That(seeds, Is.GreaterThan(0));
            int score = run.Score;
            run.Step(new Route(t => new FlightCommand(Vector2.Zero, release: true)));
            Assert.That(run.Score - score, Is.EqualTo(seeds * GardenTuning.SpectrumBulletScore));
            Assert.That(run.Shots.Any(s => s.Kind == ShotKind.Seed), Is.False);
        }

        /// <summary>The rendered ring reports the radius resolved on this tick, including the final sweep.</summary>
        [Test]
        public void SunburstShowsTheResolvedRadius()
        {
            var run = new GardenEncounter(Stage(QuietWave(1200)), StageEntry.Practice(1, PrismKind.Sunburst));
            var route = new Route(t => new FlightCommand(Vector2.Zero, release: t == 0));
            run.Step(route);
            Assert.That(run.PulseRadius, Is.EqualTo(GardenTuning.SunburstStartRadius));
            int radius = GardenTuning.SunburstStartRadius;
            while (radius < GardenTuning.SunburstMaxRadius)
            {
                run.Step(route);
                radius = Math.Min(radius + GardenTuning.SunburstGrowth, GardenTuning.SunburstMaxRadius);
                Assert.That(run.PulseRadius, Is.EqualTo(radius));
            }
            run.Step(route);
            Assert.That(run.PulseRadius, Is.Zero);
        }

        /// <summary>Tracks a nearby seed and checks that the expanding Sunburst clears it before damage.</summary>
        [Test]
        public void SunburstClearsAThreatInsideItsExpandingRadius()
        {
            var run = Acquire(PrismKind.Sunburst, TargetWave("PetalPunk", 360));
            IShotView threatened = null;
            while (run.Tick < 780 && threatened == null && run.Hearts == 3)
            {
                threatened = run.Shots.FirstOrDefault(s => s.Kind == ShotKind.Seed &&
                    Vector2.Distance(s.Position, run.Torso + new Vector2(50, -10)) < 180);
                if (threatened == null) run.Step(new Route(t => default));
            }
            Assert.That(threatened, Is.Not.Null);
            run.Step(new Route(t => new FlightCommand(Vector2.Zero, release: true)));
            for (int i = 0; i < 20; i++) run.Step(new Route(t => default));
            Assert.That(run.Shots.Contains(threatened), Is.False);
            Assert.That(run.Hearts, Is.EqualTo(3));
        }

        /// <summary>Flies a scripted pickup route and returns the live encounter with the requested charge.</summary>
        private static GardenEncounter Acquire(PrismKind kind, Wave target)
        {
            var prize = PrizeWave(0, false);
            if (kind == PrismKind.SpectrumBreak) prize.prismColor = kind.ToString();
            var run = new GardenEncounter(Stage(prize, target, QuietWave(1200)));
            var route = new Route(t => new FlightCommand(Vector2.Zero,
                fire: !run.Prism.HasValue || run.Prism.Value.X < 410 &&
                    run.Prism.Value.X > 285 &&
                    (kind == PrismKind.SpectrumBreak || run.PrismColor != kind)));
            while (run.Tick < 900 && run.Charges == 0 && run.Hearts > 0) run.Step(route);
            Assert.That(run.ChargeKind, Is.EqualTo(kind));
            return run;
        }

        /// <summary>Defines a projectile target with the vertical position and attack cadence used by charge tests.</summary>
        private static Wave TargetWave(string enemy, int y) => new Wave
        {
            id = "charge-target",
            tick = 250,
            enemy = enemy,
            attack = "aimed",
            y = y,
            speed = 100,
            firstVolley = 100,
            repeat = 140,
            lifetime = 800
        };

        /// <summary>Creates a seeded encounter from the supplied waves in timeline order.</summary>
        private static GardenStageData Stage(params Wave[] waves) => new GardenStageData { seed = 1971, waves = waves };

        /// <summary>Provides a one-hit target that enters quickly and waits at a fixed location during an accuracy test.</summary>
        private static Wave AccuracyTarget(int tick, int x, int y, bool rooted = false) => new Wave
        {
            id = $"accuracy-{x}-{y}",
            enemy = rooted ? "VelvetSnaptrap" : "PetalPunk",
            tick = tick, holdX = x, y = y, speed = 600, health = 4, rooted = rooted,
            firstVolley = 999, repeat = 999, lifetime = 500
        };

        /// <summary>Defines a Prism-bearing flower that can be defeated before its first attack.</summary>
        private static Wave PrizeWave(int tick, bool locked) => new Wave
        {
            id = "prism-" + tick,
            tick = tick,
            enemy = "PetalPunk",
            attack = "aimed",
            y = 360,
            speed = 142,
            firstVolley = 999,
            repeat = 999,
            lifetime = 610,
            prism = true,
            prismLocked = locked
        };

        /// <summary>Schedules a late flower to keep the encounter active while the Prism is exercised.</summary>
        private static Wave QuietWave(int tick) => new Wave
        {
            id = "quiet-guard",
            tick = tick,
            enemy = "PetalPunk",
            attack = "aimed",
            y = 600,
            speed = 130,
            firstVolley = 999,
            repeat = 999,
            lifetime = 600
        };
    }
}
