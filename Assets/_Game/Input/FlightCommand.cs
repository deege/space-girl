using System.Numerics;

namespace SpaceGirl
{
    /// <summary>Controls for one simulation tick, shared by human input and recorded routes.</summary>
    internal readonly struct FlightCommand
    {
        internal readonly Vector2 Movement;
        internal readonly bool Fire;
        internal readonly bool Bomb;
        internal readonly bool Release;

        /// <summary>Captures movement and weapon intent, clamping diagonal input to unit length.</summary>
        internal FlightCommand(Vector2 movement, bool fire = false, bool bomb = false, bool release = false)
        {
            Movement = movement.LengthSquared() > 1 ? Vector2.Normalize(movement) : movement;
            Fire = fire;
            Bomb = bomb;
            Release = release;
        }
    }

    /// <summary>Produces the same tick-level commands from physical controls or a recorded route.</summary>
    internal interface IFlightInput
    {
        /// <summary>Returns the pilot command for the given zero-based simulation tick.</summary>
        FlightCommand ReadTick(int tick);
    }
}
