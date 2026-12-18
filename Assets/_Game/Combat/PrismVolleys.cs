using System;
using System.Numerics;

namespace SpaceGirl
{
    internal sealed partial class GardenEncounter
    {
        /// <summary>Build the signature patterns from the firing bearing captured at the end of the tell.</summary>
        private void PrismVolley(Flower actor, float angle)
        {
            actor.VolleyCount++;
            var aim = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            var normal = new Vector2(-aim.Y, aim.X);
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
            else if (actor.Attack is "bank-shot" or "burnout" or "lucky-roll") RicochetVolley(actor);
            else WingPairs(actor, actor.Position, aim, 2);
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
                    SeedPattern.Pinwheel : shot.Emitter == "PoolGhoul" ? SeedPattern.Ricochet : SeedPattern.Straight });
            }
            CueAt(Cue.Impact, shot.Position, shot.Source);
            return true;
        }
    }
}
