using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl
{
    internal sealed partial class GardenField
    {
        private Sprite[] machineParts = System.Array.Empty<Sprite>();
        private Sprite[] pressPanels = new Sprite[3];
        private Sprite rimLamp;
        private readonly Sprite[] discoParts = new Sprite[5];
        private static readonly Color[] Lamps =
        {
            new Color32(39, 241, 255, 255), new Color32(255, 91, 196, 255), new Color32(255, 182, 65, 255)
        };

        /// <summary>Renders a shootable core above the apparatus. Only the arms follow the angular clock.</summary>
        private void DrawMachine(IFlowerView generator)
        {
            var machine = generator.Machine;
            var center = generator.Position;
            var core = Actor(generator, generator.Enemy, machineParts[0], 63, 63, 16, Color.green);
            core.transform.localPosition = At(center.X, center.Y);
            core.color = HitTint(Color.white, generator.TicksSinceHit, 8);
            Size(core, 63, 63, 1 - .13f * Mathf.Clamp01(1 - generator.TicksSinceHit / 9f));
            if (machine.Rotor)
            {
                float angle = -Mathf.Atan2(machine.Reach.Y, machine.Reach.X) * Mathf.Rad2Deg;
                int width = Mathf.Abs(machine.Span);
                const int height = 2 * CanyonMachine.BladeRadius + 14;
                Layer(machineParts[1], center + machine.Reach / 2, width, height, angle, Color.white, 13);
                Layer(machineParts[1], center - machine.Reach / 2, width, height, angle + 180, Color.white, 13);
            }
            else DrawGate(center, machine);
        }

        /// <summary>The dashed path, live column and collision share endpoints. Reduced flashes keeps a steady warning.</summary>
        private void DrawGate(Point center, CanyonMachine gate)
        {
            var end = center + gate.Reach;
            float angle = gate.Span > 0 ? 0 : 180;
            var nozzle = center + new Point(0, Mathf.Sign(gate.Span) * 28);
            Layer(machineParts[2], nozzle, 48, 33, angle, Color.white, 15);
            int height = Mathf.Abs(gate.Span);
            var middle = (center + end) / 2;
            if (gate.Live)
            {
                Layer(machineParts[3], middle, CanyonMachine.BeamRadius * 5, height, 0, Color.white, 14);
                Layer(Fx.CometFlare, end, 51, 49, angle, 1, 15);
            }
            else if (gate.Charge > 0)
            {
                float alpha = reduceFlashes ? 1 : .84f + .16f * Mathf.Cos(gate.Charge * Mathf.PI * 4);
                Layer(machineParts[4], middle, 45, height, 0, new Color(1, 1, 1, alpha), 14);
                int size = Mathf.RoundToInt(16 + gate.Charge * 26);
                Layer(Fx.Coil, end, size, size, angle, 1, 15);
            }
        }

        /// <summary>Projects the collision profile at the last completed simulation tick, including the lead-in and exit.</summary>
        private void DrawPressWalls(IGardenWorldView run)
        {
            const int width = CanyonPassage.Panel;
            var passage = run.Passage;
            float x = passage.Left(run.Tick - 1);
            float y = passage.Top(run.Tick - 1);
            float chase = LightingBeat(run) * 8;
            for (int i = 0; i < passage.ceiling.Length - 1; i++, x += width)
            {
                if (x < -width || x > PlayfieldWidth) continue;
                float phase = chase - i * 4;
                DrawPanel(x + width / 2, y + passage.ceiling[i], y + passage.ceiling[i + 1], true, phase, i + 2);
                DrawPanel(x + width / 2, y + passage.floor[i], y + passage.floor[i + 1], false, phase, i);
            }
        }

        /// <summary>Turning a floor panel upside down preserves its slope and places its mass above the lip.</summary>
        private void DrawPanel(float x, float left, float right, bool ceiling, float phase, int index)
        {
            int height = theme.pressWall.height;
            int slope = System.Math.Sign(right - left);
            // Anchor each three-slope set to the passage so its decoration travels with the rock.
            var panel = pressPanels[index % (pressPanels.Length / 3) * 3 + 1 + slope];
            float y = ceiling ? Mathf.Max(left, right) - height / 2 : Mathf.Min(left, right) + height / 2;
            Layer(panel, new Point(x, y), CanyonPassage.Panel + 1, height, ceiling ? 180 : 0, Color.white, 17);
            if (!rimLamp) return;

            // PressWall.svg stretches the 52 px inset by 1.4 on both angled panels.
            float inset = (ceiling ? -52 : 52) * (slope == 0 ? 1 : 1.4f);
            for (int bulb = 0; bulb < 4; bulb++)
            {
                float offset = (bulb - 1.5f) * CanyonPassage.Panel / 4;
                var center = new Point(x + offset, (left + right) * .5f + offset * slope + inset);
                Layer(rimLamp, center, slope == 0 ? 38 : 48, 23, -45 * slope, RimColor(phase - bulb), 18);
            }
        }

        /// <summary>Alternate cyan and pink waves with a bright leading bulb and a fading tail along both walls.</summary>
        private Color RimColor(float phase)
        {
            if (reduceFlashes) return new Color(.22f, .8f, .86f, .8f);
            float cycle = Mathf.Repeat(phase + 1, 16);
            float age = cycle % 8;
            float glow = Mathf.SmoothStep(0, 1, age) * Mathf.SmoothStep(1, 0, (age - 1) / 5);
            var tint = Lamps[cycle < 8 ? 0 : 1];
            return Color.Lerp(new Color(.16f, .4f, .55f, .55f), tint, glow);
        }

        /// <summary>Tracks the actual diagonal camera displacement, fading over the horizontal scenery at both turns.</summary>
        private float DrawDropShaft(IGardenWorldView run)
        {
            if (!theme.dropShaft || run.CameraTravel is not Point cameraCenter) return 0;
            var route = theme.cameraPath.waypoints;
            for (int i = 1; i < route.Length; i++)
            {
                var start = route[i - 1];
                var end = route[i];
                if (!end.linear || end.position.y >= start.position.y) continue;
                int inside = Mathf.Min(run.Tick - start.tick, end.tick - run.Tick);
                float blend = Mathf.SmoothStep(0, 1, (inside + 32) / 64f);
                if (blend <= 0) continue;
                var direction = (end.position - start.position).normalized;
                var along = new Point(direction.x, -direction.y);
                var across = new Point(-along.Y, along.X);
                var origin = new Point(640, 360);
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                float travel = Vector2.Dot(new Vector2(cameraCenter.X, cameraCenter.Y) - start.position, direction) * Ppu;
                float offset = Mathf.Repeat(travel + 512, 1024) - 512;
                for (int tile = -1; tile <= 1; tile++)
                    Layer(theme.dropShaft, origin + along * (1024 * tile - offset), 1025, 1460, angle,
                        new Color(1, 1, 1, blend), 3);

                if (!discoParts[2]) return blend;
                // The nearer banks of bulbs slide past faster than the steel behind them.
                float beat = LightingBeat(run);
                int first = Mathf.FloorToInt(travel / 80);
                for (int lamp = first - 8; lamp <= first + 8; lamp++)
                {
                    var center = origin + along * (100 * lamp - travel * 1.25f);
                    var tint = Lamps[Mathf.Abs(lamp) % Lamps.Length];
                    tint.a = blend * (reduceFlashes ? .7f : .68f + .3f * Mathf.Cos(beat * Mathf.PI - lamp));
                    Layer(discoParts[2], center + across * 290, 100, 96, angle, tint, 4);
                    Layer(discoParts[2], center - across * 290, 100, 96, angle, tint, 4);
                }
                return blend;
            }
            return 0;
        }

        /// <summary>Locks the foundry rig to the flight clock so pausing and scrubbing preserve the light pattern.</summary>
        private float LightingBeat(IGardenWorldView run) =>
            reduceFlashes && theme.discoRig ? 0 : run.Tick * theme.lightingBpm / (60 * GardenTuning.Hz);

        /// <summary>Sweeps paired cones from the trusses, behind every hazard and shot.</summary>
        private void DrawFoundryLights(IGardenWorldView run)
        {
            float beat = LightingBeat(run);
            for (int i = 0; i < 6; i++)
            {
                bool lower = i % 2 != 0;
                var pivot = new Point(90 + 220 * i, lower ? 695 : 25);
                float angle = (lower ? 180 : 0) + 39 * Mathf.Sin(beat * Mathf.PI / 4 + i * 2.1f);
                float radians = angle * Mathf.Deg2Rad;
                var center = pivot + new Point(Mathf.Sin(radians), Mathf.Cos(radians)) * 355;
                Color tint = Lamps[i % Lamps.Length];
                tint.a = .54f;
                Layer(discoParts[0], center, 264, 710, angle, tint, -3);
                Layer(discoParts[3], pivot, 138, 138, 0, tint, -2);
            }
            DrawMarquee(beat, 25);
            DrawMarquee(-beat, 695);
            var ball = new Point(640, 114);
            Layer(discoParts[4], ball, 138, 138, 0, new Color(1, 1, 1, .82f), -2);
            for (int i = 0; i < 3; i++)
            {
                float phase = beat * Mathf.PI / 4 + i * 2.09f;
                var shine = ball + new Point(49 * Mathf.Sin(phase), 31 * (i - 1));
                Layer(discoParts[3], shine, 60, 60, 0, new Color(1, 1, 1, .55f + .4f * Mathf.Cos(phase)), -1);
            }
        }

        /// <summary>Moves a smooth pool of light along each bank of four bulbs.</summary>
        private void DrawMarquee(float beat, int y)
        {
            for (int i = 0; i < 12; i++)
            {
                var center = new Point(90 + 100 * i, y);
                Color tint = Lamps[i / 2 % Lamps.Length];
                tint.a = .64f + .32f * Mathf.Cos(beat * Mathf.PI - i * Mathf.PI / 3);
                Layer(discoParts[1], center, 100, 96, 0, new Color(1, 1, 1, .8f), -2);
                Layer(discoParts[2], center, 100, 96, 0, tint, -1);
            }
        }
    }
}
