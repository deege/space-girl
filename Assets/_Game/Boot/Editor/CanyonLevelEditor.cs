using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpaceGirl.Editor
{
    /// <summary>Authors the Canyon's existing stage assets in a dockable window and the 2D Scene view.</summary>
    internal sealed partial class CanyonLevelEditor : EditorWindow
    {
        internal const string StageAsset = "Assets/_Game/Levels/ChromeCanyon/ChromeCanyon.asset";
        private const string PreviousScene = "SpaceGirl.CanyonRehearsal.PreviousStartScene";
        [SerializeField] private int tick, landmark = -1, knot = -1;
        [SerializeField] private string platform;
        [SerializeField] private bool pathMode, showLayers;
        private CampaignStage stage;
        private GardenStageData data;
        private string message;
        private int lastPlayable = -1;
        private Vector2 scroll;
        private StageCameraPath Route => stage.scenery.cameraPath;
        private int EndTick => Route.waypoints[^1].tick + 1;
        private Vector2 Center => Route.Sample(Math.Max(0, tick - 1));

        /// <summary>Opens the visual editor and frames its current playfield.</summary>
        [MenuItem("Space Girl/Level Editor/Chrome Canyon")]
        internal static void Open()
        {
            var window = GetWindow<CanyonLevelEditor>("Chrome Canyon");
            window.minSize = new Vector2(290, 250);
            if (window.Refresh()) window.Frame();
        }

        /// <summary>Registers Scene view handles and responds to asset and Undo changes.</summary>
        private void OnEnable()
        {
            SceneView.duringSceneGui += DrawScene;
            Undo.undoRedoPerformed += Reload;
            EditorApplication.projectChanged += Reload;
        }

        /// <summary>Removes all drawing and project callbacks when this editor closes.</summary>
        private void OnDisable()
        {
            SceneView.duringSceneGui -= DrawScene;
            Undo.undoRedoPerformed -= Reload;
            EditorApplication.projectChanged -= Reload;
            SceneView.RepaintAll();
        }

        /// <summary>Invalidates derived preview data after import or Undo.</summary>
        private void Reload()
        {
            data = null;
            editIsland = null;
            InvalidatePreview();
        }

        /// <summary>Forces projection and rehearsal checks to use the current route on the next repaint.</summary>
        private void InvalidatePreview()
        {
            previewTick = -1;
            message = null;
            lastPlayable = -1;
            Repaint();
            SceneView.RepaintAll();
        }

        /// <summary>Lazily reloads invalidated stage data and clamps the restored selections.</summary>
        private bool Refresh()
        {
            if (!stage) stage = AssetDatabase.LoadAssetAtPath<CampaignStage>(StageAsset);
            if (!stage || !stage.timeline || !Route || Route.waypoints.Length == 0) return false;
            if (data == null) data = stage.Load();
            tick = Mathf.Clamp(tick, 0, EndTick);
            if (landmark >= Route.landmarks.Length) landmark = -1;
            if (knot >= Route.waypoints.Length) knot = -1;
            return true;
        }

        /// <summary>Draws section navigation, the scrubber and tools for the active selection.</summary>
        private void OnGUI()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("Stop Play Mode to return to the selected frame.", MessageType.Info);
                return;
            }
            if (!Refresh())
            {
                EditorGUILayout.HelpBox("Chrome Canyon needs its timeline and camera route.", MessageType.Error);
                return;
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            int section = Math.Max(0, Array.FindLastIndex(data.sections, item => item.tick <= tick));
            int choice = EditorGUILayout.Popup("Section", section, data.sections.Select(item => item.title).ToArray());
            if (choice != section) Seek(data.sections[choice].tick);
            int next = EditorGUILayout.IntSlider("Frame (60 Hz)", tick, 0, EndTick);
            if (next != tick) Seek(next);
            EditorGUILayout.LabelField(TimeSpan.FromSeconds(tick / 60d).ToString(@"mm\:ss\.fff"));
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Frame playfield")) Frame();
            using (new EditorGUI.DisabledScope(!EditorUtility.IsDirty(Route) && !EditorUtility.IsDirty(stage)))
                if (GUILayout.Button("Save edits")) SaveArt();
            if (GUILayout.Button("Play From Here")) PlayFromHere();
            EditorGUILayout.EndHorizontal();
            if (message != null) EditorGUILayout.HelpBox(message, MessageType.Warning);
            if (lastPlayable >= 0 && GUILayout.Button("Go to last playable frame")) Seek(lastPlayable);
            EditorGUILayout.Space();
            pathMode = GUILayout.Toolbar(pathMode ? 1 : 0, new[] { "Scenery", "Camera path" }) == 1;
            if (pathMode)
            {
                EditorGUILayout.HelpBox("Click the Scene to place a knot at this time. Drag a knot to shape the camera path.", MessageType.None);
                using (new EditorGUI.DisabledScope(knot <= 0 || knot == Route.waypoints.Length - 1))
                    if (GUILayout.Button("Remove selected knot"))
                    {
                        RecordRoute("Remove camera knot");
                        ArrayUtility.RemoveAt(ref Route.waypoints, knot);
                        knot = -1;
                    }
            }
            else DrawSceneryControls();
            EditorGUILayout.EndScrollView();
            if (GUI.changed) SceneView.RepaintAll();
        }

        /// <summary>Edits overlapping landmarks and the shared repeating artwork without opening an asset Inspector.</summary>
        private void DrawSceneryControls()
        {
            EditorGUILayout.HelpBox("Drop a sprite onto a landmark to replace it, or onto empty space to add it. Drag the center to move or the corner to resize.", MessageType.None);
            int index = EditorGUILayout.Popup("Landmark", landmark + 1, new[] { "Select…" }.Concat(
                Route.landmarks.Select((item, i) => $"{i + 1}  {(item.sprite ? item.sprite.name : "Missing sprite")}")).ToArray()) - 1;
            if (index != landmark) { landmark = index; platform = null; }
            if (landmark >= 0)
            {
                var item = Route.landmarks[landmark];
                EditorGUI.BeginChangeCheck();
                item.sprite = (Sprite)EditorGUILayout.ObjectField("Sprite", item.sprite, typeof(Sprite), false);
                item.layer = EditorGUILayout.Popup("Depth", item.layer, new[] { "Back", "Middle", "Front" });
                if (EditorGUI.EndChangeCheck())
                {
                    RecordRoute("Edit Canyon landmark");
                    Route.landmarks[landmark] = item;
                }
                if (GUILayout.Button("Remove landmark"))
                {
                    RecordRoute("Remove Canyon landmark");
                    ArrayUtility.RemoveAt(ref Route.landmarks, landmark);
                    landmark = -1;
                }
            }
            if (!string.IsNullOrEmpty(platform)) EditorGUILayout.LabelField("Solid platform", platform);
            showLayers = EditorGUILayout.Foldout(showLayers, "Stage-wide artwork", true);
            if (!showLayers) return;
            using var serialized = new SerializedObject(stage);
            var art = serialized.FindProperty("scenery");
            foreach (var field in new[] { "landscape", "farHills", "midCanopy", "groundEdge", "island" })
                EditorGUILayout.PropertyField(art.FindPropertyRelative(field));
            serialized.ApplyModifiedProperties();
        }

        /// <summary>Positions the timeline and Scene camera together.</summary>
        private void Seek(int value)
        {
            tick = value;
            platform = null;
            editIsland = null;
            lastPlayable = -1;
            message = null;
            Frame();
            Repaint();
        }

        /// <summary>Centers the 2D Scene view on the game's 1280 by 720 playfield.</summary>
        private void Frame()
        {
            var view = SceneView.lastActiveSceneView ?? GetWindow<SceneView>();
            view.in2DMode = true;
            view.Frame(new Bounds(Center, new Vector3(13.2f, 7.6f, .01f)), true);
            view.Repaint();
        }

        /// <summary>Records one route edit and invalidates projected terrain.</summary>
        private void RecordRoute(string label)
        {
            Undo.RecordObject(Route, label);
            EditorUtility.SetDirty(Route);
            InvalidatePreview();
        }

        /// <summary>Persists just the route and the stage artwork edited in this window.</summary>
        private void SaveArt()
        {
            AssetDatabase.SaveAssetIfDirty(Route);
            AssetDatabase.SaveAssetIfDirty(stage);
        }

        /// <summary>Checks that the recorded approach survives and launches Boot for a live controller handoff.</summary>
        private void PlayFromHere()
        {
            try
            {
                var run = new CanyonRehearsal(tick).Prepare(stage.Load(), stage.PracticeEntry, out _);
                if (run.Hearts == 0 || run.Cleared)
                {
                    lastPlayable = Math.Max(0, run.World.Tick - 1);
                    message = $"The recorded flight {(run.Cleared ? "cleared" : "ended")} at frame {run.World.Tick}.";
                    return;
                }
                SaveArt();
                var previous = EditorSceneManager.playModeStartScene;
                SessionState.SetString(PreviousScene, previous ? AssetDatabase.GetAssetPath(previous) : "");
                SessionState.SetInt(CanyonRehearsal.LaunchKey, tick);
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(DistributionBuild.Boot);
                EditorApplication.EnterPlaymode();
            }
            catch (Exception error) { message = error.Message; }
        }

        /// <summary>Restores the user's play-mode start scene even after a domain reload or cancelled launch.</summary>
        [InitializeOnLoadMethod]
        private static void RegisterLaunchCleanup() => EditorApplication.playModeStateChanged += RestoreStartScene;

        /// <summary>Releases the temporary launch override and focuses the Game view at handoff.</summary>
        private static void RestoreStartScene(PlayModeStateChange change)
        {
            var previous = SessionState.GetString(PreviousScene, "#");
            if (previous == "#") return;
            if (change == PlayModeStateChange.EnteredPlayMode)
                EditorApplication.ExecuteMenuItem("Window/General/Game");
            if (change != PlayModeStateChange.EnteredEditMode) return;
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
            SessionState.EraseString(PreviousScene);
            SessionState.EraseInt(CanyonRehearsal.LaunchKey);
        }
    }
}
