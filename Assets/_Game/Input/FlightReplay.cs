using System;
using System.Numerics;

namespace SpaceGirl
{
    /// <summary>Development replay of ordinary tick commands, indexed by stable campaign stage ID.</summary>
    [Serializable]
    internal sealed class FlightReplay
    {
        public Track[] stages;

        /// <summary>Opens an independent input cursor for a stage or returns null when no track was recorded.</summary>
        internal IFlightInput Open(string stageId)
        {
            var track = Array.Find(stages ?? Array.Empty<Track>(), candidate => candidate.stageId == stageId);
            return track?.commands is { Length: > 0 } ? new Cursor(track.commands) : null;
        }

        [Serializable]
        internal sealed class Track
        {
            public string stageId;
            public Command[] commands;
        }

        [Serializable]
        internal sealed class Command
        {
            public int tick;
            public float x, y;
            public bool fire, bomb, release;
        }

        private sealed class Cursor : IFlightInput
        {
            private readonly Command[] commands;
            private int index = -1;

            /// <summary>Starts before the first input change of an ordered track.</summary>
            internal Cursor(Command[] commands) => this.commands = commands;

            /// <inheritdoc/>
            public FlightCommand ReadTick(int tick)
            {
                while (index + 1 < commands.Length && commands[index + 1].tick <= tick) index++;
                if (index < 0) return default;
                var command = commands[index];
                return new FlightCommand(new Vector2(command.x, command.y), command.fire, command.bomb,
                    command.release && tick == command.tick);
            }
        }
    }
}
