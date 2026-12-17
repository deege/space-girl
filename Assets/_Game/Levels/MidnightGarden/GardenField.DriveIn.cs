using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl
{
    internal sealed partial class GardenField
    {
        private readonly Sprite[] driveInParts = new Sprite[21];

        /// <summary>Charge at the lens, then send ripples along the live collision segment.</summary>
        private void DrawProjector(BossPart part, int age, int length, float angle)
        {
            float pulse = reduceFlashes ? 0 : Mathf.Sin(age * .32f);
            int flare = (part.Live ? 154 : 58) + Mathf.RoundToInt(11 * pulse);
            Layer(driveInParts[12], part.A, flare, flare, age * 2, Color.white, 16);
            if (!part.Live) return;
            var reach = part.B - part.A;
            Layer(driveInParts[11], part.A + reach / 2, length, 116, angle, Color.white, 14);
            for (int i = 0; i < 4; i++)
            {
                float travel = (i + age % 19 / 19f) / 4;
                Layer(driveInParts[13], part.A + travel * reach, 185, 67, angle, Color.white, 15);
            }
            Layer(driveInParts[12], part.B, 92, 92, -age * 3, Color.white, 16);
        }

        /// <summary>Extend the plated forearm between the wrist cuff and the shoulder at the screen edge.</summary>
        private void DrawMonsterArm(BossPart part, int length)
        {
            var tint = new Color(1, 1, 1, part.Live ? 1 : .24f);
            int span = length - 83;
            if (span > 0)
                Layer(bossParts[3], part.A - new Point(span * .5f, 0), span + 20, 512, 0, tint, 13);
            Layer(driveInParts[14], part.A, 201, 177, 0, tint, 14);
        }

        /// <summary>Draw the two colors out from the center with a white core along the damaging span.</summary>
        private void DrawStereo(IShotView shot)
        {
            int reach = Mathf.CeilToInt(HauntedDriveIn.StereoReach(shot.TravelTicks));
            for (int side = -1; side <= 1; side += 2)
            {
                var tint = side < 0 ? new Color32(255, 40, 80, 255) : new Color32(23, 204, 255, 255);
                var end = shot.Position + new Point(0, side * reach);
                var middle = (shot.Position + end) / 2;
                Layer(driveInParts[19], middle, 38, reach + 5, side < 0 ? 0 : 180, tint, 31);
                Layer(square, middle, 3, reach + 1, 0, Color.white, 32);
                Layer(Fx.Flash, end, 26, 24, 0, .9f, 33);
            }
        }

        /// <summary>Show the locked direction during the shiver and turn the mandibles into the lunge.</summary>
        private void DrawCrawler(SpriteRenderer mark, IFlowerView actor)
        {
            if (actor.Age < HauntedDriveIn.Listen) return;
            var direction = actor.LungeDirection;
            float angle = -Mathf.Atan2(-direction.Y, -direction.X) * Mathf.Rad2Deg;
            mark.transform.localRotation = Quaternion.Euler(0, 0, angle);
            if (actor.Age >= HauntedDriveIn.Lunge) return;
            int size = reduceFlashes ? 132 : 132 + Mathf.RoundToInt(7 * Mathf.Sin(actor.Age * .55f));
            Layer(driveInParts[20], actor.Position, size, size, angle, Color.white, 11);
            for (int step = 72; step < 1280; step += 42)
            {
                var point = actor.Position + direction * step;
                if (point.X < 0 || point.X > 1280 || point.Y < 0 || point.Y > 720) break;
                Layer(square, point, 16, 3, angle, new Color(1, .8f, .2f, .82f), 8);
            }
        }

        /// <summary>Hold the film upright during the countdown and close the ring onto its center.</summary>
        private void DrawDriveInShot(IShotView shot)
        {
            var point = shot.Position;
            float age = shot.TravelTicks;
            if (shot.Pattern == SeedPattern.Stereo)
            {
                DrawStereo(shot);
                return;
            }
            if (shot.Pattern == SeedPattern.FilmFrame)
            {
                bool armed = shot.BurstIn > 0;
                float pulse = reduceFlashes ? 0 : Mathf.Sin(age * (armed ? .52f : .18f));
                int size = (armed ? 48 : 39) + Mathf.RoundToInt((armed ? 6 : 3) * pulse);
                if (armed)
                {
                    int ring = 56 + Mathf.RoundToInt(42 * shot.BurstIn / HauntedDriveIn.Fuse);
                    Layer(driveInParts[18], point, ring, ring, age * 4, Color.white, 31);
                }
                float tilt = armed ? 0 : 18 * Mathf.Sin(age * .08f);
                Layer(driveInParts[15], point, size, size, tilt, Color.white, 32);
                return;
            }
            bool fang = shot.Pattern == SeedPattern.Fang;
            int span = fang ? 30 : 21;
            var sprite = driveInParts[fang ? 17 : 16];
            float turn = age * (fang ? 9 : 3);
            Layer(sprite, point - shot.Velocity * .038f, span - 5, span - 5, turn - 20, new Color(1, .5f, .2f, .38f), 31);
            Layer(sprite, point, span, span, turn, Color.white, 32);
        }

        /// <summary>Show the actual light cone, ghost warning eyes and headlights before contact turns on.</summary>
        private void DrawDriveInEnemy(SpriteRenderer mark, IFlowerView actor)
        {
            if (actor.Enemy == "ScreamCrawler") DrawCrawler(mark, actor);
            if (actor.Enemy == "DoubleVision" && actor.TicksUntilVolley <= actor.WarningTicks)
            {
                float charge = 1 - actor.TicksUntilVolley / (float)actor.WarningTicks;
                int size = 10 + Mathf.RoundToInt(20 * charge);
                Layer(Fx.Flash, actor.Position - new Point(19, 0), size, size, 0, charge, 11);
                Layer(Fx.Flash, actor.Position + new Point(19, 0), size, size, 0, charge, 11);
            }
            if (actor.Enemy == "Usher")
            {
                var beam = HauntedDriveIn.Beam(actor.Age);
                float angle = -Mathf.Atan2(beam.Y, beam.X) * Mathf.Rad2Deg;
                Layer(driveInParts[7], actor.Position + beam / 2,
                    HauntedDriveIn.BeamLength, HauntedDriveIn.BeamWidth, angle, Color.white, 5);
            }
            if (actor.SolidIn <= 0) return;
            float warning = Mathf.Clamp01(1 - actor.SolidIn / (float)HauntedDriveIn.Warning);
            mark.color = new Color(.7f, 1, 1, .26f + .23f * warning);
            mark.transform.localRotation = Quaternion.identity;
            if (actor.Enemy == "BooCrew")
            {
                if (warning > 0)
                    Layer(driveInParts[8], actor.Position, 74, 74, 0, new Color(1, 1, 1, warning), 14);
                return;
            }
            if (actor.SolidIn > 42) return;
            var lamp = actor.Position - new Point(43, 0);
            float light = reduceFlashes ? .75f : .65f + .3f * Mathf.Cos(actor.Age * .24f);
            Layer(driveInParts[7], lamp - new Point(109, 0), 218, 68, 180, new Color(1, .81f, .57f, light), 8);
            Layer(Fx.Flash, lamp, 42, 42, 0, light, 14);
        }

        /// <summary>The rim stays lit through the marquee flicker. Claws give a floor warning before rising.</summary>
        private void DrawDriveInProp(IIslandView island, int tick)
        {
            int cell = island.Prop switch
            {
                "show" => 0, "snack" => 1, "exit" => 2, "speaker" => 3,
                "car" => 4, "film" => 5, "hand" => 6,
                _ => 0
            };
            var point = island.Position;
            if (cell == 5)
            {
                const int frames = 6;
                float width = island.Width / (float)frames;
                for (int i = 0; i < frames; i++)
                {
                    float x = (i + .5f) * width - island.Width * .5f;
                    float left = HauntedDriveIn.Curl(x - width / 2, island.Age);
                    float right = HauntedDriveIn.Curl(x + width / 2, island.Age);
                    var center = point + new Point(x, (left + right) / 2);
                    float angle = -Mathf.Atan2(right - left, width) * Mathf.Rad2Deg;
                    Layer(driveInParts[cell], center, Mathf.CeilToInt(width + 7), island.Height, angle, Color.white, 12);
                }
                return;
            }
            // Time the floor warning from the fingertips, independent of forearm length.
            if (cell == 6 && point.Y - island.Height * .5f > 526)
                Layer(Fx.Flash, new Point(point.X, 705), 174, 66, 0, .65f, 9);
            float light = cell < 3 && !reduceFlashes && tick % 157 < 9 ? .72f : 1;
            Layer(driveInParts[cell], point, island.Width, island.Height, 0, new Color(light, light, light), 12);
        }
    }
}
