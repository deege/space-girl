using System;
using UnityEngine;

namespace SpaceGirl
{
    /// <summary>Shared menu and arcade sounds. Each campaign stage owns its own music.</summary>
    internal sealed class SoundLibrary : ScriptableObject
    {
        [Serializable]
        internal sealed class Entry
        {
            [SerializeField, Tooltip("Event shown in the Sound Library.")] internal string label;
            [SerializeField, Tooltip("Original audio. The WAV name identifies the gameplay event.")] internal AudioClip original;
            [SerializeField, Tooltip("Leave empty to play the original sound.")] private AudioClip clip;
            [SerializeField, Range(0, 100), InspectorName("Level (%)"), Tooltip("100 keeps the original mix. Zero mutes this sound.")]
            private int level = 100;

            internal AudioClip Clip => clip ? clip : original;
            internal float Gain => level * .01f;
        }

        [SerializeField, Tooltip("Loop shared by the main and Arcade menus.")] internal Entry menu;
        [SerializeField, Tooltip("One entry per arcade sound, keyed by the original filename.")] internal Entry[] effects;
    }
}
