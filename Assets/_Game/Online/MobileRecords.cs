#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace SpaceGirl
{
    /// <summary>Poll completed native tasks on the Unity thread. No callback targets outlive the scene.</summary>
    internal sealed class MobileRecords : IOnlinePlatform
    {
        private Action<bool> submitted;
        private int token;
        public bool CanPostScore => true;

#if UNITY_IOS
        private readonly string bundle;
        public string Name => "Game Center";
        public string Player => UCPlayer();

        /// <summary>Install GameKit's authentication handler once at launch.</summary>
        internal MobileRecords(string bundle)
        {
            this.bundle = bundle;
            UCLogin();
        }

        /// <summary>Start Game Center authentication.</summary>
        [DllImport("__Internal")] private static extern void UCLogin();
        /// <summary>Return the authenticated game-scoped player ID.</summary>
        [DllImport("__Internal")] private static extern string UCPlayer();
        /// <summary>Return the outstanding token, zero on success, or the negated token on failure.</summary>
        [DllImport("__Internal")] private static extern int UCResult();
        /// <summary>Report a score or completed achievement.</summary>
        [DllImport("__Internal")] private static extern void UCSubmit(int token, string id, int points);
        /// <summary>Present a Game Center dashboard.</summary>
        [DllImport("__Internal")] private static extern int UCOpen(string board);
#else
        private readonly Dictionary<string, string> ids;
        private readonly AndroidJavaClass bridge = new("com.deege.ultravioletchrome.online.PlayRecords");
        private static AndroidJavaObject Activity => UnityEngine.Android.AndroidApplication.currentActivity;
        private Action<bool, (string, int)[]> opening;
        private int viewToken;
        private double refresh, poll, viewTimeout;
        public string Name => "Google Play Games";
        public string Player => bridge.CallStatic<string>("player");

        /// <summary>Use automatic authentication until a player explicitly requests the native dashboard.</summary>
        internal MobileRecords(Dictionary<string, string> ids)
        {
            this.ids = ids;
            bridge.CallStatic("initialize", Activity);
        }
#endif
        /// <inheritdoc/>
        public void Submit(string key, int? score, Action<bool> complete)
        {
            submitted = complete;
            token++;
#if UNITY_IOS
            UCSubmit(token, OnlineSettings.AppleId(bundle, key), score ?? -1);
#else
            bridge.CallStatic("submit", Activity, token, Player, ids[key], score ?? -1);
#endif
        }

        /// <inheritdoc/>
        public void Pump()
        {
#if UNITY_ANDROID
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < poll) return;
            poll = now + .25;
            if (now >= refresh)
            {
                bridge.CallStatic("login", Activity);
                refresh = now + 30;
            }
            if (opening != null)
            {
                int status = bridge.CallStatic<int>("view");
                if (status != viewToken || now > viewTimeout)
                {
                    var callback = opening;
                    opening = null;
                    callback(status == 0, null);
                }
            }
#endif
            if (submitted == null) return;
#if UNITY_IOS
            int result = UCResult();
#else
            int result = bridge.CallStatic<int>("result");
#endif
            if (result == token) return;
            var done = submitted;
            submitted = null;
            done(result == 0);
        }

        /// <inheritdoc/>
        public void Open(string board, Action<bool, (string name, int points)[]> complete)
        {
#if UNITY_IOS
            complete(UCOpen(board == null ? null : OnlineSettings.AppleId(bundle, board)) != 0, null);
#else
            opening = complete;
            viewTimeout = Time.realtimeSinceStartupAsDouble + 60;
            bridge.CallStatic("open", Activity, ++viewToken, board == null ? "" : ids[board]);
#endif
        }

        /// <inheritdoc/>
        public void Dispose()
        {
#if UNITY_ANDROID
            bridge.Dispose();
#endif
        }
    }
}
#endif
