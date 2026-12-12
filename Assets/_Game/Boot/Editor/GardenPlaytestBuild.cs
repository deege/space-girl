using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SpaceGirl.Editor
{
    internal static class GardenPlaytestBuild
    {
        /// <summary>Builds the enabled player entry scene as a local macOS development player.</summary>
        [MenuItem("Space Girl/Build macOS Playtest")]
        public static void BuildMac()
        {
            string directory = Environment.GetEnvironmentVariable("SPACE_GIRL_BUILD_DIRECTORY") ?? "Builds/TwoStageCampaign";
            Directory.CreateDirectory(directory);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = Path.Combine(directory, "Space Girl.app"),
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Playtest build ended with {report.summary.result}");
            Debug.Log($"Playtest built at {report.summary.outputPath} ({report.summary.totalSize:N0} bytes).");
        }
    }
}
