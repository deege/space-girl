using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SpaceGirl
{
    /// <summary>Public product identifiers only. Empty fields leave the corresponding player offline.</summary>
    [Serializable]
    internal sealed class OnlineSettings
    {
        public string steamAppId, gameCenterBundle, googlePackage, googleProject;
        public Mapping[] googleIds;

        /// <summary>Google assigns opaque identifiers in Play Console.</summary>
        [Serializable]
        internal sealed class Mapping
        {
            public string key, id;
        }

        /// <summary>Read the same configuration in the export hook and the installed player.</summary>
        internal static OnlineSettings Load() =>
            JsonUtility.FromJson<OnlineSettings>(Resources.Load<TextAsset>("OnlineServices").text);

        /// <summary>Derive the board name from the same key used by the offline score store.</summary>
        internal static string Board(string challenge, string difficulty) =>
            "score." + challenge + "." + difficulty.ToLowerInvariant();

        /// <summary>Use the same uppercase API names as the store setup sheet.</summary>
        internal static string SteamName(string key) => "UC_" + key.Replace('.', '_').Replace('-', '_').ToUpperInvariant();

        /// <summary>Use identical Game Center identifiers for submission and native presentation.</summary>
        internal static string AppleId(string bundle, string key) => bundle + "." + key.Replace('-', '_');

        /// <summary>Require the full, unambiguous Play Console mapping before enabling Android.</summary>
        internal Dictionary<string, string> GoogleMap(IEnumerable<string> stages)
        {
            var ids = googleIds.ToDictionary(item => item.key, item => item.id);
            var boards = stages.Concat(new[] { "campaign", IArcadeScores.BossRush })
                .SelectMany(stage => OnlineRecords.Difficulties.Select(level => Board(stage, level)));
            if (!boards.Concat(CampaignClearLedger.Awards.Select(id => "award." + id)).ToHashSet().SetEquals(ids.Keys) ||
                ids.Values.Any(string.IsNullOrWhiteSpace) || ids.Values.Distinct().Count() != ids.Count)
                throw new InvalidDataException("Expected a distinct Google Play Games ID for each achievement and board.");
            return ids;
        }
    }

    /// <summary>Callbacks run on Unity's main thread. A null score denotes an achievement.</summary>
    internal interface IOnlinePlatform : IDisposable
    {
        string Name { get; }
        string Player { get; }
        bool CanPostScore { get; }
        /// <summary>Dispatch pending native callbacks.</summary>
        void Pump();
        /// <summary>Complete after the service acknowledges the request.</summary>
        void Submit(string key, int? score, Action<bool> complete);
        /// <summary>Open native UI or return global rows for display in the game.</summary>
        void Open(string board, Action<bool, (string name, int points)[]> complete);
    }

    /// <summary>Rebuild pending work from durable local records. Acknowledged personal bests survive restarts.</summary>
    internal sealed class OnlineRecords : IDisposable
    {
        internal static readonly string[] Difficulties = { "Easy", "Normal", "Hard" };
        private readonly IOnlinePlatform platform;
        private readonly string receiptPath;
        private readonly ICampaignProgressStore progress;
        private readonly IArcadeScores arcade;
        private readonly string[] challenges;
        private readonly Dictionary<string, int> pending = new();
        private readonly Dictionary<string, double> retry = new();
        private Receipts receipts;
        private string active;
        private double deadline, nextPoll;
        private int generation;
        private bool dirty = true, disabled;
        internal string Name => platform.Name;

        /// <summary>Bind submissions to the first authenticated account for this local profile.</summary>
        [Serializable]
        private sealed class Receipts
        {
            public string player;
            public List<string> keys = new();
            public List<int> values = new();
        }

        /// <summary>Build only for a configured full player, never for editor simulations.</summary>
        internal static OnlineRecords Connect(string directory, ICampaignProgressStore progress, IArcadeScores arcade, string[] stages)
        {
#if !UNITY_EDITOR
            try
            {
                var config = OnlineSettings.Load();
                IOnlinePlatform provider = null;
#if UNITY_STANDALONE
                if (uint.TryParse(config.steamAppId, out var app) && app > 0)
                    provider = SteamRecords.Create(app);
#elif UNITY_IOS
                if (config.gameCenterBundle == Application.identifier) provider = new MobileRecords(config.gameCenterBundle);
#elif UNITY_ANDROID
                if (config.googlePackage == Application.identifier && !string.IsNullOrEmpty(config.googleProject))
                    provider = new MobileRecords(config.GoogleMap(stages));
#endif
                if (provider != null) return new OnlineRecords(directory, provider, progress, arcade, stages);
            }
            catch (Exception error) { Debug.LogWarning($"Online services unavailable: {error.Message}"); }
#endif
            return null;
        }

        /// <summary>Keep online receipts separate from campaign checkpoints and local high scores.</summary>
        internal OnlineRecords(string directory, IOnlinePlatform platform, ICampaignProgressStore progress,
            IArcadeScores arcade, string[] stages)
        {
            this.platform = platform;
            this.progress = progress;
            this.arcade = arcade;
            receiptPath = Path.Combine(directory, platform.Name + ".json");
            challenges = stages.Append(IArcadeScores.BossRush).ToArray();
        }

        /// <summary>Refresh only after a local write, outside gameplay.</summary>
        internal void Changed() => dirty = true;

        /// <summary>Persist identity before sending any data, then update only confirmed receipts.</summary>
        private void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(receiptPath));
            string temp = receiptPath + ".pending";
            File.WriteAllText(temp, JsonUtility.ToJson(receipts));
            if (File.Exists(receiptPath)) File.Replace(temp, receiptPath, null);
            else File.Move(temp, receiptPath);
        }

        /// <summary>Each board retains the highest eligible result, including challenges ended by defeat.</summary>
        private void Refresh()
        {
            var ledger = progress.LoadLedger();
            foreach (string award in CampaignClearLedger.Awards)
                if (ledger.unlocked.Contains(award)) Queue("award." + award, -1);
            foreach (string difficulty in Difficulties)
            {
                var leaders = ledger.Leaders(difficulty);
                if (leaders.Length > 0) Queue(OnlineSettings.Board("campaign", difficulty), leaders[0].totalScore);
                foreach (string challenge in challenges)
                {
                    var scores = arcade.Read(challenge, difficulty);
                    if (scores.Length > 0) Queue(OnlineSettings.Board(challenge, difficulty), scores[0].points);
                }
            }
            dirty = false;
        }

        /// <summary>Coalesce multiple improvements while an earlier upload is outstanding.</summary>
        private void Queue(string key, int value)
        {
            int index = receipts.keys.IndexOf(key);
            if (index >= 0 && receipts.values[index] >= value) return;
            pending[key] = value;
        }

        /// <summary>Keep callbacks moving during play but start new submissions only in menus.</summary>
        internal void Tick(double now, bool inMenu)
        {
            if (disabled) return;
            try
            {
                platform.Pump();
                if (!inMenu || now < nextPoll) return;
                nextPoll = now + 1;
                string player = platform.Player;
                if (string.IsNullOrEmpty(player)) return;
                if (receipts == null)
                {
                    if (File.Exists(receiptPath))
                        receipts = JsonUtility.FromJson<Receipts>(File.ReadAllText(receiptPath));
                    else
                    {
                        receipts = new Receipts { player = player };
                        Save();
                    }
                }
                if (receipts == null || receipts.player != player)
                {
                    disabled = true;
                    Debug.LogWarning("Different online account detected. This profile will stay local.");
                    return;
                }
                if (active != null && now >= deadline) Finish(generation, false);
                if (active != null) return;
                if (dirty) Refresh();
                foreach (var item in pending)
                {
                    if (retry.TryGetValue(item.Key, out var after) && now < after) continue;
                    if (item.Value >= 0 && !platform.CanPostScore) continue;
                    active = item.Key;
                    deadline = now + 30;
                    int request = ++generation;
                    platform.Submit(active, item.Value < 0 ? null : item.Value, success => Finish(request, success));
                    break;
                }
            }
            catch (Exception error)
            {
                disabled = true;
                Debug.LogWarning($"Online sync stopped. Local records remain available. {error.Message}");
            }
        }

        /// <summary>Late replies and failed submissions must never acknowledge a different request.</summary>
        private void Finish(int request, bool success)
        {
            if (disabled || request != generation || active == null) return;
            string key = active;
            active = null;
            if (!success || platform.Player != receipts.player)
            {
                retry[key] = deadline + 30;
                return;
            }
            int index = receipts.keys.IndexOf(key);
            if (index < 0)
            {
                receipts.keys.Add(key);
                receipts.values.Add(pending[key]);
            }
            else receipts.values[index] = pending[key];
            pending.Remove(key);
            Save();
        }

        /// <summary>Keep local navigation available when the platform client is unavailable.</summary>
        internal void Open(string board, Action<bool, (string name, int points)[]> complete)
        {
            try
            {
                if (!disabled) { platform.Open(board, complete); return; }
            }
            catch (Exception error) { Debug.LogWarning(error.Message); }
            complete(false, null);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            generation++;
            platform.Dispose();
        }
    }
}
