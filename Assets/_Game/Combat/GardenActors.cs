using System;
using System.Collections.Generic;
using System.Numerics;

namespace SpaceGirl
{
    internal sealed class Flower : IFlowerView
    {
        internal readonly Wave Wave;
        public float? RailLaneY { get; internal set; }
        public bool RailLive => RailLaneY.HasValue && TicksSinceVolley < GardenTuning.RailLiveTicks;
        public float RailMuzzleX => Position.X - 44;
        Vector2 IGardenActorView.Position => Position;
        internal Vector2 Position;
        internal int Age, Health, NextVolley;
        internal int? LastVolleyAge;
        internal readonly float Phase;
        public bool Rooted => Wave.rooted || Wave.enemy == "VelvetSnaptrap";
        public bool Boss => Wave.boss || Wave.enemy == "SolarBloom";
        public string Enemy => Wave.enemy;
        public bool InSecondPhase => Boss && Health <= MaxHealth / 2;
        public int TicksUntilVolley => NextVolley - Age;
        public int TicksSinceVolley => LastVolleyAge.HasValue ? Age - LastVolleyAge.Value : int.MaxValue;
        internal int Radius => Boss ? 86 : Rooted ? 34 : 22;
        internal int MaxHealth { get; }

        /// <summary>Places a flower on its entry lane and initializes health and the first volley from its wave.</summary>
        internal Flower(Wave wave, float phase, int firstVolley)
        {
            Wave = wave;
            Phase = phase;
            Position = new Vector2(1330, wave.y);
            MaxHealth = wave.health > 0 ? wave.health : Rooted ? 60 : 24;
            Health = MaxHealth;
            NextVolley = firstVolley;
        }

        /// <summary>Advances the flower along its approach and sinusoidal flight path by one tick.</summary>
        internal void Fly()
        {
            Age++;
            Position.X -= Wave.speed / (float)GardenTuning.Hz;
            // A boss must stay reachable until defeated, including waves that omit a hold point.
            int holdX = Wave.holdX > 0 ? Wave.holdX : Boss ? 1050 : 0;
            if (holdX > 0) Position.X = Math.Max(holdX, Position.X);
            Position.Y = Wave.y + Wave.sway * (float)Math.Sin(Age / 45f + Phase);
        }
    }

    internal sealed class GardenIsland : IIslandView
    {
        internal readonly GardenIslandData Data;
        Vector2 IGardenActorView.Position => Position;
        internal Vector2 Position;
        internal int Age;
        internal bool Touching;
        public int Width => Data.width;
        public int Height => Data.height;

        /// <summary>Places a solid island at its authored entry point or the default right edge.</summary>
        internal GardenIsland(GardenIslandData data)
        {
            Data = data;
            Position = new Vector2(data.startX > 0 ? data.startX : 1390, data.y);
        }

        /// <summary>Advances horizontal travel and vertical bob for one simulation tick.</summary>
        internal void Fly()
        {
            Age++;
            Position.X -= Data.speed / (float)GardenTuning.Hz;
            Position.Y = Data.y + Data.bob * (float)Math.Sin(Age / 70f);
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

    internal enum ShotKind { Bolt, Bomb, Seed, Groundwave, Lance, KittenBolt }
    internal enum PrismKind { Power, Sunburst, Groundwave, StarLance, SpectrumBreak }

    internal sealed class Shot : IShotView
    {
        public ShotKind Kind { get; }
        internal readonly int Damage;
        internal readonly string Source;
        internal Vector2 Position, Velocity;
        Vector2 IGardenActorView.Position => Position;
        Vector2 IShotView.Velocity => Velocity;
        internal readonly HashSet<Flower> HitTargets = new HashSet<Flower>();

        /// <summary>Creates a projectile with its playfield origin, velocity, damage, and source identity.</summary>
        internal Shot(ShotKind kind, Vector2 position, Vector2 velocity, int damage, string source)
        {
            Kind = kind;
            Position = position;
            Velocity = velocity;
            Damage = damage;
            Source = source;
        }
    }

    // Display tags for an immediately actionable encounter hint.
    internal enum CanyonHint { None, CollectCyan, ReleaseGroundwave, BombBatteries, DodgeRail }
    internal enum Cue { Fire, Bomb, Volley, Impact, Burst, Hurt, Power, Land, Terrain, PrismCycle, PrismRelease, Rescue, Section, BossPhase }
    internal readonly struct GardenEvent
    {
        internal readonly Cue Cue;
        internal readonly Vector2 Position;
        internal readonly string Source;

        /// <summary>Records a confirmed cue and its playfield location for presentation and replay.</summary>
        internal GardenEvent(Cue cue, Vector2 position, string source)
        {
            Cue = cue;
            Position = position;
            Source = source;
        }
    }

    /// <summary>Run counters available to the HUD and results screen.</summary>
    internal interface IGardenReadout
    {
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
