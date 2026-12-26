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
        internal const int SlowTicks = 150;
        internal readonly PrismKind Kind;
        internal readonly int Expires, Level, Lane;
        internal Vector2 Start, End;
        internal bool Star => Kind == PrismKind.SpectrumBreak && Start == End;

        /// <summary>Leaves a full beat for the bass ripple and one trail per wave or hammer strike.</summary>
        internal static int GroundLife(Heroine heroine) =>
            heroine == Heroine.DiscoQueen ? 30 : heroine == Heroine.GlamRock ? GardenTuning.GroundwaveCadence : 10;

        /// <summary>Point effects use coincident endpoints.</summary>
        internal PowerTrace(PrismKind kind, int expires, Vector2 start, Vector2 end, int level, int lane = 0)
        {
            Kind = kind;
            Expires = expires;
            Level = level;
            Lane = lane;
            Start = start;
            End = end;
        }
    }

    internal sealed partial class GardenEncounter
    {
        private readonly List<PowerTrace> powers = new();
        private readonly List<(int Tick, float X, int Level)> groundWaves = new();
        private readonly List<Flower> strikeTargets = new(GardenTuning.ChargeCap);
        private int slowUntil, shieldUntil, strikeUntil;
        private float slowRate;
        public IReadOnlyList<PowerTrace> Powers { get; }

        /// <summary>Resolves each non-solar album's stored charge on the simulation clock.</summary>
        private void ReleaseSpecial(PrismKind kind, Vector2 muzzle, int level)
        {
            bool disco = Heroine == Heroine.DiscoQueen;
            if (kind == PrismKind.Sunburst)
            {
                shieldUntil = Tick + 150;
                powers.RemoveAll(p => p.Kind == kind);
                int count = disco ? 2 * level + 1 : level;
                for (int i = 0; i < count; i++)
                    powers.Add(new PowerTrace(kind, shieldUntil, Torso, Torso, level, i));
            }
            else if (kind == PrismKind.Groundwave)
            {
                if (disco) PulseRoots(level);
                else
                {
                    strikeTargets.Clear();
                    while (strikeTargets.Count < level && Nearest(Torso, true, strikeTargets) is Flower target)
                        strikeTargets.Add(target);
                    strikeUntil = Tick + 36;
                }
            }
            else if (kind == PrismKind.StarLance)
            {
                if (disco) Chain(muzzle, level);
                else
                {
                    powers.RemoveAll(p => p.Kind == kind);
                    for (int i = 0; i < level; i++)
                        powers.Add(new PowerTrace(kind, Tick + 60, muzzle, muzzle, level, i));
                }
            }
            else
            {
                if (disco)
                {
                    foreach (var shot in shots)
                        if (VisibleHostile(shot))
                            powers.Add(new PowerTrace(kind, Tick + 210, shot.Position, shot.Position, level));
                }
                else
                {
                    slowUntil = Tick + PowerTrace.SlowTicks;
                    slowRate = level == 1 ? .35f : level == 2 ? .20f : .05f;
                    powers.RemoveAll(p => p.Kind == kind);
                    powers.Add(new PowerTrace(kind, slowUntil, Vector2.Zero, Vector2.UnitX, level));
                }
                shots.RemoveAll(VisibleHostile);
            }
        }

        /// <summary>Favor marked targets, then the nearest visible enemy not already struck.</summary>
        private Flower Nearest(Vector2 from, bool ground, ICollection<Flower> struck)
        {
            Flower closest = null;
            string match = ground ? nameof(PrismKind.Groundwave) : nameof(PrismKind.StarLance);
            float distance = float.MaxValue;
            foreach (var flower in flowers)
            {
                if (flower.SolidIn > 0 || flower.Rooted != ground || !InPlayfield(flower.Position) ||
                    struck.Contains(flower)) continue;
                float d = Vector2.DistanceSquared(from, flower.Position);
                bool marked = flower.PrismTarget == match;
                bool preferred = closest?.PrismTarget == match;
                if (marked == preferred ? d >= distance : preferred) continue;
                distance = d;
                closest = flower;
            }
            return closest;
        }

        /// <summary>Leaves a short-lived arc between each pair, hitting each enemy only once.</summary>
        private void Chain(Vector2 from, int level)
        {
            var struck = new HashSet<Flower>();
            while (struck.Count < 3 + 2 * level)
            {
                var target = Nearest(from, false, struck);
                if (target == null) break;
                struck.Add(target);
                powers.Add(new PowerTrace(PrismKind.StarLance, Tick + 15, from, target.Position, level));
                from = target.Position;
                Strike(target, 75 + 25 * (level - 1));
            }
        }

        /// <summary>Triggers simultaneous pulses under four, six or eight visible grounded targets.</summary>
        private void PulseRoots(int level)
        {
            int remaining = 2 + 2 * level;
            for (int i = flowers.Count - 1; i >= 0 && remaining > 0; i--)
            {
                var target = flowers[i];
                if (!target.Rooted || !InPlayfield(target.Position)) continue;
                GroundStrike(target, 68 + 34 * (level - 1), level);
                remaining--;
            }
        }

        /// <summary>Marks the vertical impact independently of the victim's remaining lifetime.</summary>
        private void GroundStrike(Flower target, int damage, int level)
        {
            var basePoint = target.Position + new Vector2(0, 48);
            powers.Add(new PowerTrace(PrismKind.Groundwave, Tick + PowerTrace.GroundLife(Heroine),
                basePoint, basePoint - new Vector2(0, 115 + 40 * (level - 1)), level));
            Strike(target, damage, PrismKind.Groundwave);
        }

        /// <summary>Uses the same scoring and drop logic as projectiles without counting a Fire attempt.</summary>
        private void Strike(Flower target, int damage, PrismKind kind = PrismKind.StarLance)
        {
            Damage(target, damage, prism: kind);
            if (target.Health <= 0) flowers.Remove(target);
        }

        /// <summary>Follows the pilot, handles timed damage and collects drifting bonus stars.</summary>
        private void AdvancePowers()
        {
            for (int i = groundWaves.Count - 1; i >= 0; i--)
            {
                var wave = groundWaves[i];
                if (wave.Tick > Tick) continue;
                var foot = new Vector2(wave.X, Ground);
                powers.Add(new PowerTrace(PrismKind.Groundwave, Tick + PowerTrace.GroundLife(Heroine), foot, foot, wave.Level));
                shots.Add(new Shot(ShotKind.Groundwave, foot,
                    new Vector2(620, 0), GardenTuning.GroundwaveDamage, "groundwave"));
                groundWaves.RemoveAt(i);
            }
            if (Tick < strikeUntil && (strikeUntil - Tick) % 9 == 0)
                foreach (var target in strikeTargets)
                    if (flowers.Contains(target)) GroundStrike(target, 36, strikeTargets.Count);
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
                    float angle = Tick * .085f + power.Lane * 2 * (float)Math.PI / (2 * power.Level + 1);
                    power.Start = power.End = Torso + (Heroine == Heroine.DiscoQueen ?
                        new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * (46 + 12 * power.Level) :
                        new Vector2(64, (2 * power.Lane + 1 - power.Level) * 50));
                }
                else if (power.Star)
                {
                    float pull = (power.Level - 1) * 1.5f;
                    float dy = Math.Clamp(Torso.Y - power.Start.Y, -pull, pull);
                    power.Start = power.End = power.Start + new Vector2(-4, dy);
                    if (Overlaps(power.Start, Torso, 32))
                    {
                        Award(50 * power.Level);
                        CueAt(Cue.Impact, power.Start, "bonus-star");
                        powers.RemoveAt(i);
                    }
                    else if (power.Start.X < -16) powers.RemoveAt(i);
                }
                else if (power.Kind == PrismKind.StarLance && Heroine != Heroine.DiscoQueen) AimBeam(power);
                else if (power.Kind == PrismKind.SpectrumBreak)
                {
                    power.Start = Torso - new Vector2(0, 40);
                    power.End = Torso + new Vector2(0, 40);
                }
            }
        }

        /// <summary>Tracks the firing hand. Racer lasers stop at the first target and the rainbow beam pierces the lane.</summary>
        private void AimBeam(PowerTrace power)
        {
            bool rainbow = Heroine == Heroine.GlamRock;
            int offset = power.Lane == 0 ? 0 : power.Lane == 1 ? -80 : 80;
            power.Start = Torso + HandOffset + new Vector2(0, offset);
            power.End = new Vector2(1280, power.Start.Y);
            bool damage = (power.Expires - Tick) % 6 == 0;
            if (rainbow && !damage) return;
            Flower hit = null;
            for (int index = flowers.Count - 1; index >= 0; index--)
            {
                var target = flowers[index];
                if (target.SolidIn > 0) continue;
                for (int i = 0; i <= target.Tail.Count; i++)
                {
                    var point = i == 0 ? target.Position : target.Tail[i - 1];
                    if (point.X < power.Start.X || point.X > power.End.X ||
                        Math.Abs(point.Y - power.Start.Y) > target.Radius + (rainbow ? 32 : 3)) continue;
                    if (rainbow)
                    {
                        Strike(target, 16);
                        break;
                    }
                    hit = target;
                    power.End.X = point.X;
                    break;
                }
            }
            if (hit != null && damage) Strike(hit, hit.PrismTarget == nameof(PrismKind.StarLance) ? 24 : 14);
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
