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

        internal FlightCommand(Vector2 movement, bool fire = false, bool bomb = false, bool release = false)
        {
            Movement = movement.LengthSquared() > 1 ? Vector2.Normalize(movement) : movement;
            Fire = fire;
            Bomb = bomb;
            Release = release;
        }
    }

    internal interface IFlightInput
    {
        FlightCommand ReadTick(int tick);
    }
}
