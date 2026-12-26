using System.Linq;
using System.Numerics;
using NUnit.Framework;

namespace SpaceGirl.Tests
{
    /// <summary>Exercises confirmed discharges through the simulation, including effects that outlive the button press.</summary>
    internal sealed class HeroineArsenalTests
    {
        private sealed class Pilot : IFlightInput
        {
            internal FlightCommand Command;

            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) => Command;
        }

        /// <summary>Starts a long enough flight to observe the end of a timed power.</summary>
        private static GardenEncounter Start(Heroine heroine, PrismKind kind, params Wave[] waves) =>
            new GardenEncounter(new GardenStageData { minimumTicks = 500, waves = waves },
                StageEntry.Practice(1, kind), heroine: heroine);

        /// <summary>Advances the same command over a bounded interval.</summary>
        private static void Fly(GardenEncounter run, int ticks, FlightCommand command = default)
        {
            var pilot = new Pilot { Command = command };
            for (int i = 0; i < ticks; i++) run.Step(pilot);
        }

        /// <summary>Models one rising edge with no held starter weapon.</summary>
        private static void Release(GardenEncounter run)
        {
            Fly(run, 1, new FlightCommand(Vector2.Zero, release: true));
            Assert.That(run.Charges, Is.Zero);
            Assert.That(run.Events.Count(e => e.Cue == Cue.PrismRelease), Is.EqualTo(1));
            Assert.That(run.Result.Level.Accuracy.Value.fireFired, Is.Zero);
        }

        /// <summary>Uses an authored hold point and suppresses enemy fire during targeting checks.</summary>
        private static Wave Target(int x, int y, bool rooted = false, int health = 60) => new Wave
        {
            id = $"target-{x}", enemy = rooted ? "VelvetSnaptrap" : "PetalPunk", speed = 600, holdX = x,
            y = y, health = health, firstVolley = 999, lifetime = 500
        };

        /// <summary>Compare ordinary fire against a saved violet charge in the same marked lane.</summary>
        [TestCase(Heroine.GlamRock)]
        [TestCase(Heroine.DiscoQueen)]
        [TestCase(Heroine.SpaceRacer)]
        public void VioletFinishAddsOneMatchPerTarget(Heroine hero)
        {
            var row = new[] { Target(520, 360), Target(685, 360), Target(850, 360) };
            foreach (var wave in row) wave.prismTarget = nameof(PrismKind.StarLance);
            var normal = Start(hero, PrismKind.StarLance, row);
            var violet = Start(hero, PrismKind.StarLance, row);
            Fly(normal, 100);
            Fly(violet, 100);
            Release(violet);
            Fly(violet, 170);
            Fly(normal, 300, new FlightCommand(Vector2.Zero, fire: true));
            Assert.That(normal.Flowers, Is.Empty);
            Assert.That(violet.Flowers, Is.Empty);
            Assert.That(violet.Score - normal.Score, Is.EqualTo(1500));
        }

        /// <summary>Fires one ranked charge and checks that the release keeps its level after the stock drops.</summary>
        private static GardenEncounter Cast(Heroine hero, PrismKind kind, int level, params Wave[] waves)
        {
            var run = Start(hero, kind, waves);
            Fly(run, 100);
            run.SetPreviewLoadout(1, kind, level, 0);
            if (kind == PrismKind.SpectrumBreak) run.SpawnPreviewVolley();
            Fly(run, 1, new FlightCommand(Vector2.Zero, release: true));
            Assert.That(run.Events.Single(e => e.Cue == Cue.PrismRelease).PrismLevel, Is.EqualTo(level));
            Assert.That(run.Charges, Is.EqualTo(level - 1));
            return run;
        }

        /// <summary>Verifies the final pulse, the delayed wave train, the lance lanes and per-seed points.</summary>
        [TestCase(1, 220, 1)]
        [TestCase(2, 360, 3)]
        [TestCase(3, 500, 0)]
        public void GlamRockLevels(int level, int radius, int lances)
        {
            var pulse = Cast(Heroine.GlamRock, PrismKind.Sunburst, level);
            while (pulse.PulseRadius < radius && pulse.Tick < 160) Fly(pulse, 1);
            Assert.That(pulse.PulseRadius, Is.EqualTo(radius));
            Fly(pulse, 1);
            Assert.That(pulse.PulseRadius, Is.Zero);
            var wave = Cast(Heroine.GlamRock, PrismKind.Groundwave, level);
            Fly(wave, 30);
            Assert.That(wave.Shots.Count, Is.EqualTo(level));
            var violet = Cast(Heroine.GlamRock, PrismKind.StarLance, level, Target(540, 350), Target(780, 350));
            Assert.That(violet.Shots.Count, Is.EqualTo(lances));
            Assert.That(violet.Powers.Count, Is.EqualTo(level == 3 ? 1 : 0));
            Fly(violet, 90);
            Assert.That(violet.Flowers, Is.Empty);
            Assert.That(violet.Powers, Is.Empty);
            Assert.That(Cast(Heroine.GlamRock, PrismKind.SpectrumBreak, level).Score, Is.EqualTo(100 * level));
        }

        /// <summary>Measures orbit, multi-target attacks and how many stars reach a stationary pilot.</summary>
        [TestCase(1, 3, 4, 5, 100)]
        [TestCase(2, 5, 6, 7, 800)]
        [TestCase(3, 7, 8, 9, 1500)]
        public void DiscoQueenLevels(int level, int shields, int roots, int links, int score)
        {
            const Heroine hero = Heroine.DiscoQueen;
            Assert.That(Cast(hero, PrismKind.Sunburst, level).Powers.Count, Is.EqualTo(shields));
            var ground = Enumerable.Range(0, 8).Select(i => Target(480 + i * 100, 648, true)).ToArray();
            var air = Enumerable.Range(0, 9).Select(i => Target(460 + i * 95, 350)).ToArray();
            Assert.That(Cast(hero, PrismKind.Groundwave, level, ground).Flowers.Count, Is.EqualTo(8 - roots));
            Assert.That(Cast(hero, PrismKind.StarLance, level, air).Flowers.Count, Is.EqualTo(9 - links));
            var stars = Cast(hero, PrismKind.SpectrumBreak, level);
            Fly(stars, 110);
            Assert.That(stars.Score, Is.EqualTo(score));
        }

        /// <summary>Counts shield panels, drilled roots and laser lanes and measures post-clear shot speed.</summary>
        [TestCase(1, .35f)]
        [TestCase(2, .20f)]
        [TestCase(3, .05f)]
        public void SpaceRacerLevels(int level, float rate)
        {
            const Heroine hero = Heroine.SpaceRacer;
            Assert.That(Cast(hero, PrismKind.Sunburst, level).Powers.Count, Is.EqualTo(level));
            var drill = Cast(hero, PrismKind.Groundwave, level, Target(500, 648, true, 140),
                Target(720, 648, true, 140), Target(970, 648, true, 140));
            Fly(drill, 28);
            Assert.That(drill.Flowers.Count, Is.EqualTo(3 - level));
            var lines = Cast(hero, PrismKind.StarLance, level);
            Assert.That(lines.Powers.Any(p => p.Start.Y == lines.Torso.Y - 10), Is.True);
            Assert.That(lines.Powers.Select(p => p.Start.Y).Distinct().Count(), Is.EqualTo(level));
            var warp = Cast(hero, PrismKind.SpectrumBreak, level);
            warp.SpawnPreviewVolley();
            var seed = warp.Shots[0];
            var start = seed.Position;
            Fly(warp, 1);
            Assert.That(Vector2.Distance(seed.Position, start), Is.EqualTo(135 * rate / 60).Within(.001f));
        }

        /// <summary>Amber interception follows the moving torso and expires after two and a half seconds.</summary>
        [TestCase(Heroine.SpaceRacer, 1)]
        [TestCase(Heroine.DiscoQueen, 3)]
        public void ShieldsFollowAndExpire(Heroine heroine, int count)
        {
            var run = Start(heroine, PrismKind.Sunburst);
            run.SpawnPreviewVolley();
            Release(run);
            Fly(run, 30);
            Assert.That(run.Powers.Count, Is.EqualTo(count));
            Assert.That(run.Shots.Count, Is.InRange(1, 9));
            Fly(run, 10, new FlightCommand(-Vector2.UnitY));
            Assert.That(run.Powers.Count, Is.EqualTo(count));
            foreach (var shield in run.Powers)
                Assert.That(Vector2.Distance(run.Torso, shield.Start), Is.EqualTo(count == 1 ? 64 : 58).Within(.01f));
            Fly(run, 115);
            Assert.That(run.Powers, Is.Empty);
        }

        /// <summary>Cyan targets multiple roots on Disco and repeatedly strikes only the nearest on Racer.</summary>
        [TestCase(Heroine.DiscoQueen)]
        [TestCase(Heroine.SpaceRacer)]
        public void GroundTargeting(Heroine heroine)
        {
            bool disco = heroine == Heroine.DiscoQueen;
            var run = Start(heroine, PrismKind.Groundwave, Target(490, 620, true, disco ? 60 : 130),
                Target(750, 620, true), Target(630, 350));
            Fly(run, 100);
            Release(run);
            Assert.That(run.Flowers.Count, Is.EqualTo(disco ? 1 : 3));
            Fly(run, 40);
            Assert.That(run.Flowers.Count, Is.EqualTo(disco ? 1 : 2));
            Assert.That(run.Flowers.Any(f => f.Position.X == 490), Is.False);
            Assert.That(run.Flowers.Single(f => !f.Rooted).Position.X, Is.EqualTo(630));
        }

        /// <summary>A nearer battery below the playfield cannot take a strike from a visible one.</summary>
        [TestCase(Heroine.DiscoQueen)]
        [TestCase(Heroine.SpaceRacer)]
        public void GroundTargetingSkipsHiddenBatteries(Heroine heroine)
        {
            var hidden = Target(490, 810, true, 30);
            var run = Start(heroine, PrismKind.Groundwave, hidden, Target(900, 620, true, 30));
            Fly(run, 100);
            Release(run);
            Assert.That(run.Flowers.Select(f => f.Position.Y), Is.EqualTo(new[] { (float)hidden.y }));
        }

        /// <summary>Chain Flash skips roots and Laser Line tracks only the first enemy in the firing lane.</summary>
        [TestCase(Heroine.DiscoQueen)]
        [TestCase(Heroine.SpaceRacer)]
        public void AirTargeting(Heroine heroine)
        {
            bool disco = heroine == Heroine.DiscoQueen;
            var run = Start(heroine, PrismKind.StarLance, Target(540, 350, false, disco ? 60 : 135),
                Target(700, 350), Target(820, 215), Target(620, 620, true));
            Fly(run, 100);
            Release(run);
            Assert.That(run.Powers.Count, Is.EqualTo(disco ? 3 : 1));
            Assert.That(run.Flowers.Count, Is.EqualTo(disco ? 1 : 4));
            Fly(run, 65);
            Assert.That(run.Powers, Is.Empty);
            Assert.That(run.Flowers.Count, Is.EqualTo(disco ? 1 : 3));
            Assert.That(run.Flowers.Any(f => f.Position.X == 540), Is.False);
            Assert.That(run.Flowers.Count(f => f.Rooted), Is.EqualTo(1));
        }

        /// <summary>Disco's emergency clear creates rewards that score only on contact.</summary>
        [Test]
        public void BonusStarsRequireCollection()
        {
            var run = Start(Heroine.DiscoQueen, PrismKind.SpectrumBreak);
            run.SpawnPreviewVolley();
            Release(run);
            Assert.That(run.Shots, Is.Empty);
            Assert.That(run.Powers.Count(p => p.Star), Is.EqualTo(10));
            Assert.That(run.Score, Is.Zero);
            Fly(run, 105);
            Assert.That(run.Score, Is.EqualTo(100));
            Fly(run, 110);
            Assert.That(run.Powers, Is.Empty);
        }

        /// <summary>Racer clears current shots and restores normal speed for subsequent shots when the timer ends.</summary>
        [Test]
        public void TimeWarpIsTemporary()
        {
            var run = Start(Heroine.SpaceRacer, PrismKind.SpectrumBreak);
            run.SpawnPreviewVolley();
            Release(run);
            Assert.That(run.Shots, Is.Empty);
            run.SpawnPreviewVolley();
            var seed = run.Shots[1];
            var start = seed.Position;
            Fly(run, 1);
            Assert.That(Vector2.Distance(seed.Position, start), Is.EqualTo(135f * .35f / 60).Within(.001f));
            Fly(run, 149);
            start = seed.Position;
            Fly(run, 1);
            Assert.That(Vector2.Distance(seed.Position, start), Is.EqualTo(135f / 60).Within(.001f));
        }

        /// <summary>The first burst creates a Prism, then its later rounds change the face just once.</summary>
        [Test]
        public void TwinBurstCyclesOnceAcrossTicks()
        {
            var wave = Target(600, 350, health: 6);
            wave.prism = true;
            var run = Start(Heroine.SpaceRacer, PrismKind.Power, wave);
            run.SetPreviewLoadout(3, null, 0, 0);
            Fly(run, 80);
            Fly(run, 1, new FlightCommand(Vector2.Zero, fire: true));
            Fly(run, 60);
            Assert.That(run.PrismColor, Is.EqualTo(PrismKind.Sunburst));
            var stats = run.Result.Level.Accuracy.Value;
            Assert.That((stats.fireFired, stats.fireHits), Is.EqualTo((1L, 1L)));
        }

        /// <summary>Retains the selected heroine in current saves and assigns the original kit to pre-album entrances.</summary>
        [TestCase(Heroine.GlamRock)]
        [TestCase(Heroine.DiscoQueen)]
        [TestCase(Heroine.SpaceRacer)]
        public void CheckpointAlbum(Heroine heroine)
        {
            var run = Start(heroine, PrismKind.StarLance);
            var save = run.Result.Exit.Checkpoint("chrome-canyon");
            Assert.That(StageEntry.TryRestore(save, out var entry), Is.True);
            Assert.That(entry.Heroine, Is.EqualTo(heroine));
            Assert.That(new GardenEncounter(new GardenStageData(), entry).Heroine, Is.EqualTo(heroine));
            save.heroine = "unknown";
            Assert.That(StageEntry.TryRestore(save, out _), Is.False);
            save.version = 4;
            save.heroine = null;
            Assert.That(StageEntry.TryRestore(save, out entry), Is.True);
            Assert.That(entry.Heroine, Is.EqualTo(Heroine.GlamRock));
        }
    }
}
