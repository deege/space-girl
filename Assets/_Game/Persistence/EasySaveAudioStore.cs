using System;
using System.IO;

namespace SpaceGirl
{
    /// <summary>Player volume preferences as percentages of the authored mix.</summary>
    [Serializable]
    public struct AudioLevels
    {
        public int master, music, effects;

        /// <summary>Creates a volume profile with each percentage limited to its supported range.</summary>
        public AudioLevels(int master, int music, int effects)
        {
            this.master = Math.Clamp(master, 0, 100);
            this.music = Math.Clamp(music, 0, 100);
            this.effects = Math.Clamp(effects, 0, 100);
        }

        public static AudioLevels Full => new AudioLevels(100, 100, 100);
    }

    /// <summary>Stores all three volume preferences as one local setting.</summary>
    public interface IAudioSettingsStore
    {
        /// <summary>Reads saved percentages, defaulting to the full authored mix on a fresh profile.</summary>
        AudioLevels Load();

        /// <summary>Commits the current volume preferences.</summary>
        void Save(AudioLevels levels);
    }

    /// <summary>Persists audio preferences in a dedicated Easy Save file.</summary>
    public sealed class EasySaveAudioStore : IAudioSettingsStore
    {
        private readonly string path;
        private readonly ES3Settings settings = new ES3Settings(ES3.Location.File);

        /// <summary>Uses the audio settings in the given player profile directory.</summary>
        public EasySaveAudioStore(string directory) => path = Path.Combine(directory, "Audio.es3");

        /// <inheritdoc/>
        public AudioLevels Load()
        {
            var saved = ES3.Load("volume", path, AudioLevels.Full, settings);
            return new AudioLevels(saved.master, saved.music, saved.effects);
        }

        /// <inheritdoc/>
        public void Save(AudioLevels levels) => ES3.Save("volume", levels, path, settings);
    }
}
