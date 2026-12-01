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
        internal int Radius => Rooted ? 34 : 22;

        internal Flower(Wave wave, float phase)
        {
            Wave = wave;
            Phase = phase;
            Position = new Vector2(1330, wave.y);
            Health = Rooted ? 60 : 24;
            NextVolley = wave.firstVolley;
        }

        internal void Fly()
        {
            Age++;
            Position.X -= Wave.speed / 60f;
            Position.Y = Wave.y + Wave.sway * (float)Math.Sin(Age / 45f + Phase);
        }
    }

    internal enum ShotKind { Bolt, Bomb, Seed, Groundwave, Lance }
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

    internal enum Cue { Fire, Bomb, Volley, Impact, Burst, Hurt, Power, Land, PrismCycle, PrismRelease }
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
    }
}
