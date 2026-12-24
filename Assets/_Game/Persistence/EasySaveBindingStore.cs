using System.IO;

namespace SpaceGirl
{
    /// <summary>Loads and commits gameplay binding overrides independently of the campaign slot.</summary>
    public interface IBindingStore
    {
        /// <summary>Reads the Input System override JSON, or an empty string for factory settings.</summary>
        string Load();

        /// <summary>Writes the current keyboard and gamepad overrides together.</summary>
        void Save(string json);

        /// <summary>Reads motor intensity, using the fallback for profiles created before rumble settings.</summary>
        int LoadRumble(int fallback);

        /// <summary>Saves motor intensity separately from the binding overrides.</summary>
        void SaveRumble(int level);
    }

    /// <summary>Stores the local control profile in its own Easy Save file.</summary>
    public sealed class EasySaveBindingStore : IBindingStore
    {
        private readonly string path;
        private readonly ES3Settings settings = new ES3Settings(ES3.Location.File);

        /// <summary>Opens the settings file in the supplied player profile.</summary>
        public EasySaveBindingStore(string directory) => path = Path.Combine(directory, "Controls.es3");

        /// <inheritdoc/>
        public string Load() => ES3.Load("bindings", path, string.Empty, settings);

        /// <inheritdoc/>
        public void Save(string json) => ES3.Save("bindings", json, path, settings);

        /// <inheritdoc/>
        public int LoadRumble(int fallback) => ES3.Load("rumble", path, fallback, settings);

        /// <inheritdoc/>
        public void SaveRumble(int level) => ES3.Save("rumble", level, path, settings);
    }
}
