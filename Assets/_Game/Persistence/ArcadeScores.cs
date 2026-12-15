using System;
using System.IO;
using System.Linq;

namespace SpaceGirl
{
    /// <summary>One completed attempt in a local challenge table.</summary>
    [Serializable]
    public sealed class ArcadeScore
    {
        public string heroine;
        public int points;
        public bool cleared;
    }

    /// <summary>Challenge results never share a file or write operation with campaign progress.</summary>
    public interface IArcadeScores
    {
        /// <summary>Read a difficulty table for a stage or the complete boss sequence.</summary>
        ArcadeScore[] Read(string challenge, string difficulty);

        /// <summary>Post one finished attempt and return the updated top five.</summary>
        ArcadeScore[] Post(string challenge, string difficulty, ArcadeScore attempt);
    }

    /// <summary>Store each challenge and difficulty as an independent key under the local profile.</summary>
    public sealed class ArcadeScores : IArcadeScores
    {
        private readonly string path;
        private readonly ES3Settings settings = new(ES3.Location.File);

        /// <summary>Open the dedicated score file without creating a campaign slot.</summary>
        public ArcadeScores(string directory) => path = Path.Combine(directory, "Arcade.es3");

        /// <inheritdoc/>
        public ArcadeScore[] Read(string challenge, string difficulty)
        {
            string key = challenge + "/" + difficulty;
            return File.Exists(path) && ES3.KeyExists(key, path, settings)
                ? ES3.Load<ArcadeScore[]>(key, path, settings) : Array.Empty<ArcadeScore>();
        }

        /// <inheritdoc/>
        public ArcadeScore[] Post(string challenge, string difficulty, ArcadeScore attempt)
        {
            var scores = Read(challenge, difficulty).Append(attempt)
                .OrderByDescending(s => s.points).ThenByDescending(s => s.cleared).Take(5).ToArray();
            ES3.Save(challenge + "/" + difficulty, scores, path, settings);
            return scores;
        }
    }
}
