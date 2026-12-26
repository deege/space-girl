using System.IO;
using System.Linq;
using NUnit.Framework;
using SpaceGirl.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;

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
                Directory.CreateDirectory(Path.Combine(work, "Mac", "UltravioletChrome.app"));
                File.WriteAllText(Path.Combine(work, "Windows", "UltravioletChrome.exe"), "");
                Assert.Throws<InvalidDataException>(() =>
                    StorePackages.WriteScripts(work, destination, "Demo", "1.0.7", null));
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

#if UNITY_EDITOR_OSX
        /// <summary>Apple must see every manual localization once, even if the export already declares a language.</summary>
        [Test]
        public void ApplePlayersDeclareSupportedLanguages()
        {
            string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".plist");
            try
            {
                File.WriteAllText(path, "<plist version=\"1.0\"><dict><key>CFBundleLocalizations</key>" +
                    "<array><string>en</string></array><key>CFBundleVersion</key><string>14</string></dict></plist>");
                StorePackages.SetAppleLocalizations(path);
                var fields = System.Xml.Linq.XDocument.Load(path).Root.Element("dict");
                Assert.That(fields.Element("array").Elements().Select(item => item.Value), Is.EqualTo(GameText.Supported));
                Assert.That(fields.Element("string").Value, Is.EqualTo("14"));
            }
            finally { File.Delete(path); }
        }
#endif

        /// <summary>Refuse accidental inclusions before a recursive depot mapping or ZIP can be written.</summary>
        [TestCase("Windows", "steam_appid.txt")]
        [TestCase("Windows", "UltravioletChrome_Data/Managed/Symbols.PDB")]
        [TestCase("Windows", "UltravioletChrome_BurstDebugInformation_DoNotShip/a.txt")]
        [TestCase("Mac", "UltravioletChrome.app/Contents/Resources/player.log")]
        [TestCase("Mac", "UltravioletChrome.app/Contents/Resources/Assets/Stage.cs")]
        [TestCase("Mac", "old-player.zip")]
        public void RejectsDepotDebris(string platform, string extra)
        {
            string work = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Directory.CreateDirectory(Path.Combine(work, "Windows"));
                Directory.CreateDirectory(Path.Combine(work, "Mac", "UltravioletChrome.app"));
                File.WriteAllText(Path.Combine(work, "Windows", "UltravioletChrome.exe"), "");
                string path = Path.Combine(work, platform, extra);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, "");
                Assert.Throws<InvalidDataException>(() =>
                    StorePackages.WriteScripts(work, work, "Full", "1.0.7", null));
                Assert.That(Directory.Exists(Path.Combine(work, "Steam")), Is.False);
            }
            finally { Directory.Delete(work, true); }
        }

        /// <summary>Process an isolated copy of Boot and verify the development tracks are no longer reachable.</summary>
        [Test]
        public void FullPlayerDropsTestTimelinesAndKeepsCampaign()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/_Game/Boot/Boot.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                var game = roots.SelectMany(root => root.GetComponentsInChildren<GardenGame>()).Single();
                using var host = new SerializedObject(game);
                var shortStage = host.FindProperty("shortStage").objectReferenceValue;
                var prismTest = host.FindProperty("prismTest").objectReferenceValue;
                Assert.That(shortStage && prismTest, Is.True);
                DistributionBuild.StripPlaytests(scene);
                var dependencies = EditorUtility.CollectDependencies(roots);
                Assert.That(dependencies, Has.No.Member(shortStage));
                Assert.That(dependencies, Has.No.Member(prismTest));
                Assert.That(dependencies.OfType<CampaignStage>().Count(), Is.EqualTo(10));
                Assert.That(dependencies, Has.Member(host.FindProperty("shortArt").objectReferenceValue));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        /// <summary>Checks that switching the demo stage also switches its exclusive music dependency.</summary>
        [TestCase("MidnightGarden", true)]
        [TestCase("ChromeCanyon", false)]
        [TestCase("BalloonRace", false)]
        [TestCase("SkyOcean", false)]
        [TestCase("ElectricCity", false)]
        [TestCase("PinballParadise", false)]
        [TestCase("HauntedDriveIn", false)]
        [TestCase("SaturnDisco", false)]
        [TestCase("SunFactory", false)]
        [TestCase("InsideThePrism", false)]
        public void StagesOnlySelectedDemoMusic(string level, bool garden)
        {
            var previous = Selection.objects;
            try
            {
                string path = $"Assets/_Game/Levels/{level}/{level}.asset";
                var requested = AssetDatabase.LoadAssetAtPath<CampaignStage>(path);
                Selection.activeObject = requested;
                DemoPlaytestBuild.BuildSelectedStage((scene, id, audit) =>
                {
                    Assert.That(id, Is.EqualTo(requested.stageId));
                    string[] assets = AssetDatabase.GetDependencies(scene, true);
                    Assert.That(assets, Does.Contain(path));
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
