using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl
{
    internal sealed partial class GardenField
    {
        // Square cells in SolarLight.svg, from left to right.
        private const int Lance = 0, Crescent = 1, Crystal = 2, Spark = 3, Molten = 4, Prominence = 5,
            Kiss = 6, LittleKiss = 7, Fusion = 8, Braid = 9, Lens = 10, Glow = 11, Arc = 12, Orbit = 13,
            ImpactSpark = 14, SunRipple = 15;
        private readonly Sprite[] solarLight = new Sprite[16];

        /// <summary>Pass a gold pulse outward across the concentric rings painted into Arena.svg.</summary>
        private void DrawSolarRings(float skyX, int age, float intensity)
        {
            if (reduceFlashes) return;
            // Match the backdrop's overscan and its 640 x 360 view box. The sprite rim sits at r = 112.
            const float stretch = 1304f / 1280;
            var center = new Point(skyX + (526 - 320) * 2 * stretch, 356);
            for (int ring = 0; ring < 5; ring++)
            {
                float phase = (age - ring * 30) * (2 * Mathf.PI / 150);
                float light = Mathf.Pow(.5f + .5f * Mathf.Cos(phase), 6);
                if (light < .01f) continue;
                float span = (92 + ring * 32) * 2 * (256f / 112);
                Layer(solarLight[Orbit], center, Mathf.RoundToInt(span * stretch), Mathf.RoundToInt(span),
                    0, new Color(1, 1, 1, intensity * light), -19);
            }
        }

        /// <summary>Send a hollow ripple from each sun's center past its rim, keeping the halo steady.</summary>
        private void DrawSunGlow(float x, float y, float repeat, int radius, int tick)
        {
            int halo = Mathf.RoundToInt(radius * 3.5f);
            float progress = tick % 156 / 156f;
            // The crest sits at 80% of the sprite radius. Fade it away before restarting at the center.
            int span = Mathf.RoundToInt(radius * 3.75f * progress);
            float fade = Mathf.SmoothStep(0, 1, progress / .13f) * Mathf.SmoothStep(1, 0, (progress - .58f) / .42f);
            float reach = Mathf.Max(halo, span) * .5f;
            for (float cx = Mathf.Repeat(x + reach, repeat) - reach; cx < PlayfieldWidth + reach; cx += repeat)
            {
                var center = new Point(cx, y);
                Layer(solarLight[Glow], center, halo, halo, 0, new Color(1, 1, 1, .18f), -13);
                if (!reduceFlashes && fade > .01f)
                    Layer(solarLight[SunRipple], center, span, span, 0, new Color(1, 1, 1, .5f * fade), -12);
            }
        }

        /// <summary>Match the same silhouette to each emitter across aimed shots, echoes and lane volleys.</summary>
        private void DrawSolarShot(IShotView shot)
        {
            float angle = -Mathf.Atan2(shot.Velocity.Y, shot.Velocity.X) * Mathf.Rad2Deg;
            if (shot.Emitter == "KilnImp")
            {
                DrawCinder(shot, angle);
                return;
            }
            if (shot.GroundSource == "vent")
            {
                var tail = shot.Position - Point.Normalize(shot.Velocity) * 22;
                Layer(factoryParts[5], tail, 56, 27, angle, Color.white, 31);
                Layer(factoryParts[4], shot.Position, 34, 34, 0, Color.white, 32);
                return;
            }
            if (shot.Pattern == SeedPattern.Kiss)
            {
                float progress = shot.TravelTicks / shot.BurstIn;
                int span = Mathf.RoundToInt(105 + 65 * progress * progress);
                Layer(solarLight[Lens], shot.Position, span, span, 90 * progress, new Color(1, .6f, .55f, .78f), 31);
                Layer(solarLight[Kiss], shot.Position, 80, 80, 0, Color.white, 32);
                return;
            }
            if (shot.Pattern == SeedPattern.Heart)
            {
                Layer(solarLight[LittleKiss], shot.Position, 34, 34, 0, Color.white, 32);
                return;
            }
            if (shot.Pattern == SeedPattern.Sunbow)
            {
                Layer(factoryParts[9], shot.Position, 49, 32, angle, Color.white, 32);
                return;
            }
            if (shot.Pattern == SeedPattern.Eclipse)
            {
                float progress = Mathf.Clamp01(shot.TravelTicks / shot.BurstIn);
                int span = Mathf.RoundToInt(118 - progress * 60);
                Layer(solarLight[Orbit], shot.Position, span, span, 0, Color.white, 31);
                float turn = reduceFlashes ? 0 : Mathf.Sign(shot.Velocity.Y) * progress * 360;
                Layer(factoryParts[10], shot.Position, 54, 54, turn, Color.white, 32);
                return;
            }
            if (shot.Pattern == SeedPattern.Crescent)
            {
                Layer(solarLight[Crescent], shot.Position, 33, 36, angle, Color.white, 32);
                return;
            }
            if (shot.Pattern == SeedPattern.SunRain)
            {
                var tail = shot.Position - Point.Normalize(shot.Velocity) * 26;
                Layer(factoryParts[5], tail, 65, 23, angle, new Color(1, .7f, .6f, .8f), 31);
                Layer(factoryParts[11], shot.Position, 46, 46, angle, Color.white, 32);
                return;
            }
            int cell = shot.Emitter switch
            {
                "LightSail" or "HelioMoth" or "FlareHawk" or "AuroraFan" => Crescent,
                "MirrorCrown" or "DiamondRing" or "Heliostat" or "FluxLoop" => Crystal,
                "SunSpark" or "SunFreckle" or "CoronaWisp" or "SunLion" => Spark,
                "SolarLance" or "DawnArrow" or "SunChariot" => Lance,
                "LadySol" => Prominence,
                _ => Molten
            };
            if (cell == Prominence)
            {
                // Face out from the translating ring as its spokes turn.
                var radial = shot.Velocity + Point.UnitX * BossAct.CoronaSpeed;
                angle = -Mathf.Atan2(radial.Y, radial.X) * Mathf.Rad2Deg;
            }
            int size = 4 * shot.SeedRadius + 6;
            int width = cell == Lance ? size * 3 / 2 : size;
            Layer(solarLight[cell], shot.Position, width, size, angle, Color.white, 32);
        }

        /// <summary>Mark the exact hot edge and entry point of each star before the shower starts.</summary>
        private void DrawSunRainWarning(IFlowerView sol)
        {
            float charge = 1 - sol.TicksUntilVolley / (float)sol.WarningTicks;
            int size = Mathf.RoundToInt(28 + 28 * charge);
            for (int i = 0; i < sol.Act.SunRainCount; i++)
            {
                var start = sol.Act.SunRainOrigin(i, sol.Bank);
                Layer(solarLight[Glow], start, 104, 116, 0, Color.white, 14);
                Layer(solarLight[Spark], start + Point.UnitY * (sol.Bank * 12), size, size, 0, Color.white, 15);
            }
        }

        /// <summary>Grow a harmless heart at her lips until the combat projectile takes its place.</summary>
        private void DrawKissCharge(Point center, int release)
        {
            int size = Mathf.RoundToInt(Mathf.SmoothStep(0, 80, (release + 42) / 42f));
            if (size < 1) return;
            var lips = center + BossAct.SolLips;
            Layer(solarLight[Glow], lips, size * 2, size * 2, 0, Color.white, 12);
            Layer(solarLight[Kiss], lips, size, size, 0, Color.white, 13);
        }

        /// <summary>Sample the wave in playfield coordinates so it runs continuously across segment joins.</summary>
        private void DrawFlare(BossPart part, int length, float angle, int age)
        {
            var middle = (part.A + part.B) / 2;
            Layer(solarLight[Glow], middle, length * 3, part.Width * 4, angle, new Color(1, .32f, .18f, .44f), 8);
            Layer(solarLight[Arc], middle, length + 4, part.Width * 3, angle, Color.white, 9);

            float phase = reduceFlashes ? 0 : age * .18f;
            DrawHeatWave(part.A, part.B, length, phase);
            if (part.Ink == BossPart.FlareTip)
            {
                Layer(solarLight[Lens], part.B, 98, 98, phase * 12, Color.white, 13);
                Layer(solarLight[Braid], part.B - Point.Normalize(part.B - part.A) * 54, 136, 80, angle, Color.white, 12);
            }
        }

        /// <summary>Send a traveling white core down the live band. Horizontal segments share a world-space phase.</summary>
        private void DrawHeatWave(Point start, Point end, int length, float phase, bool jet = false)
        {
            int samples = Mathf.CeilToInt(length / 18f);
            var last = Point.Zero;
            for (int sample = 0; sample <= samples; sample++)
            {
                var next = Point.Lerp(start, end, sample / (float)samples);
                if (jet) next.X += 15 * Mathf.Sin(phase - Mathf.Abs(next.Y - start.Y) * .044f);
                else next.Y += 9 * Mathf.Sin(phase + next.X * .036f);
                if (sample > 0)
                {
                    var span = next - last;
                    float turn = -Mathf.Atan2(span.Y, span.X) * Mathf.Rad2Deg;
                    Layer(square, (last + next) / 2, Mathf.CeilToInt(span.Length()) + 2, jet ? 10 : 7, turn, Color.white, 10);
                }
                last = next;
            }
        }

        /// <summary>Keep the igniter fixed on its warning and fit the plume to the live capsule as it rises and falls.</summary>
        private void DrawBurner(BossPart part, int length, int age)
        {
            bool floor = part.A.Y > 0;
            var up = floor ? -Point.UnitY : Point.UnitY;
            float turn = floor ? 0 : 180;
            var lip = part.A + up * 26;
            float phase = reduceFlashes ? 0 : age * .21f + part.A.X;
            if (!part.Live)
            {
                for (int step = 50; step < length; step += 32)
                    Layer(square, part.A + up * step, 5, 16, 0, Color.yellow, 8);
            }
            else
            {
                var middle = (part.A + part.B) / 2;
                Layer(solarLight[Arc], middle, length, part.Width * 3, 90, new Color(1, .55f, .32f, .72f), 8);
                Layer(factoryParts[7], middle, 116, length, turn, Color.white, 9);
                DrawHeatWave(part.A, part.B, length, phase, true);
                Layer(solarLight[Lens], part.B, 130, 130, phase * 9, Color.white, 11);
                if (!reduceFlashes) DrawJetSparks(part.B, floor, phase);
            }
            Layer(factoryParts[6], part.A + up * 12, 118, 72, turn, Color.white, 12);
            Layer(solarLight[Glow], lip, 140, 80, 0, new Color(1, .62f, .24f, .62f + .22f * Mathf.Sin(phase)), 13);
        }

        /// <summary>Fan short-lived embers away from the advancing flame front.</summary>
        private void DrawJetSparks(Point tip, bool floor, float phase)
        {
            for (int spark = 0; spark < 6; spark++)
            {
                float t = Mathf.Repeat(phase * .26f + spark * .37f, 1);
                float angle = (floor ? 90 : -90) + (spark - 2.5f) * 19;
                var ember = tip + BlastDirection(angle) * (22 + 59 * t);
                Layer(solarLight[ImpactSpark], ember, 24, 5, angle, new Color(1, 1, 1, 1 - t), 12);
            }
        }

        /// <summary>Anchor the valve at the rim and animate only the exposed portion of the moving solid.</summary>
        private void DrawFactoryFire(IIslandView machine, bool above, int cell)
        {
            var direction = above ? Point.UnitY : -Point.UnitY;
            var origin = new Point(machine.Position.X, above ? 0 : 720);
            var tip = machine.Position + direction * (machine.Height * .5f);
            int length = Mathf.RoundToInt(Point.Dot(tip - origin, direction));
            float turn = above ? 180 : 0;
            float phase = reduceFlashes ? 0 : machine.Age * (above ? .18f : .26f);
            if (length > 0)
            {
                var middle = (origin + tip) / 2;
                Layer(solarLight[Glow], middle, length * 2, 300, 90, new Color(1, .46f, .18f, .72f), 8);
                Layer(factoryParts[cell], machine.Position, machine.Width, machine.Height, turn + 180, Color.white, 9);
                // Stagger the tongues so the silhouette keeps moving even at full extension.
                for (int i = -1; i <= 1; i++)
                {
                    float roll = Mathf.Sin(phase + i * 2);
                    int reach = Mathf.Min(length, 116 + Mathf.RoundToInt(24 * roll));
                    var tongue = tip - direction * (reach * .5f + 14 * Mathf.Abs(i) - 8 * roll);
                    tongue.X += 29 * i + 5 * Mathf.Cos(phase + i);
                    Layer(factoryParts[7], tongue, 50, reach, turn + roll * 8, Color.white, 9);
                }
                DrawHeatWave(origin, tip, length, phase, true);
                Layer(solarLight[Lens], tip, 116, 116, phase * 11, Color.white, 11);
                if (!reduceFlashes) DrawJetSparks(tip, !above, phase);
            }
            Layer(factoryParts[6], origin + direction * 9, 128, 66, turn, Color.white, 12);
            if (length > 0 || GardenIsland.FactoryWarning(machine.Age))
                Layer(solarLight[Glow], origin + direction * 22, 160, 112, 0, new Color(1, .64f, .3f, .7f + .2f * Mathf.Sin(phase)), 13);
        }

        /// <summary>Focus the telescope on the marked line, then drive solar braids out to the clipped ray endpoint.</summary>
        private void DrawTelescopeRay(IFlowerView source, float length, float angle, float charge)
        {
            var muzzle = source.RailMuzzle;
            float spin = reduceFlashes ? 0 : source.Age * 5;
            if (!source.RailLive)
            {
                int size = Mathf.RoundToInt(126 - 68 * charge);
                Layer(solarLight[Orbit], muzzle, size, size, 0, Color.white, 15);
                Layer(solarLight[Lens], muzzle, 58, 58, spin, new Color(1, 1, 1, .45f + charge * .55f), 16);
                return;
            }

            var direction = source.RailDirection;
            int age = source.TicksSinceVolley;
            float travel = reduceFlashes ? 0 : age * 16;
            for (float d = Mathf.Repeat(travel, 190); d < length; d += 190)
            {
                int width = Mathf.Min(228, Mathf.RoundToInt(2 * Mathf.Min(d, length - d)));
                if (width > 0) Layer(solarLight[Braid], muzzle + direction * d, width, 94, angle, Color.white, 15);
            }
            Layer(solarLight[Lens], muzzle, 145, 145, spin, Color.white, 16);
            DrawSolarImpact(muzzle + direction * length, age, angle);
        }

        /// <summary>Keep a cracked shell around the hot core and throw sparks back from each banked impact.</summary>
        private void DrawCinder(IShotView shot, float angle)
        {
            var direction = Point.Normalize(shot.Velocity);
            var tail = shot.Position - direction * 21;
            Layer(factoryParts[5], tail, 53, 24, angle, Color.white, 30);
            Layer(factoryParts[8], shot.Position, 42, 42, angle + shot.TravelTicks * 3, Color.white, 32);
            if (reduceFlashes || shot.Pattern != SeedPattern.Ricochet) return;
            float rim = shot.Velocity.Y > 0 ? 10 : 710;
            float elapsed = (shot.Position.Y - rim) / shot.Velocity.Y;
            if (elapsed < 0 || elapsed > .25f) return;
            var impact = shot.Position - shot.Velocity * elapsed;
            float fade = 1 - elapsed * 4;
            Layer(solarLight[Lens], impact, 88, 88, angle, new Color(1, 1, 1, fade), 27);
            for (int i = -2; i <= 2; i++)
            {
                float turn = (rim == 10 ? -90 : 90) + i * 32;
                var point = impact + BlastDirection(turn) * (16 + elapsed * 231);
                Layer(solarLight[ImpactSpark], point, 21, 5, turn, new Color(1, 1, 1, fade), 28);
            }
        }

        /// <summary>Bloom on contact, then shed short cooling sparks along the edge as the beam sweeps.</summary>
        private void DrawSolarImpact(Point edge, int ticks, float reflection = 0)
        {
            float burst = reduceFlashes ? 0 : Mathf.Clamp01(1 - ticks / 18f);
            float turn = reduceFlashes ? 0 : ticks * 3;
            int span = Mathf.RoundToInt(108 + 92 * burst);
            var tint = new Color(1, 1, 1, reduceFlashes ? .62f : 1);
            Layer(solarLight[Glow], edge, span, span * 2, 0, tint, 10);
            Layer(solarLight[Lens], edge, span, span, turn, tint, 12);
            Layer(solarLight[Lens], edge, 55, span + 65, 0, tint, 13);
            if (reduceFlashes) return;

            for (int spark = 0; spark < 10; spark++)
            {
                int life = 14 + spark % 4 * 3;
                float t = (ticks + spark * 7) % life / (float)life;
                float angle = reflection + (spark % 2 == 0 ? 1 : -1) * (27 + spark * 5);
                float distance = (22 + 94 * t) * (1 + .44f * burst);
                var ember = edge + BlastDirection(angle) * distance;
                var color = Color.Lerp(Color.white, new Color(1, .31f, .06f, 0), t);
                Layer(solarLight[ImpactSpark], ember, Mathf.RoundToInt(39 - 22 * t), 5, angle, color, 12);
            }
        }

        /// <summary>Keep the white-hot band on the live capsule. Braids travel outward from the charging lens.</summary>
        private void DrawPlasma(BossPart part, int age, int length, float angle)
        {
            var direction = (part.B - part.A) / length;
            var lens = part.A + direction * 223;
            float turn = reduceFlashes ? 0 : age * 2.5f;
            if (!part.Live)
            {
                for (int i = 256; i < length; i += 36)
                    Layer(square, part.A + direction * i, 19, 4, angle, Color.yellow, 12);
                Layer(solarLight[Lens], lens, 100, 100, turn, Color.white, 13);
                return;
            }

            Layer(solarLight[Fusion], (part.A + part.B) / 2, length, part.Width * 4, angle, Color.white, 9);
            float travel = reduceFlashes ? 0 : age * 9;
            for (float offset = Mathf.Repeat(travel, 248); offset < length; offset += 248)
            {
                float fade = Mathf.Clamp01((offset - 160) / 160);
                if (fade > 0)
                    Layer(solarLight[Braid], part.A + direction * offset, 298, 145, angle, new Color(1, 1, 1, fade), 10);
            }
            Layer(solarLight[Lens], lens, 170, 170, turn, Color.white, 13);
            Layer(solarLight[Lens], lens + direction * 42, 56, 135, angle, Color.white, 14);
        }
    }
}
