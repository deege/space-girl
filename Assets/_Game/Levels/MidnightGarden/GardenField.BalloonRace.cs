using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl
{
    internal sealed partial class GardenField
    {
        private readonly Sprite[] raceParts = new Sprite[25];

        /// <summary>Scroll spectator balloons in the distance and sample obstacles at the last completed tick.</summary>
        private void DrawCourse(IGardenWorldView run)
        {
            if (run.Course.Count == 0) return;
            int tick = Mathf.Max(0, run.Tick - 1);
            float storm = Mathf.SmoothStep(0, 1, Mathf.Min(tick - 7260, 10920 - tick) / 240f);
            float finish = Mathf.SmoothStep(0, 1, (tick - 10680) / 360f);
            Layer(square, new Point(640, 360), 1300, 720, 0, new Color(.06f, .1f, .25f, .66f * storm), -19);
            Layer(raceParts[22], new Point(1000, 590 - finish * 310), 390, 390, 0,
                new Color(1, .74f, .56f, finish * .64f), -18);
            var haze = new Color(1, .85f, .94f, .38f - .23f * storm);
            for (int i = 0; i < 5; i++)
            {
                float x = Mathf.Repeat(380 * i + 280 - tick * (.29f + .09f * (i % 2)), 1900) - 180;
                float y = 190 + 145 * (i % 3) + 54 * Mathf.Sin(tick * .013f + i * 3);
                int width = 95 + 48 * (i % 3);
                Layer(raceParts[14 + i], new Point(x, y), width, width, 5 * Mathf.Sin(tick * .017f + i), haze, -16);
            }
            for (int i = 0; i < 6; i++)
            {
                float x = Mathf.Repeat(i * 320 - tick * .64f, 1920) - 320;
                Layer(raceParts[21], new Point(x, 722 + 46 * Mathf.Cos(i * 3)), 382, 390, 0, haze, -15);
                x = Mathf.Repeat(i * 340 - tick * 1.05f, 2040) - 340;
                Layer(raceParts[20], new Point(x, 655 + 53 * Mathf.Sin(i * 2)), 461, 240, 0, haze, -14);
            }
            float stands = Mathf.SmoothStep(0, 1, Mathf.Max(1680 - tick, tick - 10980) / 480f);
            if (stands > 0)
                for (int i = 0; i < 9; i++)
                    Layer(raceParts[19], new Point(Mathf.Repeat(i * 192 - tick * 2.4f, 1728) - 192, 820 - 176 * stands),
                        198, 164, 0, new Color(1, .76f, .76f, .65f), -12);

            foreach (var obstacle in run.Course)
            {
                if (obstacle.tick > tick) break;
                if (obstacle.Visible(tick, out var pivot)) DrawFixture(obstacle, pivot, tick - obstacle.tick);
            }
        }

        /// <summary>Place the painted blade, gate ends, swinging basket and cables on their collision geometry.</summary>
        private void DrawFixture(RaceObstacle obstacle, Point pivot, int age)
        {
            var ink = Color.white;
            var down = Point.UnitY;
            if (obstacle.kind == "mill")
            {
                var arm = obstacle.Arm(age);
                float angle = -Mathf.Atan2(arm.Y, arm.X) * Mathf.Rad2Deg;
                Layer(raceParts[0], pivot, 418, 418, angle, ink, 7);
                Layer(raceParts[1], pivot, 52, 52, 0, ink, 8);
            }
            else if (obstacle.kind == "gate")
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var end = pivot + down * side * RaceObstacle.GateHalf;
                    for (int i = 0; i < 7; i++)
                    {
                        var center = end + down * (side * (40 + 80 * i));
                        if (center.Y < -40 || center.Y > 760) break;
                        Layer(raceParts[2], center, 61, 82, 0, ink, 7);
                    }
                    Layer(raceParts[1], end + down * (side * 19), 44, 44, 0, ink, 8);
                }
            }
            else if (obstacle.kind == "tether")
            {
                var center = pivot + down * (obstacle.span * .5f);
                int length = Mathf.Abs(obstacle.span);
                Layer(square, center, 11, length, 0, new Color32(28, 19, 51, 255), 6);
                Layer(square, center, 5, length, 0, new Color32(255, 201, 92, 255), 7);
                Layer(raceParts[3], pivot, 118, 118, 0, ink, 8);
            }
            else if (obstacle.kind == "basket")
            {
                var arm = obstacle.Arm(age);
                float angle = Mathf.Atan2(arm.X, arm.Y) * Mathf.Rad2Deg;
                Layer(square, pivot + arm * .5f, 3, obstacle.span, angle, new Color(1, .94f, .77f, .65f), 5);
                Layer(raceParts[14], pivot - down * 51, 120, 120, 0, ink, 5);
                Layer(raceParts[4], pivot + arm, 88, 89, angle * .44f, ink, 8);
            }
            else if (obstacle.kind == "wind")
            {
                for (int i = 0; i < 8; i++)
                {
                    float y = Mathf.Repeat(i * 108 + obstacle.span * age, 864) - 72;
                    Layer(raceParts[5], new Point(pivot.X, y), 196, 88, obstacle.span > 0 ? 180 : 0,
                        new Color(1, 1, 1, .43f), 2);
                }
            }
            else if (obstacle.kind == "twister")
                Layer(raceParts[6], pivot, 235, 328, 9 * Mathf.Sin(age * .08f), new Color(1, 1, 1, .69f), 5);
            else if (obstacle.kind == "storm")
            {
                if (age % 180 >= 60) DrawStrike(pivot, obstacle.span, RaceObstacle.Charged(age));
                Layer(raceParts[7], pivot, 238, 139, 0, ink, 8);
            }
        }

        /// <summary>Mark the complete path before changing the dotted guide to a live bolt.</summary>
        private void DrawStrike(Point start, int length, bool live)
        {
            if (live) Layer(raceParts[8], start + Point.UnitY * (length * .5f), 61, length, 0, Color.white, 7);
            else
                for (int offset = 32; offset < length; offset += 30)
                    Layer(square, start + Point.UnitY * offset, 6, 15, 0, new Color32(255, 227, 106, 240), 7);
        }

        /// <summary>Show recovery windows, changing hit sizes and which way the racers will cross the screen.</summary>
        private void DrawRacer(SpriteRenderer mark, IFlowerView flower)
        {
            int age = flower.Age;
            var p = flower.Position;
            if (flower.Enemy == "Pinwheel" && age % 120 < 75)
                Layer(raceParts[13], p - Point.UnitX * 28, 31, 79, 0, Color.white, 11);
            else if (flower.Enemy == "WeatherBalloon")
            {
                int size = Mathf.RoundToInt(flower.Radius * 2.36f);
                Size(mark, size, size);
            }
            else if (flower.Enemy == "Skydiver" && age >= 60)
                Layer(raceParts[12], p - Point.UnitY * 72, 133, 119, 0, Color.white, 9);
            else if (flower.Enemy == "KiteViper")
            {
                var last = p;
                foreach (var knot in flower.Tail)
                {
                    float angle = -Mathf.Atan2(knot.Y - last.Y, knot.X - last.X) * Mathf.Rad2Deg;
                    Layer(raceParts[9], knot, 33, 40, angle, Color.white, 9);
                    last = knot;
                }
            }
            else if (flower.Enemy == "FlyingCircus")
                Layer(raceParts[23], p + Point.UnitY * (46 + Mathf.Abs(Mathf.Sin(age * Mathf.PI / 96)) * 162),
                    114, 62, 0, Color.white, 8);
            else if (flower.Enemy == "RedBaroness" && age < 70)
                Layer(raceParts[5], new Point(48 + age % 16, p.Y), 66, 63, -90, Color.white, 14);
            else if (flower.Enemy == "CloudNine" && (flower.TicksSinceVolley < 26 || flower.TicksUntilVolley <= 45))
                DrawStrike(p, 435, flower.TicksSinceVolley < 26);
            else if (flower.Enemy == "Windbag")
            {
                bool pull = age % 144 < 80;
                float first = 76 + Mathf.Repeat(age * (pull ? -3 : 5), 84);
                for (float distance = first; distance < p.X + 20; distance += 84)
                {
                    Layer(raceParts[5], p - Point.UnitX * distance, 106, 44, pull ? -90 : 90,
                        new Color(1, 1, 1, .5f), 6);
                }
            }
        }
    }
}
