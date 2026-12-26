using System;
using System.Collections.Generic;
using System.Numerics;

namespace SpaceGirl
{
    /// <summary>Keeps reef hit locations, shell protection and the animated windup on the same tick.</summary>
    internal static class ReefPose
    {
        internal const int VentRadius = 60, VentTop = 140;
        internal const int SquidStop = 315, SquidLaunch = SquidStop + GardenTuning.Hz;

        /// <summary>Drifts bubble vents left at 150 pixels per second.</summary>
        internal static float VentX(int age) => 1330 - age * 2.5f;

        /// <summary>Open over half a second, hold through the shot, then settle back into the reef.</summary>
        internal static float Opening(IFlowerView enemy) => Math.Clamp(Math.Max(
            1 - enemy.TicksUntilVolley / 30f, (48 - enemy.TicksSinceVolley) / 24f), 0, 1);

        /// <summary>Tracks the Garden Eel's head relative to its fixed burrow, in playfield pixels.</summary>
        internal static float HeadOffset(IFlowerView enemy) => 22 - 44 * Opening(enemy);
    }

    internal sealed class Flower : IFlowerView
    {
        internal const float EelLength = 134;
        internal const int EelInset = 9, ZeppelinInset = 12;
        internal const int CruiserHalfLength = 25, ZeppelinHalfLength = 50;
        internal readonly Wave Wave;
        public CanyonMachine Machine { get; }
        internal Flower Partner;
        public PrismBeam Beam { get; internal set; }
        public IFlowerView LinkedPlug => Partner?.Health > 0 ? Partner : null;
        public TapeLoop Recording { get; }
        public float LaneChange => Wave.y < 340 ? 120 : -120;
        internal readonly GardenIsland Perch;
        internal Vector2? RailTarget;
        public float? RailLaneY => RailTarget?.Y;
        public bool RailLive => RailLaneY.HasValue && TicksSinceVolley < GardenTuning.RailLiveTicks;
        public Vector2 LungeDirection { get; internal set; }
        public Vector2 RailMuzzle => Wave.attack == "rail-salvo"
            ? new Vector2(Position.X - 44, RailLaneY ?? Position.Y)
            : Position - new Vector2(44, 14);

        /// <summary>Pivot the moving cutter through its locked point. The Warden fires horizontally.</summary>
        public Vector2 RailDirection
        {
            get
            {
                if (Wave.attack != "chrome-cutter" || !RailTarget.HasValue) return -Vector2.UnitX;
                var aim = RailTarget.Value - RailMuzzle;
                aim.X = Math.Min(-1, aim.X);
                return Vector2.Normalize(aim);
            }
        }
        Vector2 IGardenActorView.Position => Position;
        internal Vector2 Position;
        internal Vector2 PreviousPosition { get; private set; }
        public int Age { get; private set; }
        internal Vector2 Detour;
        internal readonly Vector2[] Links, LinkDetours;
        public IReadOnlyList<Vector2> Tail => Links;
        internal int Health, NextVolley, StoredBalls;
        public int VolleyCount { get; internal set; }
        internal GrazePass Graze;
        internal int? LastVolleyAge;
        internal int? LastHitAge;
        internal float EchoAngle;
        internal readonly float Phase;
        public bool Rooted => Perch != null || Wave.rooted || Wave.enemy == "VelvetSnaptrap";
        // Ground targets that crawl or jump still need to pass the foreground.
        internal bool Mobile => Wave.speed > 0 && Wave.holdX == 0 && !Boss && Machine == null && Perch == null &&
            (!Rooted || Enemy is "SeaCucumber" or "GraveyardGreaser");
        internal bool WindingUp =>
            Enemy == "JetSquid" && Age > ReefPose.SquidStop && Age <= ReefPose.SquidLaunch ||
            Enemy == "ScreamCrawler" && Age >= HauntedDriveIn.Listen && Age < HauntedDriveIn.Lunge ||
            Enemy == "PhantomCruiser" && Age < HauntedDriveIn.Charge ||
            Enemy == "SlingShot" && TicksUntilVolley is > 0 and < 32;
        public BossAct Act { get; internal set; }
        public bool Boss => Wave.boss || Wave.midBoss;
        public bool Soloist => Wave.soloist;
        public int SolidIn { get; internal set; }
        public string Enemy => Wave.enemy;
        public int TicksSinceHit => LastHitAge.HasValue ? Age - LastHitAge.Value : int.MaxValue;
        public bool InSecondPhase => Boss && Health <= MaxHealth / 2;
        public float HealthFraction => Health / (float)MaxHealth;
        public int TicksUntilVolley => NextVolley - Age;
        public int TicksSinceVolley => LastVolleyAge.HasValue ? Age - LastVolleyAge.Value : int.MaxValue;
        public int? EchoDelay { get; }
        public bool Solar => Wave.attack == "solar-fan";
        internal int? CoreRadius;
        public int Radius => Act?.Radius ?? CoreRadius ?? (Solar ? 96 : Boss ? 86 :
            Enemy == "PinWizard" ? 41 : Enemy == "Zeppelin" ? 47 : Enemy == "WeatherBalloon" ? 23 + Math.Min(Age / 5, 31) :
            Enemy == "GardenEel" ? 17 : Enemy == "SeaCucumber" ? 21 : Rooted ? 34 : 22);
        public int WarningTicks { get; internal set; } = 30;
        public int Bank => VolleyCount % 2 == 0 ? -1 : 1;
        public string Attack => Wave.attack;
        public string PrismTarget => Wave.prismTarget;
        public int? SolarGap => Solar && VolleyCount % 2 == 0
            ? 360 + (VolleyCount % 4 == 0 ? -1 : 1) * (InSecondPhase ? 114 : 86) : (int?)null;
        internal int MaxHealth { get; }
        internal int MinFightTicks { get; }
        private int StartX => Wave.startX > 0 ? Wave.startX : 1330;

        /// <summary>Places a flower on its entry lane and initializes health and the first volley from its wave.</summary>
        internal Flower(Wave wave, float phase, int firstVolley, GardenIsland perch, int difficulty = 0)
        {
            Wave = wave;
            if (wave.attack == "echo" && difficulty >= 0) EchoDelay = 24;
            if (wave.enemy is "BooCrew" or "PhantomCruiser") SolidIn = HauntedDriveIn.Warning + 1;
            if (wave.attack == "playback") Recording = new TapeLoop();
            if (wave.attack is "rotor" or "gate") Machine = new CanyonMachine(wave);
            Links = wave.enemy is "RibbonWorm" or "ChainWorm" or "KiteViper" ? new Vector2[9] : Array.Empty<Vector2>();
            LinkDetours = Links.Length == 0 ? Array.Empty<Vector2>() : new Vector2[Links.Length];
            Phase = phase;
            Perch = perch;
            Position = perch?.PlantPosition ?? new Vector2(StartX,
                wave.y + (wave.riseTicks > 0 ? wave.risePixels : 0));
            MaxHealth = wave.health > 0 ? wave.health : Rooted ? 60 : 24;
            if (Boss)
            {
                MaxHealth += MaxHealth * difficulty / 10;
                MinFightTicks = wave.minFightTicks + wave.minFightTicks * difficulty / 10;
            }
            Health = MaxHealth;
            NextVolley = wave.Fires ? firstVolley : int.MaxValue;
            if (Links.Length > 0) Wriggle();
        }

        /// <summary>Samples the head's path at fixed distances so every link follows the same bends.</summary>
        private void Wriggle()
        {
            float travel = Age * (Wave.speed / (float)GardenTuning.Hz);
            Position.Y = Wave.y + Wave.sway * (float)Math.Sin(travel / 66);
            for (int i = 0; i < Links.Length; i++)
            {
                float behind = (i + 1) * 27;
                Links[i] = new Vector2(Position.X + behind, Wave.y + Wave.sway * (float)Math.Sin((travel - behind) / 66));
            }
        }

        /// <summary>Tests the complete moving silhouette once per shot or pilot contact.</summary>
        internal bool Touches(Vector2 point, float radius)
        {
            if (SolidIn > 0) return false;
            if (Enemy == "SpectralProjector")
            {
                float lens = radius - Radius + 54;
                return Vector2.DistanceSquared(Position + HauntedDriveIn.Lens, point) <= lens * lens;
            }
            if (Enemy is "PhantomCruiser" or "ScreamCrawler")
                return CanyonMachine.HitsSegment(point - Position, new Vector2(CruiserHalfLength, 0), radius, true);
            if (Vector2.DistanceSquared(Position, point) <= radius * radius) return true;
            if (Enemy == "Zeppelin")
                return CanyonMachine.HitsSegment(point - Position, new Vector2(ZeppelinHalfLength, 0), radius - ZeppelinInset, true);
            if (Enemy == "ElectricEel")
            {
                // The narrow core is hittable. Spare the player contact with the outer sparks.
                float behind = Math.Clamp(point.X - Position.X, 0, EelLength);
                float reach = radius - EelInset;
                return Vector2.DistanceSquared(Position + new Vector2(behind, 0), point) <= reach * reach;
            }
            foreach (var link in Links)
                if (Vector2.DistanceSquared(link, point) <= radius * radius) return true;
            return false;
        }

        /// <summary>Retains a long enemy until its last segment leaves the playfield.</summary>
        internal bool Departed => Enemy == "RedBaroness" ? Position.X > 1350 : Machine?.Rotor == true ? Position.X < -Math.Abs(Machine.Span) - 20 :
            Enemy == "ElectricEel" ? Position.X < -165 :
            (Links.Length == 0 ? Position.X : Links[^1].X) < -60;

        /// <summary>Skate around a moving lane center. Reserve the whole arc before turning at a wall.</summary>
        private void Skate(CanyonPassage rink, bool conveyor)
        {
            float turn = Age * (2 * MathF.PI / Wave.swayTicks) + Phase;
            float stride = Wave.swayTicks * (conveyor ? .38f : .35f);
            Position.X = StartX - Age * (Wave.speed / (float)GardenTuning.Hz) + stride * MathF.Cos(turn);

            // Use the same clearance on flats and diagonals so the center stays continuous across joints.
            var gap = rink.Opening(Position.X, Wave.tick + Age - 1);
            float clearance = (Radius + 13) * MathF.Sqrt(2);
            float top = Math.Max(0, gap.X) + clearance;
            float bottom = Math.Min(720, gap.Y) - clearance;
            float swing = Math.Min(Math.Abs(Wave.sway) * 1.5f, (bottom - top) * .5f);
            // Fit the whole formation into the conveyor opening instead of stacking outlying lanes on a wall.
            float center = conveyor
                ? top + swing + (bottom - top - 2 * swing) * (Wave.y / 720f)
                : Math.Clamp(Wave.y, top + swing, bottom - swing);
            Position.Y = center + Math.Sign(Wave.sway) * swing * MathF.Sin(turn);
        }

        /// <summary>Saves the last position and advances the authored path before ClearTerrain reapplies the detour.</summary>
        internal void Fly(CanyonPassage rink = null, bool conveyor = false)
        {
            PreviousPosition = Position;
            Position -= Detour;
            Age++;
            if (rink != null && Wave.speed == rink.speed && Wave.swayTicks > 0)
            {
                Skate(rink, conveyor);
                return;
            }
            Machine?.Advance(Wave.tick + Age, Age);
            if (Enemy == "JetSquid" && Age > ReefPose.SquidStop)
            {
                // Stop drifting for the warning, then launch straight up through that exact lane.
                if (Age > ReefPose.SquidLaunch) Position.Y -= 12;
                return;
            }
            if (Perch != null)
            {
                Position = Perch.PlantPosition;
                if (Enemy == "GardenEel") Position.Y += ReefPose.HeadOffset(this);
                return;
            }
            float speed = Mobile && !WindingUp ? Math.Max(Wave.speed, GardenTuning.MinimumFlightSpeed) : Wave.speed;
            Position.X -= speed / GardenTuning.Hz;
            if (Links.Length > 0)
            {
                Wriggle();
                return;
            }
            // A boss must stay reachable until defeated, including waves that omit a hold point.
            int holdX = Wave.holdX > 0 ? Wave.holdX : Boss ? 1050 : 0;
            if (holdX > 0) Position.X = Math.Max(holdX, Position.X);
            // A supporting act that survives its window retreats before the next section.
            if (Wave.midBoss && Age > Wave.lifetime - 60)
                Position.X += (Age - Wave.lifetime + 60) * 8;
            // Authored skating arcs set a full cycle in ticks. Other flights keep their original cadence.
            float travel = Wave.swayTicks > 0 ? Age * (2 * MathF.PI / Wave.swayTicks) : Age / 45f;
            // Records enter near the edge, cut across the lane and bank back to the same edge.
            Position.Y = Wave.y + Wave.sway * (float)(Enemy == GardenPatrol.Vinyl
                ? Math.Cos(Age / 42f) : Math.Sin(travel + Phase));
            if (Attack == "lane-change")
            {
                float t = LastVolleyAge.HasValue ? 1 : Math.Clamp(1 - TicksUntilVolley / 24f, 0, 1);
                Position.Y += LaneChange * t * t * (3 - 2 * t);
            }
            if (Age < Wave.riseTicks)
            {
                float remaining = 1f - (float)Age / Wave.riseTicks;
                Position.Y += Wave.risePixels * remaining * remaining;
            }
        }
    }

    internal sealed class GardenIsland : IIslandView
    {
        internal readonly GardenIslandData Data;
        Vector2 IGardenActorView.Position => Position;
        internal Vector2 Position;
        public int Age { get; private set; }
        internal Vector2 Travel { get; private set; }
        private readonly Vector2? entryCamera;
        internal bool Touching;
        public Vector2 Arm { get; private set; }
        public string Prop => Data.prop;
        public int Width => Data.width;
        public int Height => Data.height;
        // Sink the leaves into the leading half of the rim, keeping the mouth clear.
        internal Vector2 PlantPosition => Position - new Vector2(Width * .2f, Height * .5f + 38);

        /// <summary>Places a solid island at its authored entry point or the default right edge.</summary>
        internal GardenIsland(GardenIslandData data, Vector2? cameraTravel)
        {
            Data = data;
            entryCamera = data.anchoredToRoute ? cameraTravel : null;
            Position = new Vector2(data.EntryX, data.y);
        }

        /// <summary>Shares the solid silhouette between torso contact and shot interception.</summary>
        internal bool Touches(Vector2 point, float radius)
        {
            var offset = point - Position;
            if (Prop == "film")
                offset.Y -= HauntedDriveIn.Curl(Math.Clamp(offset.X, -Width / 2f, Width / 2f), Age);
            if (Prop == "speaker" && offset.Y > -Height * .16f + radius)
                return Math.Abs(offset.X) < 7 + radius && offset.Y < Height / 2f + radius;
            if (Data.spin == 0)
                return Math.Abs(offset.X) < Width / 2f - 10 + radius && Math.Abs(offset.Y) < Height / 2f - 10 + radius;
            float hub = Height / 2f + radius;
            return offset.LengthSquared() <= hub * hub ||
                CanyonMachine.HitsSegment(offset, Arm, radius + CanyonMachine.BladeRadius, true);
        }

        private const int FactoryCycle = 240, ExtensionStart = 96;
        internal bool LaunchFireball => Prop == "vent" && Age % FactoryCycle == ExtensionStart;

        /// <summary>Light the upcoming stroke for one second before extension.</summary>
        internal static bool FactoryWarning(int age) =>
            age % FactoryCycle is >= (ExtensionStart - GardenTuning.Hz) and < ExtensionStart;

        /// <summary>Extend over half a second, hold for a second and retract over half a second.</summary>
        private static float FactoryStroke(int age)
        {
            int phase = age % FactoryCycle;
            return Math.Clamp(Math.Min(phase - ExtensionStart, ExtensionStart + 120 - phase) / 30f, 0, 1);
        }

        /// <summary>Projects fixed route terrain into playfield pixels, or advances an independently drifting island.</summary>
        internal void Fly(Vector2? cameraTravel)
        {
            Age++;
            var before = Position;
            if (entryCamera.HasValue && cameraTravel.HasValue)
            {
                var delta = (cameraTravel.Value - entryCamera.Value) * 100;
                Position = new Vector2(Data.EntryX - delta.X, Data.y + delta.Y);
            }
            else
            {
                Position.X -= Data.speed / (float)GardenTuning.Hz;
                Position.Y = Data.y + Data.bob * (float)Math.Sin(Age / 70f);
            }
            if (Prop is "press" or "pour" or "vent")
            {
                // The full rectangle withdraws beyond its origin edge. Only the exposed end is solid.
                float depth = Height * FactoryStroke(Age);
                Position.Y = Data.y == 0 ? depth - Height * .5f : 720 - depth + Height * .5f;
            }
            if (Data.spin != 0)
            {
                double angle = Age * (2 * Math.PI / Data.spin);
                Arm = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * (Width / 2f - CanyonMachine.BladeRadius);
            }
            Travel = Position - before;
        }
    }

    internal sealed class GardenRescue : IGardenActorView
    {
        internal readonly GardenRescueData Data;
        Vector2 IGardenActorView.Position => Position;
        internal Vector2 Position;

        /// <summary>Places a kitten pickup beyond the right edge on its authored lane.</summary>
        internal GardenRescue(GardenRescueData data)
        {
            Data = data;
            Position = new Vector2(1350, data.y);
        }

        /// <summary>Drifts the kitten pickup toward the left edge for one tick.</summary>
        internal void Fly() => Position.X -= Data.speed / (float)GardenTuning.Hz;
    }

    /// <summary>Tracks one projectile, machine or live rail pulse without paying for lingering or being hit.</summary>
    internal struct GrazePass
    {
        private bool entered, spent;
        private float closest;
        internal Vector2 Contact, Direction;
        internal bool Tight => Direction != Vector2.Zero && closest <= 4;

        /// <summary>Keep the nearest point until the projectile safely leaves the graze band.</summary>
        internal void Track(Vector2 point, Vector2 velocity, float clearance)
        {
            if (spent || (entered && clearance >= closest)) return;
            closest = clearance;
            Contact = point;
            Direction = velocity == Vector2.Zero ? default : Vector2.Normalize(velocity);
        }

        /// <summary>Only a clean exit pays. Contact during damage protection also disqualifies that pass.</summary>
        internal bool ExitedSafely(bool close, bool protectedPilot)
        {
            if (spent || (!close && !entered)) return false;
            if (protectedPilot) spent = true;
            if (close)
            {
                entered = true;
                return false;
            }
            spent = true;
            return !protectedPilot;
        }
    }

    /// <summary>A vinyl pickup follows its platform or coasts along the generator's lane even after a kill.</summary>
    internal sealed class GardenRecord : IGardenActorView
    {
        internal readonly string Source;
        private readonly GardenIsland platform;
        private readonly Vector2 offset;
        public Vector2 Position { get; private set; }

        /// <summary>Tucks a record next to the moving rim, clear of the mounted enemy.</summary>
        internal GardenRecord(GardenIsland island)
        {
            platform = island;
            Source = island.Data.id;
            offset = new Vector2(island.Width * .25f, (island.Data.vinylBelow ? 1 : -1) * (island.Height * .5f + 33));
            Position = island.Position + offset;
        }

        /// <summary>Starts a record inside a rotor sweep or just beyond a gate.</summary>
        internal GardenRecord(Wave wave, Vector2 start)
        {
            Source = wave.id;
            Position = start + new Vector2(wave.vinylX, wave.vinylY);
            offset = new Vector2(-wave.speed / (float)GardenTuning.Hz, 0);
        }

        /// <summary>Moves on the same tick and projection as the hazard.</summary>
        internal void Fly() => Position = (platform?.Position ?? Position) + offset;
    }

    internal enum ShotKind { Bolt, Bomb, Seed, Groundwave, Lance, KittenBolt }
    internal enum SeedPattern { Straight, Comet, Wave, Ricochet, Pinwheel, Arc, Spark, Sandbag, Hoop, FilmFrame, FilmSpark, Fang, Stereo, Moon, Stardust, Kiss, Heart, Sunbow, Eclipse, Crescent, SunRain, Wing, Bloom, Skip, Rewind, Orbit, Card, BankBall }
    internal enum PrismKind { Power, Sunburst, Groundwave, StarLance, SpectrumBreak }

    internal sealed class Shot : IShotView
    {
        public ShotKind Kind { get; }
        public SeedPattern Pattern { get; internal set; }
        public string Emitter { get; }
        private readonly int emitterRadius = 6;
        public bool BossShot { get; }
        public int SeedRadius => Pattern switch
        {
            SeedPattern.FilmFrame or SeedPattern.Moon => 14,
            SeedPattern.Kiss => 18,
            SeedPattern.Heart => 7,
            SeedPattern.Eclipse => 17,
            SeedPattern.Crescent => 6,
            SeedPattern.SunRain => 10,
            SeedPattern.FilmSpark or SeedPattern.Fang or SeedPattern.Stardust => 6,
            _ => emitterRadius
        };

        /// <summary>Choose a stable core size once at launch, independent of speed and firing pattern.</summary>
        private static int RadiusFor(Flower emitter) => emitter.Enemy switch
        {
            "TapeWasp" or "ScrapClaw" or "Skydiver" or "NeonTetra" or
            "TicketMeter" or "ShortCircuit" or "BooCrew" or "Meteorite" => 4,
            "EchoBud" or "JackBoot" or "FlyingAce" or "Clownfish" or "Sailfish" or
            "NeonBat" or "TaxiCab" or "SlingShot" or "FlyingSaucer" or "TwinSuns" or "Ziggy" => 5,
            "VinylFly" or "ForgePod" or "Barnstormer" or "RibbonRay" or "StarPuffer" or
            "ElectricEel" or "DiscoStar" or "PowerPlug" or "DoubleTrouble" or "PopcornPoltergeist" or
            "Pulsar" or "Quasar" => 7,
            "ThornCrown" or "BoilerTrain" or "BassCab" or "RedBaroness" or "ReefShark" or
            "Hammerhead" or "MirrorBall" or "Jackpot" or "Usher" or "VinylVortex" or "IceGiant" => 8,
            "VelvetSnaptrap" or "RailBattery" or "Bombardier" or "FlyingCircus" or "GiantClam" or
            "BoomBox" or "EightBall" or "BlackHole" => 9,
            "Tripwing" or "ZipBat" => 4,
            "AmpWasp" or "PickPunk" or "PopRock" => 5,
            "LavaLamp" or "ShroomPop" or "DiscoRay" or "RinkRat" or "MixTape" or "KeyGeist" => 6,
            "VelvetMaw" or "MirrorCat" or "TimeCoil" or "FizzFin" or "VoidOwl" or "LuxStag" or "OrbitKid" => 7,
            "TiltDevil" or "LipSync" or "PalmHex" or "WildJack" or "PrismPlume" => 8,
            "FuzzKing" or "HotDice" or "BeatCrab" or "RiffRail" or "KilnToad" => 9,
            "SolarLeo" or "PoolGhoul" => 10,
            "SunSpark" or "SunFreckle" => 4,
            "LightSail" or "CoronaWisp" or "DawnArrow" => 5,
            "AuroraFan" or "DiamondRing" or "FluxLoop" or "LadySol" => 7,
            "MirrorCrown" or "FlareHawk" or "PlasmaDrop" or "SolarLance" => 8,
            "SunChariot" or "SunLion" or "KilnImp" => 9,
            "ZenithHammer" or "UmbraMask" => 10,
            _ => emitter.Wave.midBoss ? 9 : emitter.Boss ? 10 : 6
        };

        public string GroundSource { get; internal set; }
        public float TravelTicks { get; private set; }
        public float BurstIn { get; internal set; }
        internal float StereoReach => Pattern == SeedPattern.Stereo ? HauntedDriveIn.StereoReach(TravelTicks) : 0;
        public TapeLoop Playback { get; internal set; }

        /// <summary>Retraces one recorded second, respecting slow motion and the usual seed collisions.</summary>
        internal bool PlaySample(float ticks)
        {
            int index = (int)TravelTicks;
            if (index >= Playback.Count) return false;
            Position = Playback[index];
            TravelTicks += ticks;
            return true;
        }
        internal GardenIsland LaunchIsland;
        private Vector2 flightStep;
        internal Vector2 WaveDrift, WaveSwing;
        internal readonly int Damage;
        internal readonly int DischargeId;
        internal readonly string Source;
        internal Vector2 Position, Velocity;
        internal int Bounces, SpreadTicks;
        internal GrazePass Graze;
        Vector2 IGardenActorView.Position => Position;
        Vector2 IShotView.Velocity => LaunchIsland == null || flightStep == Vector2.Zero ? Velocity : flightStep * GardenTuning.Hz;
        internal readonly HashSet<Flower> HitTargets;

        /// <summary>Routes a blocked downward shot around its own moving lip, then resumes the original bearing.
        /// Other terrain and the pilot can still intercept it anywhere along the way.</summary>
        internal void LeavePlatform(Vector2 step)
        {
            var island = LaunchIsland;
            float side = Velocity.X > 0 ? 1 : -1;
            var corner = island.Position + new Vector2(side * (island.Width * .5f + 16), -island.Height * .5f - 16);
            var next = Position + step;
            if (Position.Y > island.Position.Y + island.Height * .5f + 16)
                LaunchIsland = null;
            else if ((next.X - corner.X) * side < 0)
            {
                // Work in the island's frame so a slow shot can clear a faster platform.
                var carried = flightStep == Vector2.Zero ? Position : Position + island.Travel;
                var toEdge = corner - carried;
                if (toEdge.X * side <= .01f)
                    next.X = corner.X;
                else if (toEdge.Y <= 0 || step.Y * Math.Abs(toEdge.X) > toEdge.Y * (next.X - carried.X) * side)
                    next = carried + toEdge * Math.Min(1, step.Length() / toEdge.Length());
            }
            flightStep = next - Position;
            Position = next;
        }

        /// <summary>Uses projectile time so a slow field also stretches a curve or acceleration.</summary>
        internal void Bend(float ticks)
        {
            TravelTicks += ticks;
            if (Pattern is SeedPattern.Arc or SeedPattern.Sandbag or SeedPattern.Moon) Velocity.Y += 360f * ticks / GardenTuning.Hz;
            else if (Pattern == SeedPattern.Skip)
            {
                Velocity.Y += 460 * ticks / GardenTuning.Hz;
                if (Position.Y >= GardenEncounter.Ground && Velocity.Y > 0 && Bounces < 3)
                {
                    Bounces++;
                    Velocity.Y = -Math.Min(390, Velocity.Y * .76f);
                }
            }
            else if (Pattern == SeedPattern.Rewind)
                Velocity = TravelTicks < 38 ? WaveDrift : TravelTicks < 66 ? Vector2.Zero : -WaveDrift * 1.3f;
            else if (Pattern == SeedPattern.Orbit)
            {
                float angle = TravelTicks * .084f;
                Velocity = WaveDrift + WaveSwing * MathF.Cos(angle) +
                    new Vector2(-WaveSwing.Y, WaveSwing.X) * MathF.Sin(angle);
            }
            else if (Pattern == SeedPattern.Sunbow)
                Velocity.Y = WaveSwing.Y * MathF.Sin(TravelTicks / 23f);
            else if (Pattern == SeedPattern.SunRain)
                Velocity.Y += Math.Sign(Velocity.Y) * 340f * ticks / GardenTuning.Hz;
            else if (Pattern == SeedPattern.Comet && TravelTicks <= 54)
                Velocity *= 1 + .016f * ticks;
            else if (Pattern is SeedPattern.Wave or SeedPattern.Spark)
                Velocity = WaveDrift + WaveSwing * (float)Math.Cos(TravelTicks / 21);
            else if (Pattern == SeedPattern.Wing)
                Velocity = WaveDrift + WaveSwing * MathF.Cos(Math.Min(TravelTicks, 72) * (MathF.PI / 144));
            else if (Pattern == SeedPattern.Heart && TravelTicks > 90)
                Velocity = WaveDrift;
            else if (((Pattern == SeedPattern.Ricochet && Bounces == 0) ||
                       (Pattern == SeedPattern.BankBall && Bounces < 4)) &&
                ((Position.Y <= 10 && Velocity.Y < 0) || (Position.Y >= 710 && Velocity.Y > 0)))
            {
                Velocity.Y = -Velocity.Y;
                Bounces++;
            }
            else if (Pattern == SeedPattern.Pinwheel && TravelTicks <= 60)
            {
                float angle = ticks * .028f;
                var radial = Velocity + new Vector2(248, 0);
                Velocity += radial * ((float)Math.Cos(angle) - 1) + new Vector2(-radial.Y, radial.X) * (float)Math.Sin(angle);
            }
        }

        /// <summary>Keep the firing type for seed size and art, and the individual wave ID for scoring.</summary>
        internal Shot(Flower emitter, Vector2 position, Vector2 velocity)
            : this(ShotKind.Seed, position, velocity, 1, emitter.Wave.id)
        {
            Emitter = emitter.Enemy;
            BossShot = emitter.Boss;
            emitterRadius = RadiusFor(emitter);
        }

        /// <summary>Carry the source through a split even after the firing actor has left the field.</summary>
        internal Shot(Shot parent, Vector2 velocity)
            : this(ShotKind.Seed, parent.Position, velocity, 1, parent.Source)
        {
            Emitter = parent.Emitter;
            BossShot = parent.BossShot;
            emitterRadius = parent.emitterRadius;
        }

        /// <summary>Creates a projectile with its origin, damage, and optional player weapon discharge ID.</summary>
        internal Shot(ShotKind kind, Vector2 position, Vector2 velocity, int damage, string source, int dischargeId = 0)
        {
            Kind = kind;
            if (kind == ShotKind.Groundwave || kind == ShotKind.Lance) HitTargets = new HashSet<Flower>();
            Position = position;
            Velocity = velocity;
            Damage = damage;
            Source = source;
            DischargeId = dischargeId;
        }
    }

    internal enum Cue { Fire, Bomb, Volley, Impact, Burst, Hurt, Power, Land, Terrain, PrismCycle, PrismRelease, Rescue, Section, BossPhase, Graze, Record, MidBossEnter, BossEnter, Double, Triple, MaxGroove, GrooveBreak, Extend, Warning, Defeat,
        PinLow, PinHigh, PinRail, Flipper, Plunger, Jackpot, Multiball }
    internal readonly struct GardenEvent
    {
        internal readonly Cue Cue;
        internal readonly Vector2 Position;
        internal readonly string Source;
        internal readonly int ScoreAwarded, PrismLevel, KillPoints;
        internal readonly bool AtCap;
        internal readonly PrismKind? MatchedPrism;
        internal readonly int RecordNumber, Multiplier;
        internal readonly string Enemy;
        internal readonly bool Boss, MidBoss, TightGraze;
        internal readonly IFlowerView Defeated;
        internal readonly Vector2 Impulse;
        internal readonly IReadOnlyList<Vector2> Tail;

        /// <summary>Records a confirmed cue and its playfield location for presentation and replay.</summary>
        internal GardenEvent(Cue cue, Vector2 position, string source, int scoreAwarded = 0,
            string enemy = null, bool boss = false, IReadOnlyList<Vector2> tail = null, int prismLevel = 0,
            bool midBoss = false, int killPoints = 0, bool atCap = false,
            PrismKind? matchedPrism = null, int recordNumber = 0, IFlowerView defeated = null, Vector2 impulse = default,
            bool tightGraze = false, int multiplier = 1)
        {
            Defeated = defeated;
            Impulse = impulse;
            TightGraze = tightGraze;
            MatchedPrism = matchedPrism;
            RecordNumber = recordNumber;
            Multiplier = multiplier;
            KillPoints = killPoints;
            AtCap = atCap;
            Cue = cue;
            Position = position;
            Source = source;
            ScoreAwarded = scoreAwarded;
            PrismLevel = prismLevel;
            Enemy = enemy;
            Boss = boss;
            MidBoss = midBoss;
            Tail = tail;
        }
    }

    /// <summary>Run counters available to the HUD and results screen.</summary>
    internal interface IGardenReadout
    {
        Heroine Heroine { get; }
        int Hearts { get; }
        int Power { get; }
        int Score { get; }
        PrismKind? ChargeKind { get; }
        int Charges { get; }
        int Kittens { get; }
        int BossHealth { get; }
        int BossMaxHealth { get; }
    }
}
