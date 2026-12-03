#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SpaceGirl
{
    /// <summary>Reconstructs a Canyon Practice encounter for an editor-only controller handoff.</summary>
    internal sealed class CanyonRehearsal : IRunSaveStore, IPracticeUnlockStore
    {
        internal const string StageId = "chrome-canyon";
        internal const string LaunchKey = "SpaceGirl.CanyonRehearsal.Tick";
        private readonly FlightReplay replay;
        private readonly HashSet<string> reached = new();
        private RunCheckpoint checkpoint;
        internal int Tick { get; }

        /// <summary>Reads the recorded inputs once so retries repeat the same approach.</summary>
        internal CanyonRehearsal(int tick)
        {
            Tick = tick;
            replay = JsonUtility.FromJson<FlightReplay>(File.ReadAllText("Tools/Playtests/Campaign.json"));
        }

        /// <summary>Consumes the editor's one-shot request before Boot opens a progression store.</summary>
        internal static CanyonRehearsal TakeLaunch()
        {
            int tick = SessionState.GetInt(LaunchKey, -1);
            SessionState.EraseInt(LaunchKey);
            return tick < 0 ? null : new CanyonRehearsal(tick);
        }

        /// <summary>Advances the real simulation silently and leaves the next tick for live input.</summary>
        internal IGardenRun Prepare(GardenStageData stage, StageEntry entry, out float bank)
        {
            var pilot = replay.Open(StageId) ?? throw new InvalidDataException("Missing Chrome Canyon controller recording.");
            var run = new GardenEncounter(stage, entry, PracticeDifficulty.Normal);
            bank = 0;
            while (run.Tick < Tick && run.Hearts > 0 && !run.Cleared)
            {
                float y = run.Torso.Y;
                run.Step(pilot);
                bank = Mathf.Lerp(bank, (run.Torso.Y - y) * 1.65f, .25f);
            }
            return run;
        }

        /// <inheritdoc/>
        public RunCheckpoint Load() => checkpoint;
        /// <inheritdoc/>
        public void Save(RunCheckpoint value) => checkpoint = value;
        /// <inheritdoc/>
        public void Clear() => checkpoint = null;
        /// <inheritdoc/>
        string[] IPracticeUnlockStore.Load() => new List<string>(reached).ToArray();
        /// <inheritdoc/>
        public void Unlock(string stageId) => reached.Add(stageId);
    }
}
#endif
