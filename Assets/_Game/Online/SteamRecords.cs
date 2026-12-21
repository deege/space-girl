#if UNITY_STANDALONE
using System;
using System.Collections.Generic;
using Steamworks;
using UnityEngine;

namespace SpaceGirl
{
    /// <summary>Use existing Steamworks definitions only. Never create a leaderboard from an untrusted client.</summary>
    internal sealed class SteamRecords : IOnlinePlatform
    {
        private readonly uint app;
        private readonly Callback<UserStatsStored_t> stored;
        private readonly CallResult<LeaderboardFindResult_t> findUpload = CallResult<LeaderboardFindResult_t>.Create();
        private readonly CallResult<LeaderboardFindResult_t> findView = CallResult<LeaderboardFindResult_t>.Create();
        private readonly CallResult<LeaderboardScoreUploaded_t> upload = CallResult<LeaderboardScoreUploaded_t>.Create();
        private readonly CallResult<LeaderboardScoresDownloaded_t> download = CallResult<LeaderboardScoresDownloaded_t>.Create();
        private readonly Queue<double> uploads = new();
        private Action<bool> storing;
        private Action<bool, (string, int)[]> viewing;
        private double viewDeadline, submitDeadline;
        public string Name => "Steam";
        public string Player => SteamUser.BLoggedOn() ? SteamUser.GetSteamID().ToString() : null;
        public bool CanPostScore => !upload.IsActive() && !findUpload.IsActive() && uploads.Count < 10;

        /// <summary>Itch and standalone launches without this game's Steam context stay offline.</summary>
        internal static SteamRecords Create(uint app)
        {
            if (!SteamAPI.Init()) return null;
            if (SteamUtils.GetAppID().m_AppId == app) return new SteamRecords(app);
            SteamAPI.Shutdown();
            return null;
        }

        /// <summary>Steam loads the player's stats during client initialization.</summary>
        private SteamRecords(uint app)
        {
            this.app = app;
            stored = Callback<UserStatsStored_t>.Create(OnStored);
        }

        /// <summary>Use the same uppercase API names as the store setup sheet.</summary>
        internal static string ApiName(string key) => "UC_" + key.Replace('.', '_').Replace('-', '_').ToUpperInvariant();

        /// <inheritdoc/>
        public void Pump()
        {
            SteamAPI.RunCallbacks();
            double now = Time.realtimeSinceStartupAsDouble;
            while (uploads.Count > 0 && uploads.Peek() <= now) uploads.Dequeue();
            if (submitDeadline > 0 && now >= submitDeadline)
            {
                // The synchronizer retries from the local ledger after a lost client callback.
                findUpload.Cancel();
                upload.Cancel();
                storing = null;
                submitDeadline = 0;
            }
            if (viewing != null && now >= viewDeadline) EndView(false, null);
        }

        /// <inheritdoc/>
        public void Submit(string key, int? score, Action<bool> complete)
        {
            submitDeadline = Time.realtimeSinceStartupAsDouble + 30;
            string id = ApiName(key);
            if (!score.HasValue)
            {
                if (storing != null || !SteamUserStats.SetAchievement(id) || !SteamUserStats.StoreStats())
                    complete(false);
                else storing = complete;
                return;
            }
            string player = Player;
            findUpload.Set(SteamUserStats.FindLeaderboard(id), (found, failed) =>
            {
                if (failed || found.m_bLeaderboardFound == 0 || player == null || player != Player)
                {
                    complete(false);
                    return;
                }
                uploads.Enqueue(Time.realtimeSinceStartupAsDouble + 601);
                var call = SteamUserStats.UploadLeaderboardScore(found.m_hSteamLeaderboard,
                    ELeaderboardUploadScoreMethod.k_ELeaderboardUploadScoreMethodKeepBest, score.Value, null, 0);
                upload.Set(call, (result, error) => complete(!error && result.m_bSuccess != 0));
                if (!upload.IsActive()) complete(false);
            });
            if (!findUpload.IsActive()) complete(false);
        }

        /// <summary>Only a successful store for this app acknowledges the achievement.</summary>
        private void OnStored(UserStatsStored_t response)
        {
            if (response.m_nGameID != app) return;
            var done = storing;
            storing = null;
            done?.Invoke(response.m_eResult == EResult.k_EResultOK);
        }

        /// <inheritdoc/>
        public void Open(string board, Action<bool, (string name, int points)[]> complete)
        {
            if (Player == null) { complete(false, null); return; }
            if (board == null)
            {
                bool enabled = SteamUtils.IsOverlayEnabled();
                if (enabled) SteamFriends.ActivateGameOverlay("achievements");
                complete(enabled, null);
                return;
            }
            download.Cancel();
            viewing = complete;
            viewDeadline = Time.realtimeSinceStartupAsDouble + 15;
            findView.Set(SteamUserStats.FindLeaderboard(ApiName(board)), (found, failed) =>
            {
                if (failed || found.m_bLeaderboardFound == 0) { EndView(false, null); return; }
                download.Set(SteamUserStats.DownloadLeaderboardEntries(found.m_hSteamLeaderboard,
                    ELeaderboardDataRequest.k_ELeaderboardDataRequestGlobal, 1, 5), OnScores);
                if (!download.IsActive()) EndView(false, null);
            });
            if (!findView.IsActive()) EndView(false, null);
        }

        /// <summary>Copy Steam entries before returning from the download callback.</summary>
        private void OnScores(LeaderboardScoresDownloaded_t result, bool failed)
        {
            if (failed) { EndView(false, null); return; }
            var rows = new (string, int)[result.m_cEntryCount];
            for (int i = 0; i < rows.Length; i++)
            {
                if (!SteamUserStats.GetDownloadedLeaderboardEntry(result.m_hSteamLeaderboardEntries, i, out var entry, null, 0))
                {
                    EndView(false, null);
                    return;
                }
                string name = SteamFriends.GetFriendPersonaName(entry.m_steamIDUser);
                rows[i] = (name.Replace('\n', ' ').Replace('\r', ' '), entry.m_nScore);
            }
            EndView(true, rows);
        }

        /// <summary>Cancel obsolete reads so late callbacks cannot replace the active menu.</summary>
        private void EndView(bool success, (string, int)[] rows)
        {
            findView.Cancel();
            download.Cancel();
            var done = viewing;
            viewing = null;
            done?.Invoke(success, rows);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            stored.Dispose();
            findView.Dispose();
            findUpload.Dispose();
            upload.Dispose();
            download.Dispose();
            SteamAPI.Shutdown();
        }
    }
}
#endif
