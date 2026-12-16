using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace SpaceGirl.Editor
{
    /// <summary>Auditions shared sounds and edits stage music without adding stage dependencies to the library.</summary>
    [CustomEditor(typeof(SoundLibrary))]
    internal sealed class SoundLibraryEditor : UnityEditor.Editor
    {
        internal const string LibraryPath = "Assets/_Game/Audio/SoundLibrary.asset";

        private MethodInfo play, stop, playing;
        internal bool CanPreview => play != null && stop != null && playing != null;

        private readonly HashSet<CampaignStage> expanded = new();
        private SerializedObject[] stages;
        private string current;
        private string filter = "";

        /// <summary>Opens the shared asset referenced by Boot.</summary>
        [MenuItem("Space Girl/Sound Library")]
        private static void Open() => Selection.activeObject = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);

        /// <summary>Finds the stage assets for editing only while the Inspector is open.</summary>
        private void OnEnable()
        {
            // Unity 6000.7 exposes its Inspector preview player only through internal editor APIs.
            var audio = Type.GetType("UnityEditor.AudioUtil, UnityEditor");
            play = audio?.GetMethod("PlayPreviewClip", new[] { typeof(AudioClip), typeof(int), typeof(bool) });
            stop = audio?.GetMethod("StopAllPreviewClips", Type.EmptyTypes);
            playing = audio?.GetMethod("IsPreviewClipPlaying", Type.EmptyTypes);
            stages = AssetDatabase.FindAssets("t:CampaignStage", new[] { "Assets/_Game/Levels" })
                .Select(id => AssetDatabase.LoadAssetAtPath<CampaignStage>(AssetDatabase.GUIDToAssetPath(id)))
                .Where(stage => stage).OrderBy(stage => stage.title).Select(stage => new SerializedObject(stage)).ToArray();
            Undo.undoRedoPerformed += StopPreview;
            EditorApplication.playModeStateChanged += ModeChanged;
        }

        /// <summary>Releases editor-only references and any active audition.</summary>
        private void OnDisable()
        {
            Undo.undoRedoPerformed -= StopPreview;
            EditorApplication.playModeStateChanged -= ModeChanged;
            StopPreview();
            foreach (var stage in stages) stage.Dispose();
        }

        /// <summary>Keep auditions out of Play Mode even with domain reload disabled.</summary>
        private void ModeChanged(PlayModeStateChange state) => StopPreview();

        /// <inheritdoc/>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            if (!CanPreview) EditorGUILayout.HelpBox("Audio previews are unavailable in this Unity version.", MessageType.Warning);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                EditorGUILayout.LabelField("Music", EditorStyles.boldLabel);
                var library = (SoundLibrary)target;
                DrawEntry(serializedObject.FindProperty("menu"), library.menu);
                foreach (var stage in stages)
                    if (stage.targetObject) DrawStage(stage);

                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Sound effects", EditorStyles.boldLabel);
                EditorGUI.BeginChangeCheck();
                filter = EditorGUILayout.TextField("Filter", filter);
                if (EditorGUI.EndChangeCheck()) StopPreview();
                var effects = serializedObject.FindProperty("effects");
                for (int i = 0; i < effects.arraySize; i++)
                {
                    var entry = library.effects[i];
                    if (entry.label.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                        entry.original && entry.original.name.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                        entry.Clip && entry.Clip.name.Contains(filter, StringComparison.OrdinalIgnoreCase))
                        DrawEntry(effects.GetArrayElementAtIndex(i), entry);
                }
            }
            if (serializedObject.ApplyModifiedProperties()) StopPreview();
        }

        /// <summary>Keep the event and original clip fixed while allowing independent overrides.</summary>
        private void DrawEntry(SerializedProperty row, SoundLibrary.Entry entry)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                row.isExpanded = EditorGUILayout.Foldout(row.isExpanded, entry.label, true);
                PreviewButton(row.propertyPath, entry.Clip);
            }
            if (!row.isExpanded) return;
            using (new EditorGUI.IndentLevelScope())
            {
                using (new EditorGUI.DisabledScope(true)) EditorGUILayout.PropertyField(row.FindPropertyRelative("original"));
                EditorGUILayout.PropertyField(row.FindPropertyRelative("clip"));
                EditorGUILayout.PropertyField(row.FindPropertyRelative("level"));
            }
        }

        /// <summary>Write through to the playlist, boss loop and levels on each Campaign Stage.</summary>
        private void DrawStage(SerializedObject data)
        {
            data.Update();
            var stage = (CampaignStage)data.targetObject;
            var tracks = stage.musicPlaylist ?? Array.Empty<AudioClip>();
            int first = Array.FindIndex(tracks, clip => clip);
            using (new EditorGUILayout.HorizontalScope())
            {
                bool open = EditorGUILayout.Foldout(expanded.Contains(stage), stage.title, true);
                if (open) expanded.Add(stage);
                else if (expanded.Remove(stage)) StopPreview();
                PreviewButton(stage.stageId, first < 0 ? null : tracks[first]);
            }
            if (!expanded.Contains(stage)) return;
            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.PropertyField(data.FindProperty("musicPlaylist"), true);
                for (int i = first + 1; i < tracks.Length; i++)
                {
                    if (!tracks[i]) continue;
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField(tracks[i].name);
                        PreviewButton(stage.stageId + "." + i, tracks[i]);
                    }
                }
                EditorGUILayout.PropertyField(data.FindProperty("musicLevel"));
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.PropertyField(data.FindProperty("bossMusic"));
                    PreviewButton(stage.stageId + ".boss", stage.bossMusic);
                }
                EditorGUILayout.PropertyField(data.FindProperty("bossLevel"));
            }
            if (data.ApplyModifiedProperties()) StopPreview();
        }

        /// <summary>Audition one clip at editor volume, including sounds muted in the game.</summary>
        private void PreviewButton(string id, AudioClip clip)
        {
            bool active = current == id;
            using (new EditorGUI.DisabledScope(!CanPreview || !clip))
                if (!GUILayout.Button(active ? "Stop" : "Play", GUILayout.Width(54))) return;
            StopPreview();
            if (active) return;
            play.Invoke(null, new object[] { clip, 0, false });
            current = id;
            EditorApplication.update += CheckPreview;
        }

        /// <summary>Restore the Play button after a clip ends naturally.</summary>
        private void CheckPreview()
        {
            if ((bool)playing.Invoke(null, null)) return;
            StopPreview();
            Repaint();
        }

        /// <summary>Stop only when the Inspector has started a preview.</summary>
        private void StopPreview()
        {
            if (current == null) return;
            EditorApplication.update -= CheckPreview;
            current = null;
            stop.Invoke(null, null);
        }
    }
}
