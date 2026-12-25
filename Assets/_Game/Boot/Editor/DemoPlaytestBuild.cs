using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpaceGirl.Editor
{
    /// <summary>Stages a one-level bootstrap and audits its dependencies and packed assets.</summary>
    internal static class DemoPlaytestBuild
    {
        private const string Boot = "Assets/_Game/Boot/Boot.unity";
        private const string Scratch = "Assets/_DemoBuildScratch";
        private const string GardenPath = "Assets/_Game/Levels/MidnightGarden/";
        private const string SharedGardenArt = "Assets/_Game/Levels/MidnightGarden/Art/";
        private static readonly HashSet<string> DevelopmentRoutes = new(StringComparer.Ordinal)
        {
            GardenPath + "MidnightGarden.json", GardenPath + "PrismTest.json"
        };
        private static readonly HashSet<string> SharedArt = new(StringComparer.Ordinal)
        {
            SharedGardenArt + "Power.png", SharedGardenArt + "Sunburst.png",
            SharedGardenArt + "Groundwave.png", SharedGardenArt + "StarLance.png",
            SharedGardenArt + "SpectrumBreak.png", SharedGardenArt + "RescueKitten.png",
            SharedGardenArt + "SpaceKittens.png", SharedGardenArt + "GoldRecord.png",
            SharedGardenArt + "Ring.png", SharedGardenArt + "BonusStar.png", SharedGardenArt + "Arc.png"
        };

        /// <summary>Builds a selected stage asset or the stable ID supplied with the batch command.</summary>
        [MenuItem("Space Girl/Build Selected Stage macOS Demo")]
        public static void BuildMac()
        {
            BuildSelectedStage((staged, id, audit) =>
            {
                string directory = Path.Combine("Builds", "Demo", id);
                Directory.CreateDirectory(directory);
                string app = Path.GetFullPath(Path.Combine(directory, "Space Girl Demo.app"));
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { staged },
                    locationPathName = app,
                    target = BuildTarget.StandaloneOSX,
                    options = BuildOptions.Development | BuildOptions.DetailedBuildReport
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException($"Demo build ended with {report.summary.result}.");
                WriteReceipt(report, app, Path.Combine(directory, "packed-assets.tsv"), id, audit);
            });
        }

        /// <summary>Keeps the audited temporary scene alive for all targets in one build.</summary>
        internal static void BuildSelectedStage(Action<string, string, Action<IEnumerable<string>>> build)
        {
            var stage = Selection.activeObject as CampaignStage;
            string id = ReadArgument("-sg-demo-stage") ?? (stage ? stage.stageId : null);
            if (string.IsNullOrWhiteSpace(id))
                throw new InvalidOperationException("Select a campaign stage asset or supply -sg-demo-stage <stage-id>.");

            bool created = !AssetDatabase.IsValidFolder(Scratch);
            if (created && string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets", "_DemoBuildScratch")))
                throw new IOException("Could not create the demo staging folder.");
            string staged = AssetDatabase.GenerateUniqueAssetPath(Scratch + "/DemoBoot.unity");
            try
            {
                if (!AssetDatabase.CopyAsset(Boot, staged)) throw new IOException("Could not stage the demo boot scene.");
                var content = ConfigureScene(staged, id);
                AuditDependencies(AssetDatabase.GetDependencies(staged, true), content);

                build(staged, id, paths => AuditDependencies(paths, content));
            }
            finally
            {
                AssetDatabase.DeleteAsset(created ? Scratch : staged);
            }
        }

        /// <summary>Replaces the staged scene's catalog and removes the two Garden development timelines.</summary>
        private static (string[] required, string[] forbiddenRoots) ConfigureScene(string path, string id)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var game = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<GardenGame>()).Single();
                using var host = new SerializedObject(game);
                var catalog = host.FindProperty("campaign");
                var stages = Enumerable.Range(0, catalog.arraySize)
                    .Select(index => (CampaignStage)catalog.GetArrayElementAtIndex(index).objectReferenceValue).ToArray();
                var stage = stages.SingleOrDefault(item => item && item.stageId == id);
                if (!stage) throw new InvalidOperationException($"Unknown campaign stage '{id}'.");
                if (!stage.timeline) throw new InvalidOperationException($"Stage '{id}' has no timeline.");

                string selected = AssetDatabase.GetAssetPath(stage);
                string ownedRoot = StageRoot(stage);
                string[] required = AssetDatabase.GetDependencies(selected, true)
                    .Where(asset => asset.StartsWith(ownedRoot, StringComparison.Ordinal) && Path.GetExtension(asset) != ".cs").ToArray();
                string[] forbidden = stages.Where(item => item && item != stage).Select(StageRoot).ToArray();
                host.FindProperty("bossPreviews").arraySize = 0;
                catalog.arraySize = 1;
                catalog.GetArrayElementAtIndex(0).objectReferenceValue = stage;
                host.FindProperty("shortArt").objectReferenceValue = null;
                host.FindProperty("shortStage").objectReferenceValue = null;
                host.FindProperty("prismTest").objectReferenceValue = null;
                host.FindProperty("singleStageDemo").boolValue = true;
                host.ApplyModifiedPropertiesWithoutUndo();
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the staged demo scene.");
                return (required, forbidden);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>Returns the slash-terminated ownership folder of a campaign stage.</summary>
        private static string StageRoot(CampaignStage stage) =>
            Path.GetDirectoryName(AssetDatabase.GetAssetPath(stage)).Replace('\\', '/') + "/";

        /// <summary>Rejects missing selected-stage assets or exclusive content owned by another level.</summary>
        private static void AuditDependencies(IEnumerable<string> paths, (string[] required, string[] forbiddenRoots) content)
        {
            var included = new HashSet<string>(paths, StringComparer.Ordinal);
            var missing = content.required.Where(asset => !included.Contains(asset)).ToArray();
            var leaked = included.Where(asset => DevelopmentRoutes.Contains(asset) ||
                (!SharedArt.Contains(asset) && Path.GetExtension(asset) != ".cs" &&
                 content.forbiddenRoots.Any(root => asset.StartsWith(root, StringComparison.Ordinal)))).ToArray();
            if (missing.Length != 0 || leaked.Length != 0)
                throw new InvalidOperationException($"Demo content audit failed. Missing: {string.Join(", ", missing)}. " +
                    $"Unexpected: {string.Join(", ", leaked)}.");
        }

        /// <summary>Records installed size and packed assets, applying the content audit for a demo.</summary>
        internal static void WriteReceipt(BuildReport report, string player, string receipt, string id,
            Action<IEnumerable<string>> audit)
        {
            var assets = report.packedAssets.SelectMany(bundle => bundle.contents)
                .Where(asset => !string.IsNullOrEmpty(asset.sourceAssetPath))
                .GroupBy(asset => asset.sourceAssetPath)
                .Select(group => (path: group.Key, bytes: group.Sum(asset => (long)asset.packedSize)))
                .OrderByDescending(item => item.bytes).ThenBy(item => item.path, StringComparer.Ordinal).ToArray();
            audit?.Invoke(assets.Select(item => item.path));
            if ((report.summary.options & BuildOptions.Development) == 0 &&
                assets.Any(item => DevelopmentRoutes.Contains(item.path)))
                throw new InvalidOperationException("A development timeline was packed into a distribution player.");
            var files = Directory.EnumerateFiles(player, "*", SearchOption.AllDirectories).ToArray();
            if (audit != null && files.Any(path => path.Replace('\\', '/').Contains("/StreamingAssets/", StringComparison.Ordinal)))
                throw new InvalidOperationException("A loose StreamingAssets file was copied into the demo.");
            long installed = files.Sum(path => new FileInfo(path).Length);
            string revision = ReadArgument("-sg-source-revision") ?? "local checkout";
            File.WriteAllLines(receipt,
                new[] { $"stage\t{id}", $"revision\t{revision}", $"installation-bytes\t{installed}", "packed-bytes\tasset" }
                    .Concat(assets.Select(item => $"{item.bytes}\t{item.path}")));
            Debug.Log($"Built {id} at {player} ({installed:N0} installed bytes).");
        }

        /// <summary>Reads one optional value immediately following its batch build flag.</summary>
        private static string ReadArgument(string flag)
        {
            var arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, flag);
            return index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : null;
        }
    }
}
