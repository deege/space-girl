using System;
using System.Numerics;
using System.Collections.Generic;

namespace SpaceGirl
{
    /// <summary>Trace the entire reflected path once. The pilot sees the same path throughout the warning and strike.</summary>
    internal sealed class PrismBeam
    {
        internal const int Warning = 54, Duration = 16;
        private readonly List<BossPart> path = new(8);
        internal IReadOnlyList<BossPart> Path => path;
        internal int Age { get; private set; }
        internal bool Live => Age >= Warning && Age < Warning + Duration;

        /// <summary>The iris fires through the marked point, with the aperture on the opposite rail.</summary>
        internal PrismBeam(Vector2 target)
        {
            float slope = target.Y < 360 ? -.22f : .22f;
            var start = new Vector2(1260, target.Y - slope * (1260 - target.X));
            Trace(start, slope, false);
        }

        /// <summary>Bank at the upper and lower rails. Keep an opening between the two halves of a portal.</summary>
        internal PrismBeam(Vector2 source, string attack, int side)
        {
            source.Y = Math.Clamp(source.Y, 13, 707);
            float slope = attack == "prism-skip" ? 1.56f : .88f;
            Trace(source, slope * side, attack == "sleight");
            if (attack is "crossfire" or "curtain-call") Trace(source, -side * .62f, false);
            if (attack == "mirror-split" && path.Count > 1) Trace(path[0].B, -side * .41f, false);
        }

        /// <summary>Reflect at each rail until the ray reaches the left edge.</summary>
        private void Trace(Vector2 start, float slope, bool portal)
        {
            while (start.X > 0)
            {
                float rail = slope > 0 ? 708 : 12;
                float distance = (rail - start.Y) / slope;
                var end = distance >= start.X ? new Vector2(0, start.Y + slope * start.X) :
                    new Vector2(start.X - distance, rail);
                if (portal && start.X - end.X > 230)
                {
                    path.Add(new BossPart(start, Vector2.Lerp(start, end, .31f), 10, BossPart.Plasma, true));
                    start = Vector2.Lerp(start, end, .69f);
                }
                path.Add(new BossPart(start, end, 10, BossPart.Plasma, true));
                start = end;
                slope = -slope;
            }
        }

        /// <summary>Return false when the flash finishes.</summary>
        internal bool Advance() => ++Age < Warning + Duration;

        /// <summary>Collide with the bright core only during the firing interval.</summary>
        internal bool Touches(Vector2 point, float radius)
        {
            if (Live)
                foreach (var leg in path)
                    if (leg.Touches(point, radius)) return true;
            return false;
        }
    }

    internal sealed partial class GardenEncounter
    {
        /// <summary>Lock the iris on the pilot at the start of the tell and let the bosses have the stage alone.</summary>
        private void AdvanceIris()
        {
            if (bossEntered.HasValue || Boss != null)
            {
                Iris = null;
                return;
            }
            if (Tick >= stage.irisInterval && Tick % stage.irisInterval == 0)
                Iris = new PrismBeam(Torso);
            else if (Iris != null && !Iris.Advance()) Iris = null;
            if (Iris != null && Iris.Touches(Torso, TorsoRadius)) Hurt("blind-iris");
        }

        /// <summary>Build the signature patterns from the firing bearing captured at the end of the tell.</summary>
        private void PrismVolley(Flower actor, float angle)
        {
            actor.VolleyCount++;
            var aim = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            var normal = new Vector2(-aim.Y, aim.X);
            if (actor.Attack is "prism-skip" or "mirror-split" or "sleight" or "crossfire" or "curtain-call")
                actor.Beam = new PrismBeam(actor.Position, actor.Attack, actor.Bank < 0 ? -1 : 1);
            if (actor.Attack == "star-braid") RippleVolley(actor, aim);
            else if (actor.Attack == "power-slide") RippleVolley(actor, -Vector2.UnitX);
            else if (actor.Attack == "split-current") WingPairs(actor, actor.Position, aim, 2);
            else if (actor.Attack is "spore-bounce" or "ring-skip" or "hot-spots")
            {
                int count = actor.Attack == "hot-spots" ? 3 : 1;
                for (int i = 0; i < count; i++)
                    shots.Add(new Shot(actor, actor.Position, new Vector2(-256 + i * 56, -164 - i * 65))
                        { Pattern = SeedPattern.Skip });
            }
            else if (actor.Attack is "superbloom" or "heartbreak" or "bubble-mine" or "star-chain" or "break-shot")
            {
                int count = actor.Attack == "star-chain" ? 3 : 1;
                for (int i = 0; i < count; i++)
                    shots.Add(new Shot(actor, actor.Position, aim * (195 - i * 42))
                        { Pattern = SeedPattern.Bloom, BurstIn = 49 + i * 12, WaveDrift = aim });
            }
            else if (actor.Attack is "live-wire" or "fang-zipper")
            {
                int reach = actor.Attack == "live-wire" ? 29 : 51;
                for (int side = -1; side <= 1; side += 2)
                    shots.Add(new Shot(actor, actor.Position + normal * (side * reach),
                        aim * 278 - normal * (side * (reach - 18) * .52f)));
            }
            else if (actor.Attack is "rewind" or "eclipse")
            {
                for (int i = -3; i <= 3; i++)
                {
                    float turn = angle + i * .24f;
                    var drift = new Vector2(MathF.Cos(turn), MathF.Sin(turn)) * 220;
                    bool moon = actor.Attack == "eclipse";
                    var origin = moon ? actor.Position + aim * 174 + drift * .72f : actor.Position;
                    shots.Add(new Shot(actor, origin, moon ? -drift : drift)
                        { Pattern = SeedPattern.Rewind, WaveDrift = moon ? -drift : drift });
                }
            }
            else if (actor.Attack is "tape-loop" or "wall-of-sound")
            {
                int count = actor.Attack == "tape-loop" ? 6 : 9;
                for (int i = 0; i < count; i++)
                {
                    float a = i * 2 * MathF.PI / count;
                    var swing = new Vector2(MathF.Cos(a), MathF.Sin(a)) * 300;
                    shots.Add(new Shot(actor, actor.Position, aim * 210 + swing)
                        { Pattern = SeedPattern.Orbit, WaveDrift = aim * 210, WaveSwing = swing });
                }
            }
            else if (actor.Attack is "chord-rush" or "drum-break" or "ghost-express")
            {
                int gap = actor.Bank * 2;
                for (int key = -4; key <= 4; key++)
                {
                    if (Math.Abs(key - gap) < 2) continue;
                    var p = actor.Position + new Vector2(0, key * 39);
                    shots.Add(new Shot(actor, p, new Vector2(actor.Attack == "ghost-express" ? -392 : -227, 0)));
                }
            }
            else if (actor.Attack == "cut-deck")
            {
                for (int card = -2; card <= 2; card++)
                {
                    var drift = aim * 218 + normal * (card * 87);
                    shots.Add(new Shot(actor, actor.Position, drift)
                        { Pattern = SeedPattern.Card, BurstIn = 52, WaveDrift = Vector2.Normalize(drift) });
                }
            }
            else if (actor.Attack is "solar-roar" or "curtain-call")
            {
                for (int ring = 0; ring < 2; ring++)
                    for (int ray = -5; ray <= 5; ray++)
                        if (Math.Abs(ray - (ring == 0 ? -1 : 1)) > 1)
                            Seed(actor, angle + ray * .19f, 185 + 96 * ring, SeedPattern.Comet);
            }
            else if (actor.Attack is "bank-shot" or "burnout" or "lucky-roll")
            {
                int speed = actor.Attack == "burnout" ? 354 : 213;
                for (int side = -1; side <= 1; side += 2)
                    shots.Add(new Shot(actor, actor.Position, new Vector2(-speed, side * 522))
                        { Pattern = SeedPattern.BankBall });
                if (actor.Attack == "lucky-roll") Seed(actor, angle, 297, SeedPattern.BankBall);
            }
            else WingPairs(actor, actor.Position, aim, 2);
        }

        /// <summary>Two spinning clusters climb and descend the borders of a central escape lane.</summary>
        private void PrismOrbits(Flower sun, int gap, int speed)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var origin = sun.Position + new Vector2(-38, gap * side);
                var drift = new Vector2(-speed, -side * 9);
                for (int i = 0; i < 6 + Density; i++)
                {
                    float a = i * 2 * MathF.PI / (6 + Density);
                    var swing = new Vector2(MathF.Cos(a), MathF.Sin(a)) * 202;
                    shots.Add(new Shot(sun, origin, drift + swing)
                        { Pattern = SeedPattern.Orbit, WaveDrift = drift, WaveSwing = swing });
                }
            }
        }

        /// <summary>Reprise the garden blooms, the pinball banks and Corona's twin orbits under the moving fan.</summary>
        private void HollowSunVolley(Flower sun, float angle)
        {
            int refrain = sun.VolleyCount % 3;
            if (refrain == 0)
            {
                BossWreath(sun, new Vector2(MathF.Cos(angle), MathF.Sin(angle)));
                Seed(sun, angle, 308, SeedPattern.Comet);
            }
            else if (refrain == 1)
            {
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 3 + sun.Act.Phase + Density; i++)
                        shots.Add(new Shot(sun, sun.Position, new Vector2(-230 - 12 * i, side * (266 + 6 * i)))
                            { Pattern = SeedPattern.BankBall });
            }
            else PrismOrbits(sun, 182, 221);
            for (int i = 0; i < 2 + sun.Act.Phase + Density; i++)
            {
                float spread = .17f + .095f * i;
                Seed(sun, angle + spread, 242 + i * 11);
                Seed(sun, angle - spread, 242 + i * 11);
            }
            sun.VolleyCount++;
        }

        /// <summary>Replace a spent carrier with a broken ring, a paired cut or the next burst in a chain.</summary>
        private bool OpenPrismShot(Shot shot)
        {
            if (shot.TravelTicks < shot.BurstIn) return false;
            float bearing = MathF.Atan2(shot.WaveDrift.Y, shot.WaveDrift.X);
            int count = shot.Emitter switch
            {
                "WildJack" or "PopRock" => 2,
                "FizzFin" => 4,
                "LipSync" => 12,
                _ => 8
            };
            for (int i = 0; i < count; i++)
            {
                if (shot.Emitter == "LipSync" && (i == 0 || i == count / 2)) continue;
                float a = bearing + (count == 2 ? (i * 2 - 1) * .23f : i * MathF.PI * 2 / count);
                var velocity = new Vector2(MathF.Cos(a), MathF.Sin(a)) * 204;
                if (shot.Emitter == "VelvetMaw") velocity -= Vector2.UnitX * 248;
                shots.Add(new Shot(shot, velocity) { Pattern = shot.Emitter == "VelvetMaw" ?
                    SeedPattern.Pinwheel : shot.Emitter == "PoolGhoul" ? SeedPattern.BankBall : SeedPattern.Straight });
            }
            CueAt(Cue.Impact, shot.Position, shot.Source);
            return true;
        }
    }
}
