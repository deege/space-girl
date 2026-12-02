using System;
using System.IO;

namespace SpaceGirl
{
    /// <summary>Stores a single versioned checkpoint with Easy Save 3 in the supplied profile directory.</summary>
    public sealed class EasySaveRunStore : IRunSaveStore
    {
        private const string Key = "stageEntrance";
        private readonly string path;
        private readonly ES3Settings settings;

        /// <summary>Uses the same slot on each launch for a given profile directory.</summary>
        public EasySaveRunStore(string directory)
        {
            path = Path.Combine(directory, "Campaign.es3");
            settings = new ES3Settings(ES3.Location.File);
        }

        /// <inheritdoc/>
        public RunCheckpoint Load() => ES3.FileExists(path, settings) ? ES3.Load<RunCheckpoint>(Key, path, settings) : null;

        /// <inheritdoc/>
        public void Save(RunCheckpoint checkpoint)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string pending = path + "." + Guid.NewGuid().ToString("N") + ".pending";
            try
            {
                ES3.Save(Key, checkpoint, pending, settings);
                // Publish a finished ES3 file in one same-volume operation, leaving the previous slot readable during the write.
                if (File.Exists(path)) File.Replace(pending, path, null);
                else File.Move(pending, path);
            }
            finally
            {
                File.Delete(pending);
                File.Delete(pending + ".tmp");
            }
        }

        /// <inheritdoc/>
        public void Clear() => ES3.DeleteFile(path, settings);
    }
}
