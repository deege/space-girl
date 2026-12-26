using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpaceGirl.Editor;
using UnityEditor;
using UnityEngine;

namespace SpaceGirl.Tests
{
    internal sealed class ArcadeAudioTests
    {
        /// <summary>Compare combat routes and the opening and flyby asset inventory with the imported clips.</summary>
        [Test]
        public void ImportedSoundsMatchCombatRoutesAndExtraClips()
        {
            var names = new HashSet<string>();
            foreach (Cue cue in Enum.GetValues(typeof(Cue)))
            {
                if (cue == Cue.PrismRelease) continue;
                foreach (Heroine artist in Enum.GetValues(typeof(Heroine)))
                {
                    var stem = GardenAudio.Stem(new GardenEvent(cue, default, null), artist);
                    if (stem != null) names.Add(stem);
                }
            }
            foreach (Heroine artist in Enum.GetValues(typeof(Heroine)))
                foreach (PrismKind kind in Enum.GetValues(typeof(PrismKind)))
                    if (kind != PrismKind.Power)
                        names.Add(GardenAudio.Stem(new GardenEvent(Cue.PrismRelease, default, kind.ToString()), artist));
            names.Add(GardenAudio.Stem(new GardenEvent(Cue.Power, default, null, prismLevel: 1), default));
            names.Add(GardenAudio.Stem(new GardenEvent(Cue.Power, default, null, prismLevel: 2), default));
            names.Add(GardenAudio.Stem(new GardenEvent(Cue.Record, default, null), default, true));
            names.Add(GardenAudio.Stem(new GardenEvent(Cue.Burst, default, null, boss: true), default));
            Assert.That(names.Count, Is.EqualTo(47));
            names.UnionWith(new[] { "ClawClick", "PowerDown", "Flyby" });
            var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(SoundLibraryEditor.LibraryPath);
            Assert.That(library.menu.Clip, Is.Not.Null);
            Assert.That(library.effects.Select(entry => entry.original.name), Is.EquivalentTo(names));
            Assert.That(library.effects.All(entry => entry.Clip && !string.IsNullOrEmpty(entry.label)), Is.True);
            var clips = Resources.LoadAll<AudioClip>("Arcade");
            Assert.That(clips.Select(c => c.name), Is.EquivalentTo(names));
            Assert.That(clips.All(c => c.samples > 0 && c.channels == 1), Is.True);
        }

        /// <summary>Exercise the same serialized controls as the Inspector without changing the checked-in mix.</summary>
        [Test]
        public void OverrideAndMuteAffectOnlyOneSound()
        {
            var library = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<SoundLibrary>(SoundLibraryEditor.LibraryPath));
            try
            {
                using var data = new SerializedObject(library);
                var row = data.FindProperty("effects").GetArrayElementAtIndex(0);
                var clip = row.FindPropertyRelative("clip");
                var level = row.FindPropertyRelative("level");
                var neighbor = library.effects[1].Clip;
                float gain = library.effects[1].Gain;
                clip.objectReferenceValue = neighbor;
                level.intValue = 35;
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(library.effects[0].Clip, Is.SameAs(neighbor));
                Assert.That(library.effects[0].Gain, Is.EqualTo(.35f).Within(.0001f));
                clip.objectReferenceValue = null;
                level.intValue = 0;
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(library.effects[0].Clip, Is.SameAs(library.effects[0].original));
                Assert.That(library.effects[0].Gain, Is.Zero);
                Assert.That(library.effects[1].Clip, Is.SameAs(neighbor));
                Assert.That(library.effects[1].Gain, Is.EqualTo(gain));
            }
            finally { UnityEngine.Object.DestroyImmediate(library); }
        }

        /// <summary>Guard the internal Unity preview API used for Edit Mode auditions.</summary>
        [Test]
        public void InspectorPreviewMethodsAreAvailable()
        {
            var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(SoundLibraryEditor.LibraryPath);
            var editor = UnityEditor.Editor.CreateEditor(library);
            try { Assert.That(((SoundLibraryEditor)editor).CanPreview, Is.True); }
            finally { UnityEngine.Object.DestroyImmediate(editor); }
        }
    }
}
