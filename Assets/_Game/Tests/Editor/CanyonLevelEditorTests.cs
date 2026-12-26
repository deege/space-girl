using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SpaceGirl.Editor;
using UnityEditor;
using UnityEngine;

namespace SpaceGirl.Tests
{
    internal sealed class CanyonLevelEditorTests
    {
        /// <summary>Compares the reconstructed entrance with uninterrupted play before the first live command, including active shots.</summary>
        [TestCase(0), TestCase(2950), TestCase(5511)]
        public void HandoffReconstructsUninterruptedFlight(int tick)
        {
            var stage = AssetDatabase.LoadAssetAtPath<CampaignStage>(CanyonLevelEditor.StageAsset);
            var replay = JsonUtility.FromJson<FlightReplay>(File.ReadAllText("Tools/Playtests/Campaign.json"));
            var pilot = replay.Open(stage.stageId);
            var expected = new GardenEncounter(stage.Load(), stage.PracticeEntry);
            for (int frame = 0; frame < tick; frame++) expected.Step(pilot);
            var actual = new CanyonRehearsal(tick).Prepare(stage.Load(), stage.PracticeEntry, out _);
            Assert.That(actual.World.Tick, Is.EqualTo(tick));
            Assert.That(actual.World.Torso, Is.EqualTo(expected.Torso));
            Assert.That(actual.World.CameraTravel, Is.EqualTo(expected.CameraTravel));
            Assert.That(CanyonLevelEditor.GroundScrollAt(stage.scenery.cameraPath, tick), Is.EqualTo(expected.GroundScroll));
            Assert.That(actual.Result.Exit, Is.EqualTo(expected.Result.Exit));
            Assert.That(actual.World.Shots.Select(shot => (shot.Kind, shot.Position, shot.Velocity)),
                Is.EqualTo(expected.Shots.Select(shot => (shot.Kind, shot.Position, shot.Velocity))));
            Assert.That(actual.World.Flowers.Select(enemy => (enemy.Enemy, enemy.Position, enemy.TicksUntilVolley)),
                Is.EqualTo(expected.Flowers.Select(enemy => (enemy.Enemy, enemy.Position, enemy.TicksUntilVolley))));
        }

        /// <summary>Checks the foundry projection and recovers authored centers after a Scene drag or drop.</summary>
        [Test]
        public void LandmarkEditsRoundTripAtGameplayDepth()
        {
            var center = new Vector2(61, -19);
            var position = new Vector2(53, -19.65f);
            var projected = GardenField.ProjectLandmark(position, center);
            Assert.That(projected.x - center.x, Is.EqualTo(-3.6f).Within(.0001f));
            Assert.That(projected.y - center.y, Is.EqualTo(-.2925f).Within(.0001f));
            Assert.That(Vector2.Distance(GardenField.UnprojectLandmark(projected, center), position), Is.LessThan(.0001f));
        }

        /// <summary>Moves and resizes one solid on disk, reimports, undoes and redoes without touching unrelated bytes.</summary>
        [TestCase("signal-ledge"), TestCase("trestle-crossbeam")]
        public void PlatformEditsRoundTripThroughImportAndUndo(string id)
        {
            var stage = AssetDatabase.LoadAssetAtPath<CampaignStage>(CanyonLevelEditor.StageAsset);
            var before = stage.timeline.text;
            var spec = stage.Load().islands.Single(solid => solid.id == id);
            string path = $"Assets/CanyonTerrainTest-{Guid.NewGuid():N}.json";
            try
            {
                File.WriteAllText(path, before);
                AssetDatabase.ImportAsset(path);
                var timeline = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                var line = before.Split('\n').Single(row => row.Contains($"\"id\": \"{id}\""));
                var edited = line.Replace($"\"y\": {spec.y}", $"\"y\": {spec.y + 7}")
                    .Replace($"\"width\": {spec.width}", $"\"width\": {spec.width + 4}")
                    .Replace($"\"height\": {spec.height}", $"\"height\": {spec.height + 2}");
                edited = spec.startX == 0 ? edited.Replace($"\"y\": {spec.y + 7}", $"\"y\": {spec.y + 7}, \"startX\": 1200")
                    : edited.Replace($"\"startX\": {spec.startX}", "\"startX\": 1200");
                var expected = before.Replace(line, edited);
                Undo.IncrementCurrentGroup();
                CanyonTerrainFile.instance.Commit(timeline, spec, 1200, spec.y + 7, spec.width + 4, spec.height + 2);
                Assert.That(File.ReadAllText(path), Is.EqualTo(expected));
                Assert.That(AssetDatabase.LoadAssetAtPath<TextAsset>(path).text, Is.EqualTo(expected));
                Undo.PerformUndo();
                Assert.That(File.ReadAllText(path), Is.EqualTo(before));
                Undo.PerformRedo();
                Assert.That(File.ReadAllText(path), Is.EqualTo(expected));
            }
            finally
            {
                Undo.ClearUndo(CanyonTerrainFile.instance);
                AssetDatabase.DeleteAsset(path);
            }
        }
    }
}
