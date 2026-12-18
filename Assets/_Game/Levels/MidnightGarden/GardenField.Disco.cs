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
            new Color32(39, 241, 255, 255), new Color32(255, 91, 196, 255), new Color32(152, 113, 255, 255)
        };

        private const int MirrorFrames = 24;
        private readonly Sprite[] mirrorTurn = new Sprite[MirrorFrames + 3];

        /// <summary>Pivot each lamp and its cone together. Stagger the sweep along the repeating truss.</summary>
        private void DrawSpotlights(float left, float top, float repeat, int tick)
        {
            const int lamps = 6;
            const int length = 650;
            const int margin = 500;
            float phase = tick * (2 * Mathf.PI / (7.2f * GardenTuning.Hz));
            for (int i = 0; i < lamps; i++)
            {
                int color = i % 2;
                float tilt = 32 * Mathf.Sin(phase + i * (2 * Mathf.PI / 3));
                float radians = tilt * Mathf.Deg2Rad;
                var direction = new Point(Mathf.Sin(radians), Mathf.Cos(radians));
                var tint = Lamps[color];
                tint.a = reduceFlashes ? .11f : .22f;
                float socket = left + (i + .5f) * repeat / lamps;
                for (float x = Mathf.Repeat(socket + margin, repeat) - margin; x < PlayfieldWidth + margin; x += repeat)
                {
                    var pivot = new Point(x, top + 32);
                    Layer(mirrorTurn[MirrorFrames], pivot + direction * (length * .5f), length, 250,
                        tilt - 90, tint, -15);
                    Layer(mirrorTurn[MirrorFrames + 1 + color], pivot, 56, 56, tilt, new Color(1, 1, 1, .78f), -14);
                }
            }
        }

        /// <summary>Each loop advances two of 32 facet columns. Include offscreen sockets until their rays fade.</summary>
        private void DrawMirrorBall(float x, float y, float repeat, int span, int tick)
        {
            const int reach = 620;
            const int ticksPerPose = 3;
            float turn = tick * (360f / (16 * MirrorFrames * ticksPerPose));
            var globe = mirrorTurn[tick / ticksPerPose % MirrorFrames];
            for (float cx = Mathf.Repeat(x + reach, repeat) - reach; cx < PlayfieldWidth + reach; cx += repeat)
            {
                var center = new Point(cx, y);
                for (int i = 0; i < 10; i++)
                {
                    float angle = turn + i * 36 + (i % 2) * 12;
                    float radians = angle * Mathf.Deg2Rad;
                    var direction = new Point(Mathf.Cos(radians), Mathf.Sin(radians));
                    int length = i % 2 == 0 ? reach : 460;
                    var end = center + direction * length;
                    if (Mathf.Max(cx, end.X) < -60 || Mathf.Min(cx, end.X) > PlayfieldWidth + 60) continue;
                    var tint = Lamps[i % Lamps.Length];
                    tint.a = reduceFlashes ? .12f : .24f;
                    Layer(mirrorTurn[MirrorFrames], (center + end) * .5f, length, i % 2 == 0 ? 110 : 46,
                        -angle, tint, -13);
                }
                Layer(globe, center, span, span, 0, new Color(1, 1, 1, .78f), -12);
            }
        }

        /// <summary>Tile the divider across its solid span so the chevrons keep their shape.</summary>
        private void DrawRingRoad(IIslandView island)
        {
            int cell = island.Prop switch { "meteor" => 0, "satellite" => 1, "tower" => 2, _ => 3 };
            int tiles = island.Prop == "divider" ? 4 : 1;
            int width = island.Width / tiles;
            for (int i = 0; i < tiles; i++)
            {
                float offset = (i + .5f) * width - island.Width * .5f;
                Layer(ringRoad[cell], island.Position + new Point(offset, 0), width, island.Height, 0, Color.white, 12);
            }
        }

        /// <summary>Shows the cab destination, plug circuit, speaker buildup and recorded flight before they threaten.</summary>
        private void DrawCityPatrol(IFlowerView enemy, float tell)
        {
            int remaining = enemy.TicksUntilVolley;
            if (enemy.Attack == "lane-change" && remaining is > 24 and <= 78)
                DrawTurnSignal(enemy);
            else if (enemy.LinkedPlug is IFlowerView partner)
                DrawCircuit(enemy, partner);
            else if (enemy.Attack == "bass-ring" && (tell > 0 || enemy.TicksSinceVolley < 20))
            {
                int diameter = tell > 0 ? 128 - Mathf.RoundToInt(60 * tell) : 68 + enemy.TicksSinceVolley * 8;
                Layer(Fx.Bass, enemy.Position, diameter, diameter, 0, tell > 0 ? .8f : 1 - enemy.TicksSinceVolley / 20f, 9);
            }
            else if (enemy.Recording is { Count: > 0 } tape && remaining <= TapeLoop.Warning + GardenTuning.Hz)
            {
                DrawTapePath(tape, 0);
                int size = 36 + Mathf.Min(TapeLoop.Warning, remaining);
                Layer(theme.tapeCue, tape[0], size, size, 0, Color.white, 30);
                Layer(art.seed, enemy.Position + new Point(0, -29), 14, 14, 0, Color.white, 14);
            }
        }

        /// <summary>Point along the destination lane for nine tenths of a second before the cab cuts across.</summary>
        private void DrawTurnSignal(IFlowerView enemy)
        {
            float sign = Mathf.Sign(enemy.LaneChange);
            for (int i = 0; i < 2; i++)
            {
                var center = enemy.Position + new Point(0, (37 + 19 * i) * sign);
                for (int side = -1; side <= 1; side += 2)
                {
                    var bar = center + new Point(7 * side, 0);
                    Layer(square, bar, 23, 9, 36 * sign * side, Color.black, 13);
                    Layer(square, bar, 18, 5, 36 * sign * side, new Color32(255, 228, 72, 255), 14);
                }
            }
        }

        /// <summary>A dashed cable becomes a solid electric arc between the same two collision points.</summary>
        private void DrawCircuit(IFlowerView enemy, IFlowerView partner)
        {
            var offset = partner.Position - enemy.Position;
            var center = enemy.Position + offset / 2;
            int length = Mathf.RoundToInt(offset.Length());
            float angle = -Mathf.Atan2(offset.Y, offset.X) * Mathf.Rad2Deg;
            if (enemy.TicksSinceVolley == int.MaxValue)
            {
                for (int d = 32; d < length - 22; d += 18)
                    Layer(square, enemy.Position + offset * (d / (float)length), 10, 4, angle, Color.yellow, 9);
            }
            else
            {
                Layer(square, center, length, 16, angle, new Color32(6, 28, 55, 255), 7);
                Layer(square, center, length, 12, angle, new Color32(23, 228, 249, 255), 8);
                Layer(square, center, length, 5, angle, Color.white, 9);
                float phase = reduceFlashes ? .5f : Mathf.Repeat(enemy.Age / 32f, 1);
                Layer(Fx.Crackle, enemy.Position + offset * phase, 47, 47, angle, 1, 11);
            }
        }

        /// <summary>Trace the part still to play, skipping stationary or overlapping samples.</summary>
        private void DrawTapePath(TapeLoop tape, int start)
        {
            Point previous = new Point(-100, -100);
            for (int i = start; i < tape.Count; i += 2)
            {
                var point = tape[i];
                if (Point.DistanceSquared(point, previous) < 100) continue;
                Layer(square, point, 9, 9, 45, new Color32(255, 77, 32, 255), 15);
                Layer(square, point, 5, 5, 45, Color.white, 16);
                previous = point;
            }
        }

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

        /// <summary>Draw the solid load below its decorative cable, or project the approaching stroke from its rim.</summary>
        private void DrawFactoryMachine(IIslandView machine)
        {
            var at = machine.Position;
            int height = machine.Height;
            if (machine.Prop == "crane")
            {
                int cable = Mathf.RoundToInt(at.Y) - height / 2;
                Layer(square, new Point(at.X, cable * .5f), 6, cable, 0, new Color32(96, 95, 123, 255), -1);
                Layer(factoryParts[3], at, machine.Width, height, 0, Color.white, 12);
                return;
            }

            bool above = at.Y < 360;
            int cell = machine.Prop == "press" ? 0 : machine.Prop == "pour" ? 1 : 2;
            if (cell == 0)
                Layer(factoryParts[cell], at, machine.Width, height, above ? 0 : 180, Color.white, 12);
            else
                DrawFactoryFire(machine, above, cell);
            var mouth = new Point(at.X, above ? 16 : 704);
            bool warning = GardenIsland.FactoryWarning(machine.Age);
            if (warning)
            {
                for (int distance = 32; distance < height; distance += 32)
                    Layer(square, new Point(at.X, above ? distance : 720 - distance), 5, 15, 0, Color.yellow, 11);
                Layer(factoryParts[cell], new Point(at.X, above ? height / 2f : 720 - height / 2f),
                    machine.Width, height, above ? 0 : 180, new Color(1, 1, 1, .25f), 11);
            }
            int size = warning ? 44 : 23;
            Layer(factoryParts[4], mouth, size, size, 0, warning ? Color.white : Color.gray, 13);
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

            // The lamp channel runs at the same vertical depth through every PressWall turn.
            float inset = (ceiling ? -52 : 52) * 1.4f;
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
            if (theme.raceParts && run.Course.Count == 0 || theme.pinParts && !run.Pinball) return 0;
            var route = theme.cameraPath.waypoints;
            for (int i = 1; i < route.Length; i++)
            {
                var start = route[i - 1];
                var end = route[i];
                if (!end.linear || end.position.y == start.position.y) continue;
                // The encounter increments Tick after sampling the camera and resolving collision.
                int frame = theme.runningLights ? run.Tick - 1 : run.Tick;
                int elapsed = frame - start.tick;
                int remaining = end.tick - frame;
                int lead = theme.runningLights ? GardenTuning.Hz : 32;
                if (elapsed <= -lead || remaining <= -32) continue;
                float blend = Mathf.SmoothStep(0, 1, (Mathf.Min(elapsed, remaining) + 32) / 64f);
                var direction = (end.position - start.position).normalized;
                var along = new Point(direction.x, -direction.y);
                var across = new Point(-along.Y, along.X);
                var origin = GardenEncounter.FieldCenter;
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                if (theme.runningLights)
                {
                    float fade = elapsed < 0 ? Mathf.SmoothStep(0, 1, (elapsed + lead) / 40f) : 1;
                    if (remaining < 32) fade = blend;
                    var edge = theme.cameraPath.RailAt(Mathf.Min(frame, end.tick - 1));
                    DrawRunningLights(origin, along, edge, angle, elapsed, fade);
                    if (blend <= 0) return 0;
                }
                float travel = Vector2.Dot(new Vector2(cameraCenter.X, cameraCenter.Y) - start.position, direction) * Ppu;
                float speed = (end.position - start.position).magnitude * Ppu * GardenTuning.Hz / (end.tick - start.tick);
                // The nearest lamps travel 25% faster than the shaft.
                travel *= Mathf.Min(1, GardenTuning.ScenerySpeed / (1.25f * speed));
                // Match the repeat distance exactly so translucent tiles never double up during a turn.
                const int tileWidth = 1024;
                float offset = Mathf.Repeat(travel + tileWidth / 2, tileWidth) - tileWidth / 2;
                for (int tile = -1; tile <= 1; tile++)
                    Layer(theme.dropShaft, origin + along * (tileWidth * tile - offset), tileWidth, 1460, angle,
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

        /// <summary>Leads each turn with paired light strips that chase forward along the inner cables.</summary>
        private void DrawRunningLights(Point origin, Point along, Point edge, float angle, int elapsed, float fade)
        {
            float offset = reduceFlashes ? 0 : Mathf.Repeat(elapsed * 3 + 512, 1024) - 512;
            var tint = new Color(1, 1, 1, fade * (reduceFlashes ? .65f : .9f));
            const int width = GardenEncounter.RailStripWidth;
            for (int tile = -1; tile <= 1; tile++)
            {
                var center = origin + along * (1024 * tile + offset);
                Layer(theme.runningLights, center + edge, 1024, width, angle, tint, 4);
                Layer(theme.runningLights, center - edge, 1024, width, angle, tint, 4);
            }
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
