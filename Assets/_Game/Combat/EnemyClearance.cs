using System;
using System.Numerics;

namespace SpaceGirl
{
    internal sealed partial class GardenEncounter
    {
        /// <summary>Keep a turn or a wall deflection from cancelling the flight's forward progress.</summary>
        private void KeepPace(Flower actor)
        {
            const float stride = GardenTuning.MinimumFlightSpeed / GardenTuning.Hz;
            var step = actor.Position - actor.PreviousPosition;
            if (step.LengthSquared() >= stride * stride) return;

            // Preserve the authored rise or dive. Correcting both axes can cause a wobble on the next tick.
            float advance = MathF.Sqrt(stride * stride - step.Y * step.Y);
            var next = new Vector2(actor.PreviousPosition.X - advance, actor.Position.Y);
            if (Blocked(next, actor.Radius, actor))
            {
                float vertical = MathF.Sqrt(stride * stride - step.X * step.X);
                next = new Vector2(actor.Position.X, actor.PreviousPosition.Y + (step.Y < 0 ? -vertical : vertical));
                if (Blocked(next, actor.Radius, actor)) next.Y = actor.PreviousPosition.Y + (step.Y < 0 ? vertical : -vertical);
                if (Blocked(next, actor.Radius, actor)) next = new Vector2(actor.PreviousPosition.X + advance, actor.Position.Y);
                if (Blocked(next, actor.Radius, actor)) return;
            }
            actor.Detour += next - actor.Position;
            actor.Position = next;
        }

        /// <summary>Resolve solid terrain before contact and firing. Mounted guards keep their own perch.</summary>
        private void ClearTerrain(Flower actor)
        {
            // Retreating acts can travel far beyond the camera into a future, narrower tunnel.
            if (actor.Wave.midBoss && actor.Age > actor.Wave.lifetime - 60 && actor.Position.X > 1400) return;
            if (Passage != null && actor.Perch == null)
            {
                var gap = Passage.Opening(actor.Position.X, Tick, actor.Radius + 13);
                if (gap.X <= gap.Y) actor.Position.Y = Math.Clamp(actor.Position.Y, gap.X, gap.Y);
            }
            if (islands.Count == 0 && Course.Count == 0 && fixtures.Count == 0 && actor.Detour == Vector2.Zero &&
                actor.Links.Length == 0 && Passage == null)
                return;

            actor.Position = Slide(actor.Position, actor.Radius, actor, ref actor.Detour);
            for (int i = 0; i < actor.Links.Length; i++)
                actor.Links[i] = Slide(actor.Links[i], actor.Radius, null, ref actor.LinkDetours[i]);
        }

        /// <summary>Carry a deflection forward, then ease back onto the authored path once clear.</summary>
        private Vector2 Slide(Vector2 path, int radius, Flower actor, ref Vector2 detour)
        {
            var point = path + detour - Vector2.Clamp(detour, new Vector2(-2), new Vector2(2));
            if (stage.campaignSlot == 9 && Passage != null && actor?.Wave.speed == Passage.speed)
                point = SpaceConveyorFlight(actor, point);
            if (Blocked(point, radius, actor))
                point = Outside(point, radius, actor, detour.Y);
            if (Passage != null && actor != null && !actor.Boss && !actor.Rooted && actor.Machine == null)
                point = SpaceTunnelFlight(actor, point);
            detour = point - path;
            return point;
        }

        /// <summary>Yield to earlier flights after wall deflection. Slide along a rim if it blocks the direct escape.</summary>
        private Vector2 SpaceTunnelFlight(Flower actor, Vector2 point)
        {
            if (FreeLane(actor, point)) return point;
            // Stagger a blocked row along the wall. Search farther than one step to avoid dead ends.
            for (int distance = 2; distance <= 300; distance += distance < 6 ? 2 : 6)
                for (int spoke = 0; spoke < 8; spoke++)
                {
                    float angle = spoke * (MathF.PI / 4);
                    var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                    var lane = point + direction * distance;
                    if (!FreeLane(actor, lane) || Blocked(lane, actor.Radius, actor)) continue;
                    var step = point + direction * Math.Min(12, distance);
                    if (!Blocked(step, actor.Radius, actor)) return step;
                }
            return point;
        }

        /// <summary>Reserve earlier actors' solid cores, independent of which wall forced the detour.</summary>
        private bool FreeLane(Flower actor, Vector2 point)
        {
            foreach (var other in flowers)
            {
                if (other == actor) break;
                float space = (actor.Radius + other.Radius) * 1.35f;
                if (Vector2.DistanceSquared(point, other.Position) < space * space) return false;
            }
            return true;
        }

        /// <summary>Steer conveyor flights around the swept disc before a blade can pin them against its hub.</summary>
        private Vector2 SpaceConveyorFlight(Flower actor, Vector2 point)
        {
            foreach (var wheel in islands)
            {
                if (wheel.Prop != "wheel") continue;
                var offset = point - wheel.Position;
                float space = wheel.Width * .5f + actor.Radius;
                if (offset.LengthSquared() < space * space)
                    point = wheel.Position + (offset == Vector2.Zero ? Vector2.UnitX : Vector2.Normalize(offset)) * space;
            }
            return point;
        }

        /// <summary>Try a short sidestep first. Let moving surfaces push a trapped actor along either axis.</summary>
        private Vector2 Outside(Vector2 point, int radius, Flower actor, float previousY)
        {
            int sign = Math.Abs(previousY) > 2 ? Math.Sign(previousY) : point.Y < FieldCenter.Y ? 1 : -1;
            for (int step = 2; step <= 1440; step += step < 16 ? 2 : 8)
            {
                var dy = new Vector2(0, step * sign);
                var dx = new Vector2(step, 0);
                if (!Blocked(point + dy, radius, actor)) return point + dy;
                if (!Blocked(point - dy, radius, actor)) return point - dy;
                // Keep sliding along a vertical face instead of riding the obstacle offscreen.
                var slide = new Vector2(0, sign * 6);
                if (!Blocked(point + dx, radius, actor))
                    return Blocked(point + dx + slide, radius, actor) ? point + dx : point + dx + slide;
                if (!Blocked(point - dx, radius, actor))
                    return Blocked(point - dx + slide, radius, actor) ? point - dx : point - dx + slide;
            }
            return point;
        }

        /// <summary>Share the solids used for pilot contact, excluding currents, lightning and weapon effects.</summary>
        private bool Blocked(Vector2 point, int radius, Flower actor)
        {
            if (TouchesTerrain(point, radius, actor?.Perch)) return true;
            // Check the extended solid cores used by Flower.Touches and the second pinball rider.
            if (actor == null) return false;
            if (actor.Enemy == "DoubleTrouble")
                return TouchesTerrain(point + PinPose.Link(actor.Age), PinPose.RiderRadius);
            if (actor.Enemy == "ElectricEel")
            {
                for (int n = 1; n <= 6; n++)
                    if (TouchesTerrain(point + new Vector2(Flower.EelLength * n / 6, 0), radius - Flower.EelInset)) return true;
            }
            if (actor.Enemy is "Zeppelin" or "PhantomCruiser" or "ScreamCrawler")
            {
                bool zeppelin = actor.Enemy == "Zeppelin";
                int reach = zeppelin ? Flower.ZeppelinHalfLength : Flower.CruiserHalfLength;
                int endRadius = zeppelin ? radius - Flower.ZeppelinInset : radius;
                for (int x = 25; x <= reach; x += 25)
                    if (TouchesTerrain(point + new Vector2(x, 0), endRadius) ||
                        TouchesTerrain(point - new Vector2(x, 0), endRadius)) return true;
            }
            return false;
        }

        /// <summary>Check a circular body or link against the active physical fixtures.</summary>
        private bool TouchesTerrain(Vector2 point, float radius, GardenIsland perch = null)
        {
            if (Passage != null && perch == null)
            {
                var gap = Passage.Opening(point.X, Tick, radius);
                if (point.Y < gap.X || point.Y > gap.Y) return true;
            }
            foreach (var island in islands)
                if (island != perch && island.Touches(point, radius)) return true;
            foreach (var pin in fixtures)
                if (pin.Touches(point, radius)) return true;
            if (stage.course != null)
                foreach (var obstacle in stage.course)
                {
                    if (obstacle.tick > Tick) break;
                    if (obstacle.kind is "wind" or "twister" or "storm") continue;
                    if (obstacle.Visible(Tick, out var pivot) &&
                        obstacle.Touches(point - pivot, Tick - obstacle.tick, radius)) return true;
                }
            return false;
        }
    }
}
