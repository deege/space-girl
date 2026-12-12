using System.IO;
using NUnit.Framework;
using SpaceGirl.Editor;
using UnityEditor;

namespace SpaceGirl.Tests
{
    internal sealed class DistributionBuildTests
    {
        /// <summary>Checks the tracked counter format including the initial build.</summary>
        [TestCase("0\n", 1)]
        [TestCase(" 39\r\n", 40)]
        public void AdvancesOnePatch(string counter, int expected) =>
            Assert.That(DistributionBuild.NextPatch(counter), Is.EqualTo(expected));

        /// <summary>Damaged state must not silently restart numbering.</summary>
        [TestCase("")]
        [TestCase("-1")]
        [TestCase("1.0.3")]
        public void RejectsInvalidCounter(string counter) =>
            Assert.Throws<InvalidDataException>(() => DistributionBuild.NextPatch(counter));

        /// <summary>Verifies the platform order for real and unconfigured installations.</summary>
        [Test]
        public void MapsDepotIdsByPlatform()
        {
            Assert.That(StorePackages.SteamIds(null), Is.EqualTo(("APP_ID", "WINDOWS_DEPOT_ID", "MAC_DEPOT_ID")));
            Assert.That(StorePackages.SteamIds("101 102\n103\n"), Is.EqualTo(("101", "102", "103")));
        }

        /// <summary>Refuses ambiguous, incomplete or invalid Steam configurations.</summary>
        [TestCase("")]
        [TestCase("100 101")]
        [TestCase("100 101 101")]
        [TestCase("0 101 102")]
        [TestCase("100 0101 101")]
        [TestCase("100 101 x")]
        public void RejectsInvalidIds(string config) =>
            Assert.Throws<InvalidDataException>(() => StorePackages.SteamIds(config));

        /// <summary>Checks that a configured app references only the matching, final player directories.</summary>
        [Test]
        public void StagesTwoIndependentDepots()
        {
            string work = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            string destination = Path.Combine(work, "Final build");
            Directory.CreateDirectory(Path.Combine(work, "Windows"));
            try
            {
                Assert.Throws<DirectoryNotFoundException>(() =>
                    StorePackages.WriteScripts(work, destination, "Full", "1.0.7", "111 112 113"));
                Directory.CreateDirectory(Path.Combine(work, "Mac"));
                StorePackages.WriteScripts(work, destination, "Full", "1.0.7", "111 112 113");
                string folder = Path.Combine(work, "Steam");
                string app = File.ReadAllText(Path.Combine(folder, "app_build.vdf"));
                Assert.That(app, Does.Contain("\"AppID\" \"111\"").And.Not.Contain("SetLive"));
                foreach (var (platform, id) in new[] { ("Windows", "112"), ("Mac", "113") })
                {
                    string name = $"depot_{platform.ToLowerInvariant()}.vdf";
                    Assert.That(app, Does.Contain($"\"{id}\" \"{name}\""));
                    string depot = File.ReadAllText(Path.Combine(folder, name));
                    Assert.That(depot, Does.Contain($"\"DepotID\" \"{id}\""));
                    Assert.That(depot, Does.Contain(destination.Replace('\\', '/') + "/" + platform));
                }
            }
            finally
            {
                Directory.Delete(work, true);
            }
        }

        /// <summary>Checks that switching the demo stage also switches its exclusive music dependency.</summary>
        [TestCase("MidnightGarden", true)]
        [TestCase("ChromeCanyon", false)]
        public void StagesOnlySelectedDemoMusic(string level, bool garden)
        {
            var previous = Selection.objects;
            try
            {
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<CampaignStage>($"Assets/_Game/Levels/{level}/{level}.asset");
                DemoPlaytestBuild.BuildSelectedStage((scene, id, audit) =>
                {
                    string[] assets = AssetDatabase.GetDependencies(scene, true);
                    audit(assets);
                    Assert.That(assets, Does.Contain("Assets/_Game/Audio/Ultraviolet Chrome.mp3"));
                    Assert.That(System.Array.Exists(assets, asset => asset.EndsWith("/Midnight Garden.mp3")), Is.EqualTo(garden));
                });
            }
            finally
            {
                Selection.objects = previous;
            }
        }
    }
}
