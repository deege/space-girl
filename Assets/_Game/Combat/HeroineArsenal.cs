using System;
using System.Collections.Generic;
using System.Numerics;

namespace SpaceGirl
{
    /// <summary>Player-facing names indexed by the stable album and Prism face IDs.</summary>
    internal static class HeroineArsenal
    {
        private static readonly string[,] Names =
        {
            { "Power", "Sunburst", "Groundwave", "StarLance", "SpectrumBreak" },
            { "Power", "Mirrors", "Bass Drop", "Chain Flash", "Star Party" },
            { "Power", "Slipstream", "Pile Driver", "Laser Line", "Time Warp" }
        };

        /// <summary>Uses the same effect name in the kit preview, notices, HUD and results.</summary>
        internal static string Name(Heroine heroine, PrismKind kind) => Names[(int)heroine, (int)kind];
    }

    /// <summary>One live section of an ability, expressed in playfield coordinates.</summary>
    internal sealed class PowerTrace
    {
        internal readonly PrismKind Kind;
        internal readonly int Expires;
        internal Vector2 Start, End;
        internal bool Star => Kind == PrismKind.SpectrumBreak && Start == End;

        /// <summary>Point effects use coincident endpoints.</summary>
        internal PowerTrace(PrismKind kind, int expires, Vector2 start, Vector2 end)
        {
            Kind = kind;
            Expires = expires;
            Start = start;
            End = end;
        }
    }

    internal sealed partial class GardenEncounter
    {
        private readonly List<PowerTrace> powers = new();
        private int slowUntil, shieldUntil, beamUntil, strikeUntil;
        private Flower strikeTarget;
        public IReadOnlyList<PowerTrace> Powers { get; }

        /// <summary>Resolves each non-solar album's stored charge on the simulation clock.</summary>
        private void ReleaseSpecial(PrismKind kind, Vector2 muzzle)
        {
            bool disco = Heroine == Heroine.DiscoQueen;
            if (kind == PrismKind.Sunburst)
            {
                shieldUntil = Tick + 150;
                powers.RemoveAll(p => p.Kind == kind);
                for (int i = 0; i < (disco ? 3 : 1); i++)
                    powers.Add(new PowerTrace(kind, shieldUntil, Torso, Torso));
            }
            else if (kind == PrismKind.Groundwave)
            {
                if (disco) PulseRoots();
                else
                {
                    strikeTarget = Nearest(Torso, true);
                    strikeUntil = Tick + 36;
                }
            }
            else if (kind == PrismKind.StarLance)
            {
                if (disco) Chain(muzzle);
                else
                {
                    beamUntil = Tick + 60;
                    powers.RemoveAll(p => p.Kind == kind);
                    powers.Add(new PowerTrace(kind, beamUntil, muzzle, muzzle));
                }
            }
            else
            {
                if (disco)
                {
                    foreach (var shot in shots)
                        if (VisibleHostile(shot))
                            powers.Add(new PowerTrace(kind, Tick + 210, shot.Position, shot.Position));
                }
                else
                {
                    slowUntil = Tick + 150;
                    powers.Add(new PowerTrace(kind, slowUntil, Vector2.Zero, Vector2.UnitX));
                }
                shots.RemoveAll(VisibleHostile);
            }
        }

        /// <summary>Finds the closest visible target of the requested type, skipping previous lightning hits.</summary>
        private Flower Nearest(Vector2 from, bool ground, HashSet<Flower> struck = null)
        {
            Flower closest = null;
            float distance = float.MaxValue;
            foreach (var flower in flowers)
            {
                if (flower.Rooted != ground || !InPlayfield(flower.Position) ||
                    struck?.Contains(flower) == true) continue;
                float d = Vector2.DistanceSquared(from, flower.Position);
                if (d >= distance) continue;
                distance = d;
                closest = flower;
            }
            return closest;
        }

        /// <summary>Leaves a short-lived arc between each pair, hitting each enemy only once.</summary>
        private void Chain(Vector2 from)
        {
            var struck = new HashSet<Flower>();
            while (struck.Count < 5)
            {
                var target = Nearest(from, false, struck);
                if (target == null) break;
                struck.Add(target);
                powers.Add(new PowerTrace(PrismKind.StarLance, Tick + 15, from, target.Position));
                from = target.Position;
                Strike(target, 75);
            }
        }

        /// <summary>Triggers simultaneous pulses under up to four visible grounded targets.</summary>
        private void PulseRoots()
        {
            int remaining = 4;
            for (int i = flowers.Count - 1; i >= 0 && remaining > 0; i--)
            {
                var target = flowers[i];
                if (!target.Rooted || !InPlayfield(target.Position)) continue;
                GroundStrike(target, 68);
                remaining--;
            }
        }

        /// <summary>Marks the vertical impact independently of the victim's remaining lifetime.</summary>
        private void GroundStrike(Flower target, int damage)
        {
            var basePoint = target.Position + new Vector2(0, 48);
            powers.Add(new PowerTrace(PrismKind.Groundwave, Tick + 10, basePoint, basePoint - new Vector2(0, 115)));
            Strike(target, damage);
        }

        /// <summary>Uses the same scoring and drop logic as projectiles without counting a Fire attempt.</summary>
        private void Strike(Flower target, int damage)
        {
            Damage(target, damage);
            if (target.Health <= 0) flowers.Remove(target);
        }

        /// <summary>Follows the pilot, handles timed damage and collects drifting bonus stars.</summary>
        private void AdvancePowers()
        {
            if (Tick < strikeUntil && (strikeUntil - Tick) % 9 == 0 && strikeTarget != null && flowers.Contains(strikeTarget))
                GroundStrike(strikeTarget, 36);
            int mirror = 0;
            for (int i = powers.Count - 1; i >= 0; i--)
            {
                var power = powers[i];
                if (Tick >= power.Expires)
                {
                    powers.RemoveAt(i);
                    continue;
                }
                if (power.Kind == PrismKind.Sunburst)
                {
                    float angle = Tick * .085f + mirror++ * 2 * (float)Math.PI / 3;
                    power.Start = power.End = Torso + (Heroine == Heroine.DiscoQueen ?
                        new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * 58 : new Vector2(64, 0));
                }
                else if (power.Star)
                {
                    power.Start = power.End = power.Start - new Vector2(4, 0);
                    if (Overlaps(power.Start, Torso, 32))
                    {
                        Score += 50;
                        CueAt(Cue.Impact, power.Start, "bonus-star");
                        powers.RemoveAt(i);
                    }
                    else if (power.Start.X < -16) powers.RemoveAt(i);
                }
                else if (power.Kind == PrismKind.StarLance && Tick < beamUntil) AimBeam(power);
                else if (power.Kind == PrismKind.SpectrumBreak)
                {
                    power.Start = Torso - new Vector2(0, 40);
                    power.End = Torso + new Vector2(0, 40);
                }
            }
        }

        /// <summary>Stops the precision beam on the first enemy along the current firing lane.</summary>
        private void AimBeam(PowerTrace power)
        {
            power.Start = Torso + new Vector2(50, -10);
            power.End = new Vector2(1280, power.Start.Y);
            Flower hit = null;
            foreach (var target in flowers)
            {
                for (int i = 0; i <= target.Tail.Count; i++)
                {
                    var point = i == 0 ? target.Position : target.Tail[i - 1];
                    if (point.X < power.Start.X || point.X > power.End.X ||
                        Math.Abs(point.Y - power.Start.Y) > target.Radius + 3) continue;
                    hit = target;
                    power.End.X = point.X;
                    break;
                }
            }
            if (hit != null && (beamUntil - Tick) % 6 == 0) Strike(hit, 14);
        }

        /// <summary>Intercepts seeds only where a moving shield is actually drawn.</summary>
        private bool Shielded(Shot shot)
        {
            if (Tick >= shieldUntil || shot.Kind != ShotKind.Seed) return false;
            foreach (var power in powers)
            {
                if (power.Kind != PrismKind.Sunburst) continue;
                Vector2 offset = shot.Position - power.Start;
                if (Heroine == Heroine.DiscoQueen ? offset.LengthSquared() <= 22 * 22 :
                    Math.Abs(offset.X) <= 13 && Math.Abs(offset.Y) <= 55) return true;
            }
            return false;
        }
    }
}
