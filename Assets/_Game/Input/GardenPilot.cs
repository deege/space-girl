using System;
using System.Numerics;

namespace SpaceGirl
{
    /// <summary>A reactive Garden pilot. Tracks one visible target and sidesteps the closest nearby seed.</summary>
    internal sealed class GardenPilot : IFlightInput
    {
        internal const string Version = "dodge-v1";
        private readonly IGardenWorldView field;

        /// <summary>Only the current playfield is available to this pilot.</summary>
        internal GardenPilot(IGardenWorldView field) => this.field = field;

        /// <inheritdoc/>
        public FlightCommand ReadTick(int tick)
        {
            var here = field.Torso;
            float targetY = 360, nearestX = 1281;
            foreach (var enemy in field.Flowers)
            {
                var point = enemy.Position;
                if (!Visible(point) || point.X <= here.X || point.X >= nearestX) continue;
                nearestX = point.X;
                targetY = point.Y + 10;
            }

            float vertical = Math.Abs(targetY - here.Y) > 5 ? Math.Sign(targetY - here.Y) : 0;
            float nearest = 85 * 85;
            foreach (var shot in field.Shots)
            {
                if (shot.Kind != ShotKind.Seed || !Visible(shot.Position)) continue;
                var offset = shot.Position - here;
                if (offset.LengthSquared() >= nearest || Vector2.Dot(offset, shot.Velocity) >= 0) continue;
                nearest = offset.LengthSquared();
                vertical = here.Y < 60 ? 1 : here.Y > 660 ? -1 : offset.Y >= 0 ? -1 : 1;
            }
            return new FlightCommand(new Vector2(0, vertical), fire: true, bomb: true);
        }

        /// <summary>Ignore off-screen actors even if the simulation has already admitted them.</summary>
        private static bool Visible(Vector2 position) =>
            position.X is >= 0 and < 1280 && position.Y is >= 0 and < 720;
    }
}
