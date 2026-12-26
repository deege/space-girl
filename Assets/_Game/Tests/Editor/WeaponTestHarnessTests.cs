using System.Linq;
using System.Numerics;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace SpaceGirl.Tests
{
    internal sealed class WeaponTestHarnessTests
    {
        /// <summary>Checks that the independent scene has the real controls and Garden art assigned without including Boot.</summary>
        [Test]
        public void WeaponTestSceneIsWiredAndOutsideCampaignBuild()
        {
            Assert.That(EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == WeaponTestHarness.ScenePath), Is.False);
            var scene = EditorSceneManager.OpenPreviewScene(WeaponTestHarness.ScenePath);
            try
            {
                var root = scene.GetRootGameObjects().Single();
                Assert.That(root.GetComponent<GardenGame>(), Is.Null);
                var preview = new SerializedObject(root.GetComponent<WeaponTestHarness>());
                Assert.That(preview.FindProperty("controls").objectReferenceValue, Is.Not.Null);
                Assert.That(preview.FindProperty("backdrop").objectReferenceValue, Is.Not.Null);
                var records = (ShortGardenArt)preview.FindProperty("records").objectReferenceValue;
                Assert.That(records, Is.Not.Null);
                Assert.That(records.attacks, Is.Not.Null);
                var sheet = (UnityEngine.Texture2D)preview.FindProperty("art.combatFX").objectReferenceValue;
                Assert.That((sheet.width, sheet.height), Is.EqualTo((1152, 1536)));
                Assert.That(preview.FindProperty("art.bolt").objectReferenceValue, Is.Not.Null);
                Assert.That(preview.FindProperty("art.kitten").objectReferenceValue, Is.Not.Null);
                var kittens = (UnityEngine.Texture2D)preview.FindProperty("art.kittenFlight").objectReferenceValue;
                Assert.That((kittens.width, kittens.height), Is.EqualTo((1152, 288)));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        /// <summary>Changes the next live volley while preserving the first bolt and moving the current kitten emitters.</summary>
        [Test]
        public void SwitchingPowerAndKittensKeepsProjectilesInFlight()
        {
            var run = WeaponTestHarness.OpenRange();
            run.Step(new Input(new FlightCommand(Vector2.Zero, fire: true)));
            var original = run.Shots.Single(shot => shot.Kind == ShotKind.Bolt);
            run.SetPreviewLoadout(3, null, 0, 3);
            var east = new Input(new FlightCommand(Vector2.UnitX));
            while (run.Tick < GardenTuning.FireCadence) run.Step(east);
            run.Step(new Input(new FlightCommand(-Vector2.UnitX, fire: true, bomb: true)));
            Assert.That(run.Shots, Does.Contain(original));
            Assert.That(run.Shots.Count(shot => shot.Kind == ShotKind.Bolt), Is.EqualTo(4));
            Assert.That(run.Shots.Count(shot => shot.Kind == ShotKind.Bomb), Is.EqualTo(1));
            var support = run.Shots.Where(shot => shot.Kind == ShotKind.KittenBolt).ToArray();
            Assert.That(support.Length, Is.EqualTo(3));
            for (int index = 0; index < support.Length; index++)
                Assert.That(Vector2.Distance(support[index].Position - support[index].Velocity / GardenTuning.Hz,
                    run.KittenPosition(index)), Is.LessThan(.001f));
        }

        /// <summary>Spends one of two preview charges and checks each effect and the remaining loadout.</summary>
        [TestCase(PrismKind.Sunburst)]
        [TestCase(PrismKind.Groundwave)]
        [TestCase(PrismKind.StarLance)]
        [TestCase(PrismKind.SpectrumBreak)]
        public void ArmedChargeRunsItsNormalEffect(PrismKind kind)
        {
            var run = WeaponTestHarness.OpenRange();
            run.SetPreviewLoadout(2, kind, 2, 1);
            run.SpawnPreviewVolley();
            run.Step(new Input(new FlightCommand(Vector2.Zero, release: true)));
            Assert.That(run.Charges, Is.EqualTo(1));
            Assert.That(run.Events.Single(cue => cue.Cue == Cue.PrismRelease).Source, Is.EqualTo(kind.ToString()));
            Assert.That(run.Power, Is.EqualTo(2));
            Assert.That(run.Kittens, Is.EqualTo(1));
            switch (kind)
            {
                case PrismKind.Sunburst:
                    Assert.That(run.PulseRadius, Is.Positive);
                    while (run.Tick < 16) run.Step(new Input(default));
                    Assert.That(run.Shots.Count(shot => shot.Kind == ShotKind.Seed), Is.InRange(1, 9));
                    break;
                case PrismKind.Groundwave:
                    var wave = run.Shots.Single(shot => shot.Kind == ShotKind.Groundwave);
                    Assert.That(wave.Position.Y, Is.EqualTo(GardenEncounter.Ground));
                    while (run.Tick <= GardenTuning.GroundwaveCadence) run.Step(new Input(default));
                    var second = run.Shots.Last(shot => shot.Kind == ShotKind.Groundwave);
                    Assert.That(second.TravelTicks, Is.EqualTo(1));
                    Assert.That(wave.TravelTicks - second.TravelTicks, Is.EqualTo(GardenTuning.GroundwaveCadence));
                    break;
                case PrismKind.StarLance:
                    Assert.That(run.Shots.Count(shot => shot.Kind == ShotKind.Lance), Is.EqualTo(3));
                    break;
                case PrismKind.SpectrumBreak:
                    Assert.That(run.Shots, Is.Empty);
                    Assert.That(run.Score, Is.EqualTo(20 * GardenTuning.SpectrumBulletScore));
                    break;
            }
        }

        private sealed class Input : IFlightInput
        {
            private readonly FlightCommand command;

            /// <summary>Captures the normal gameplay command to use on the next simulation ticks.</summary>
            internal Input(FlightCommand command) => this.command = command;

            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick) => command;
        }
    }
}
