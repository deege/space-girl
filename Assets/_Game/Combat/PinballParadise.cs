using System;
using System.Collections.Generic;
using System.Numerics;

namespace SpaceGirl
{
    /// <summary>One cabinet mechanism. The sign of span selects the upper or lower mounting.</summary>
    [Serializable]
    internal sealed class PinFixture
    {
        public string kind;
        public int tick, y, speed, span;
        internal Vector2 Pivot, Arm;
        internal int Age, Glow, Dropped;
        private const int FlipperCycle = 114;
        internal const int SwatStart = 82;
        internal int FlipperPhase => Age % FlipperCycle;
        internal int TicksUntilServe => 145 - Age;
        internal bool Swatting => kind == "flipper" && FlipperPhase is >= SwatStart and < 97;
        internal bool Charging => kind == "magnet" && Age % 156 < 100;

        /// <summary>Keep switches, lamps and target masks local to one attempt.</summary>
        internal PinFixture Spawn() => new PinFixture { kind = kind, tick = tick, y = y, speed = speed, span = span };

        /// <summary>Track the same arm endpoints for rendering, ball rebounds and player contact.</summary>
        internal void Advance(int now)
        {
            Age = now - tick;
            Pivot = new Vector2(1460 - Age * speed / (float)GardenTuning.Hz, y);
            if (Glow > 0) Glow--;
            if (kind == "spinner")
                Arm = new Vector2(MathF.Cos(Age * .034f), MathF.Sin(Age * .034f)) * span;
            else if (kind == "rail") Arm = new Vector2(-Math.Abs(span), span);
            else if (kind == "flipper")
            {
                int beat = FlipperPhase;
                float stroke = Math.Clamp(Math.Min((beat - SwatStart) / 9f, (FlipperCycle - beat) / 17f), 0, 1);
                float angle = (.38f - 1.21f * stroke) * Math.Sign(span);
                Arm = new Vector2(-MathF.Cos(angle), MathF.Sin(angle)) * Math.Abs(span);
            }
        }

        /// <summary>Find the nearest point on a two-ended spinner or a hinged rubber rail.</summary>
        internal Vector2 Nearest(Vector2 point) =>
            Pivot + CanyonMachine.NearestPoint(point - Pivot, Arm, kind == "spinner");

        /// <summary>Use the same solid rubber and standing targets for skaters and the pilot.</summary>
        internal bool Touches(Vector2 point, float radius)
        {
            if (kind is "magnet" or "return") return false;
            if (kind == "bank")
            {
                for (int i = 0; i < 3; i++)
                    if ((Dropped & (1 << i)) == 0 && Vector2.DistanceSquared(point, Target(i)) <=
                        (25 + radius) * (25 + radius)) return true;
                return false;
            }
            float reach = radius + (kind == "bumper" ? 41 : kind == "plunger" ? 37 : 12);
            return Vector2.DistanceSquared(point, Nearest(point)) <= reach * reach;
        }

        /// <summary>Each numbered paddle drops independently.</summary>
        internal Vector2 Target(int n) => Pivot + new Vector2(0, (n - 1) * 53);
    }

    /// <summary>A live steel ball. Shooting it buys a short, safe scoring run through the enemy line.</summary>
    internal sealed class PinBall
    {
        internal Vector2 Position, Velocity;
        internal int Life = 385, Charged, Flash;
        internal const int LaunchDuration = 84;
        internal int LaunchTicks = -1;
        internal bool Multiball => LaunchTicks >= 0;
        internal readonly int Number;
        internal int Radius => Multiball ? 24 : Number == 0 ? 20 : 14;

        /// <summary>Velocity is in playfield pixels per second.</summary>
        internal PinBall(Vector2 origin, Vector2 velocity, int number)
        {
            Position = origin;
            Velocity = velocity;
            Number = number;
        }

        /// <summary>Depenetrate once and reflect only an incoming ball, even if the rubber is moving.</summary>
        internal bool Bounce(Vector2 contact, float radius, float boost)
        {
            var delta = Position - contact;
            float distance = delta.Length();
            if (distance >= radius + Radius) return false;
            var normal = distance < .01f ? -Vector2.UnitX : delta / distance;
            Position = contact + normal * (radius + Radius);
            if (Vector2.Dot(Velocity, normal) < 0) Velocity = Vector2.Reflect(Velocity, normal);
            else if (boost <= 0) return false;
            Velocity += normal * boost;
            if (Velocity.LengthSquared() > 640 * 640) Velocity = Vector2.Normalize(Velocity) * 640;
            return true;
        }
    }

    internal sealed partial class GardenEncounter
    {
        private readonly List<PinBall> balls = new();
        private readonly List<PinFixture> fixtures = new();
        private int nextFixture, nextChime;
        public IReadOnlyList<PinBall> Balls => balls;
        public IReadOnlyList<PinFixture> Fixtures => fixtures;
        public bool Pinball => stage.table != null && stage.table.Length > 0;

        /// <summary>Limit simultaneous ricochets without muting mechanical warnings.</summary>
        private void Chime(Vector2 point, Cue sound)
        {
            if (Tick < nextChime) return;
            nextChime = Tick + 6;
            CueAt(sound, point, "pinball");
        }

        /// <summary>Limit sustained multiball pressure. New shots never displace an existing ball.</summary>
        private void Serve(Vector2 origin, Vector2 velocity, int number = 0)
        {
            if (balls.Count < 7 + Density)
                balls.Add(new PinBall(origin, velocity, number));
        }

        /// <summary>Fan a full rack across the glass on the call. Loose balls cannot consume its slots.</summary>
        private void LaunchMultiball(PinFixture pin)
        {
            CueAt(Cue.Multiball, FieldCenter, pin.kind);
            int count = 6 + Density;
            for (int i = 0; i < count; i++)
            {
                float lane = i - (count - 1) * .5f;
                float lead = 3 - Math.Abs(lane);
                var origin = new Vector2(1220 - 42 * lead, pin.y + lane * 72);
                var velocity = new Vector2(-pin.speed - 50 * lead, lane * 14);
                balls.Add(new PinBall(origin, velocity, 0) { LaunchTicks = PinBall.LaunchDuration });
            }
        }

        /// <summary>Apply cabinet forces before the usual flight and slope constraints.</summary>
        private void PlayTable()
        {
            while (nextFixture < stage.table.Length && stage.table[nextFixture].tick <= Tick)
            {
                var next = stage.table[nextFixture++].Spawn();
                if (next.kind == "multiball") LaunchMultiball(next);
                else if (next.kind == "serve")
                {
                    CueAt(Cue.Plunger, FieldCenter, next.kind);
                    Serve(new Vector2(1270, next.y), new Vector2(-next.speed, next.span));
                }
                else fixtures.Add(next);
            }

            foreach (var pin in fixtures)
            {
                pin.Advance(Tick);
                var pivot = pin.Pivot;
                if (pin.kind == "plunger" && pin.TicksUntilServe == 0)
                {
                    Serve(pivot - Vector2.UnitX * 50, new Vector2(-560, pin.span));
                    CueAt(Cue.Plunger, pivot, pin.kind);
                    pin.Glow = 15;
                }
                if (pin.kind == "flipper" && pin.FlipperPhase == PinFixture.SwatStart && pivot.X < 1320)
                    CueAt(Cue.Flipper, pivot, pin.kind);
                if (pin.kind == "magnet")
                {
                    var pull = pivot - Torso;
                    if (pin.Charging && pull.LengthSquared() < 205 * 205) Torso += pull * .012f;
                    if (pin.Age % 156 == 100 && pull.LengthSquared() < 205 * 205)
                    {
                        Torso -= Direction(pull) * 51;
                        Chime(pivot, Cue.PinHigh);
                    }
                }
                else if (pin.kind == "return")
                {
                    if (InLane(Torso, pin)) Torso += new Vector2(4, -Math.Sign(pin.span) * 2);
                }
                else if (pin.kind == "bumper")
                {
                    if (!pin.Touches(Torso, TorsoRadius)) continue;
                    Torso = pivot + Direction(Torso - pivot) * (58 + TorsoRadius);
                    pin.Glow = 15;
                    Chime(pivot, Cue.PinLow);
                }
                else if (pin.Touches(Torso, TorsoRadius))
                    Hurt(pin.kind);
            }
            fixtures.RemoveAll(p => p.Pivot.X < -210);
            Torso = Vector2.Clamp(Torso, PilotMin, PilotMax);
        }

        /// <summary>Keep a deterministic exit direction on dead-center impacts.</summary>
        private static Vector2 Direction(Vector2 v) => v.LengthSquared() < .01f ? -Vector2.UnitX : Vector2.Normalize(v);

        /// <summary>Follow the quadratic centerline painted on the speed lane.</summary>
        private static bool InLane(Vector2 point, PinFixture pin)
        {
            var delta = point - pin.Pivot;
            return Math.Abs(delta.X) < 116 && Math.Abs(delta.Y - pin.span * (delta.X * delta.X / 13456f - 1)) < 34;
        }

        /// <summary>Move live balls after enemy motion and before shot contacts. A return scores one clean hit.</summary>
        private void RollBalls()
        {
            for (int i = balls.Count - 1; i >= 0; i--)
            {
                var ball = balls[i];
                if (--ball.Life <= 0 || ball.Position.X < -36 || ball.Position.X > 1380)
                {
                    balls.RemoveAt(i);
                    continue;
                }
                if (ball.Charged > 0) ball.Charged--;
                if (ball.Flash > 0) ball.Flash--;
                ball.Position += ball.Velocity / GardenTuning.Hz;
                // Keep the rack intact through the voice cue, then kick each lane into a bank shot.
                if (ball.LaunchTicks > 0)
                {
                    if (--ball.LaunchTicks == 0)
                    {
                        ball.Velocity.Y = (ball.Velocity.Y < 0 ? -1 : 1) * (190 + Math.Abs(ball.Velocity.Y) * 4);
                        ball.Flash = 12;
                        Chime(ball.Position, Cue.Flipper);
                    }
                    continue;
                }
                int rim = 24 + ball.Radius;
                if (ball.Position.Y < rim || ball.Position.Y > 720 - rim)
                {
                    ball.Position.Y = Math.Clamp(ball.Position.Y, rim, 720 - rim);
                    ball.Velocity.Y *= -1;
                    Chime(ball.Position, Cue.PinRail);
                }
                foreach (var pin in fixtures) BankBall(ball, pin);
                if (ball.Charged > 0)
                {
                    for (int j = flowers.Count - 1; j >= 0; j--)
                    {
                        var target = flowers[j];
                        if (target.Boss || !target.Touches(ball.Position, target.Radius + ball.Radius)) continue;
                        Damage(target, 90, ball.Position);
                        if (target.Health <= 0) flowers.RemoveAt(j);
                        balls.RemoveAt(i);
                        Chime(ball.Position, Cue.Jackpot);
                        break;
                    }
                }
                else if (Overlaps(Torso, ball.Position, TorsoRadius + ball.Radius))
                {
                    Hurt("silver-bullet");
                    balls.RemoveAt(i);
                }
            }
        }

        /// <summary>Magnets curve an approach, active flippers kick, and stationary rubber reflects.</summary>
        private void BankBall(PinBall ball, PinFixture pin)
        {
            var delta = pin.Pivot - ball.Position;
            if (pin.Charging && delta.LengthSquared() < 230 * 230)
                ball.Velocity += Direction(delta) * 9;
            if (pin.kind == "return" && InLane(ball.Position, pin))
                ball.Velocity = new Vector2(-540, -Math.Sign(pin.span) * 215);
            if (pin.Arm == Vector2.Zero && pin.kind != "bumper") return;
            bool pop = pin.kind == "bumper";
            if (!ball.Bounce(pin.Nearest(ball.Position), pop ? 41 : 12, pop ? 64 : pin.Swatting ? 320 : 0)) return;
            ball.Flash = pin.Glow = 12;
            Chime(ball.Position, pop ? (pin.y < 360 ? Cue.PinHigh : Cue.PinLow) : Cue.PinRail);
        }

        /// <summary>Consume the first friendly shot, including bombs and special shots, that charges a ball or trips a switch.</summary>
        private bool HitTable(Shot shot)
        {
            foreach (var ball in balls)
            {
                if (ball.LaunchTicks > 0 || ball.Charged > 0 || !Overlaps(shot.Position, ball.Position, ball.Radius + 7)) continue;
                ball.Charged = 135;
                ball.Flash = 12;
                ball.Velocity = new Vector2(535, Math.Clamp((ball.Position.Y - shot.Position.Y) * 13, -271, 271));
                Chime(ball.Position, Cue.PinHigh);
                return true;
            }
            foreach (var pin in fixtures)
            {
                if (pin.kind != "bank") continue;
                for (int n = 0; n < 3; n++)
                {
                    if ((pin.Dropped & (1 << n)) != 0 || !Overlaps(pin.Target(n), shot.Position, 30)) continue;
                    pin.Dropped |= 1 << n;
                    CueAt(pin.Dropped == 7 ? Cue.Jackpot : Cue.Flipper, pin.Target(n), pin.kind);
                    Award(pin.Dropped == 7 ? 500 : 50);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Wind up a launch, swing on a wire or absorb a loose ball before the next volley.</summary>
        private void MovePinEnemy(Flower f)
        {
            if (f.Enemy == "SlingShot")
            {
                if (f.TicksUntilVolley < 32) f.Position.X += 2;
                if (f.TicksSinceVolley < 58) f.Position.X -= 6;
            }
            if (f.Enemy == "ChromeComet")
                f.Position.Y = f.Wave.y + f.Wave.sway * MathF.Sin(f.Age * .032f);
            if (f.Enemy == "Tilt")
                f.Position.Y += PinPose.Tilt(f.Age);
            if (f.Enemy == "PopStar" && PinPose.Pushing(f))
            {
                var away = Torso - f.Position;
                if (Math.Abs(away.Length() - PinPose.Ring(f.TicksSinceVolley)) < 13)
                    Torso = Vector2.Clamp(Torso + Direction(away) * 7, PilotMin, PilotMax);
            }
            if (f.Enemy != "BallHog" || !PinPose.Pulling(f)) return;
            for (int i = balls.Count - 1; i >= 0; i--)
            {
                var ball = balls[i];
                var delta = f.Position - ball.Position;
                if (ball.LaunchTicks > 0 || ball.Charged > 0 || delta.LengthSquared() > 235 * 235) continue;
                ball.Velocity = Direction(delta) * 435;
                if (delta.LengthSquared() < 35 * 35)
                {
                    f.StoredBalls++;
                    balls.RemoveAt(i);
                }
            }
        }

        /// <summary>Settle the reels or launch a physical ball using the same volley clock as other stages.</summary>
        private void PinVolley(Flower f, float aim)
        {
            if (f.Enemy == "FlipJack")
            {
                foreach (var ball in balls)
                    if (ball.LaunchTicks <= 0 && ball.Charged == 0 && Overlaps(f.Position, ball.Position, 166))
                        ball.Velocity = Direction(Torso - ball.Position) * 492;
                Serve(f.Position, Direction(Torso - f.Position) * 356);
                Chime(f.Position, Cue.Flipper);
            }
            else if (f.Enemy == "PinWizard")
            {
                Serve(f.Position + new Vector2(-42, -45), new Vector2(-309, -228));
                Serve(f.Position + new Vector2(-42, 45), new Vector2(-309, 228));
                Chime(f.Position, Cue.PinHigh);
            }
            else if (f.Enemy == "BallHog")
            {
                int count = Math.Min(4, 2 + f.StoredBalls);
                for (int n = 0; n < count; n++)
                    Serve(f.Position, new Vector2(-385 - 35 * n, 142 * (n - (count - 1) * .5f)));
                f.StoredBalls = 0;
                Chime(f.Position, Cue.Plunger);
            }
            else if (f.Enemy == "Jackpot")
            {
                int reel = PinPose.Reel(f);
                if (reel == 2) Serve(f.Position, new Vector2(-368, 247));
                else if (reel == 1)
                {
                    Seed(f, aim - .22f, 226);
                    Seed(f, aim + .22f, 226);
                }
                else Seed(f, aim, 267);
                Chime(f.Position, Cue.Jackpot);
            }
            else if (f.Enemy == "SlingShot") Seed(f, MathF.PI, 310);
            else if (f.Enemy == "ShortCircuit")
                Seed(f, f.Position.Y < 360 ? 1.98f : -1.98f, 253);
            else if (f.Enemy == "PopStar") Chime(f.Position, Cue.PinLow);
            else if (f.Enemy == "EightBall") Seed(f, aim, 209, SeedPattern.Ricochet);
            else if (f.Enemy == "DoubleTrouble") Seed(f, aim, 222, origin: f.Position + PinPose.Link(f.Age));
            else Seed(f, aim, 226);
        }
    }

    /// <summary>Shared geometry for movable enemy parts and their warnings.</summary>
    internal static class PinPose
    {
        internal const int RiderRadius = 18;

        /// <summary>Orbit the second ball around the vulnerable first ball.</summary>
        internal static Vector2 Link(int age) => new Vector2(MathF.Cos(age * .054f), MathF.Sin(age * .054f)) * 70;

        /// <summary>Measure Tilt's vertical displacement from its anchor.</summary>
        internal static float Tilt(int age) => 135 * MathF.Sin(age * .039f);

        /// <summary>Pull steel balls during Ball Hog's windup, including its first tick.</summary>
        internal static bool Pulling(IFlowerView actor) => actor.TicksUntilVolley <= 83;

        /// <summary>Keep the push ring live for half a second.</summary>
        internal static bool Pushing(IFlowerView actor) => actor.TicksSinceVolley < 30;

        /// <summary>Expand the push ring for half a second.</summary>
        internal static int Ring(int since) => 32 + since * 7;

        /// <summary>Hold the last result through recovery before predicting the next volley.</summary>
        private static int? ReelStop(IFlowerView actor) =>
            actor.TicksSinceVolley < 45 ? actor.Age - actor.TicksSinceVolley :
            actor.TicksUntilVolley < 36 ? actor.Age + actor.TicksUntilVolley : null;

        /// <summary>Show matching symbols while the reels are locked.</summary>
        internal static bool ReelsStopped(IFlowerView actor) => ReelStop(actor).HasValue;

        /// <summary>Freeze the predicted result through the reel stop and attack.</summary>
        internal static int Reel(IFlowerView actor) => ((ReelStop(actor) ?? actor.Age * 4) / 20) % 3;
    }
}
