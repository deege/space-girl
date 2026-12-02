using System;
using UnityEngine;

namespace SpaceGirl
{
    /// <summary>Connects display controls to the active presenters and the local profile.</summary>
    internal interface IDisplaySettings
    {
        DisplayPreferences Current { get; }
        string Message { get; }

        /// <summary>Applies the selected presentation settings and saves the complete profile.</summary>
        void Change(DisplayPreferences preferences);
    }

    internal sealed class DisplaySettings : IDisplaySettings
    {
        private readonly IDisplaySettingsStore store;
        private readonly Action<DisplayPreferences> apply;
        public DisplayPreferences Current { get; private set; }
        public string Message { get; private set; }

        /// <summary>Restores saved settings before the title or first flight is displayed.</summary>
        internal DisplaySettings(IDisplaySettingsStore store, Action<DisplayPreferences> apply)
        {
            this.store = store;
            this.apply = apply;
            try { Current = store.Load(); }
            catch (Exception error)
            {
                Current = DisplayPreferences.Default;
                Message = "Could not load display settings. Using defaults.";
                Debug.LogWarning($"{Message} {error.Message}");
            }
            apply(Current);
        }

        /// <inheritdoc/>
        public void Change(DisplayPreferences preferences)
        {
            Current = preferences;
            apply(Current);
            try
            {
                store.Save(Current);
                Message = null;
            }
            catch (Exception error)
            {
                Message = "Display changed for this session. Could not save.";
                Debug.LogWarning($"{Message} {error.Message}");
            }
        }
    }
}
