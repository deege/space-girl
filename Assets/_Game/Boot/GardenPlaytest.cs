using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SpaceGirl
{
    /// <summary>One development-player attempt. Flush receipts as they happen so a watchdog can recover partial runs.</summary>
    internal sealed class GardenPlaytest : IFlightInput, IDisposable
    {
        [Serializable]
        private sealed class Receipt
        {
            public int tick, hearts, power, charges, kittens, score;
            public string kind, source;
            public float x, y;
        }

        internal int Seed { get; }
        private readonly StreamWriter events, commands;
        private IFlightInput pilot;
        private FlightCommand last;
        private readonly List<Flower> active = new();
        private GardenEncounter run;
        private System.Numerics.Vector2 previous;

        /// <summary>Creates an exclusive journal next to the attempt's isolated profile.</summary>
        internal GardenPlaytest(string scratch, int seed, bool usePilot)
        {
            Seed = seed;
            Directory.CreateDirectory(scratch);
            events = Journal(scratch, "events.jsonl");
            if (usePilot) commands = Journal(scratch, "commands.jsonl");
        }

        /// <summary>Never replace an existing attempt's evidence.</summary>
        private static StreamWriter Journal(string scratch, string name) =>
            new StreamWriter(File.Open(Path.Combine(scratch, name), FileMode.CreateNew)) { AutoFlush = true };

        /// <summary>Attaches to the actual campaign encounter before tick zero. Never fall back to live controls.</summary>
        internal IFlightInput Begin(GardenEncounter encounter, IFlightInput replay)
        {
            run = encounter;
            previous = run.Torso;
            run.WaveSpawned += Spawn;
            Record("Start", run.Heroine.ToString(), 0);
            if (commands == null) return replay ?? throw new InvalidDataException("Missing Midnight Garden replay.");
            Record("Pilot", GardenPilot.Version, 0);
            pilot = new GardenPilot(run.World);
            return this;
        }

        /// <summary>Persist pilot changes before combat consumes them. Release is a one-tick edge in FlightReplay.</summary>
        public FlightCommand ReadTick(int tick)
        {
            var command = pilot.ReadTick(tick);
            if (tick == 0 || command.Movement != last.Movement || command.Fire != last.Fire ||
                command.Bomb != last.Bomb || command.Release)
                commands.WriteLine(JsonUtility.ToJson(new FlightReplay.Command
                {
                    tick = tick, x = command.Movement.X, y = command.Movement.Y,
                    fire = command.Fire, bomb = command.Bomb, release = command.Release
                }));
            last = command;
            return command;
        }

        /// <summary>Uses authored IDs for regular waves, patrol members and bosses.</summary>
        private void Spawn(Flower flower)
        {
            active.Add(flower);
            Record(Category(flower) + "Start", flower.Wave.id, run.Tick);
        }

        /// <summary>Separates staggered patrol members from the hand-authored wave track.</summary>
        private static string Category(Flower flower) => flower.Boss ? "Boss" :
            flower.Enemy == GardenPatrol.Enemy ? "Patrol" : "Wave";

        /// <summary>Uses the same zero-based tick as ReadTick, before the next step clears the cues.</summary>
        internal void AfterTick()
        {
            int tick = run.Tick - 1;
            if (run.Torso != previous) Record("Move", "", tick);
            previous = run.Torso;
            foreach (var cue in run.Events)
            {
                if (cue.Cue is Cue.Fire or Cue.Bomb or Cue.Hurt or Cue.Power or Cue.PrismRelease or
                    Cue.BossPhase or Cue.Rescue or Cue.Burst)
                    Record(cue.Cue.ToString(), cue.Source, tick);
                if (cue.Cue == Cue.Hurt && run.Hearts == 0) Record("Death", cue.Source, tick);
            }
            active.RemoveAll(Ended);
            if (run.Tick % GardenTuning.Hz == 0) Record("Clock", "", tick);
        }

        /// <summary>Observe removal after either a defeat or a live despawn, including same-tick kills.</summary>
        private bool Ended(Flower flower)
        {
            if (run.Flowers.Contains(flower)) return false;
            Record(Category(flower) + "End", flower.Wave.id, run.Tick - 1);
            return true;
        }

        /// <summary>Only acknowledge completion after the standard Results screen has opened.</summary>
        internal void Results()
        {
            Record("Results", run.Cleared ? "clear" : "death", run.Tick - 1);
            Application.Quit();
        }

        /// <summary>Snapshots gameplay state alongside each observed event.</summary>
        private void Record(string kind, string source, int tick) => events.WriteLine(JsonUtility.ToJson(new Receipt
        {
            tick = tick, kind = kind, source = source, x = run.Torso.X, y = run.Torso.Y, hearts = run.Hearts,
            score = run.Score, power = run.Power, charges = run.Charges, kittens = run.Kittens
        }));

        /// <inheritdoc/>
        public void Dispose()
        {
            if (run != null) run.WaveSpawned -= Spawn;
            commands?.Dispose();
            events.Dispose();
        }
    }
}
