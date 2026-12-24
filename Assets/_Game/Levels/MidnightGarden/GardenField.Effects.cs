using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl
{
    internal sealed partial class GardenField
    {
        private readonly Dictionary<string, (Sprite[] frames, int period, Vector2Int size)> enemyLoops = new();
        private readonly Dictionary<string, Sprite> prismShots = new();
        private Texture2D enemySheet;
        private readonly Sprite[] factoryParts = new Sprite[12];
        private readonly Sprite[] ringRoad = new Sprite[4];
        private readonly Sprite[] gardenParts = new Sprite[10];

        /// <summary>Pairs the rows in enemy_poses.py with the stage sprites and their cycle lengths in ticks.</summary>
        private void BindEnemyPoses()
        {
            if (enemySheet == theme.enemyPoses) return;
            ClearEnemyPoses();
            enemySheet = theme.enemyPoses;
            if (theme.pressWall)
            {
                pressPanels = new Sprite[theme.pressWall.width / CanyonPassage.Panel];
                for (int i = 0; i < pressPanels.Length; i++)
                {
                    var rect = new Rect(i * CanyonPassage.Panel, 0, CanyonPassage.Panel, theme.pressWall.height);
                    pressPanels[i] = Sprite.Create(theme.pressWall, rect, Vector2.one * .5f, Ppu, 0, SpriteMeshType.FullRect);
                    pressPanels[i].name = "Shaft wall";
                }
            }
            if (!enemySheet) return;
            if (theme.raceParts) SliceStrip(theme.raceParts, raceParts);
            if (theme.factoryParts) SliceStrip(theme.factoryParts, factoryParts);
            if (theme.solarLight) SliceStrip(theme.solarLight, solarLight);
            if (theme.ringRoad) SliceStrip(theme.ringRoad, ringRoad);
            if (theme.mirrorTurn) SliceStrip(theme.mirrorTurn, mirrorTurn);
            if (theme.driveInParts) SliceStrip(theme.driveInParts, driveInParts);
            if (theme.pinParts) SliceStrip(theme.pinParts, pinParts);
            if (theme.generators)
            {
                machineParts = new Sprite[theme.generators.width / theme.generators.height];
                SliceStrip(theme.generators, machineParts);
            }
            if (theme.enemyRows is { Length: > 0 })
            {
                for (int i = 0; i < theme.enemyRows.Length; i++)
                {
                    var row = theme.enemyRows[i];
                    string name = theme.gardenParts && row.enemy == GardenPatrol.Enemy ? "LanternMidge" : row.enemy;
                    EnemyLoop(row.enemy, i, row.period, name, row.size);
                }
                if (!theme.gardenParts) return;
            }
            if (theme.canyonParts)
            {
                SliceStrip(theme.canyonParts, gardenParts);
                if (theme.discoRig)
                {
                    SliceStrip(theme.discoRig, discoParts);
                    // The first bulb in the marquee strip includes its soft halo.
                    var strip = discoParts[2].rect;
                    float size = strip.width * .24f;
                    var bulb = new Rect(strip.x + strip.width * .01f, strip.center.y - size / 2, size, size);
                    rimLamp = Sprite.Create(theme.discoRig, bulb, Vector2.one * .5f, Ppu, 0, SpriteMeshType.FullRect);
                    rimLamp.name = "Rim lamp";
                }
                gardenParts[0].name = "ChainWorm";
                gardenParts[4].name = "ForgePod";
                gardenParts[5].name = "ForgeSpark";
                gardenParts[6].name = "Gear";
                gardenParts[7].name = "Volt";
                gardenParts[8].name = "Spike";
                gardenParts[9].name = "LaunchPlume";
                EnemyLoop(GardenPatrol.Enemy, 0, 30, "ReelRunner");
                EnemyLoop("ScrapClaw", 1, 32);
                EnemyLoop("JackBoot", 2, 36);
                EnemyLoop("BassCab", 3, 30);
                EnemyLoop("BoilerTrain", 4, 20);
                EnemyLoop("RailBattery", 5, 42);
                EnemyLoop("ArcCoil", 6, 34);
                EnemyLoop("SpikePress", 7, 38);
                return;
            }
            if (theme.gardenParts)
            {
                SliceStrip(theme.gardenParts, gardenParts);
                gardenParts[0].name = "RibbonWorm";
                gardenParts[4].name = "FlarePod";
                gardenParts[5].name = "FlareSeed";
                gardenParts[6].name = "BriarRing";
                gardenParts[7].name = "EchoSeed";
                gardenParts[8].name = "CrownThorn";
                gardenParts[9].name = "ShootingBloom";
                EnemyLoop("VelvetSnaptrapRest", 6, 60);
                EnemyLoop("VelvetSnaptrapOpen", 7, 60);
                EnemyLoop("EchoBud", 8, 42);
                EnemyLoop("ThornCrown", 9, 48);
            }
        }

        /// <summary>Splits a stage strip into its square cells once on entry.</summary>
        private static void SliceStrip(Texture2D sheet, Sprite[] parts)
        {
            int side = sheet.height;
            for (int i = 0; i < parts.Length; i++)
                parts[i] = Sprite.Create(sheet, new Rect(i * side, 0, side, side),
                    Vector2.one * .5f, Ppu, 0, SpriteMeshType.FullRect);
        }

        /// <summary>Slices one padded row once per stage, keeping the body centered through each stroke.</summary>
        private void EnemyLoop(string key, int row, int period, string spriteName = null, Vector2Int size = default)
        {
            const int border = 4;
            var frames = new Sprite[12];
            int cell = enemySheet.width / frames.Length;
            int side = cell - 2 * border;
            int y = enemySheet.height - (row + 1) * cell + border;
            // Keep the eel's mouth at the shot origin as its longer tail flexes behind it.
            var pivot = key == "ElectricEel" ? new Vector2(.125f, .5f) : Vector2.one * .5f;
            for (int i = 0; i < frames.Length; i++)
            {
                var rect = new Rect(i * cell + border, y, side, side);
                frames[i] = Sprite.Create(enemySheet, rect, pivot, Ppu, 0, SpriteMeshType.FullRect);
                frames[i].name = spriteName ?? key;
            }
            enemyLoops.Add(key, (frames, period, size));
            // The Canyon registers its rows directly. Optional pose variants share the base enemy's weapon.
            if (!theme.prismShots) return;
            int width = theme.prismShots.height;
            if ((row + 1) * width > theme.prismShots.width) return;
            var shot = new Rect(row * width, 0, width, width);
            prismShots.Add(key, Sprite.Create(theme.prismShots, shot, Vector2.one * .5f, Ppu, 0, SpriteMeshType.FullRect));
        }

        /// <summary>Releases runtime sprites when changing stages or closing the field.</summary>
        private void ClearEnemyPoses()
        {
            foreach (var loop in enemyLoops.Values)
                foreach (var frame in loop.frames) Object.Destroy(frame);
            enemyLoops.Clear();
            foreach (var sprite in prismShots.Values) Object.Destroy(sprite);
            prismShots.Clear();
            foreach (var part in mirrorTurn) Object.Destroy(part);
            System.Array.Clear(mirrorTurn, 0, mirrorTurn.Length);
            foreach (var part in solarLight) Object.Destroy(part);
            System.Array.Clear(solarLight, 0, solarLight.Length);
            foreach (var part in factoryParts) Object.Destroy(part);
            System.Array.Clear(factoryParts, 0, factoryParts.Length);
            foreach (var part in ringRoad) Object.Destroy(part);
            System.Array.Clear(ringRoad, 0, ringRoad.Length);
            foreach (var part in driveInParts) Object.Destroy(part);
            System.Array.Clear(driveInParts, 0, driveInParts.Length);
            foreach (var part in pinParts) Object.Destroy(part);
            System.Array.Clear(pinParts, 0, pinParts.Length);
            foreach (var part in raceParts) Object.Destroy(part);
            System.Array.Clear(raceParts, 0, raceParts.Length);
            foreach (var part in gardenParts) Object.Destroy(part);
            foreach (var part in machineParts) Object.Destroy(part);
            System.Array.Clear(machineParts, 0, machineParts.Length);
            foreach (var part in discoParts) Object.Destroy(part);
            Object.Destroy(rimLamp);
            rimLamp = null;
            foreach (var panel in pressPanels) Object.Destroy(panel);
            System.Array.Clear(pressPanels, 0, pressPanels.Length);
            System.Array.Clear(gardenParts, 0, gardenParts.Length);
            System.Array.Clear(discoParts, 0, discoParts.Length);
        }

        /// <summary>Turns each plate along the same curve used for contact and tapers the last links.</summary>
        private void DrawWorm(IFlowerView worm)
        {
            var head = Actor(worm, worm.Enemy, gardenParts[0], 78, 78, 10, Color.white);
            head.transform.localPosition = At(worm.Position.X, worm.Position.Y);
            var neck = worm.Tail[0] - worm.Position;
            head.transform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(neck.Y, neck.X) * Mathf.Rad2Deg);
            head.color = HitTint(Color.white, worm.TicksSinceHit, 8);
            var previous = worm.Position;
            for (int i = 0; i < worm.Tail.Count; i++)
            {
                var here = worm.Tail[i];
                bool tip = i == worm.Tail.Count - 1;
                var axis = (tip ? here : worm.Tail[i + 1]) - previous;
                float angle = -Mathf.Atan2(axis.Y, axis.X) * Mathf.Rad2Deg;
                int size = tip ? 64 : 64 - i * 2;
                Layer(gardenParts[tip ? 2 : 1], here, size, size, angle, head.color, 9 - i);
                previous = here;
            }
        }

        /// <summary>Rebuilds the pose from simulation time so recoil never moves the hitbox or accumulates while paused.</summary>
        private void DrawEnemy(SpriteRenderer mark, IFlowerView flower, Sprite sprite, float tell)
        {
            bool vinyl = flower.Enemy == GardenPatrol.Vinyl;
            bool bud = flower.Enemy == "EchoBud";
            bool crown = flower.Enemy == "ThornCrown";
            var (width, height) = flower.Enemy switch
            {
                GardenPatrol.Enemy when theme.patrolSize.x > 0 && theme.patrolSize.y > 0 =>
                    (theme.patrolSize.x, theme.patrolSize.y),
                "ScrapClaw" => (99, 82),
                "JackBoot" => (75, 83),
                "BoilerTrain" => (108, 75),
                "BassCab" => (114, 95),
                "RailBattery" => (117, 109),
                "ArcCoil" or "SpikePress" => (98, 98),
                "VelvetSnaptrap" => (108, 120),
                "EchoBud" => (92, 118),
                "ThornCrown" => (122, 118),
                _ => flower.Rooted ? (93, 104) : flower.Soloist ? (76, 72) : (60, 57)
            };
            string key = theme.gardenParts && flower.Enemy == "VelvetSnaptrap"
                ? (sprite == theme.turretRest ? "VelvetSnaptrapRest" : "VelvetSnaptrapOpen")
                : flower.Enemy;
            if (enemyLoops.TryGetValue(key, out var loop))
            {
                int frame = flower.Age % loop.period * loop.frames.Length / loop.period;
                if (flower.Rooted && flower.Enemy is "SnapCrab" or "GardenEel" or "GiantClam")
                {
                    frame = Mathf.RoundToInt(ReefPose.Opening(flower) * (loop.frames.Length / 2));
                    if (flower.Enemy == "GardenEel")
                        mark.transform.localPosition += Vector3.up * (ReefPose.HeadOffset(flower) / Ppu);
                }
                sprite = loop.frames[frame];
                if (loop.size.x > 0 && loop.size.y > 0) (width, height) = (loop.size.x, loop.size.y);
                if (flower.Rooted && flower.Enemy == "SnapCrab") (width, height) = (124, 98);
            }
            mark.sprite = sprite ? sprite : square;
            // Preserve the size of each flyer through windup and recoil. Tilt and hit tint still apply.
            bool fixedSize = theme.ringRoad || theme.factoryParts || (theme.gardenParts && !flower.Rooted);
            Size(mark, width, height, flower.Rooted || fixedSize ? 1 : 1 + tell * .12f);
            Color normal = sprite ? Color.white : flower.Rooted ? new Color32(250, 135, 98, 255) : new Color32(255, 197, 55, 255);
            if (bud)
            {
                normal = new Color32(178, 212, 255, 255);
                Layer(Fx.Ribbon, flower.Position - new Point(0, 49 + tell * 6), 98, 60, 0, 1, 11);
            }
            if (crown)
            {
                for (int thorn = -1; thorn <= 1; thorn++)
                    Layer(Fx.PrismChip, flower.Position + new Point(thorn * 30, -49 - tell * 9),
                        51, 31, 90 - thorn * 32, 1, 9);
            }
            float kick = Mathf.Clamp01(1 - flower.TicksSinceHit / 12f);
            mark.color = HitTint(normal, flower.TicksSinceHit, 9);
            if (flower.Enemy == "RailBattery")
            {
                float recoil = ShotRecoil(flower.TicksSinceVolley);
                mark.transform.localPosition += Vector3.right * (7 * recoil / Ppu);
                if (!flower.RailLaneY.HasValue && tell > 0)
                {
                    int size = Mathf.RoundToInt(12 + 26 * tell);
                    Layer(Fx.Coil, flower.RailMuzzle, size, size, flower.Age * 6, tell, 13);
                }
            }
            else if (flower.Rooted && flower.Enemy != "GiantClam" && GroundSeed(flower.Enemy))
                ShootPlant(mark, flower, tell);
            float tilt = flower.Rooted ? 0 : 13 * tell;
            if (vinyl) tilt += 22 * Mathf.Sin(flower.Position.Y * .02f);
            mark.transform.localRotation = Quaternion.Euler(0, 0, tilt - 17 * kick);
            if (kick <= 0) return;
            mark.transform.localPosition += Vector3.right * ((flower.Rooted ? 3 : 8) * kick / Ppu);
            if (!fixedSize)
                mark.transform.localScale = Vector3.Scale(mark.transform.localScale, new Vector3(1 - .22f * kick, 1 + .16f * kick, 1));
        }

        /// <summary>Holds red briefly, then fades back to the original ink. Reduced flashes keeps the pose alone.</summary>
        private Color HitTint(Color normal, int elapsed, int duration)
        {
            if (reduceFlashes || elapsed >= duration) return normal;
            float strength = Mathf.Clamp01(2f * (duration - elapsed) / duration);
            return Color.Lerp(normal, new Color32(255, 28, 42, 255), strength);
        }

        // Cell order in CombatFX.svg, starting at the upper left.
        private enum Fx
        {
            Ink, Flash, Dust, Crackle, Petals, Vinyl,
            Tape, Bass, Glass, Lava, Nova, Kitten,
            Sun, Wave, Lance, Mirror, Slip, Warp,
            Drop, Driver, Arc, Laser, Gold, Spectrum,
            Warning, Rail, Coil, Decay, GlamTail, DiscoTail,
            RacerTail, Twinkle, Pop, Hurt, Strum, Zap,
            Aftershock, Petal, Groove, Ribbon, PrismChip, CometFlare
        }

        private readonly Sprite[] prints = new Sprite[42];
        private readonly Sprite[] groundwaveFrames = new Sprite[24];
        private readonly List<SpriteRenderer> layers = new();
        private readonly List<(Fx ink, Point point, int start, int life, int size, float turn)> bursts = new();
        private readonly List<(IFlowerView pose, int until)> heldKills = new();
        private const int FragmentLimit = 128;
        private readonly List<(Fx ink, Point origin, Point drift, int start, int life, int size, float angle, float spin)> fragments = new(FragmentLimit);
        private int usedLayers, railEnd;
        private int hurtTick = -100;
        private Point hurtPosition;
        private (Point center, int width, float angle) railTrail;
        private Heroine Artist => illustrated.Album?.Heroine ?? Heroine.GlamRock;

        /// <summary>Slices the shared SVG export once per field, keeping transparent padding around the pivot.</summary>
        private void SliceEffects()
        {
            var sheet = art.combatFX;
            int side = sheet.width / 6;
            for (int i = 0; i < prints.Length; i++)
            {
                var rect = new Rect(i % 6 * side, sheet.height - (1 + i / 6) * side, side, side);
                prints[i] = Sprite.Create(sheet, rect, Vector2.one * .5f, Ppu, 0, SpriteMeshType.FullRect);
                prints[i].name = ((Fx)i).ToString();
            }
            // Two half-size rows below the original combat marks, ordered left to right.
            int cell = side / 2;
            for (int i = 0; i < groundwaveFrames.Length; i++)
            {
                var rect = new Rect(i % 12 * cell, (1 - i / 12) * cell, cell, cell);
                groundwaveFrames[i] = Sprite.Create(sheet, rect, Vector2.one * .5f, Ppu, 0, SpriteMeshType.FullRect);
                groundwaveFrames[i].name = $"Groundwave-{i}";
            }
        }

        /// <summary>Returns the cropped illustration at a named cell.</summary>
        private Sprite Print(Fx ink) => prints[(int)ink];

        /// <summary>Reuses transient sprite layers in draw order, independent of the number of simulation steps.</summary>
        private void BeginEffects()
        {
            usedLayers = 0;
            railBand.enabled = railCore.enabled = false;
        }

        /// <summary>Hides pooled layers on menus, retry and stage transitions.</summary>
        private void ResetEffects()
        {
            finaleStart = -1;
            midBossBlastEnd = 0;
            portraitOwner = null;
            baronFaceStart = -1;
            baronFace = Expression.Wink;
            bursts.Clear();
            fragments.Clear();
            heldKills.Clear();
            companions.Clear();
            cheerStart = -100;
            hurtTick = -100;
            railEnd = 0;
            foreach (var layer in layers) layer.enabled = false;
        }

        /// <summary>Draws a transient print below live projectiles and collectible faces.</summary>
        private void Layer(Fx ink, Point point, int width, int height, float angle, float opacity, int order = 17) =>
            Layer(Print(ink), point, width, height, angle, new Color(1, 1, 1, opacity), order);

        /// <summary>Reuses the field's layer pool for moving enemy parts and combat effects.</summary>
        private void Layer(Sprite sprite, Point point, int width, int height, float angle, Color tint, int order)
        {
            if (usedLayers == layers.Count)
                layers.Add(Mark(world, "Combat FX", sprite, 1, 1, order, Color.white));
            var layer = layers[usedLayers++];
            layer.enabled = true;
            layer.sprite = sprite;
            layer.sortingOrder = order;
            layer.transform.localPosition = At(point.X, point.Y);
            layer.transform.localRotation = Quaternion.Euler(0, 0, angle);
            Size(layer, width, height);
            layer.color = tint;
        }

        /// <summary>Pool the extra rays and keep the hot center pointed along the instantaneous tangent.</summary>
        private void DrawWing(IShotView shot)
        {
            float angle = -Mathf.Atan2(shot.Velocity.Y, shot.Velocity.X) * Mathf.Rad2Deg;
            if (shot.Emitter == "FlyingSaucer" && theme.driveInParts)
            {
                Layer(driveInParts[10], shot.Position, 35, 13, angle, Color.white, 32);
                return;
            }
            int size = 2 * shot.SeedRadius + 4;
            var shape = shot.Emitter switch
            {
                "ScrapClaw" or "JackBoot" or "EightBall" or "BooCrew" or "BlackHole" or "GlassMoth" => SeedPattern.Pinwheel,
                "BalloonBandit" or "Sailfish" or "Clownfish" or "Pulsar" or "Ziggy" => SeedPattern.Wave,
                _ => shot.BossShot || shot.SeedRadius >= 7 ? SeedPattern.Comet : SeedPattern.Ricochet
            };
            Layer(art.Seed(shape), shot.Position, shape == SeedPattern.Comet ? size * 5 / 3 : size + 5,
                size, angle, Color.white, 32);
            if (shot.BossShot) DrawBossTrail(shot, (int)shot.TravelTicks);
        }

        /// <summary>Preserve ground launches, recorded paths and special shapes that show how an attack moves.</summary>
        private bool UsesFlightMark(IShotView shot)
        {
            if (shot.Playback != null) return false;
            if (shot.GroundSource != null) return shot.GroundSource == "CoilTurret";
            if (theme.refraction) return true;
            if (shot.Pattern == SeedPattern.Straight) return true;
            return !theme.gardenParts && shot.Pattern is SeedPattern.Comet or SeedPattern.Wave or
                SeedPattern.Ricochet or SeedPattern.Pinwheel;
        }

        /// <summary>Keep the impact core centered through turns and telegraph the final beat before a split.</summary>
        private void DrawPrismShot(IShotView shot, Sprite sprite, int tick)
        {
            float angle = -Mathf.Atan2(shot.Velocity.Y, shot.Velocity.X) * Mathf.Rad2Deg;
            int size = shot.SeedRadius * 2 + 9;
            bool spinning = shot.Emitter is "Tripwing" or "PickPunk" or "HotDice" or "PopRock" or "RinkRat";
            if (shot.Pattern is SeedPattern.Bloom or SeedPattern.Card)
            {
                float remaining = shot.BurstIn - shot.TravelTicks;
                int halo = size + Mathf.CeilToInt(Mathf.Min(30, remaining));
                Layer(Fx.Coil, shot.Position, halo, halo, tick * 3, reduceFlashes ? .35f : .7f, 30);
            }
            if (shot.Pattern == SeedPattern.Rewind && shot.Velocity == Point.Zero)
                Layer(Fx.Warp, shot.Position, 45, 45, -tick * 5, .7f, 30);
            if (shot.Pattern is SeedPattern.Wave or SeedPattern.Orbit or SeedPattern.Comet)
                Layer(Fx.DiscoTail, shot.Position - shot.Velocity * .055f, 32, 7, angle, .48f, 29);
            Layer(sprite, shot.Position, size, size, spinning ? tick * 5 : angle + 180, Color.white, 32);
        }

        /// <summary>Aligns the tapered tail with travel while the leading cel stays centered on the shot.</summary>
        private void DrawFriendly(SpriteRenderer mark, IShotView shot, int tick, int power)
        {
            float angle = -Mathf.Atan2(shot.Velocity.Y, shot.Velocity.X) * Mathf.Rad2Deg;
            int width, height;
            switch (shot.Kind)
            {
                case ShotKind.Lance:
                    mark.sprite = Print(Fx.Lance);
                    if (illustrated.Album != null)
                        Layer(illustrated.Album.Beam, shot.Position - new Point(52, 0), 94, 15, 0, Color.white, 18);
                    width = 116;
                    height = 40;
                    break;
                case ShotKind.Groundwave:
                    mark.sprite = groundwaveFrames[(int)shot.TravelTicks % groundwaveFrames.Length];
                    if (illustrated.Album != null) DrawCrests(shot, tick);
                    width = 98;
                    height = 63;
                    break;
                case ShotKind.KittenBolt:
                    mark.sprite = Print(Fx.Kitten);
                    width = height = 17;
                    break;
                case ShotKind.Bomb:
                    DrawBomb(mark, shot, tick, angle);
                    return;
                default:
                    bool disco = Artist == Heroine.DiscoQueen;
                    bool racer = Artist == Heroine.SpaceRacer;
                    width = disco ? 25 : racer ? 32 : 44;
                    height = disco ? 25 : 16;
                    if (illustrated.Album != null)
                    {
                        mark.sprite = illustrated.Album.ForwardShot(shot.Velocity.Y);
                        int length = racer ? 12 + 3 * power : 20 + 6 * power;
                        var behind = shot.Position - Point.Normalize(shot.Velocity) * ((length + width) * .5f - 5);
                        Layer(illustrated.Album.Trail, behind, length, disco ? 11 : 7, angle,
                            new Color(1, 1, 1, racer ? .81f : .72f), 18);
                    }
                    if (disco) angle += tick * 5.73f;
                    break;
            }
            Size(mark, width, height);
            mark.transform.localRotation = Quaternion.Euler(0, 0, angle);
        }

        /// <summary>Keep the disc level over both skips and turn the other two cores along their fall.</summary>
        private void DrawBomb(SpriteRenderer mark, IShotView shot, int tick, float angle)
        {
            var album = illustrated.Album;
            if (album != null) mark.sprite = album.Bomb;
            var tip = shot.Position;
            if (Artist == Heroine.DiscoQueen)
            {
                Size(mark, 55, 26);
                angle = 10 * Mathf.Sin(.1f * tick);
                var rim = tip + new Point(20 * Mathf.Cos(.2f * tick), 6 * Mathf.Sin(.2f * tick));
                Layer(Fx.Flash, rim, 19, 19, tick * 4, reduceFlashes ? .45f : 1, 26);
                for (int i = 1; i <= 6; i++)
                {
                    float t = i * .018f;
                    var pos = tip - shot.Velocity * t + new Point(0, 325 * t * t);
                    if (pos.Y > GardenEncounter.Ground) break;
                    Layer(i % 2 == 0 ? Fx.Gold : Fx.Twinkle, pos, 16 - i, 16 - i, tick * 5, .9f - i * .1f, 18);
                }
            }
            else
            {
                bool flame = Artist == Heroine.GlamRock;
                int size = flame ? 38 : 32;
                Size(mark, size, size);
                var direction = Point.Normalize(shot.Velocity);
                int tail = flame ? 57 : 86;
                if (album != null)
                {
                    var outer = flame ? new Color32(249, 28, 80, 210) : new Color32(29, 77, 255, 210);
                    var inner = flame ? new Color32(255, 135, 32, 255) : new Color32(43, 245, 255, 255);
                    Layer(album.Taper, tip - direction * (tail * .5f), tail, 34, angle, outer, 17);
                    Layer(album.Taper, tip - direction * (tail * .32f), tail * 2 / 3, 24, angle, inner, 18);
                }
                if (flame) angle += tick * 7;
            }
            mark.transform.localRotation = Quaternion.Euler(0, 0, angle);
        }

        /// <summary>Successive gold flame tips rise behind the active edge of a ground wave.</summary>
        private void DrawCrests(IShotView wave, int tick)
        {
            for (int i = 0; i < 6 && i * 1.5f <= wave.TravelTicks; i++)
            {
                int h = Mathf.RoundToInt((7 - i) * (11 + Mathf.Sin(tick * .37f - i)));
                var p = wave.Position - new Point(i * 15, h * .5f - 8);
                Layer(illustrated.Album.Ground, p, 35, h, 0, new Color(1, 1, 1, 1 - i * .1f), 18);
            }
        }

        /// <summary>Connects each actual strike to the moving hand, sharing one emitter across a whole volley.</summary>
        private void DrawPowers(IGardenWorldView run)
        {
            var hand = run.Torso + GardenEncounter.HandOffset;
            float strength = 0;
            foreach (var power in run.Powers)
            {
                if (power.Kind != PrismKind.Groundwave)
                {
                    DrawPower(power, run.Tick);
                    continue;
                }
                int life = PowerTrace.GroundLife(Artist);
                float age = Mathf.Clamp01(1 - (power.Expires - run.Tick + 1f) / life);
                float fade = (1 - age * age) * (reduceFlashes ? .48f : 1);
                strength = Mathf.Max(strength, fade);
                DrawGroundLink(power, hand, age, fade);
            }
            if (strength <= 0) return;
            if (Artist == Heroine.DiscoQueen)
            {
                int size = 82 + Mathf.RoundToInt(6 * Mathf.Sin(run.Tick * .42f));
                Layer(Fx.Spectrum, hand, size, size, -run.Tick * 5, strength, 24);
                Layer(Fx.Coil, hand, 58, 58, run.Tick * 6, strength, 25);
            }
            else Layer(Fx.Zap, hand, 60, 60, run.Tick * 5, strength, 25);
        }

        /// <summary>Draws the instantaneous connection first, then sends the visible pulse along it.</summary>
        private void DrawGroundLink(PowerTrace power, Point hand, float age, float fade)
        {
            bool disco = Artist == Heroine.DiscoQueen;
            bool glam = Artist == Heroine.GlamRock;
            var hit = glam ? power.Start : power.Start - new Point(0, 48);
            var path = hit - hand;
            float angle = -Mathf.Atan2(path.Y, path.X) * Mathf.Rad2Deg;
            int span = Mathf.RoundToInt(path.Length());
            var center = (hand + hit) * .5f;
            if (span > 1 && (glam || disco))
            {
                var tint = disco ? new Color(.1f, 1, .92f, .74f * fade) : new Color(.5f, .85f, 1, fade);
                Layer(square, center, span, disco ? 3 : 5, angle, tint, 17);
                if (disco)
                {
                    Layer(Fx.DiscoTail, center, span, 14, angle, fade * .32f, 17);
                    // Each line of the fan carries two successive sound fronts.
                    for (int beat = 0; beat < 2; beat++)
                    {
                        float t = 1.55f * age - beat * .46f;
                        if (t < 0 || t > 1) continue;
                        int size = Mathf.RoundToInt(24 + 66 * t);
                        Layer(Fx.Drop, hand + path * t, size, size, angle, fade, 19);
                    }
                }
                else
                {
                    Layer(Fx.GlamTail, center, span, 25, angle, fade, 18);
                    Layer(Fx.Wave, hand + path * age, 82, 48, angle, fade, 19);
                }
            }
            if (glam)
            {
                Layer(Fx.Aftershock, hit, 108 + 16 * power.Level, 60, 0, fade, 19);
                return;
            }
            int width = 64 + (power.Level - 1) * 16;
            int height = Mathf.RoundToInt(power.Start.Y - power.End.Y);
            var impact = (power.Start + power.End) * .5f;
            if (disco)
            {
                float kick = Mathf.Clamp01(1 - age * 3);
                if (kick > 0) Layer(Fx.Drop, impact, height, width, 90, kick * fade, 24);
                int diameter = Mathf.RoundToInt(48 + age * 92);
                Layer(Fx.Bass, hit, diameter, diameter, age * 90, fade * .76f, 18);
                for (int i = 0; i < 3; i++)
                {
                    float t = Mathf.Repeat(age + i / 3f, 1);
                    var ring = Point.Lerp(power.Start, power.End, t);
                    Layer(illustrated.Album.Ground, ring, 65, 24, 0, new Color(1, 1, 1, fade), 25);
                }
            }
            else
            {
                Layer(Fx.Driver, impact, height, width, -90, fade, 24);
                var column = new Point(hit.X, hit.Y * .5f);
                var tint = new Color(1, 1, 1, fade);
                Layer(illustrated.Album.Beam, column, Mathf.RoundToInt(hit.Y), 13, -90, tint, 18);
                for (int i = 0; i < 4; i++)
                {
                    float y = hit.Y * Mathf.Repeat(age + i * .25f, 1);
                    Layer(illustrated.Album.Ground, new Point(hit.X, y), 17, 23, 0, tint, 25);
                }
            }
        }

        /// <summary>Centers each shield, collectible or beam on the simulation's live geometry.</summary>
        private void DrawPower(PowerTrace power, int tick)
        {
            var album = illustrated.Album;
            var center = (power.Start + power.End) * .5f;
            var sprite = power.Kind == PrismKind.Sunburst ? album.Shield :
                power.Kind == PrismKind.StarLance ? album?.Beam ?? Print(Fx.Laser) :
                Print(power.Star ? Fx.Gold : Fx.Warp);
            var mark = Actor(power, "Prism effect", sprite, 1, 1, 24, Color.white);
            mark.transform.localPosition = At(center.X, center.Y);
            if (power.Star)
            {
                int size = 29 + 6 * (power.Level - 1);
                Size(mark, size, size);
                mark.transform.localRotation = Quaternion.Euler(0, 0, tick * 2);
            }
            else if (power.Kind == PrismKind.Sunburst)
            {
                bool mirror = Artist == Heroine.DiscoQueen;
                if (mirror) mark.transform.localRotation = Quaternion.Euler(0, 0, -tick * 3);
                Size(mark, mirror ? 46 : 30, mirror ? 46 : 116);
                Layer(Fx.Flash, center, 19, 19, tick * 4, reduceFlashes ? .4f : .82f, 25);
            }
            else if (power.Kind == PrismKind.SpectrumBreak) DrawClock(mark, center, power, tick);
            else DrawBeam(mark, power, tick);
        }

        /// <summary>Expand concentric ripples behind the hour marks for the remaining slow-motion time.</summary>
        private void DrawClock(SpriteRenderer mark, Point center, PowerTrace power, int tick)
        {
            float age = (150 - power.Expires + tick) / 150f;
            float fade = Mathf.Clamp01((1 - age) * 5) * (reduceFlashes ? .35f : .75f);
            Size(mark, 216, 216);
            mark.color = new Color(.3f, .8f, 1, fade);
            mark.sortingOrder = 16;
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6;
                var p = center + new Point(Mathf.Cos(a), Mathf.Sin(a)) * 104;
                Layer(illustrated.Album.Ground, p, 10, 16, 90 - i * 30, new Color(.4f, 1, 1, fade), 17);
            }
            float phase = age * Mathf.PI * 2;
            var hand = center - new Point(Mathf.Sin(phase), Mathf.Cos(phase)) * 48;
            Layer(square, hand, 96, 3, 90 + 360 * age, new Color(.25f, 1, 1, fade), 17);
            int count = 2 + power.Level;
            for (int i = 0; i < count; i++)
            {
                float t = Mathf.Repeat(age + i / (float)count, 1);
                int size = Mathf.RoundToInt(210 + t * 960);
                Layer(illustrated.Album.Ripple, center, size, size, 0,
                    new Color(.49f, .55f, 1, fade * .56f * (1 - t)), 15);
            }
        }

        /// <summary>Mark the banks before ignition, then light the reflected path with a travelling wave.</summary>
        private void DrawBankShot(PrismBeam beam, int tick)
        {
            float charge = Mathf.Clamp01(beam.Age / (float)PrismBeam.Warning);
            float light = reduceFlashes ? .55f : 1;
            var wave = illustrated.Album?.Wave(tick);
            foreach (var leg in beam.Path)
            {
                var line = leg.B - leg.A;
                var center = leg.A + line * .5f;
                float angle = -Mathf.Atan2(line.Y, line.X) * Mathf.Rad2Deg;
                int span = Mathf.Max(1, Mathf.CeilToInt(line.Length()));
                int size = beam.Live ? 60 : 13 + Mathf.RoundToInt(13 * charge);
                Layer(Fx.Twinkle, leg.A, size, size, tick * 4, light, 18);
                Layer(Fx.Flash, leg.B, size, size, -tick * 5, light, 18);
                if (!beam.Live)
                {
                    Layer(square, center, span, 2, angle, new Color(1, .74f, .17f, .32f + .46f * charge), 16);
                    continue;
                }
                Layer(square, center, span, 25, angle, new Color(1, .05f, .67f, .27f * light), 16);
                Layer(square, center, span, leg.Width, angle, new Color(1, .19f, .55f, .94f), 17);
                Layer(square, center, span, 4, angle, new Color(1, 1, .83f, light), 18);
                if (!wave) continue;
                int count = Mathf.CeilToInt(span / 118f);
                for (int i = 0; i < count; i++)
                    Layer(wave, leg.A + line * ((i + .5f) / count), span / count, 18, angle, Color.white * light, 19);
            }
        }

        /// <summary>Tile the moving white wave along each live beam, including diagonal chain links.</summary>
        private void DrawBeam(SpriteRenderer mark, PowerTrace power, int tick)
        {
            var line = power.End - power.Start;
            float angle = -Mathf.Atan2(line.Y, line.X) * Mathf.Rad2Deg;
            int span = Mathf.Max(1, Mathf.RoundToInt(line.Length()));
            bool wide = Artist == Heroine.GlamRock;
            bool chain = Artist == Heroine.DiscoQueen;
            float fade = reduceFlashes ? .53f : 1;
            if (chain) fade *= Mathf.Clamp01((power.Expires - tick) / 6f);
            var tint = new Color(1, 1, 1, fade);
            if (!chain && !wide && power.Lane != 0)
                tint = power.Lane == 1 ? new Color(.38f, .58f, 1, fade) : new Color(1, .28f, .64f, fade);
            mark.color = tint;
            Size(mark, span, wide ? 64 : chain ? 12 : 16);
            mark.transform.localRotation = Quaternion.Euler(0, 0, angle);
            var wave = illustrated.Album?.Wave(tick);
            if (!wave) return;
            int count = Mathf.Max(1, Mathf.RoundToInt(span / 108f));
            int width = Mathf.CeilToInt(span / (float)count);
            for (int i = 0; i < count; i++)
            {
                var p = power.Start + line * ((i + .5f) / count);
                Layer(wave, p, width, wide ? 37 : 13, angle, new Color(1, 1, 1, fade), 25);
            }
            for (int i = 0; i < 6; i++)
            {
                float t = Mathf.Repeat(tick / 30f + i / 6f, 1);
                int size = wide ? 28 : 14;
                Layer(Fx.Flash, power.Start + line * t, size, size, tick * 4, fade, 26);
            }
            if (!chain) Layer(Fx.Zap, power.Start, 47, 47, tick * 4, fade, 26);
            int impact = wide ? 91 : 48;
            Layer(chain ? Fx.Glass : Fx.Crackle, power.End, impact, impact, -tick * 6, fade, 26);
            Layer(Fx.Flash, power.End, impact, impact, tick * 3, fade, 27);
        }

        /// <summary>Uses the same lock, endpoints and active ticks as the rail collision check.</summary>
        private void DrawRail(IFlowerView source, int tick)
        {
            var muzzle = source.RailMuzzle;
            var direction = source.RailDirection;
            float length = -muzzle.X / direction.X;
            if (direction.Y != 0)
                length = Mathf.Min(length, ((direction.Y < 0 ? 0 : 720) - muzzle.Y) / direction.Y);
            var center = muzzle + direction * (length * .5f);
            int width = Mathf.CeilToInt(length);
            float angle = Mathf.Atan2(direction.Y, -direction.X) * Mathf.Rad2Deg;
            bool live = source.RailLive;
            float charge = 1 - Mathf.Clamp01((float)source.TicksUntilVolley / (source.WarningTicks + 18));
            railBand.enabled = railCore.enabled = true;
            railBand.transform.localPosition = railCore.transform.localPosition = At(center.X, center.Y);
            railBand.transform.localRotation = railCore.transform.localRotation = Quaternion.Euler(0, 0, angle);
            bool telescope = source.Enemy == "DKIST";
            railBand.sprite = !live ? square : telescope ? solarLight[Fusion] : Print(Fx.Rail);
            railCore.sprite = live ? square : Print(Fx.Warning);
            Size(railBand, width, (live && telescope ? 8 : 2) * GardenTuning.RailHalfHeight);
            Size(railCore, width, live ? 6 : 10);
            railBand.color = live ? new Color(1, 1, 1, reduceFlashes ? .68f : 1) :
                new Color(1, .22f, .05f, .15f + .24f * charge);
            railCore.color = live && !reduceFlashes ? Color.white : new Color32(255, 183, 62, 255);
            if (telescope)
                DrawTelescopeRay(source, length, angle, charge);
            else
            {
                int size = live ? 57 : Mathf.RoundToInt(82 - charge * 51);
                Layer(Fx.Coil, muzzle, size, size, tick * 4, 1);
            }
            if (live)
            {
                railTrail = (center, width, angle);
                railEnd = tick + GardenTuning.RailLiveTicks - source.TicksSinceVolley;
            }
        }

        /// <summary>Stores a tick-stamped burst so even short hits survive multiple simulation steps per frame.</summary>
        private void Burst(Fx ink, Point point, int tick, int life, int size, float turn = 40) =>
            bursts.Add((ink, point, tick, life, size, turn));

        /// <summary>Fans alternating streaks and tumbling fragments out at uneven speeds without consuming gameplay randomness.</summary>
        private void Scatter(Fx chip, Point origin, int tick, int count, float radius, Point impulse = default)
        {
            float offset = (tick * 17 + origin.X + origin.Y) % 360;
            for (int i = 0; i < count && fragments.Count < FragmentLimit; i++)
            {
                float angle = offset + i * 360f / count + (i % 3 - 1) * 7;
                float radians = angle * Mathf.Deg2Rad;
                var direction = new Point(Mathf.Cos(radians), -Mathf.Sin(radians));
                if (impulse != Point.Zero)
                {
                    direction = direction * .78f + impulse * .68f;
                    angle = Mathf.Atan2(-direction.Y, direction.X) * Mathf.Rad2Deg;
                }
                bool streak = i % 3 == 0;
                float reach = radius * (.72f + (i * 7 % 5) * .085f);
                float spin = (i % 2 == 0 ? 1 : -1) * (155 + 47 * (i % 4));
                fragments.Add((streak ? Fx.CometFlare : chip, origin, direction * reach, tick + i % 3,
                    streak ? 13 : 21 + i % 8, streak ? 61 : 27 + i % 5 * 3, angle, spin));
            }
        }

        /// <summary>Samples outward travel, drag, fall and rotation on the same clock as the hit.</summary>
        private void DrawFragments(int tick)
        {
            for (int i = fragments.Count - 1; i >= 0; i--)
            {
                var part = fragments[i];
                float age = (tick - part.start) / (float)part.life;
                if (age < 0) continue;
                if (age >= 1)
                {
                    fragments.RemoveAt(i);
                    continue;
                }
                bool streak = part.ink == Fx.CometFlare;
                var position = part.origin + part.drift * (.12f + .88f * age * (2 - age));
                if (!streak) position.Y += 55 * age * age;
                float angle = part.angle + (streak ? 0 : age * part.spin);
                int size = Mathf.RoundToInt(part.size * (1 - age * age));
                float fade = Mathf.Clamp01((1 - age) * 3) * (reduceFlashes ? .48f : 1);
                Layer(part.ink, position, size, streak ? size / 2 : size, angle, fade);
            }
        }

        /// <inheritdoc/>
        public IEnumerator ExplodePilot(IGardenWorldView run)
        {
            pilot.gameObject.SetActive(false);
            pulse.gameObject.SetActive(false);
            ResetEffects();
            var center = run.Torso;
            StartShake(0, 24, 9);
            Burst(Fx.Ink, center, 0, 15, 300, -30);
            if (!reduceFlashes) Burst(Fx.Flash, center, 0, 7, 205);
            Burst(Fx.Nova, center, 2, 29, 415, 85);
            Burst(Fx.Aftershock, center, 3, 35, 550, -60);
            Burst(Fx.Spectrum, center, 9, 49, 660, 115);
            Scatter(Fx.PrismChip, center, 0, 24, 282);
            Scatter(Fx.Ribbon, center, 9, 14, 200);
            Scatter(Fx.Gold, center, 19, 17, 250);

            // Only the effects clock advances. Shots, stage time and the final score stay fixed.
            float elapsed = 0;
            while (elapsed < 1f)
            {
                int tick = (int)(elapsed * GardenTuning.Hz);
                UpdateShake(tick);
                BeginEffects();
                FinishEffects(tick);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            ClearShake();
            ResetEffects();
        }

        /// <summary>Combines a sharp central strike, a rotating hollow print and a longer spray of individual pieces.</summary>
        private void Shatter(GardenEvent hit, int tick)
        {
            if (hit.Boss)
            {
                cheerStart = tick + Detonation;
                StartFinale(hit, tick);
                return;
            }
            if (hit.MidBoss)
            {
                cheerStart = tick + 9;
                ShatterMidBoss(hit, tick);
                return;
            }
            if (hit.Defeated != null)
            {
                tick += 3;
                heldKills.Add((hit.Defeated, tick));
            }
            var (debris, chip) = hit.Enemy switch
            {
                "PetalPunk" or "VelvetSnaptrap" or "ThornCrown" or "FlarePod" or GardenPatrol.Bell => (Fx.Petals, Fx.Petal),
                "ScrapClaw" or "ChainWorm" or "ForgePod" => (Fx.Vinyl, Fx.Gold),
                "Generator" or "ArcCoil" or "SpikePress" or "JackBoot" => (Fx.Tape, Fx.PrismChip),
                "RibbonWorm" => (Fx.Petals, Fx.Ribbon),
                "EchoBud" => (Fx.Petals, Fx.Ribbon),
                GardenPatrol.Vinyl or "BassCab" or "BoilerTrain" => (Fx.Vinyl, Fx.Groove),
                GardenPatrol.Tape or "RailBattery" or "SwitchDrone" => (Fx.Tape, Fx.Ribbon),
                "NeonBat" or "CoilTurret" => (Fx.Bass, Fx.Groove),
                "RibbonRay" or "VelvetJelly" or "SnapCrab" or "RockLobster" => (Fx.Lava, Fx.Ribbon),
                "MirrorSpider" or "GlassMoth" or "ShardObelisk" => (Fx.Glass, Fx.PrismChip),
                _ => (Fx.Dust, Fx.Gold)
            };
            var center = hit.Position;
            Burst(Fx.Ink, center, tick, 9, 126, -25);
            if (!reduceFlashes) Burst(Fx.Flash, center, tick, 5, 74);
            Burst(Fx.Aftershock, center, tick + 1, 15, 188, -48);
            Burst(debris, center, tick + 3, 19, 155, 113);
            Scatter(chip, center, tick, hit.Multiplier >= 3 ? 12 : 9, 122, hit.Impulse);
            if (hit.Multiplier == 5)
            {
                var flourish = Artist == Heroine.GlamRock ? Fx.Zap : Artist == Heroine.DiscoQueen ? Fx.Mirror : Fx.RacerTail;
                Burst(flourish, center, tick + 2, 12, 115);
            }
            if (hit.Tail != null)
                foreach (var link in hit.Tail)
                {
                    tick += 2;
                    Burst(Fx.Pop, link, tick, 12, 85);
                    Scatter(Fx.Ribbon, link, tick, 3, 65);
                }
        }

        /// <inheritdoc/>
        public void Feedback(GardenEvent hit, int tick)
        {
            var point = hit.Position;
            switch (hit.Cue)
            {
                case Cue.Fire:
                    illustrated.Fire(tick);
                    Burst(Artist == Heroine.GlamRock ? Fx.Zap : Artist == Heroine.DiscoQueen ? Fx.Twinkle : Fx.Crackle,
                        point, tick, 5, 30);
                    break;
                case Cue.Bomb:
                    Burst(Fx.Dust, point, tick, 6, 28);
                    break;
                case Cue.Impact:
                    Burst(Artist == Heroine.DiscoQueen ? Fx.Twinkle : Artist == Heroine.SpaceRacer ? Fx.Crackle : Fx.Ink,
                        point, tick, 9, 43);
                    Scatter(Fx.Gold, point, tick, 3, 41);
                    break;
                case Cue.Terrain:
                    Burst(Fx.Crackle, point, tick, 8, 42);
                    break;
                case Cue.Land:
                    Burst(Artist == Heroine.DiscoQueen ? Fx.Bass : Artist == Heroine.SpaceRacer ? Fx.Glass : Fx.Pop,
                        point, tick, 16, 131);
                    Burst(Fx.Ink, point, tick, 8, 95);
                    Scatter(Fx.Gold, point, tick, 6, 87);
                    break;
                case Cue.Burst:
                    Shatter(hit, tick);
                    break;
                case Cue.GrooveBreak:
                    Scatter(Fx.Groove, point, tick, 6, 90, -Point.UnitX);
                    break;
                case Cue.Hurt:
                    hurtTick = tick;
                    hurtPosition = point;
                    StartShake(tick, 12, 3.5f);
                    Burst(Fx.Hurt, point, tick, 17, 176, -45);
                    Burst(Fx.Crackle, point, tick, 12, 198);
                    break;
                case Cue.PrismCycle:
                    Burst(Fx.Twinkle, point, tick, 8, 64);
                    break;
                case Cue.Graze:
                    illustrated.Graze(tick);
                    if (hit.Impulse != Point.Zero && fragments.Count < FragmentLimit)
                    {
                        float angle = Mathf.Atan2(-hit.Impulse.Y, hit.Impulse.X) * Mathf.Rad2Deg;
                        fragments.Add((Fx.CometFlare, point, hit.Impulse * 48, tick, 9, 44, angle, 0));
                    }
                    goto case Cue.Extend;
                case Cue.Extend:
                    Burst(Fx.Twinkle, point - new Point(14, 20), tick, 11, 42);
                    Scatter(Fx.Gold, point, tick, 4, 55);
                    break;
                case Cue.Record:
                    Burst(Fx.Spectrum, point, tick, 18, 138);
                    Scatter(Fx.Gold, point, tick, 9, 100);
                    break;
                case Cue.Rescue:
                case Cue.Power:
                    Burst(hit.PrismLevel > 0 ? Fx.Spectrum : Fx.Groove, point, tick, 17, 135);
                    if (hit.PrismLevel > 1) Scatter(Fx.PrismChip, point, tick, 6, 110);
                    break;
                case Cue.PrismRelease:
                    if (hit.Source == nameof(PrismKind.Groundwave))
                    {
                        illustrated.Fire(tick);
                        Burst(Fx.Twinkle, point, tick, 6, 40);
                    }
                    else if (hit.Source == nameof(PrismKind.SpectrumBreak)) SpectrumClear(point, tick, hit.PrismLevel);
                    else Burst(Fx.Twinkle, point, tick, 10, 62);
                    break;
                case Cue.BossPhase:
                    Burst(Fx.Sun, point, tick, 24, 240);
                    break;
            }
        }

        /// <summary>Leaves brief confetti at the last displayed positions of cleared seeds, capped for dense walls.</summary>
        private void SpectrumClear(Point point, int tick, int level)
        {
            Burst(Fx.Spectrum, point, tick, 28, 650);
            if (Artist == Heroine.GlamRock)
                for (int i = 1; i < level; i++)
                {
                    Burst(Fx.Spectrum, point, tick + i * 9, 32, 650 + i * 180, -65 * i);
                    Scatter(Fx.PrismChip, point, tick + i * 9, 12, 170 + i * 60);
                }
            int remaining = 48;
            foreach (var pair in actors)
            {
                if (!(pair.Key is IShotView shot) || shot.Kind != ShotKind.Seed) continue;
                var pos = shot.Position;
                if (pos.X < 0 || pos.X > 1280 || pos.Y < 0 || pos.Y > 720) continue;
                Burst(Artist == Heroine.GlamRock ? Fx.Gold : Artist == Heroine.DiscoQueen ? Fx.Twinkle : Fx.Glass,
                    pos, tick, 14, 33);
                if (--remaining == 0) break;
            }
        }

        /// <summary>Splits two sparks away from the impact above the pilot art but below the chest marker.</summary>
        private void DrawHitSparks(int elapsed)
        {
            if (elapsed < 0 || elapsed >= 15) return;
            float age = elapsed / 15f;
            float reach = 17 + 40 * age * (2 - age);
            int size = Mathf.RoundToInt(58 * (1 - age * age));
            float opacity = (1 - age) * (reduceFlashes ? .45f : 1);
            Layer(Fx.Twinkle, hurtPosition + new Point(reach, -reach * .65f), size, size, 65 * age, opacity, 20);
            Layer(Fx.Twinkle, hurtPosition + new Point(-reach, reach * .55f), size, size, 140 - 60 * age, opacity, 20);
        }

        /// <summary>Fades secondary marks on the flight clock and hides any surplus pooled layers.</summary>
        private void FinishEffects(int tick)
        {
            worldLayers = usedLayers;
            if (finaleStart >= 0) DrawFinale(tick - finaleStart);
            AnimateKittens(tick);
            if (!railBand.enabled && tick < railEnd + 8 && tick >= railEnd && railEnd > 0)
                Layer(Fx.Decay, railTrail.center, railTrail.width, 13, railTrail.angle, (railEnd + 8 - tick) / 10f);
            for (int i = bursts.Count - 1; i >= 0; i--)
            {
                var burst = bursts[i];
                float age = (tick - burst.start) / (float)burst.life;
                if (age < 0) continue;
                if (age >= 1)
                {
                    bursts.RemoveAt(i);
                    continue;
                }
                int span = Mathf.RoundToInt(burst.size * (1 - .65f * (1 - age) * (1 - age)));
                float opacity = (1 - age * age) * (reduceFlashes ? .34f : 1);
                if (burst.ink == Fx.Spectrum && burst.size > 200) opacity *= .52f;
                Layer(burst.ink, burst.point, span, span, age * burst.turn, opacity);
            }
            DrawFragments(tick);
            DrawHitSparks(tick - hurtTick);
            for (int i = usedLayers; i < layers.Count; i++) layers[i].enabled = false;
        }
    }
}
