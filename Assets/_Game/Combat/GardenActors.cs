using System;
using System.Collections.Generic;
using System.Numerics;

namespace SpaceGirl
{
    internal sealed class Flower
    {
        internal readonly Wave Wave;
        internal Vector2 Position;
        internal int Age, Health, NextVolley;
        internal readonly float Phase;
        internal bool Rooted => Wave.enemy == "VelvetSnaptrap";
        internal bool Boss => Wave.enemy == "SolarBloom";
        internal int Radius => Boss ? 86 : Rooted ? 34 : 22;
        internal int MaxHealth { get; }

        internal Flower(Wave wave, float phase)
        {
            Wave = wave;
            Phase = phase;
            Position = new Vector2(1330, wave.y);
            MaxHealth = wave.health > 0 ? wave.health : Rooted ? 60 : 24;
            Health = MaxHealth;
            NextVolley = wave.firstVolley;
        }

        internal void Fly()
        {
            Age++;
            Position.X = Wave.holdX > 0 ? Math.Max(Wave.holdX, Position.X - Wave.speed / 60f) :
                Position.X - Wave.speed / 60f;
            Position.Y = Wave.y + Wave.sway * (float)Math.Sin(Age / 45f + Phase);
        }
    }

    internal sealed class GardenIsland
    {
        internal readonly GardenIslandData Data;
        internal Vector2 Position;
        internal int Age;
        internal bool Touching;

        internal GardenIsland(GardenIslandData data)
        {
            Data = data;
            Position = new Vector2(data.startX > 0 ? data.startX : 1390, data.y);
        }

        internal void Fly()
        {
            Age++;
            Position.X -= Data.speed / 60f;
            Position.Y = Data.y + Data.bob * (float)Math.Sin(Age / 70f);
        }
    }

    internal sealed class GardenRescue
    {
        internal readonly GardenRescueData Data;
        internal Vector2 Position;

        internal GardenRescue(GardenRescueData data)
        {
            Data = data;
            Position = new Vector2(1350, data.y);
        }

        internal void Fly() => Position.X -= Data.speed / 60f;
    }

    internal enum ShotKind { Bolt, Bomb, Seed, Groundwave, Lance, KittenBolt }
    internal enum PrismKind { Power, Sunburst, Groundwave, StarLance, SpectrumBreak }

    internal sealed class Shot
    {
        internal readonly ShotKind Kind;
        internal readonly int Damage;
        internal readonly string Source;
        internal Vector2 Position, Velocity;
        internal readonly HashSet<Flower> HitTargets = new HashSet<Flower>();

        internal Shot(ShotKind kind, Vector2 position, Vector2 velocity, int damage, string source)
        {
            Kind = kind;
            Position = position;
            Velocity = velocity;
            Damage = damage;
            Source = source;
        }
    }

    internal enum Cue { Fire, Bomb, Volley, Impact, Burst, Hurt, Power, Land, Terrain, PrismCycle, PrismRelease, Rescue, Section, BossPhase }
    internal readonly struct GardenEvent
    {
        internal readonly Cue Cue;
        internal readonly Vector2 Position;
        internal readonly string Source;

        internal GardenEvent(Cue cue, Vector2 position, string source)
        {
            Cue = cue;
            Position = position;
            Source = source;
        }
    }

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
