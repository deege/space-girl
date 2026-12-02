using System;
using System.IO;

namespace SpaceGirl
{
    /// <summary>Records the permanent set of campaign stage IDs available in Practice.</summary>
    public interface IPracticeUnlockStore
    {
        /// <summary>Reads previously reached stage IDs, returning an empty collection on a fresh profile.</summary>
        string[] Load();

        /// <summary>Adds a reached stage without replacing other unlocks.</summary>
        void Unlock(string stageId);
    }

    /// <summary>Stores each reached stage as a key in a dedicated Easy Save file.</summary>
    public sealed class EasySavePracticeStore : IPracticeUnlockStore
    {
        private readonly string path;
        private readonly ES3Settings settings = new ES3Settings(ES3.Location.File);

        /// <summary>Opens the unlock file in the player's local profile.</summary>
        public EasySavePracticeStore(string directory) => path = Path.Combine(directory, "Practice.es3");

        /// <inheritdoc/>
        public string[] Load() => ES3.FileExists(path, settings) ? ES3.GetKeys(path, settings) : Array.Empty<string>();

        /// <inheritdoc/>
        public void Unlock(string stageId) => ES3.Save(stageId, true, path, settings);
    }
}
