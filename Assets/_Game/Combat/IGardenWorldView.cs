using System.Collections.Generic;
using System.Numerics;

namespace SpaceGirl
{
    /// <summary>Live, read-only playfield state. Actor identities stay stable from spawn to despawn.</summary>
    internal interface IGardenWorldView
    {
        int Tick { get; }
        int Multiplier { get; }
        PrismBeam Iris { get; }
        bool Pinball { get; }
        IReadOnlyList<PinBall> Balls { get; }
        IReadOnlyList<PinFixture> Fixtures { get; }
        IReadOnlyList<RaceObstacle> Course { get; }
        CanyonPassage Passage { get; }
        IReadOnlyList<int> BubbleVentTicks { get; }
        Vector2 Torso { get; }
        bool Protected { get; }
        IGardenSection Section { get; }
        float SkyPhase { get; }
        System.Numerics.Vector2? CameraTravel { get; }
        float FarScroll { get; }
        float MiddleScroll { get; }
        float GroundScroll { get; }
        IReadOnlyList<IFlowerView> Flowers { get; }
        IReadOnlyList<IIslandView> Islands { get; }
        IReadOnlyList<IGardenActorView> Rescues { get; }
        IReadOnlyList<IGardenActorView> Records { get; }
        int RecordsCollected { get; }
        IReadOnlyList<IShotView> Shots { get; }
        IReadOnlyList<PowerTrace> Powers { get; }
        int Power { get; }
        int Kittens { get; }
        /// <summary>First displayed tick and participating companions of the most recent support volley.</summary>
        (int tick, int count) KittenVolley { get; }
        Vector2? Prism { get; }
        PrismKind PrismColor { get; }
        Vector2 PulseOrigin { get; }
        float PulseRadius { get; }

        /// <summary>Returns the playfield position shared by an orbiting kitten and its weapon muzzle.</summary>
        Vector2 KittenPosition(int index);
    }

    /// <summary>Current location in playfield pixels, measured from the upper left.</summary>
    internal interface IGardenActorView
    {
        Vector2 Position { get; }
    }

    internal interface IFlowerView : IGardenActorView
    {
        PrismBeam Beam { get; }
        int SolidIn { get; }
        string Enemy { get; }
        CanyonMachine Machine { get; }
        IFlowerView LinkedPlug { get; }
        TapeLoop Recording { get; }
        float LaneChange { get; }
        int Age { get; }
        IReadOnlyList<Vector2> Tail { get; }
        int TicksSinceHit { get; }
        BossAct Act { get; }
        bool Boss { get; }
        bool Soloist { get; }
        bool Solar { get; }
        int Radius { get; }
        int? SolarGap { get; }
        bool Rooted { get; }
        bool InSecondPhase { get; }
        float HealthFraction { get; }
        int Bank { get; }
        int VolleyCount { get; }
        int WarningTicks { get; }
        string Attack { get; }
        string PrismTarget { get; }
        float? RailLaneY { get; }
        bool RailLive { get; }
        Vector2 LungeDirection { get; }
        Vector2 RailMuzzle { get; }
        Vector2 RailDirection { get; }
        int TicksUntilVolley { get; }
        int TicksSinceVolley { get; }
        int? EchoDelay { get; }
    }

    internal interface IIslandView : IGardenActorView
    {
        Vector2 Arm { get; }
        string Prop { get; }
        int Age { get; }
        int Width { get; }
        int Height { get; }
    }

    internal interface IShotView : IGardenActorView
    {
        ShotKind Kind { get; }
        SeedPattern Pattern { get; }
        TapeLoop Playback { get; }
        string Emitter { get; }
        bool BossShot { get; }
        int SeedRadius { get; }
        string GroundSource { get; }
        float TravelTicks { get; }
        float BurstIn { get; }
        Vector2 Velocity { get; }
    }

    /// <summary>Host access to a single run. Each step replaces the contents of the tick event list.</summary>
    internal interface IGardenRun : IGardenReadout
    {
        IGardenWorldView World { get; }
        bool Cleared { get; }
        int Groove { get; }
        int Multiplier { get; }
        int Reserve { get; }
        PracticeDifficulty Difficulty { get; }
        StageResult Result { get; }
        IReadOnlyList<GardenEvent> Events { get; }

        /// <summary>Consumes one tick of input and resolves spawns, collisions, awards, and completion in order.</summary>
        void Step(IFlightInput input);
    }
}
