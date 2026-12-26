using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceGirl.Editor
{
    /// <summary>Builds versioned players without changing the playtest configuration.</summary>
    internal sealed class DistributionBuild : IProcessSceneWithReport
    {
        internal const string Boot = "Assets/_Game/Boot/Boot.unity";
        private const string Counter = "version.txt";
        private const BuildTarget Windows = BuildTarget.StandaloneWindows64;
        private const BuildTarget Mac = BuildTarget.StandaloneOSX;
        private const string FullName = "Ultraviolet Chrome";

        public int callbackOrder => 0;

        /// <inheritdoc/>
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || scene.path != Boot ||
                (report.summary.options & (BuildOptions.Development | BuildOptions.IncludeTestAssemblies)) != 0) return;
            StripPlaytests(scene);
        }

        /// <summary>Remove test timelines from the build copy only. The campaign still needs the album and ending art.</summary>
        internal static void StripPlaytests(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (!root.TryGetComponent<GardenGame>(out var game)) continue;
                using var host = new SerializedObject(game);
                StripTimelines(host);
                host.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>Strips development timelines on the caller's build copy before it applies the scene edits.</summary>
        internal static void StripTimelines(SerializedObject host)
        {
            host.FindProperty("shortStage").objectReferenceValue = null;
            host.FindProperty("prismTest").objectReferenceValue = null;
        }

        /// <summary>Builds the local 64-bit Windows campaign.</summary>
        [MenuItem("Build/Full/Build Windows")]
        public static void BuildWindows() => Build(Boot, null, null, Windows);

        /// <summary>Builds the local universal macOS campaign.</summary>
        [MenuItem("Build/Full/Build Mac")]
        public static void BuildMac() => Build(Boot, null, null, Mac);

        /// <summary>Exports iPhone and iPad together under the Mac build's reserved version.</summary>
        public static void ExportIOS()
        {
            string number = File.ReadAllText(Counter).Trim();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS ||
                number != Environment.GetEnvironmentVariable("SG_APPLE_BUILD") ||
                !int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int patch) || patch < 1)
                throw new BuildFailedException("Use Tools/build-apple.sh to export the matching iOS build.");

            string version = ReleaseVersion(patch);
            string root = Path.GetFullPath(Path.Combine("Builds", "Full", "v" + version));
            string output = Path.Combine(root, "iOS");
            if (!Directory.Exists(Path.Combine(root, "Mac", Launcher(false) + ".app")) || Directory.Exists(output))
                throw new BuildFailedException($"Expected a Mac build and no existing iOS export in {root}.");

            BuildIOS(root, patch, BuildOptions.None);
        }

        /// <summary>Exports a local development player with full Practice access, separate from distribution builds.</summary>
        public static void ExportDevelopmentIOS()
        {
            string root = Path.GetFullPath(Path.Combine("Builds", "Development"));
            Directory.CreateDirectory(root);
            BuildIOS(root, int.Parse(File.ReadAllText(Counter), CultureInfo.InvariantCulture), BuildOptions.Development);
        }

        /// <summary>Exports the campaign and restores the editor’s signing and version settings.</summary>
        private static void BuildIOS(string root, int patch, BuildOptions options)
        {
            string output = Path.Combine(root, "iOS");
            string previousName = PlayerSettings.productName;
            string previousVersion = PlayerSettings.bundleVersion;
            string previousNumber = PlayerSettings.iOS.buildNumber;
            string previousTeam = PlayerSettings.iOS.appleDeveloperTeamID;
            try
            {
                PlayerSettings.productName = FullName;
                PlayerSettings.bundleVersion = ReleaseVersion(patch);
                PlayerSettings.iOS.buildNumber = patch.ToString(CultureInfo.InvariantCulture);
                PlayerSettings.iOS.appleDeveloperTeamID = Environment.GetEnvironmentVariable("SG_APPLE_TEAM") ?? previousTeam;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { Boot },
                    locationPathName = output,
                    target = BuildTarget.iOS,
                    options = options | BuildOptions.CleanBuildCache | BuildOptions.DetailedBuildReport
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException($"iOS export ended with {report.summary.result}.");
                StorePackages.SetAppleDisplayName(Path.Combine(output, "Info.plist"));
                StorePackages.SetAppleLocalizations(Path.Combine(output, "Info.plist"));
                DemoPlaytestBuild.WriteReceipt(report, output, Path.Combine(root, "iOS-assets.tsv"), "campaign", null);
            }
            finally
            {
                PlayerSettings.iOS.appleDeveloperTeamID = previousTeam;
                PlayerSettings.iOS.buildNumber = previousNumber;
                PlayerSettings.bundleVersion = previousVersion;
                PlayerSettings.productName = previousName;
            }
        }

        /// <summary>Builds both campaign players and their matching store packages.</summary>
        [MenuItem("Build/Full/Build All")]
        public static void BuildAll() => Build(Boot, null, null, Windows, Mac);

        /// <summary>Packages the selected stage for both platforms with its own Steam configuration.</summary>
        [MenuItem("Build/Demo/Build All")]
        public static void BuildDemo() => DemoPlaytestBuild.BuildSelectedStage(
            (scene, stage, audit) => Build(scene, stage, audit, Windows, Mac));

        /// <summary>Shares the desktop version folder's release number with the iOS bundle.</summary>
        private static string ReleaseVersion(int patch) => $"1.0.{patch}";

        /// <summary>Rejects corrupt counters to prevent accidentally reusing an earlier version.</summary>
        internal static int NextPatch(string previous)
        {
            if (!int.TryParse(previous.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int patch))
                throw new InvalidDataException("version.txt must contain the last successful patch number.");
            return checked(patch + 1);
        }

        /// <summary>Promotes a complete group together and restores project settings even on failure.</summary>
        private static void Build(string scene, string stage, Action<IEnumerable<string>> audit, params BuildTarget[] targets)
        {
            foreach (var target in targets)
                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                    throw new BuildFailedException($"Install Unity build support for {target}.");

            int patch = NextPatch(File.ReadAllText(Counter));
            string version = ReleaseVersion(patch);
            string variant = stage == null ? "Full" : "Demo";
            string root = Path.GetFullPath(Path.Combine("Builds", variant));
            string destination = Path.Combine(root, "v" + version);
            if (Directory.Exists(destination))
                throw new IOException($"Refusing to overwrite {destination}. Check version.txt.");

            string work = Path.Combine(root, ".building-" + Guid.NewGuid().ToString("N"));
            string previousVersion = PlayerSettings.bundleVersion;
            string previousName = PlayerSettings.productName;
            string previousId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone);
            string macTarget = BuildPipeline.GetBuildTargetName(Mac);
            string architecture = EditorUserBuildSettings.GetPlatformSettings(macTarget, "Architecture");
            try
            {
                PlayerSettings.bundleVersion = version;
                PlayerSettings.productName = stage == null ? FullName : FullName + " Demo";
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,
                    stage == null ? "com.deege.ultravioletchrome" : "com.deege.ultravioletchrome.demo");
                foreach (var target in targets)
                {
                    if (target == Mac)
                        EditorUserBuildSettings.SetPlatformSettings(macTarget, "Architecture", OSArchitecture.x64ARM64.ToString());
                    BuildPlayer(work, scene, stage, audit, target, patch);
                }

                if (targets.Length == 2)
                    StorePackages.Prepare(work, destination, variant, version);
                Directory.Move(work, destination);
                File.WriteAllText(Counter, patch.ToString(CultureInfo.InvariantCulture) + "\n");
                if (targets.Length == 2)
                    File.WriteAllText(Path.Combine(root, "latest.txt"), version + "\n");
                Debug.Log($"Built {variant} {version} at {destination}.");
            }
            finally
            {
                EditorUserBuildSettings.SetPlatformSettings(macTarget, "Architecture", architecture);
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, previousId);
                PlayerSettings.productName = previousName;
                PlayerSettings.bundleVersion = previousVersion;
                if (Directory.Exists(work)) Directory.Delete(work, true);
            }
        }

        /// <summary>Returns the executable stem used by packaging on both desktop targets.</summary>
        internal static string Launcher(bool demo) => demo ? "UltravioletChromeDemo" : "UltravioletChrome";

        /// <summary>Moves only player files out of Unity's output, keeping symbols and backups out of depots.</summary>
        private static void BuildPlayer(string work, string scene, string stage, Action<IEnumerable<string>> audit, BuildTarget target, int patch)
        {
            string platform = target == Mac ? "Mac" : "Windows";
            string player = Path.Combine(work, platform);
            string output = Path.Combine(work, "Unity-" + platform);
            Directory.CreateDirectory(output);
            string name = Launcher(stage != null);
            string launcher = name + (target == Mac ? ".app" : ".exe");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene },
                locationPathName = Path.Combine(output, launcher),
                target = target,
                options = BuildOptions.CompressWithLz4HC | BuildOptions.DetailedBuildReport
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"{platform} build ended with {report.summary.result}.");

            Directory.CreateDirectory(player);
            foreach (string path in Directory.GetFileSystemEntries(output))
            {
                string file = Path.GetFileName(path);
                if (file.EndsWith("_DoNotShip", StringComparison.Ordinal) ||
                    file.EndsWith("_ButDontShipItWithYourGame", StringComparison.Ordinal) ||
                    file.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase)) continue;
                string destination = Path.Combine(player, file);
                if (Directory.Exists(path)) Directory.Move(path, destination);
                else File.Move(path, destination);
            }
            Directory.Delete(output, true);
            if (target == Mac) StorePackages.SignMac(Path.Combine(player, launcher), patch, stage != null);
            DemoPlaytestBuild.WriteReceipt(report, player, Path.Combine(work, platform + "-assets.tsv"),
                stage ?? "campaign", audit);
        }
    }
}
