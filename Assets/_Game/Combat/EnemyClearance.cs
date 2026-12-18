using System;
using System.Numerics;

namespace SpaceGirl
{
    internal sealed partial class GardenEncounter
    {
        /// <summary>Resolve solid terrain before contact and firing. Mounted guards keep their own perch.</summary>
        private void ClearTerrain(Flower actor)
        {
            if (Passage != null && actor.Perch == null)
            {
                var gap = Passage.Opening(actor.Position.X, Tick, actor.Radius + 13);
                actor.Position.Y = Math.Clamp(actor.Position.Y, gap.X, gap.Y);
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
            detour = point - path;
            return point;
        }

        /// <summary>Yield to earlier arrivals at a bend, easing around them before the terrain check.</summary>
        private Vector2 SpaceConveyorFlight(Flower actor, Vector2 point)
        {
            foreach (var other in flowers)
            {
                if (other == actor) break;
                var offset = point - other.Position;
                float space = (actor.Radius + other.Radius) * 1.55f;
                if (offset.LengthSquared() >= space * space) continue;
                float distance = offset.Length();
                var direction = distance < 1 ? Vector2.UnitX : offset / distance;
                point += direction * Math.Min(space - distance, 5);
            }
            // Round the swept disc before the rotating blade can pin a ship against its hub.
            foreach (var wheel in islands)
            {
                if (wheel.Prop != "wheel") continue;
                var offset = point - wheel.Position;
                float space = wheel.Width * .5f + actor.Radius;
                if (offset.LengthSquared() < space * space)
                    point = wheel.Position + (offset == Vector2.Zero ? Vector2.UnitX : Vector2.Normalize(offset)) * space;
            }
            var gap = Passage.Opening(point.X, Tick);
            float clearance = (actor.Radius + 5) * MathF.Sqrt(2);
            point.Y = Math.Clamp(point.Y, gap.X + clearance, gap.Y - clearance);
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
                return TouchesTerrain(point + PinPose.Link(actor.Age), 18);
            if (actor.Enemy == "ElectricEel")
            {
                for (int n = 1; n <= 6; n++)
                    if (TouchesTerrain(point + new Vector2(134f * n / 6, 0), radius - 9)) return true;
            }
            if (actor.Enemy is "Zeppelin" or "PhantomCruiser" or "ScreamCrawler")
            {
                int reach = actor.Enemy == "Zeppelin" ? 50 : 25;
                int endRadius = reach == 50 ? radius - 12 : radius;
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
