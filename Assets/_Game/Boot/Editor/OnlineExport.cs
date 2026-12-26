using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Build;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace SpaceGirl
{
    /// <summary>Apply native dependencies to the generated player without changing shared Unity settings.</summary>
    internal sealed class OnlineExport
#if UNITY_ANDROID
        : UnityEditor.Android.IPostGenerateGradleAndroidProject
#endif
    {
#if UNITY_ANDROID
        public int callbackOrder => 100;

        /// <inheritdoc/>
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var settings = OnlineSettings.Load();
            if (string.IsNullOrEmpty(settings.googleProject)) return;
            if (settings.googlePackage != PlayerSettings.applicationIdentifier ||
                !ulong.TryParse(settings.googleProject, out ulong project) || project == 0)
                throw new BuildFailedException("Google Play Games needs the matching Android package and numeric project ID.");
            settings.GoogleMap(CampaignClearLedger.StageIds);
            Android(path, settings.googleProject);
        }
#endif
        /// <summary>Attach the Java bridge, Play Games v2, and the numeric project ID to unityLibrary.</summary>
        internal static void Android(string path, string project)
        {
            string main = Path.Combine(path, "src/main");
            string java = Path.Combine(main, "java/com/deege/ultravioletchrome/online");
            Directory.CreateDirectory(java);
            File.Copy("Tools/Online/PlayRecords.java", Path.Combine(java, "PlayRecords.java"), true);
            string gradle = Path.Combine(path, "build.gradle");
            string sdk = "com.google.android.gms:play-services-games-v2:" + File.ReadAllText("Tools/Online/games-v2.version").Trim();
            if (!File.ReadAllText(gradle).Contains(sdk))
                File.AppendAllText(gradle, $"\ndependencies {{ implementation '{sdk}' }}\n");
            string rules = Path.Combine(path, "proguard-unity.txt");
            const string keep = "-keep class com.deege.ultravioletchrome.online.PlayRecords { *; }";
            if (!File.Exists(rules) || !File.ReadAllText(rules).Contains(keep)) File.AppendAllText(rules, "\n" + keep + "\n");
            string values = Path.Combine(main, "res/values");
            Directory.CreateDirectory(values);
            File.WriteAllText(Path.Combine(values, "uc_game_services.xml"),
                $"<resources><string name=\"uc_games_id\" translatable=\"false\">{project}</string></resources>");
            string manifest = Path.Combine(main, "AndroidManifest.xml");
            var xml = XDocument.Load(manifest);
            XNamespace android = "http://schemas.android.com/apk/res/android";
            var application = xml.Root.Element("application");
            const string key = "com.google.android.gms.games.APP_ID";
            application.Elements("meta-data").Where(e => (string)e.Attribute(android + "name") == key).Remove();
            application.Add(new XElement("meta-data", new XAttribute(android + "name", key),
                new XAttribute(android + "value", "@string/uc_games_id")));
            xml.Save(manifest);
        }

#if UNITY_IOS
        /// <summary>Always link the P/Invoke exports. Only configured app IDs request the signing entitlement.</summary>
        [UnityEditor.Callbacks.PostProcessBuild(100)]
        internal static void Apple(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string file = PBXProject.GetPBXProjectPath(path);
            var project = new PBXProject();
            project.ReadFromFile(file);
            string framework = project.GetUnityFrameworkTargetGuid();
            const string source = "Libraries/UCGameCenter.mm";
            File.Copy("Tools/Online/UCGameCenter.mm", Path.Combine(path, source), true);
            if (string.IsNullOrEmpty(project.FindFileGuidByProjectPath(source)))
                project.AddFileToBuild(framework, project.AddFile(source, source, PBXSourceTree.Source));
            project.AddFrameworkToProject(framework, "GameKit.framework", false);
            project.WriteToFile(file);
            string bundle = OnlineSettings.Load().gameCenterBundle;
            if (string.IsNullOrEmpty(bundle)) return;
            if (bundle != PlayerSettings.applicationIdentifier)
                throw new BuildFailedException("Game Center bundle ID differs from the iOS player.");
            string app = project.GetUnityMainTargetGuid();
            string entitlements = project.GetBuildPropertyForAnyConfig(app, "CODE_SIGN_ENTITLEMENTS");
            if (string.IsNullOrEmpty(entitlements)) entitlements = "Unity-iPhone/GameCenter.entitlements";
            var capabilities = new ProjectCapabilityManager(file, entitlements, null, app);
            capabilities.AddGameCenter();
            capabilities.WriteToFile();
        }
#endif
    }
}
