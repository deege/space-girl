using System.Collections;
using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl
{
    internal sealed partial class GardenField
    {
        private readonly Sprite[] bossParts = new Sprite[5];
        // Row order in BaronFaces.svg, from the top of the sheet.
        private enum Expression { Wink, Inhale, Gust, Snarl, Laugh, Wince, Panic }
        private const int PosesPerFace = 5, GestureTicks = 100;
        // Row order for each portrait in BossFaces.svg.
        private enum Look { Tease, Glare, Triumph, Alarm }
        private const int LooksPerBoss = 4;
        private readonly Sprite[] bossFaces = new Sprite[2 * LooksPerBoss * PosesPerFace];
        private IFlowerView portraitOwner;
        private int lookStart;
        private Look currentLook;
        private readonly Sprite[] baronFaces = new Sprite[7 * PosesPerFace];
        private Expression baronFace;
        private int baronFaceStart = -1;
        private static readonly Color[] Spectrum =
        {
            new Color32(255, 51, 78, 255), new Color32(255, 134, 32, 255), Color.yellow,
            new Color32(117, 255, 83, 255), Color.cyan, new Color32(91, 149, 255, 255),
            new Color32(223, 111, 255, 255)
        };

        /// <summary>Repeat the act's signature mark in its windup, shot tails and breakup.</summary>
        private static Fx BossInk(string enemy) => enemy switch
        {
            "SolarBloom" or "SolarEmpress" => Fx.Petal,
            "SwitchyardWarden" or "IronMaestro" => Fx.Groove,
            "GaleGuppy" or "BaronBellows" => Fx.Ribbon,
            "Tidekeeper" or "MadameInkwell" => Fx.Lava,
            "GridConductor" or "Thunderhead" => Fx.Arc,
            "KingBumper" or "LuckySevens" => Fx.Vinyl,
            "SpectralProjector" or "ReelMonster" => Fx.Glass,
            "RocketSkate" or "SaturnAscendant" => Fx.Mirror,
            "KilnImp" or "LadySol" => Fx.Nova,
            _ => Fx.PrismChip
        };

        /// <summary>Contract a rotating crown into the hull, then send a hollow ripple out with the volley.</summary>
        private void DrawBossRelease(IFlowerView boss, float charge)
        {
            float strength = reduceFlashes ? .4f : .85f;
            if (charge > 0)
            {
                int count = boss.Radius < 120 ? 6 : 10;
                float radius = boss.Radius * (1.65f - .56f * charge);
                int size = Mathf.RoundToInt(26 + 30 * charge);
                var ink = BossInk(boss.Enemy);
                for (int i = 0; i < count; i++)
                {
                    float angle = 360f * i / count + boss.Bank * charge * 68;
                    Layer(ink, boss.Position + BlastDirection(angle) * radius, size, size,
                        angle, charge * strength, 13);
                }
            }
            if (boss.TicksSinceVolley >= 18) return;
            float age = boss.TicksSinceVolley / 18f;
            int span = Mathf.RoundToInt(boss.Radius * (2 + 1.8f * age));
            Layer(Fx.Aftershock, boss.Position, span, span, age * 50, strength * (1 - age), 13);
        }

        /// <summary>Place the translucent motif behind the hot core, below all live hit markers.</summary>
        private void DrawBossTrail(IShotView shot, int tick)
        {
            int span = shot.SeedRadius * 4;
            var tail = shot.Position - shot.Velocity * .068f;
            float angle = -Mathf.Atan2(shot.Velocity.Y, shot.Velocity.X) * Mathf.Rad2Deg;
            Layer(BossInk(shot.Emitter), tail, span, span, angle + (reduceFlashes ? 0 : tick * 2),
                reduceFlashes ? .38f : .72f, 30);
        }

        /// <summary>Keep the bright core on the collision center and the fading dust behind it.</summary>
        private void DrawSaturnShot(IShotView shot)
        {
            bool moon = shot.Pattern == SeedPattern.Moon;
            float angle = moon ? -shot.TravelTicks * 2 :
                -Mathf.Atan2(-shot.Velocity.Y, -shot.Velocity.X) * Mathf.Rad2Deg;
            int span = moon ? 34 : 40;
            var sprite = bossParts[moon ? 2 : 3];
            if (!reduceFlashes)
                Layer(sprite, shot.Position - shot.Velocity * .064f, 25, 25, angle, new Color(1, .7f, 1, .35f), 31);
            Layer(sprite, shot.Position, span, span, angle, Color.white, 32);
        }

        /// <summary>Slice the active stage’s boss parts and optional face sheet once on entry.</summary>
        private void BindBossParts()
        {
            if (bossParts[0] && bossParts[0].texture == theme.bossParts) return;
            ClearBossParts();
            if (theme.bossParts) SliceStrip(theme.bossParts, bossParts);
            SliceFaces(theme.bossFaces, bossFaces);
            SliceFaces(theme.baronFaces, baronFaces);
        }

        /// <summary>Read the rows from top to bottom. Balloon Race keeps its finale on a separate sheet.</summary>
        private void SliceFaces(Texture2D sheet, Sprite[] faces)
        {
            if (!sheet) return;
            int side = sheet.width / PosesPerFace;
            int count = Mathf.Min(faces.Length, sheet.height / side * PosesPerFace);
            for (int i = 0; i < count; i++)
            {
                int row = i / PosesPerFace;
                var rect = new Rect(i % PosesPerFace * side, sheet.height - (row + 1) * side, side, side);
                var cel = Sprite.Create(sheet, rect, Vector2.one * .5f, Ppu, 0, SpriteMeshType.FullRect);
                cel.name = faces == baronFaces
                    ? $"Baron-{(Expression)row}-{i % PosesPerFace}"
                    : $"BossFace-{row / LooksPerBoss}-{(Look)(row % LooksPerBoss)}-{i % PosesPerFace}";
                faces[i] = cel;
            }
        }

        /// <summary>Release the sprites created at runtime without touching the stage textures.</summary>
        private void ClearBossParts()
        {
            foreach (var part in bossParts)
                if (part) Object.Destroy(part);
            foreach (var face in bossFaces)
                if (face) Object.Destroy(face);
            System.Array.Clear(bossFaces, 0, bossFaces.Length);
            foreach (var face in baronFaces)
                if (face) Object.Destroy(face);
            System.Array.Clear(bossParts, 0, bossParts.Length);
            System.Array.Clear(baronFaces, 0, baronFaces.Length);
        }

        /// <summary>Sample once per gesture so rapid fire cannot interrupt a pose or restart its easing.</summary>
        private void DrawLook(IFlowerView actor, bool mid, Point center, int span, float angle, Color tint, int order)
        {
            int age = actor.Age;
            if (portraitOwner != actor)
            {
                portraitOwner = actor;
                lookStart = mid ? 42 : actor.Enemy == "LadySol" ? 110 : 68;
                currentLook = Look.Tease;
            }
            if (age >= lookStart + GestureTicks && currentLook != Look.Alarm)
            {
                lookStart += (age - lookStart) / GestureTicks * GestureTicks;
                if (actor.HealthFraction <= .2f) currentLook = Look.Alarm;
                else if (currentLook != Look.Glare && (actor.TicksUntilVolley <= 50 || actor.TicksSinceHit < 24))
                    currentLook = Look.Glare;
                else if (currentLook != Look.Triumph && actor.TicksSinceVolley < 70)
                    currentLook = Look.Triumph;
                else currentLook = currentLook == Look.Tease ? Look.Glare : Look.Tease;
            }

            int elapsed = age - lookStart;
            int ramp = currentLook == Look.Alarm ? elapsed : Mathf.Min(elapsed, GestureTicks - elapsed);
            var look = currentLook;
            if (actor.Enemy == "LadySol")
            {
                // Reserve the pursed lips for the actual kiss, even during her final phase.
                bool windingUp = BossAct.SolarVolley(actor.VolleyCount) == SeedPattern.Kiss;
                bool released = actor.VolleyCount > 0 && BossAct.SolarVolley(actor.VolleyCount - 1) == SeedPattern.Kiss;
                int release = windingUp ? -actor.TicksUntilVolley : released ? actor.TicksSinceVolley : int.MaxValue;
                if (release >= -42 && release < 24)
                {
                    look = Look.Tease;
                    ramp = Mathf.Min(42 + release, 24 - release) * 2;
                    if (release < 0) DrawKissCharge(center, release);
                }
                else if (look == Look.Tease) look = Look.Triumph;
            }
            int pose = Mathf.RoundToInt(Mathf.SmoothStep(0, PosesPerFace - 1, ramp / 30f));
            int row = (mid ? 0 : LooksPerBoss) + (int)look;
            FaceLayer(bossFaces[row * PosesPerFace + pose], center, span, angle, tint, order);
        }

        /// <summary>Register the 256-unit face window with the 320-unit portrait, including its bank and pulse.</summary>
        private void FaceLayer(Sprite face, Point center, int span, float angle, Color tint, int order)
        {
            if (!face) return;
            int size = Mathf.RoundToInt(span * .8f);
            Layer(face, center, size, size, angle, tint, order);
        }

        /// <summary>Keep the goggles and the painted eyes registered through pulsing, banking and collapse.</summary>
        private void BaronPortrait(Point center, int span, float angle, Color tint, Expression expression, float amount)
        {
            Layer(bossParts[0], center, span, span, angle, tint, 10);
            int pose = Mathf.RoundToInt(Mathf.Clamp01(amount) * (PosesPerFace - 1));
            int faceSize = Mathf.RoundToInt(span * .7f); // 224-unit face over a 320-unit hull.
            Layer(baronFaces[(int)expression * PosesPerFace + pose], center, faceSize, faceSize, angle, tint, 11);
        }

        /// <summary>Finish each gesture before sampling combat cues again, even under continuous fire.</summary>
        private (Expression face, float amount) BaronExpression(IFlowerView actor)
        {
            const int entrance = 130, duration = GestureTicks;
            int age = actor.Age;
            if (age < entrance)
            {
                float wink = Mathf.Min(age - 62, entrance - age) / 25f;
                return (Expression.Wink, Mathf.SmoothStep(0, 1, wink));
            }

            int start = age - (age - entrance) % duration;
            if (start != baronFaceStart && baronFace != Expression.Panic)
            {
                baronFaceStart = start;
                baronFace = NextBaronFace(actor);
            }

            int elapsed = age - baronFaceStart;
            float ramp = baronFace == Expression.Panic ? elapsed : Mathf.Min(elapsed, duration - elapsed);
            return (baronFace, Mathf.SmoothStep(0, 1, ramp / 30f));
        }

        /// <summary>Pair a breath with its gust and save the flinch for late in the fight.</summary>
        private Expression NextBaronFace(IFlowerView actor)
        {
            if (actor.HealthFraction <= .1f) return Expression.Panic;
            if (baronFace == Expression.Inhale) return Expression.Gust;
            if (actor.Act.Phase == 2 && actor.TicksSinceHit < 20 && baronFace != Expression.Wince)
                return Expression.Wince;
            if (actor.TicksSinceVolley < 45) return Expression.Laugh;
            if (actor.Act.Phase > 0 && actor.TicksUntilVolley < 45) return Expression.Snarl;
            return actor.Act.Wind > 0 ? Expression.Inhale : Expression.Gust;
        }

        private const int Detonation = 24, FinaleDuration = 144;
        private int finaleStart = -1, midBossBlastEnd, worldLayers;
        private Point finaleCenter;
        private Fx finaleChip;

        /// <summary>Break the hull in five quick hits, then throw a shockwave across the live playfield.</summary>
        private void ShatterMidBoss(GardenEvent hit, int tick)
        {
            var center = hit.Position;
            StartShake(tick, 18, 5);
            Burst(Fx.Ink, center, tick, 17, 355, -40);
            for (int i = 0; i < 5; i++)
            {
                var point = center + BlastDirection(35 + i * 144) * 132;
                int beat = tick + i * 3;
                Burst(Fx.Pop, point, beat, 18, 252, 70);
                Scatter(BossInk(hit.Enemy), point, beat, 6, 195);
            }

            int blast = tick + 9;
            if (!reduceFlashes) Burst(Fx.Flash, center, blast, 7, 285);
            Burst(Fx.Nova, center, blast, 29, 556, 110);
            Burst(Fx.Aftershock, center, blast + 1, 34, 752, -60);
            Scatter(Fx.PrismChip, center, blast, 24, 335);
            midBossBlastEnd = tick + GardenTuning.Hz;
            int ring = blast + 5;
            Burst(Fx.Spectrum, center, ring, midBossBlastEnd - ring, 930, 85);
        }

        /// <summary>Walk small detonations around the hull before the core breaks and throws off fireworks.</summary>
        private void StartFinale(GardenEvent hit, int tick)
        {
            finaleStart = tick;
            finaleCenter = hit.Position;
            finaleChip = BossInk(hit.Enemy);
            StartShake(tick, Detonation, 4);
            for (int i = 0; i < 7; i++)
            {
                var point = hit.Position + BlastDirection(i * 137) * (i == 0 ? 0 : 110 + 17 * i);
                int beat = tick + i * 3;
                Burst(Fx.Ink, point, beat, 16, 206 + i * 12, -52);
                Burst(Fx.Aftershock, point, beat + 2, 21, 318 + i * 14, 41);
                Scatter(finaleChip, point, beat, 6, 165);
            }

            int blast = tick + Detonation;
            Burst(Fx.Aftershock, hit.Position, blast, 41, 1350, 48);
            Burst(Fx.Spectrum, hit.Position, blast + 4, 66, 1980, -78);
            Burst(Fx.Sun, hit.Position, blast + 13, 73, 1180, 64);
            Scatter(Fx.Gold, hit.Position, blast, 26, 478);
            Scatter(finaleChip, hit.Position, blast + 8, 26, 375);
            for (int i = 0; i < 9; i++)
            {
                // Fan secondary bursts back into the field from the boss's right-hand stage position.
                var point = hit.Position + BlastDirection(102 + i * 19) * (410 + i % 3 * 201);
                point.Y = Mathf.Clamp(point.Y, 68, 652);
                int beat = blast + 26 + i * 6;
                Burst(Fx.Nova, point, beat, 23, 278, 95);
                Burst(Fx.Pop, point, beat + 2, 29, 352, -68);
                Scatter(finaleChip, point, beat, 7, 184);
                Burst(i % 2 == 0 ? Fx.Glass : Fx.Crackle, point, beat + 6, 36, 384, 47);
            }
        }

        /// <summary>Convert a sprite rotation to a direction in playfield pixels.</summary>
        private static Point BlastDirection(float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            return new Point(Mathf.Cos(angle), -Mathf.Sin(angle));
        }

        /// <summary>Keep the last boss portrait visible through the chain reaction, then expand a two-tone starburst.</summary>
        private void DrawFinale(int age)
        {
            if (age >= FinaleDuration)
            {
                finaleStart = -1;
                return;
            }
            var center = finaleCenter;
            if (age < Detonation && bossParts[0])
            {
                float collapse = Mathf.SmoothStep(0, 1, (age - 10) / 14f);
                int span = Mathf.RoundToInt(616 - 245 * collapse);
                var tint = new Color(1, 1 - collapse * .56f, 1 - collapse * .8f, 1 - collapse);
                if (baronFaces[0]) BaronPortrait(center, span, -14 * collapse, tint, Expression.Panic, 1);
                else
                {
                    Layer(bossParts[0], center, span, span, -14 * collapse, tint, 10);
                    FaceLayer(bossFaces[^1], center, span, -14 * collapse, tint, 11);
                }
            }
            int elapsed = age - Detonation;
            if (elapsed < 0) return;
            if (elapsed < 32 && shakeUntil < finaleStart + Detonation + 32)
                StartShake(finaleStart + Detonation, 32, 10);
            float strength = reduceFlashes ? .36f : 1;
            if (elapsed < 47)
            {
                float t = elapsed / 47f;
                float fade = strength * (1 - t * t);
                int span = Mathf.RoundToInt(300 + 884 * Mathf.Sin(t * Mathf.PI * .78f));
                Layer(Fx.Nova, center, span, span, 130 * t, fade, 14);
                Layer(Fx.Ink, center, span, span, -64 * t, fade, 15);
                Layer(Fx.Ink, center, span * 2 / 3, span * 2 / 3, 24 + 95 * t, fade, 16);
                if (!reduceFlashes)
                    Layer(Fx.Flash, center, span * 2, span / 2, 0, .85f * (1 - t), 17);
            }
            DrawFireworks(elapsed, strength);
        }

        /// <summary>Stagger long shooting stars, trailing colored light and tumbling pieces on gravity arcs.</summary>
        private void DrawFireworks(int elapsed, float strength)
        {
            for (int i = 0; i < 42; i++)
            {
                float t = (elapsed - i % 7 * 5) / (float)(66 + i % 5 * 6);
                if (t < 0 || t >= 1) continue;
                float angle = i * 137.5f;
                var direction = BlastDirection(angle);
                float reach = 376 + i % 6 * 121;
                var point = finaleCenter + direction * (reach * t * (2 - t));
                point.Y += 282 * t * t;
                if (point.X < -90 || point.X > 1370 || point.Y > 810 || point.Y < -90) continue;
                float fade = strength * Mathf.Clamp01((1 - t) * 3);
                int size = Mathf.RoundToInt((42 + i % 4 * 9) * (1 - t * t));
                var color = Spectrum[i % Spectrum.Length];
                color.a = fade;
                if (i % 3 == 0)
                {
                    Layer(finaleChip, point, size, size, angle + 320 * t, fade, 18);
                    continue;
                }
                var velocity = direction * (reach * (2 - 2 * t)) + Point.UnitY * (564 * t);
                float heading = Mathf.Atan2(-velocity.Y, velocity.X) * Mathf.Rad2Deg;
                int length = Mathf.RoundToInt(velocity.Length() * .14f);
                Layer(Print(Fx.Flash), point - velocity * .07f, length, 17, heading, color, 16);
                Layer(Print(Fx.Flash), point, size, size, angle - 160 * t, color, 18);
                Layer(Fx.Twinkle, point, size, size, angle, fade, 19);
            }
        }

        /// <inheritdoc/>
        public IEnumerator FinishBoss(int tick)
        {
            // Leave the final scenery and actors in place. Keep the fireworks and kitten celebration moving.
            float elapsed = 0;
            int frame = tick;
            while (finaleStart >= 0 || frame < midBossBlastEnd)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                frame = tick + (int)(elapsed * GardenTuning.Hz);
                usedLayers = worldLayers;
                UpdateShake(frame);
                FinishEffects(frame);
            }
        }

        /// <summary>Reveal permanent damage at each quarter lost, independent of the act's attack phases.</summary>
        internal static int DamageTier(float health) => health <= .25f ? 3 : health <= .5f ? 2 : health <= .75f ? 1 : 0;

        /// <summary>Keep the fractures on the portrait rim, below live hazards and away from the face.</summary>
        private void DrawWear(IFlowerView boss, Point center, float angle)
        {
            int tier = DamageTier(boss.HealthFraction);
            float radius = boss.Radius;
            for (int i = 0; i < tier; i++)
            {
                float turn = angle + 128 + 113 * i;
                var outward = BlastDirection(turn);
                var across = new Point(-outward.Y, outward.X);
                var rim = center + outward * (.96f * radius);
                var bend = rim - (.19f * outward + .09f * across) * radius;
                var split = bend + across * (.12f * radius);
                Fracture(rim, bend, 5);
                Fracture(bend, split, 4);
                Fracture(split, split - (.16f * outward + .05f * across) * radius, 3);
                int age = (boss.Age + i * 19) % 78;
                if (age >= 16) continue;
                float t = age / 16f;
                var point = rim + outward * (t * 38) + across * (8 * Mathf.Sin(t * Mathf.PI));
                Layer(Fx.Crackle, point, 38, 38, turn + t * 45, (1 - t) * (reduceFlashes ? .22f : .85f), 13);
                if (boss.Solar) Layer(Fx.Petal, point, 42, 42, turn + t * 150, 1 - t, 13);
            }
        }

        /// <summary>Outline each tapered break in dark ink with a thin hot seam.</summary>
        private void Fracture(Point a, Point b, int width)
        {
            var line = b - a;
            int span = Mathf.CeilToInt(line.Length()) + 2;
            float angle = Mathf.Atan2(-line.Y, line.X) * Mathf.Rad2Deg;
            Layer(square, (a + b) / 2, span, width + 2, angle, new Color32(55, 13, 59, 235), 12);
            Layer(square, (a + b) / 2, span, width - 2, angle, new Color32(255, 177, 65, 225), 13);
        }

        /// <summary>Increase the portrait's shudder without shifting any attack origin.</summary>
        private float Shudder(IFlowerView boss) => reduceFlashes ? 0 :
            DamageTier(boss.HealthFraction) * .65f * Mathf.Sin(boss.Age * .56f) * Mathf.Sin(boss.Age * .09f);

        /// <summary>Compose independently moving layers. Only the combat clock controls hazardous motion.</summary>
        private void DrawBoss(IFlowerView actor)
        {
            var act = actor.Act;
            var center = actor.Position;
            float age = actor.Age;
            float turn = age * (.27f + act.Phase * .1f);
            float wave = Mathf.Sin(age * .096f);
            float pulse = reduceFlashes ? 1 : 1 + .038f * wave;
            var tint = actor.TicksSinceHit < 4 && !reduceFlashes ? new Color(1, .79f, .75f) : Color.white;

            /// <summary>Place a square, padded cell around the authored pivot.</summary>
            void Cell(int cell, float size, float angle = 0, int layer = 10, float x = 0, float y = 0)
            {
                int span = Mathf.RoundToInt(size);
                var point = center + new Point(x, y);
                bool portrait = cell == 0 || act.Support;
                if (portrait) angle += Shudder(actor);
                Layer(bossParts[cell], point, span, span, angle, tint, layer);
                if (portrait)
                {
                    DrawLook(actor, act.Support, point, span, angle, tint, layer + 1);
                    DrawWear(actor, point, angle);
                }
            }

            if (act.Support)
            {
                Cell(4, 268 * pulse, wave * 6);
                if (actor.Enemy == "KilnImp")
                {
                    float stoke = Mathf.Clamp01(1 - actor.TicksUntilVolley / 30f);
                    var grate = center + BossAct.KilnGrate;
                    Layer(solarLight[Glow], grate, 106, 82, 0, new Color(1, .7f, .4f, .27f + stoke * .62f), 12);
                }
            }
            else if (actor.Enemy == "BaronBellows")
            {
                var (face, amount) = BaronExpression(actor);
                float tilt = wave * 2 + Shudder(actor);
                BaronPortrait(center, Mathf.RoundToInt(635 * pulse), tilt, tint, face, amount);
                DrawWear(actor, center, tilt);
            }
            else if (actor.Enemy == "SolarEmpress")
            {
                Cell(1, 615, turn, 7);
                Cell(3, 630 * pulse, -turn, 8);
                Cell(4, 621 / pulse, turn, 9);
                Cell(0, 626 * pulse, 5 * wave);
                for (int grain = 0; grain < 27; grain++)
                {
                    float t = Mathf.Repeat(age / 202f + grain * .38f, 1);
                    float arc = (grain % 2 == 0 ? -1 : 1) * (100 + 52 * Mathf.Sin(grain + 11 * t));
                    Layer(Fx.Gold, center + new Point(-185 - 785 * t, arc), 13, 13, turn, .7f, 8);
                }
            }
            else if (actor.Enemy == "IronMaestro")
            {
                Cell(4, 218, turn, 7, 0, -229);
                Cell(4, 218, -turn, 7, 0, 229);
                Cell(0, 605);
                Cell(1, 202, -2 * turn, 14, 0, 33);
            }
            else if (actor.Enemy == "MadameInkwell")
            {
                Cell(1, 904, wave * 8, 7, 43, 152);
                Cell(0, 641 * pulse, 3 * wave, 12, 0, 28);
            }
            else if (actor.Enemy == "Thunderhead")
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Cell(1, 484, 0, 7, side * 152, -187);
                    Cell(1, 484, 180, 7, side * 152, 187);
                }
                Cell(0, 610 * pulse);
                Cell(3, 568, turn * 3, 8);
            }
            else if (actor.Enemy == "ReelMonster")
            {
                Cell(1, 655, 0, 7);
                if (actor.SolidIn > 0) tint.a = .25f;
                float emerge = Mathf.SmoothStep(0, 1, (age - 78) / 60);
                Cell(0, (230 + 370 * emerge) * pulse, 4 * wave, 12, (-28 + wave * 27) * emerge);
            }
            else if (actor.Enemy == "SaturnAscendant")
            {
                float sway = Mathf.Sin(age * (2 * Mathf.PI / (10 * GardenTuning.Hz)));
                Cell(0, 620, sway * 3);
                Cell(1, 880, sway * 6, 12);
                if (actor.TicksUntilVolley is > 0 and <= 42)
                {
                    var origin = center + BossAct.SaturnMuzzle;
                    int span = 16 + 42 - actor.TicksUntilVolley;
                    bool moon = actor.Bank < 0;
                    Layer(bossParts[moon ? 2 : 3], origin, span, span, moon ? -age : 0, Color.white, 16);
                }
            }
            else if (actor.Enemy == "LadySol" || actor.Enemy == "PrismPyramid")
            {
                if (actor.Enemy == "PrismPyramid")
                {
                    Cell(3, 681 * pulse, -turn * .58f, 7);
                    Cell(4, 501 / pulse, turn * 1.27f, 8);
                }
                Cell(1, 675, turn, 8);
                Cell(0, 626 * pulse, 2 * wave);
                if (actor.Enemy == "LadySol")
                {
                    Cell(3, 628, -turn, 11);
                    if (actor.TicksUntilVolley <= actor.WarningTicks &&
                        BossAct.SolarVolley(actor.VolleyCount) == SeedPattern.SunRain)
                        DrawSunRainWarning(actor);
                }
                else if (act.Phase > 0)
                {
                    for (int facet = 0; facet < 7; facet++)
                    {
                        float a = age * .02f + facet * Mathf.PI * 2 / 7;
                        var point = center + new Point(239 * Mathf.Cos(a), 305 * Mathf.Sin(a));
                        int size = act.Phase == 2 ? 70 : 43;
                        Layer(bossParts[2], point, size, size, -turn, Spectrum[facet], 8);
                    }
                }
            }
            else
            {
                Cell(0, 635 * pulse, wave * 2);
                if (actor.Enemy == "LuckySevens")
                    for (int row = 0; row < 11; row++)
                    {
                        float glow = reduceFlashes ? .55f : .55f + .43f * Mathf.Sin(row * .76f - age * .14f);
                        for (int side = -1; side <= 1; side += 2)
                            Layer(Fx.Flash, center + new Point(side * 157, -208 + row * 38), 41, 41, 0, glow, 11);
                    }
            }
            foreach (var part in act.Parts) DrawBossPart(actor, part);
        }

        /// <summary>Use the exact endpoints used by combat for warnings, mechanical arms, magic and light.</summary>
        private void DrawBossPart(IFlowerView actor, BossPart part)
        {
            var a = part.A;
            var reach = part.B - a;
            int width = part.Width;
            if (part.Ink >= 0 && part.Ink < bossParts.Length)
            {
                float turn = actor.Enemy == "IronMaestro" ? actor.Age * 2 :
                    actor.Enemy == "ReelMonster" ? 0 : 13 * Mathf.Sin(actor.Age * .05f + a.X * .005f);
                int size = Mathf.RoundToInt(width * (
                    part.Ink == 2 && actor.Enemy == "SolarEmpress" ? 1.8f : 1.22f));
                if (actor.Enemy == "ReelMonster" && part.Ink == 2)
                {
                    Layer(bossParts[2], a + new Point(49, 0), 226, 226, 0,
                        new Color(1, 1, 1, part.Live ? 1f : .24f), 14);
                    return;
                }
                if (actor.Enemy == "BaronBellows" && part.Ink == 1)
                    Layer(bossParts[1], (a + part.B) / 2, 516, 516, 0, Color.white, 14);
                else if (actor.Enemy == "MadameInkwell" && part.Ink == 4)
                    Layer(bossParts[4], a, size, size, turn, Color.white, 10);
                else
                    Layer(bossParts[part.Ink], a, size, size, turn, Color.white, 14);
                return;
            }
            int length = Mathf.RoundToInt(reach.Length());
            if (length == 0) return;
            var middle = a + reach / 2;
            float angle = -Mathf.Atan2(reach.Y, reach.X) * Mathf.Rad2Deg;
            if (part.Live && part.B.X <= 0 && actor.Act.SolarImpactTicks > 0)
                DrawSolarImpact(part.B, actor.Act.SolarImpactTicks);
            if (part.Ink == BossPart.Furnace)
            {
                DrawBurner(part, length, actor.Age);
                return;
            }
            if (part.Ink is BossPart.Heat or BossPart.FlareTip)
            {
                DrawFlare(part, length, angle, actor.Age);
                return;
            }
            if (part.Ink == BossPart.Plasma)
            {
                DrawPlasma(part, actor.Age, length, angle);
                return;
            }
            if (actor.Enemy == "SpectralProjector")
            {
                DrawProjector(part, actor.Age, length, angle);
                if (part.Live) return;
            }
            if (part.Ink == BossPart.Warning)
            {
                for (int i = 0; i < length; i += 32)
                    Layer(square, a + reach * ((i + 6f) / length), 15, 4, angle, Color.yellow, 8);
                return;
            }
            if (part.Ink == BossPart.Rope)
            {
                Layer(square, middle, length, width, angle, Color.white, 9);
                return;
            }
            if (part.Ink == BossPart.Arm)
            {
                if (actor.Enemy == "IronMaestro" || actor.Enemy == "LuckySevens")
                {
                    Layer(bossParts[3], middle, length + 56, width * 10, angle + 180, Color.white, 12);
                    return;
                }
                if (actor.Enemy == "ReelMonster")
                {
                    DrawMonsterArm(part, length);
                    return;
                }
                bool tentacle = actor.Enemy == "MadameInkwell";
                Layer(tentacle ? bossParts[3] : square, middle, length + 18, width + 10, angle,
                    new Color32(39, 18, 61, 255), 8);
                if (tentacle)
                    Layer(bossParts[3], middle, length + 14, width + 4, angle, Color.white, 9);
                else
                {
                    Layer(square, middle, length + 10, width, angle, new Color32(21, 91, 96, 255), 9);
                    Layer(square, middle, length + 10, width * 2 / 3, angle, new Color32(46, 166, 123, 255), 10);
                    Layer(square, middle, length + 10, width / 5, angle, new Color32(165, 232, 132, 255), 11);
                }
                return;
            }
            Color ray = part.Ink >= BossPart.Spectrum ? Spectrum[part.Ink - BossPart.Spectrum] : Color.cyan;
            Layer(square, middle, length + 6, width + 15, angle, new Color(ray.r, ray.g, ray.b, .21f), 8);
            Layer(square, middle, length + 5, width + 4, angle, new Color32(21, 9, 43, 255), 8);
            Layer(square, middle, length + 5, width, angle, ray, 9);
            Layer(square, middle, length + 3, width / 3, angle, Color.white, 10);
            if (part.Ink >= BossPart.Spectrum)
            {
                float fade = reduceFlashes ? .42f : .87f;
                var ripple = illustrated.Album?.Wave(actor.Age + part.Ink * 4);
                if (ripple)
                    for (int i = 0; i < 9; i++)
                        Layer(ripple, a + reach * ((i + .5f) / 9), length / 9 + 1, 28, angle,
                            new Color(ray.r, ray.g, ray.b, fade), 11);
                var impact = a + reach * (a.X / -reach.X);
                Layer(Fx.Flash, impact, 82, 82, actor.Age * 4, fade, 13);
                Layer(Fx.Twinkle, a, 76, 76, -actor.Age, fade, 13);
            }
            if (part.Ink == BossPart.Bolt && actor.Enemy == "Thunderhead")
                for (int i = 0; i < 12; i++)
                {
                    float t = (i + .5f) / 12f;
                    float spark = reduceFlashes ? 0 : Mathf.Sin(actor.Age * .21f + i);
                    Layer(Fx.Crackle, a + reach * t, 107, 48, angle + spark * 16, 1, 11);
                }
        }
    }
}
