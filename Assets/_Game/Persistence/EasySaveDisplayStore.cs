using System;
using System.IO;

namespace SpaceGirl
{
    /// <summary>Presentation preferences stored independently of a campaign or input profile.</summary>
    [Serializable]
    public struct DisplayPreferences
    {
        public const int MinScale = 80, MaxScale = 115;
        public int hudPercent;
        public bool reduceFlashes, screenShake;
        /// <summary>Optional language override. Empty profiles follow the system UI culture.</summary>
        public string language;

        /// <summary>Creates a profile with a HUD scale supported by the playfield layout.</summary>
        public DisplayPreferences(int percent, bool reduceFlashes, bool screenShake)
        {
            hudPercent = Math.Clamp(percent, MinScale, MaxScale);
            this.reduceFlashes = reduceFlashes;
            this.screenShake = screenShake;
            language = null;
        }

        public static DisplayPreferences Default => new DisplayPreferences(100, false, true);
    }

    /// <summary>Loads and commits the local display preferences.</summary>
    public interface IDisplaySettingsStore
    {
        /// <summary>Reads the profile or returns the original presentation defaults.</summary>
        DisplayPreferences Load();

        /// <summary>Writes the display preferences together.</summary>
        void Save(DisplayPreferences preferences);
    }

    /// <summary>Stores display settings in their own Easy Save file.</summary>
    public sealed class EasySaveDisplayStore : IDisplaySettingsStore
    {
        private readonly string path;
        private readonly ES3Settings settings = new ES3Settings(ES3.Location.File);

        /// <summary>Opens the display preferences in the selected local profile.</summary>
        public EasySaveDisplayStore(string directory) => path = Path.Combine(directory, "Display.es3");

        /// <inheritdoc/>
        public DisplayPreferences Load()
        {
            var saved = ES3.Load("display", path, DisplayPreferences.Default, settings);
            saved.hudPercent = Math.Clamp(saved.hudPercent, DisplayPreferences.MinScale, DisplayPreferences.MaxScale);
            return saved;
        }

        /// <inheritdoc/>
        public void Save(DisplayPreferences preferences) => ES3.Save("display", preferences, path, settings);
    }
}
