using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl
{
    internal sealed partial class GardenField
    {
        // Table.svg contains square cells in fixture, lamp, reel and ball order.
        private readonly Sprite[] pinParts = new Sprite[24];

        /// <summary>Light the two aprons on the soundtrack beat. Keep the center dark during multiball.</summary>
        private void DrawTable(IGardenWorldView run, float? musicSeconds, float shaft)
        {
            float beat = reduceFlashes ? 0 : (musicSeconds ?? run.Tick / 60f) * theme.lightingBpm / 60;
            bool multi = run.Section?.Id == "multiball";
            int chase = Mathf.FloorToInt(beat * (multi ? 4 : 2));
            DrawCabinet(run, shaft, chase);
            if (multi) Layer(square, new Point(640, 360), 1304, 720, 0, new Color(.05f, .01f, .14f, .44f), 0);
            foreach (var pin in run.Fixtures) DrawFixture(pin, chase);
            foreach (var ball in run.Balls)
            {
                int diameter = ball.Radius * 2;
                int cell = ball.Number == 0 ? 0 : 18 + ball.Number;
                if (ball.Multiball && ball.Charged == 0) DrawMultiballTrail(ball);
                if (ball.Charged > 0)
                {
                    Layer(pinParts[23], ball.Position, diameter + 17, diameter + 17, 0, Color.white, 12);
                    Layer(Fx.GlamTail, ball.Position - ball.Velocity * .08f, 90, 31,
                        -Mathf.Atan2(ball.Velocity.Y, ball.Velocity.X) * Mathf.Rad2Deg, .8f, 12);
                }
                Layer(pinParts[cell], ball.Position, diameter + 7, diameter + 7, 0, Color.white, 13);
                if (ball.Multiball)
                    Layer(pinParts[11], ball.Position + new Point(-12, -15), 28, 28, 0, Color.white, 14);
                if (ball.Flash > 0 && !reduceFlashes)
                    Layer(Fx.Twinkle, ball.Position, 57, 57, ball.Flash * 4, ball.Flash / 12f, 14);
            }
        }

        /// <summary>Spin the drive wheels behind the ramps and keep the cabinet bulbs off the sloping lanes.</summary>
        private void DrawCabinet(IGardenWorldView run, float shaft, int chase)
        {
            if (theme.pinFlywheel && run.CameraTravel is Point cameraCenter)
            {
                float offset = Mathf.Repeat(cameraCenter.X * Ppu * .56f + 224, 944) - 224;
                float y = 651 + Mathf.Clamp(cameraCenter.Y * 2, -20, 20) * .56f;
                var tint = new Color(1, .81f, .67f, .32f);
                for (float x = 286 - offset; x < 1470; x += 944)
                {
                    Layer(theme.pinFlywheel, new Point(x, y), 324, 324, run.Tick * .28f, tint, -9);
                    Layer(theme.pinFlywheel, new Point(x + 224, y - 12), 198, 198, -run.Tick * .46f, tint, -9);
                }
            }

            if (shaft >= 1) return;
            DrawScoreLamps(chase, 1 - shaft);
            for (int i = 0; i < 32; i++)
            {
                bool lit = (i + chase) % 8 < 2;
                var tint = new Color(1, 1, 1, (lit ? .97f : .36f) * (1 - shaft));
                int size = lit ? 18 : 11;
                Layer(pinParts[12], new Point(20 + i * 40, 8), size, size, 0, tint, 3);
                Layer(pinParts[12], new Point(1260 - i * 40, 712), size, size, 0, tint, 3);
            }
        }

        /// <summary>Follow each moving five-digit display through the horizontal wrap and both changes in elevation.</summary>
        private void DrawScoreLamps(int chase, float fade)
        {
            foreach (var band in sceneryBands)
            {
                if (band.left.sprite != theme.overhead) continue;
                var center = band.left.transform.localPosition;
                // ScoreReels.svg has two displays. The first bulb sits at (505, 140) in each half.
                float left = 640 + center.x * Ppu - band.width * .5f;
                float y = 360 - center.y * Ppu - theme.overhead.rect.height * .5f + 140;
                float step = band.width * .5f;
                float first = Mathf.Repeat(left + 505 + 280, step) - 280;
                for (float start = first; start < 1300; start += step)
                    for (int i = 0; i < 14; i++)
                        if ((i + chase) % 7 < 2)
                            Layer(pinParts[12], new Point(start + i * 20, y), 13, 13, 0,
                                new Color(1, .86f, .55f, .77f * fade), 2);
            }
        }

        /// <summary>Gold launch rings shrink to the chrome edge as the rack becomes playable.</summary>
        private void DrawMultiballTrail(PinBall ball)
        {
            float launch = ball.LaunchTicks / (float)PinBall.LaunchDuration;
            int ring = 63 + Mathf.RoundToInt(launch * 42);
            float angle = -Mathf.Atan2(ball.Velocity.Y, ball.Velocity.X) * Mathf.Rad2Deg;
            var direction = Point.Normalize(ball.Velocity);
            int length = ball.LaunchTicks > 0 ? 106 : 55;
            var tail = ball.Position - direction * (length * .5f + 8);
            Layer(square, tail, length, 17, angle, new Color(1, .17f, .06f, .6f), 10);
            Layer(square, tail, length, 6, angle, new Color(1, .8f, .14f, .97f), 11);
            Layer(pinParts[14], ball.Position, ring, ring, 0, new Color(1, .8f, .2f), 12);
        }

        /// <summary>Use the simulated pivots and signed arm lengths for both the rubber and its moving lamps.</summary>
        private void DrawFixture(PinFixture pin, int chase)
        {
            var p = pin.Pivot;
            if (p.X > 1480) return;
            float width = pin.Arm.Length();
            if (width > 0)
            {
                bool spinner = pin.kind == "spinner";
                bool flipper = pin.kind == "flipper";
                float angle = -Mathf.Atan2(pin.Arm.Y, pin.Arm.X) * Mathf.Rad2Deg;
                var center = spinner ? p : p + pin.Arm * .5f;
                int length = Mathf.RoundToInt(width * (spinner ? 2.1f : 1.17f));
                Layer(pinParts[spinner ? 3 : flipper ? 2 : 4], center, length, flipper ? 43 : 28, angle, Color.white, 7);
                Layer(pinParts[12], p, 31, 31, 0, Color.white, 8);
                if (flipper && pin.Age % 114 >= 48)
                {
                    int count = Mathf.Min(5, 1 + (pin.Age % 114 - 48) / 7);
                    for (int i = 1; i <= count; i++)
                        Layer(pinParts[12], p + pin.Arm * (i / 6f), 15, 15, 0, Color.white, 8);
                    Layer(pinParts[13], p + pin.Arm + new Point(0, -41 * Mathf.Sign(pin.span)), 37, 37,
                        Mathf.Sign(pin.span) * 90, Color.white, 8);
                }
            }
            else if (pin.kind == "bumper")
                Layer(pinParts[1], p, 96, 96, chase * 3, Color.white, 7);
            else if (pin.kind == "magnet")
            {
                Layer(pinParts[5], p, 86, 86, 0, Color.white, 7);
                if (pin.Charging)
                    Layer(pinParts[23], p, 100, 100, 0, new Color(1, 1, 1, .7f), 8);
                int radius = pin.Charging ? 400 - pin.Age % 50 * 6 : 80;
                Layer(pinParts[14], p, radius, radius, 0, new Color(.24f, 1, 1, .48f), 6);
            }
            else if (pin.kind == "return")
                Layer(pinParts[6], p + new Point(0, -pin.span / 2f), 244, 246, pin.span > 0 ? 0 : 180, Color.white, 6);
            else if (pin.kind == "bank")
            {
                Layer(square, p, 12, 115, 0, new Color(.34f, .12f, .18f), 5);
                for (int n = 0; n < 3; n++)
                {
                    bool down = (pin.Dropped & (1 << n)) != 0;
                    Layer(pinParts[down ? 23 : 8 + n], pin.Target(n), down ? 18 : 56, down ? 18 : 56, 0, Color.white, 7);
                }
            }
            else if (pin.kind == "plunger")
            {
                float charge = Mathf.Clamp01((pin.Age - 80) / 65f);
                Layer(pinParts[7], p, pin.Age < 145 ? 138 - (int)(47 * charge) : 138, 114, 0, Color.white, 7);
                if (pin.Age < 145)
                    Layer(pinParts[0], p - Point.UnitX * 51, 47, 47, 0, Color.white, 8);
                if (charge > 0 && pin.Age < 145)
                    for (int i = 0; i < 4; i++)
                        Layer(pinParts[13], p - Point.UnitX * (91 + i * 37), 30, 30, 180, new Color(1, 1, 1, charge), 8);
            }
            if (pin.Glow > 0 && !reduceFlashes)
                Layer(Fx.Twinkle, p, 118, 118, 0, pin.Glow / 15f, 9);
        }

        /// <summary>Animate the charge, wire, tether, shock front and stopped jackpot reels over the body cels.</summary>
        private void DrawPinEnemy(IFlowerView enemy)
        {
            var p = enemy.Position;
            if (enemy.Enemy == "PinWizard" && enemy.TicksUntilVolley is >= 0 and <= 72)
            {
                float windup = enemy.TicksUntilVolley / 72f;
                int size = 44 - Mathf.RoundToInt(windup * 35);
                var orbit = BlastDirection(180 * windup) * (49 + 38 * windup);
                var center = p - new Point(42 * (1 - windup), 0);
                var offset = new Point(-orbit.Y, orbit.X);
                Layer(pinParts[0], center + offset, size, size, 0, Color.white, 12);
                Layer(pinParts[0], center - offset, size, size, 0, Color.white, 12);
            }
            else if (enemy.Enemy == "DoubleTrouble")
            {
                var link = PinPose.Link(enemy.Age);
                Layer(square, p + link / 2, 70, 5, -Mathf.Atan2(link.Y, link.X) * Mathf.Rad2Deg, Color.yellow, 8);
                Layer(pinParts[15], p + link, 42, 42, 0, Color.white, 10);
            }
            else if (enemy.Enemy == "ShortCircuit")
            {
                Layer(square, p, 213, 3, 0, new Color(1, .72f, .18f, .65f), 6);
                Layer(pinParts[11], p + Point.UnitX * (enemy.Age % 36 * 5 - 90), 24, 24, 0, Color.white, 8);
            }
            else if (enemy.Enemy == "Tilt")
            {
                var link = new Point(70, -135 * Mathf.Sin(enemy.Age * .039f));
                Layer(square, p + link / 2, (int)link.Length(), 4, -Mathf.Atan2(link.Y, link.X) * Mathf.Rad2Deg, Color.yellow, 7);
                Layer(pinParts[12], p + link, 20, 20, 0, Color.white, 8);
            }
            else if (enemy.Enemy == "Jackpot" && (enemy.TicksSinceVolley < 45 || enemy.TicksUntilVolley < 36))
            {
                for (int i = -1; i <= 1; i++)
                    Layer(pinParts[16 + PinPose.Reel(enemy)], p + new Point(i * 22, -4), 24, 29, 0, Color.white, 11);
            }
            else if (enemy.Enemy == "PopStar" && enemy.TicksSinceVolley < 30)
            {
                int size = Mathf.RoundToInt(PinPose.Ring(enemy.TicksSinceVolley) * 2.18f);
                Layer(pinParts[14], p, size, size, 0, new Color(.3f, 1, .95f, .64f), 9);
            }
            else if (enemy.Enemy == "BallHog" && enemy.TicksUntilVolley < 83)
            {
                int size = 205 - enemy.Age % 30 * 5;
                Layer(pinParts[14], p, size, size, 0, new Color(1, .7f, .3f, .5f), 8);
            }
        }
    }
}
