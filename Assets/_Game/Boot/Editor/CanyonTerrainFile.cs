using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace SpaceGirl.Editor
{
    /// <summary>Bridges Unity Undo to the stage's imported text asset without reformatting other tracks.</summary>
    internal sealed class CanyonTerrainFile : ScriptableSingleton<CanyonTerrainFile>
    {
        [SerializeField] private string desired;
        private string applied, path;

        /// <summary>Registers once per editor domain so undo also works with the level window closed.</summary>
        private void OnEnable() => Undo.undoRedoPerformed += ApplyUndo;

        /// <summary>Releases the editor callback at domain teardown.</summary>
        private void OnDisable() => Undo.undoRedoPerformed -= ApplyUndo;

        /// <summary>Commits a single completed handle gesture against the currently imported timeline.</summary>
        internal void Commit(TextAsset timeline, GardenIslandData original, int x, int y, int width, int height)
        {
            string file = AssetDatabase.GetAssetPath(timeline);
            string before = File.ReadAllText(file);
            if (before != timeline.text) throw new IOException("The timeline changed on disk. Reimport it before moving terrain.");
            string after = Patch(before, original, x, y, width, height);
            if (before == after) return;
            if (path != file || applied != before)
            {
                Undo.ClearUndo(this);
                path = file;
                applied = desired = before;
            }
            Undo.RegisterCompleteObjectUndo(this, "Edit Canyon platform");
            desired = after;
            ApplyUndo();
        }

        /// <summary>Writes the restored text atomically and refuses to overwrite concurrent external edits.</summary>
        private void ApplyUndo()
        {
            if (path == null || desired == applied) return;
            if (File.ReadAllText(path) != applied)
            {
                Undo.ClearUndo(this);
                applied = desired = File.ReadAllText(path);
                Debug.LogWarning("Canyon terrain changed outside the editor. The external edit was preserved.");
                return;
            }
            string temporary = path + "." + Guid.NewGuid().ToString("N") + "~";
            try
            {
                File.WriteAllText(temporary, desired);
                File.Replace(temporary, path, null);
                applied = desired;
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        /// <summary>Replaces only edited integer tokens in the island identified by its stable ID.</summary>
        internal static string Patch(string source, GardenIslandData original, int x, int y, int width, int height)
        {
            var row = JObject.Parse(source)["islands"].Children<JObject>().Single(item => (string)item["id"] == original.id);
            if (((int?)row["startX"] ?? 0) != original.startX || (int)row["y"] != original.y ||
                (int)row["width"] != original.width || (int)row["height"] != original.height)
                throw new IOException("This platform was edited on disk. Select it again before moving it.");
            var lines = new List<int> { 0 };
            for (int i = 0; i < source.Length; i++)
                if (source[i] == '\n') lines.Add(i + 1);
            var edits = new List<(int index, int length, string replacement)>();
            foreach (var field in new[] { ("startX", x), ("y", y), ("width", width), ("height", height) })
            {
                var value = row[field.Item1];
                int previous = (int?)value ?? 0;
                if (field.Item1 == "startX" && previous <= 0 && field.Item2 == 1390) continue;
                if (previous == field.Item2) continue;
                var location = (IJsonLineInfo)(value ?? row["y"]);
                int end = lines[location.LineNumber - 1] + location.LinePosition;
                string number = field.Item2.ToString(CultureInfo.InvariantCulture);
                if (value == null)
                    edits.Add((end, 0, ", \"" + field.Item1 + "\": " + number));
                else
                {
                    string old = previous.ToString(CultureInfo.InvariantCulture);
                    if (source.Substring(end - old.Length, old.Length) != old)
                        throw new InvalidDataException("Cannot locate the platform coordinate in the timeline.");
                    edits.Add((end - old.Length, old.Length, number));
                }
            }
            foreach (var edit in edits.OrderByDescending(edit => edit.index))
                source = source.Remove(edit.index, edit.length).Insert(edit.index, edit.replacement);
            return source;
        }
    }
}
