using UnityEditor;
using UnityEngine;

namespace SpaceGirl.Editor
{
    /// <summary>Edits stage camera waypoints on the XY plane and previews the playfield along the route.</summary>
    [CustomEditor(typeof(StageCameraPath))]
    internal sealed class StageCameraPathEditor : UnityEditor.Editor
    {
        private int previewTick;
        private CampaignStage canyon;

        /// <summary>Draws one interpolated segment at the sampling density of the active editor.</summary>
        internal static void DrawSegment(StageCameraPath path, int index, int samples)
        {
            var last = path.waypoints[index - 1];
            var point = path.waypoints[index];
            var previous = last.position;
            for (int sample = 1; sample <= samples; sample++)
            {
                var current = path.Sample(Mathf.RoundToInt(Mathf.Lerp(last.tick, point.tick, sample / (float)samples)));
                Handles.DrawLine(previous, current);
                previous = current;
            }
        }

        /// <summary>Listens to Scene views while a path asset is selected.</summary>
        private void OnEnable()
        {
            canyon = AssetDatabase.LoadAssetAtPath<CampaignStage>(CanyonLevelEditor.StageAsset);
            SceneView.duringSceneGui += DrawRoute;
        }

        /// <summary>Stops drawing handles when the Inspector changes selection.</summary>
        private void OnDisable() => SceneView.duringSceneGui -= DrawRoute;

        /// <inheritdoc/>
        public override void OnInspectorGUI()
        {
            if (target == canyon?.scenery?.cameraPath &&
                GUILayout.Button("Open Chrome Canyon level editor")) CanyonLevelEditor.Open();
            DrawDefaultInspector();
            var path = (StageCameraPath)target;
            if (path.waypoints.Length == 0) return;
            EditorGUI.BeginChangeCheck();
            previewTick = EditorGUILayout.IntSlider("Preview tick", previewTick, 0, path.waypoints[path.waypoints.Length - 1].tick);
            if (EditorGUI.EndChangeCheck()) SceneView.RepaintAll();
            if (!GUILayout.Button("Frame route in 2D")) return;
            var scene = EditorWindow.GetWindow<SceneView>();
            var bounds = new Bounds(path.waypoints[0].position, new Vector3(12.8f, 7.2f));
            foreach (var point in path.waypoints) bounds.Encapsulate(point.position);
            scene.in2DMode = true;
            scene.Frame(bounds, false);
        }

        /// <summary>Draws the sampled route, scenery bounds, and draggable XY waypoint handles with Undo.</summary>
        private void DrawRoute(SceneView scene)
        {
            if (target == canyon?.scenery?.cameraPath && EditorWindow.HasOpenInstances<CanyonLevelEditor>()) return;
            var path = (StageCameraPath)target;
            if (path.waypoints.Length == 0) return;
            using (new Handles.DrawingScope(new Color(.7f, .55f, .42f)))
            {
                foreach (var item in path.landmarks)
                    if (item.sprite) Handles.DrawWireCube(item.position, item.size);
            }
            using (new Handles.DrawingScope(Color.cyan))
            {
                for (int i = 0; i < path.waypoints.Length; i++)
                {
                    var point = path.waypoints[i];
                    if (i > 0) DrawSegment(path, i, 24);
                    Handles.Label(point.position + Vector2.up * .25f, $"{point.label}  ({point.tick})");
                    EditorGUI.BeginChangeCheck();
                    var position = Handles.Slider2D(point.position, Vector3.forward, Vector3.right, Vector3.up,
                        HandleUtility.GetHandleSize(point.position) * .09f, Handles.DotHandleCap, Vector2.zero);
                    if (!EditorGUI.EndChangeCheck()) continue;
                    Undo.RecordObject(path, "Move camera waypoint");
                    path.waypoints[i].position = position;
                    EditorUtility.SetDirty(path);
                    Repaint();
                }
            }
            using (new Handles.DrawingScope(Color.yellow))
                Handles.DrawWireCube(path.Sample(previewTick), new Vector3(12.8f, 7.2f));
        }
    }
}
