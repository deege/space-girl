using System;
using System.Collections.Generic;
using UnityEngine;
using Point = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace SpaceGirl
{
    [Serializable]
    internal sealed class GardenPanorama
    {
        [Tooltip("Section ID from the stage timeline.")]
        public string sectionId;
        [Tooltip("640 by 540 pixel panels, ordered from left to right.")]
        public Sprite[] panels;
    }

    [Serializable]
    internal sealed class GardenArt
    {
        [Tooltip("Provisional playtest sprites, centered and sized in playfield pixels.")]
        public Sprite power;
        [Tooltip("Four charge faces share the Power Prism's 40 px footprint and collision rule.")]
        public Sprite sunburst, groundwave, starLance, spectrumBreak;
        [Tooltip("Shared kitten rescue and follower sprite.")] public Sprite kitten;
        [Tooltip("Painted flight frames in playback order, pivoted on the chest star.")]
        public Sprite[] flightFrames;
        public Sprite torsoMark;
        public Sprite bolt, bomb, seed, impact;
        [Tooltip("Hostile shots with accelerating, weaving, bouncing and spinning paths.")]
        public Sprite comet, ripple, ricochet, pinwheel;

        [Tooltip("Shield rim, collectible star and chain lightning strip.")]
        public Sprite ring, bonusStar, arc;
        [Tooltip("Unlit 2D sprite material and transverse rainbow cape fabric material.")]
        public Material unlit, capeMaterial;
        [Tooltip("Optional animated 3D heroine shader for the Garden playtest.")]
        public Shader flightInk;

        /// <summary>Matches each path to a silhouette while supporting scenes with only the standard seed.</summary>
        internal Sprite Seed(SeedPattern pattern)
        {
            var sprite = pattern switch
            {
                SeedPattern.Comet => comet,
                SeedPattern.Wave => ripple,
                SeedPattern.Ricochet => ricochet,
                SeedPattern.Pinwheel => pinwheel,
                _ => seed
            };
            return sprite ? sprite : seed;
        }

        /// <summary>Selects the painted flight frame for the current simulation tick.</summary>
        internal Sprite FlightFrame(int tick) => flightFrames is { Length: > 0 }
            ? flightFrames[tick / (GardenTuning.Hz / 15) % flightFrames.Length]
            : null;
    }

    /// <summary>World rendering and visual feedback for the Garden scene.</summary>
    internal interface IGardenField : IDisposable
    {
        IReadOnlyList<float> PanoramaJoins { get; }

        /// <summary>Resets actors, scenery, and pilot pose for the title screen.</summary>
        void Attract(StageArt sceneryArt);

        /// <summary>Builds the scenery route once so section changes never reset the scroll or swap visible panels.</summary>
        void BeginRun(IReadOnlyList<IGardenSection> sections, StageArt sceneryArt,
            FlightCels album = null, ShortGardenArt shortArt = null);

        /// <summary>Applies player preferences to hit and encounter visuals.</summary>
        void SetDisplay(DisplayPreferences preferences);

        /// <summary>Centers the playfield immediately when flight stops.</summary>
        void ClearShake();

        /// <summary>Fits the orthographic camera to the centered 1280 × 720 playfield.</summary>
        void Layout(int width, int height);

        /// <summary>Draws the latest simulation state and retires actor visuals that have left the playfield.</summary>
        void Render(IGardenWorldView run, float bank);

        /// <summary>Creates a short-lived visual at the position of a confirmed encounter cue.</summary>
        void Feedback(GardenEvent hit, int tick);
    }

    /// <summary>Renders the Garden simulation in world space at 100 playfield pixels per Unity unit.</summary>
    internal sealed class GardenField : IGardenField
    {
        private const int ShakeTicks = 12;
        private int shakeUntil;
        private bool reduceFlashes, screenShake;
        private const float Ppu = 100;
        private const int TileWidth = 640, PanoramaHeight = 540, PlayfieldWidth = 1280;
        private readonly Camera camera;
        private readonly Transform world, pilot, routeScenery;
        private readonly SpriteRenderer player, prize, scenery, landmark, hitbox, pulse;
        private readonly SpriteRenderer railBand, railCore;
        private readonly SpriteRenderer[] farTiles, middleTiles, panoramaTiles, groundTiles;
        private readonly List<Sprite> panoramaPanels = new List<Sprite>();
        private readonly List<float> panoramaJoins = new List<float>();
        private readonly HashSet<string> panoramaSections = new HashSet<string>();
        private bool completePanorama;
        private readonly List<SpriteRenderer> routeLandmarks = new();
        private readonly List<(SpriteRenderer left, SpriteRenderer right, float width, float y, float depth)> sceneryBands = new();
        private readonly GardenArt art;
        private StageArt theme;
        private readonly Sprite square;
        private readonly FlightCape flightCape;
        private readonly IllustratedPilot illustrated;
        private readonly GardenFlightRig flightRig;
        private readonly Vector3 cameraStart;
        private readonly Dictionary<object, SpriteRenderer> actors = new Dictionary<object, SpriteRenderer>();
        private readonly HashSet<object> visible = new HashSet<object>();
        private readonly List<object> expired = new List<object>();
        private readonly List<(SpriteRenderer mark, Vector3 size, int start, int ticks)> effects =
            new List<(SpriteRenderer, Vector3, int, int)>();

        public IReadOnlyList<float> PanoramaJoins => panoramaJoins;

        /// <summary>Builds the Garden scenery, actor layers, and pilot visuals under the scene camera.</summary>
        internal GardenField(Camera camera, GardenArt art, StageArt sceneryArt)
        {
            this.camera = camera;
            cameraStart = camera.transform.position;
            this.art = art;
            theme = sceneryArt;
            world = Child(camera.transform, "Midnight Garden");
            routeScenery = Child(world, "Route scenery");
            square = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, Ppu);
            scenery = Mark(world, "Garden", theme.landscape, 1304, 720, -20, new Color32(16, 20, 34, 255));
            farTiles = CreateTiles("Far hills", theme.farHills, 220, -15);
            middleTiles = CreateTiles("Middle canopy", theme.midCanopy, 220, -12);
            panoramaTiles = CreateTiles("Panorama panel", null, PanoramaHeight, -11);
            groundTiles = CreateTiles("Ground edge", theme.groundEdge, 100, -4);
            landmark = Mark(world, "Distant planter (decorative)", theme.distantPlanter, 180, 108, -10,
                new Color32(65, 68, 86, 180));
            pilot = Child(world, "Space Girl");
            var figure = Child(pilot, "Flight art");
            figure.localScale = Vector3.one * 1.5f;
            player = Mark(figure, "Flight pose", art.FlightFrame(0), 114, 56, 20, new Color32(82, 190, 176, 255));
            if (art.flightInk != null && art.flightInk.isSupported &&
                Array.IndexOf(Environment.GetCommandLineArgs(), "-sg-sprite-heroine") < 0)
            {
                flightRig = new GardenFlightRig(figure, art.flightInk);
                player.enabled = false;
            }
            // Rear collar relative to the star, measured on the 114 × 56 canvas.
            flightCape = new FlightCape(figure, new Vector3(-.047f, .103f), art.capeMaterial);
            illustrated = new IllustratedPilot(pilot, art.unlit);
            hitbox = Mark(pilot, "Torso hitbox", art.torsoMark, 16, 16, 21, Color.clear);
            prize = Mark(world, "Power Prism", art.power, 40, 40, 22, new Color32(180, 229, 100, 255));
            pulse = Mark(world, "Sunburst radius", art.ring, 1, 1, 23, new Color32(255, 184, 66, 100));
            pulse.gameObject.SetActive(false);
            railBand = Mark(world, "Marked rail lane", null, 1, 1, 8, Color.white);
            railCore = Mark(world, "Railgun center", null, 1, 1, 9, Color.white);
            Attract(sceneryArt);
        }

        /// <inheritdoc/>
        public void SetDisplay(DisplayPreferences preferences)
        {
            reduceFlashes = preferences.reduceFlashes;
            screenShake = preferences.screenShake;
            if (!screenShake) ClearShake();
        }

        /// <inheritdoc/>
        public void ClearShake()
        {
            shakeUntil = 0;
            world.localPosition = Vector3.forward * 10;
        }

        /// <summary>Moves the rendered playfield for a brief, decaying hit reaction.</summary>
        private void UpdateShake(int tick)
        {
            if (shakeUntil == 0) return;
            int remaining = shakeUntil - tick;
            if (remaining <= 0) { ClearShake(); return; }
            int age = ShakeTicks - remaining;
            float strength = .035f * remaining / ShakeTicks;
            world.localPosition = new Vector3(Mathf.Cos(age * 1.7f) * strength,
                Mathf.Sin(age * 1.15f) * strength * .65f, 10);
        }

        /// <inheritdoc/>
        public void Layout(int width, int height)
        {
            float scale = Mathf.Min(width / 1280f, height / 720f);
            camera.orthographicSize = height / (2f * scale * Ppu);
        }

        /// <inheritdoc/>
        public void Attract(StageArt sceneryArt)
        {
            ApplyScenery(sceneryArt, null);
            ClearActors();
            panoramaPanels.Clear();
            panoramaJoins.Clear();
            panoramaSections.Clear();
            completePanorama = false;
            ScrollPanorama(0);
            camera.transform.position = cameraStart;
            SetBackdrop(theme.landscape, Color.white);
            scenery.transform.localPosition = At(642, 360);
            ScrollTiles(farTiles, 560, 0);
            ScrollTiles(middleTiles, 600, 0);
            ScrollTiles(groundTiles, 675, 0);
            landmark.gameObject.SetActive(false);
            SetPilot(923, 368, -9, 0);
            flightCape.Render(0);
            hitbox.enabled = false;
            player.color = art.FlightFrame(0) ? Color.white : new Color32(82, 190, 176, 255);
            prize.gameObject.SetActive(false);
            pulse.gameObject.SetActive(false);
        }

        /// <inheritdoc/>
        public void BeginRun(IReadOnlyList<IGardenSection> sections, StageArt sceneryArt,
            FlightCels album = null, ShortGardenArt shortArt = null)
        {
            ApplyScenery(sceneryArt, album);
            if (shortArt)
            {
                foreach (var tile in farTiles) tile.enabled = false;
                SetLayer(middleTiles, shortArt.daisies, 220);
                SetLayer(groundTiles, shortArt.waves, 100);
            }
            ClearActors();
            panoramaPanels.Clear();
            panoramaJoins.Clear();
            panoramaSections.Clear();
            if (sections != null && theme.panoramas != null)
            {
                foreach (var section in sections)
                {
                    var panorama = Array.Find(theme.panoramas, candidate => candidate.sectionId == section.Id);
                    if (panorama?.panels is not { Length: > 0 }) break;
                    if (panoramaPanels.Count > 0)
                        panoramaJoins.Add(panoramaPanels.Count * TileWidth - PlayfieldWidth / 2);
                    panoramaSections.Add(section.Id);
                    panoramaPanels.AddRange(panorama.panels);
                }
            }
            completePanorama = panoramaPanels.Count > 0 && panoramaSections.Count == sections.Count;
            if (!shortArt && (completePanorama || theme.cameraPath))
            {
                AddBand(theme.skyDetails, -4, .09f, -19);
                AddBand(theme.skyline, 728, .32f, -14);
                AddBand(theme.foreground, 738, .82f, -2);
                AddBand(theme.overhead, -24, 1.18f, 1);
                AddBand(theme.nearEdge, 752, 1.55f, 2);
            }
            if (theme.cameraPath)
                foreach (var item in theme.cameraPath.landmarks)
                {
                    if (!item.sprite) continue;
                    var mark = Mark(routeScenery, item.sprite.name, item.sprite, Mathf.RoundToInt(item.size.x * Ppu),
                        Mathf.RoundToInt(item.size.y * Ppu), -10 + item.layer, Color.white);
                    mark.color = new Color32(160, 164, 184, 255);
                    // World-space props stand still while the camera and its combat plane travel past them.
                    mark.transform.localPosition = item.position + PivotOffset(mark.sprite, item.size);
                    routeLandmarks.Add(mark);
                }
            var backdrop = shortArt ? shortArt.night : panoramaPanels.Count > 0 && theme.sky ? theme.sky : theme.landscape;
            SetBackdrop(backdrop, theme.cameraPath ? new Color32(147, 153, 180, 255) : Color.white);
        }

        /// <summary>Resets the sky tint when moving between gameplay and the menu.</summary>
        private void SetBackdrop(Sprite backdrop, Color tint)
        {
            scenery.sprite = backdrop ? backdrop : square;
            scenery.color = backdrop ? tint : new Color32(16, 20, 34, 255);
            Size(scenery, 1304, 720);
        }

        /// <summary>Rebinds reusable scenery renderers when the campaign changes its stage art.</summary>
        private void ApplyScenery(StageArt next, FlightCels album)
        {
            illustrated.Reset(album);
            player.transform.parent.gameObject.SetActive(album == null);
            foreach (var tile in farTiles) tile.enabled = true;
            theme = next;
            SetLayer(farTiles, theme.farHills, 220);
            SetLayer(middleTiles, theme.midCanopy, 220);
            SetLayer(groundTiles, theme.groundEdge, 100);
            landmark.sprite = theme.distantPlanter ? theme.distantPlanter : square;
        }

        /// <summary>Assigns a stage strip to all tiles and fits it to its scrolling layer.</summary>
        private void SetLayer(SpriteRenderer[] tiles, Sprite strip, int height)
        {
            foreach (var tile in tiles)
            {
                tile.sprite = strip ? strip : square;
                tile.color = strip ? Color.white : new Color32(45, 56, 70, 180);
                Size(tile, TileWidth, height);
            }
        }

        /// <summary>Removes actor and impact visuals and resets the cape for a fresh run.</summary>
        private void ClearActors()
        {
            ClearShake();
            foreach (var band in sceneryBands)
            {
                Remove(band.left);
                Remove(band.right);
            }
            sceneryBands.Clear();
            foreach (var mark in routeLandmarks) Remove(mark);
            routeLandmarks.Clear();
            foreach (var actor in actors.Values) Remove(actor);
            actors.Clear();
            foreach (var effect in effects) Remove(effect.mark);
            effects.Clear();
            railBand.enabled = railCore.enabled = false;
            flightCape.Clear();
        }

        /// <summary>Places and banks the pilot around the torso pivot and samples the current flight pose.</summary>
        private void SetPilot(float x, float y, float bank, int tick, bool blink = false)
        {
            pilot.localPosition = At(x, y);
            pilot.localRotation = Quaternion.Euler(0, 0, -bank);
            flightRig?.Pose(tick, bank, visible: !blink);
            var frame = art.FlightFrame(tick);
            player.sprite = frame ? frame : square;
        }

        /// <inheritdoc/>
        public void Render(IGardenWorldView run, float bank)
        {
            // The camera carries the playfield forward through world space.
            var travel = run.CameraTravel;
            if (travel is Point center)
            {
                var offset = new Vector3(center.X, center.Y);
                camera.transform.position = cameraStart + offset;
                routeScenery.localPosition = -offset;
            }
            else camera.transform.position = cameraStart + Vector3.right * (run.Tick * 4.4f / GardenTuning.Hz);
            UpdateShake(run.Tick);
            hitbox.enabled = true;
            hitbox.color = reduceFlashes && run.Protected ? new Color32(95, 211, 194, 255) :
                art.torsoMark ? Color.white : Color.clear;
            visible.Clear();
            if (theme.lightingBpm > 0 && theme.disc && theme.ribbons) DrawDiscoLights(run);
            var section = run.Section;
            scenery.transform.localPosition = At(640 - 11 * Mathf.Sin(run.SkyPhase), 360);
            var centerOffset = travel ?? Point.Zero;
            ScrollBands(travel.HasValue ? centerOffset.X * Ppu : run.GroundScroll, centerOffset.Y);
            ScrollLayer(farTiles, 560, .18f, centerOffset, travel.HasValue ? null : run.FarScroll);
            ScrollLayer(middleTiles, 600, .48f, centerOffset, travel.HasValue ? null : run.MiddleScroll);
            ScrollPanorama(completePanorama ? PanoramaTravel(run.MiddleScroll, panoramaPanels.Count) : run.MiddleScroll);
            ScrollLayer(groundTiles, 675, 1, centerOffset, travel.HasValue ? null : run.GroundScroll);
            bool showLandmark = !travel.HasValue && section != null && !panoramaSections.Contains(section.Id);
            landmark.gameObject.SetActive(showLandmark);
            if (showLandmark)
            {
                landmark.transform.localPosition = At(1320 - (run.Tick - section.StartTick) * section.LandmarkRate * 2.5f,
                    section.LandmarkY);
                Size(landmark, section.LandmarkSize, section.LandmarkSize * 3 / 5);
            }
            bool blink = !reduceFlashes && run.Protected && run.Tick % 16 < 8;
            if (illustrated.Album != null)
            {
                pilot.localPosition = At(run.Torso.X, run.Torso.Y);
                pilot.localRotation = Quaternion.identity;
                illustrated.Render(run, blink);
            }
            else
            {
                SetPilot(run.Torso.X, run.Torso.Y, bank, run.Tick, blink);
                flightCape.Render(run.Tick);
                var tint = player.color;
                tint.a = blink ? .48f : 1;
                player.color = tint;
            }
            railBand.enabled = railCore.enabled = false;
            foreach (var flower in run.Flowers)
            {
                int remaining = flower.TicksUntilVolley;
                float tell = Mathf.Clamp01(1 - remaining / 30f);
                bool biting = remaining <= 30 || flower.TicksSinceVolley < 12;
                Sprite sprite = flower.Boss ? theme.boss : flower.Rooted ?
                    (biting || !theme.turretRest ? theme.turret : theme.turretRest) :
                    flower.Soloist && theme.soloist ? theme.soloist :
                    flower.Enemy == GardenPatrol.Enemy && theme.patrol ? theme.patrol : theme.flyer;
                var mark = Actor(flower, flower.Enemy, sprite, flower.Rooted ? 93 : 60,
                    flower.Rooted ? 104 : 57, 10, flower.Rooted ? new Color32(250, 135, 98, 255) : new Color32(255, 197, 55, 255));
                mark.transform.localPosition = At(flower.Position.X, flower.Position.Y);
                if (flower.Boss)
                {
                    if (flower.RailLaneY is float y) DrawRail(flower, y);
                    bool broken = flower.InSecondPhase && theme.bossPhaseTwo;
                    mark.sprite = broken ? theme.bossPhaseTwo : sprite ? sprite : square;
                    if (flower.Solar) DrawSolarBloom(mark, flower, run.Tick, tell);
                    else Size(mark, 190, 190, flower.InSecondPhase ? 1.12f : 1);
                    mark.color = flower.InSecondPhase && !broken ? new Color32(255, 210, 168, 255) : Color.white;
                }
                else if (flower.Rooted) mark.sprite = sprite ? sprite : square;
                else
                {
                    mark.transform.localRotation = Quaternion.Euler(0, 0, 13 * tell);
                    Size(mark, flower.Soloist ? 76 : 60, flower.Soloist ? 72 : 57, 1 + tell * .12f);
                }
            }
            foreach (var island in run.Islands)
            {
                var mark = Actor(island, "Solid floating island", theme.island, island.Width,
                    island.Height, 12, new Color32(230, 222, 184, 255));
                var islandCenter = (Vector2)At(island.Position.X, island.Position.Y);
                mark.transform.localPosition = islandCenter + PivotOffset(mark.sprite, new Vector2(island.Width, island.Height) / Ppu);
            }
            foreach (var rescue in run.Rescues)
            {
                var mark = Actor(rescue, "Kitten rescue", art.kitten, 42, 42, 19,
                    new Color32(246, 213, 163, 255));
                mark.transform.localPosition = At(rescue.Position.X, rescue.Position.Y);
            }
            for (int index = 0; index < run.Kittens; index++)
            {
                var position = run.KittenPosition(index);
                var mark = Actor("kitten-" + index, "Rescued kitten", art.kitten, 38, 38, 19,
                    new Color32(246, 213, 163, 255));
                mark.transform.localPosition = At(position.X, position.Y);
            }
            foreach (var shot in run.Shots)
            {
                bool seed = shot.Kind == ShotKind.Seed, bomb = shot.Kind == ShotKind.Bomb;
                bool wave = shot.Kind == ShotKind.Groundwave, lance = shot.Kind == ShotKind.Lance;
                bool kittenShot = shot.Kind == ShotKind.KittenBolt;
                var mark = Actor(shot, seed ? "Seed" : bomb ? "Ground Bomb" : wave ? "Groundwave" :
                    lance ? "Star Lance" : kittenShot ? "Kitten bolt" : "Bolt",
                    seed ? art.Seed(shot.Pattern) : bomb ? art.bomb : art.bolt, seed ? 14 : bomb ? 16 : wave ? 48 : lance ? 68 : kittenShot ? 13 : 23,
                    seed ? 14 : bomb ? 12 : wave ? 10 : lance ? 7 : 5, seed ? 32 : 25, Color.white);
                mark.transform.localPosition = At(shot.Position.X, shot.Position.Y);
                if (shot.Pattern != SeedPattern.Straight)
                {
                    bool flare = shot.Pattern == SeedPattern.Comet;
                    Size(mark, flare ? 26 : 21, flare ? 16 : 19);
                    float angle = -Mathf.Atan2(shot.Velocity.Y, shot.Velocity.X) * Mathf.Rad2Deg;
                    mark.transform.localRotation = Quaternion.Euler(0, 0, angle);
                }
                if (illustrated.Album != null && (bomb || shot.Kind == ShotKind.Bolt))
                {
                    mark.sprite = bomb ? illustrated.Album.Bomb : illustrated.Album.ForwardShot(shot.Velocity.Y);
                    Size(mark, bomb ? 22 : 23, bomb ? 22 : 8);
                    mark.transform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(shot.Velocity.Y, shot.Velocity.X) * Mathf.Rad2Deg);
                }
                if (wave) mark.color = new Color32(83, 225, 220, 255);
                if (lance) mark.color = new Color32(219, 128, 255, 255);
                if (kittenShot) mark.color = new Color32(248, 233, 189, 255);
            }
            prize.gameObject.SetActive(run.Prism.HasValue);
            if (run.Prism is Point p)
            {
                prize.transform.localPosition = At(p.X, p.Y);
                prize.sprite = run.PrismColor switch
                {
                    PrismKind.Sunburst => art.sunburst ? art.sunburst : art.power,
                    PrismKind.Groundwave => art.groundwave ? art.groundwave : art.power,
                    PrismKind.StarLance => art.starLance ? art.starLance : art.power,
                    PrismKind.SpectrumBreak => art.spectrumBreak ? art.spectrumBreak : art.power,
                    _ => art.power
                };
                prize.color = Color.white;
                Size(prize, 40, 40);
            }
            pulse.gameObject.SetActive(run.PulseRadius > 0);
            if (run.PulseRadius > 0)
            {
                pulse.transform.localPosition = At(run.PulseOrigin.X, run.PulseOrigin.Y);
                Size(pulse, (int)(run.PulseRadius * 2), (int)(run.PulseRadius * 2));
                pulse.color = new Color32(255, 184, 66, (byte)(reduceFlashes ? 35 : 95));
            }
            foreach (var power in run.Powers) DrawPower(power, run.Tick);
            expired.Clear();
            foreach (var key in actors.Keys)
                if (!visible.Contains(key)) expired.Add(key);
            foreach (var key in expired)
            {
                Remove(actors[key]);
                actors.Remove(key);
            }
            for (int i = effects.Count - 1; i >= 0; --i)
            {
                var fx = effects[i];
                float age = (run.Tick - fx.start) / (float)fx.ticks;
                if (age >= 1)
                {
                    Remove(fx.mark);
                    effects.RemoveAt(i);
                    continue;
                }
                var c = fx.mark.color;
                c.a = (1 - age) * (reduceFlashes ? .30f : 1f);
                fx.mark.color = c;
                fx.mark.transform.localScale = fx.size * (.45f + Mathf.Sin(age * 2.25f));
                fx.mark.transform.localRotation = Quaternion.Euler(0, 0, age * 55);
            }
        }

        /// <inheritdoc/>
        public void Feedback(GardenEvent hit, int tick)
        {
            if (illustrated.Album != null) illustrated.Feedback(hit.Cue, tick);
            if (screenShake && hit.Cue == Cue.Hurt) shakeUntil = tick + ShakeTicks;
            if (hit.Cue == Cue.Fire || hit.Cue == Cue.Bomb || hit.Cue == Cue.Volley || hit.Cue == Cue.PrismCycle) return;
            if (hit.Cue == Cue.Section) return;
            int size = hit.Cue == Cue.Impact ? 26 : hit.Cue == Cue.Land ? 110 : hit.Cue == Cue.Terrain ? 46 : 65;
            var mark = Mark(world, "Impact", art.impact, size, size, 28, Color.white);
            mark.color = hit.Cue == Cue.Power ? new Color32(205, 255, 127, 255) :
                hit.Cue == Cue.Terrain ? new Color32(222, 232, 205, 255) : Color.white;
            mark.transform.localPosition = At(hit.Position.X, hit.Position.Y);
            effects.Add((mark, mark.transform.localScale, tick, hit.Cue == Cue.Impact ? 9 : 16));
        }

        /// <summary>Draws the same segment or interception point used by the simulation.</summary>
        private void DrawPower(PowerTrace power, int tick)
        {
            bool disco = illustrated.Album?.Heroine == Heroine.DiscoQueen;
            bool shield = power.Kind == PrismKind.Sunburst;
            bool ground = power.Kind == PrismKind.Groundwave;
            bool warp = power.Kind == PrismKind.SpectrumBreak && !power.Star;
            bool arc = power.Kind == PrismKind.StarLance && disco;
            Sprite sprite = power.Star ? art.bonusStar : shield || warp ? art.ring : arc ? art.arc : art.bolt;
            var mark = Actor(power, power.Star ? "Bonus star" : "Prism effect", sprite, 1, 1, 24, Color.white);
            var center = (power.Start + power.End) * .5f;
            mark.transform.localPosition = At(center.X, center.Y);
            if (power.Star || shield || warp)
            {
                if (power.Star) Size(mark, 28, 28, 1 + .08f * Mathf.Sin(tick * .2f));
                else if (warp)
                {
                    Size(mark, 155, 80);
                    mark.color = new Color32(187, 127, 255, 155);
                }
                else Size(mark, disco ? 40 : 23, disco ? 40 : 110);
                return;
            }
            var line = power.End - power.Start;
            Size(mark, Mathf.Max(1, Mathf.RoundToInt(line.Length())), ground ? 52 : arc ? 40 : 10);
            mark.transform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(line.Y, line.X) * Mathf.Rad2Deg);
            mark.color = ground ? new Color32(78, 255, 255, 225) : arc ? Color.white : new Color32(241, 155, 255, 255);
        }

        /// <summary>Reuses the sprite for a live actor identity or creates it on first appearance.</summary>
        private SpriteRenderer Actor(object key, string name, Sprite sprite, int w, int h, int order, Color fallback)
        {
            visible.Add(key);
            if (actors.TryGetValue(key, out var mark)) return mark;
            mark = Mark(world, name, sprite, w, h, order, fallback);
            actors.Add(key, mark);
            return mark;
        }

        /// <summary>Creates two copies of a wide illustration so wrapping works in either direction.</summary>
        private void AddBand(Sprite sprite, int edge, float depth, int order)
        {
            if (!sprite) return;
            int width = Mathf.Max(PlayfieldWidth, Mathf.RoundToInt(sprite.rect.width));
            int height = Mathf.RoundToInt(sprite.rect.height);
            var left = Mark(world, sprite.name, sprite, width, height, order, Color.white);
            var right = Mark(world, sprite.name, sprite, width, height, order, Color.white);
            float y = edge + (edge <= 0 ? height : -height) * .5f;
            sceneryBands.Add((left, right, width, y, depth));
        }

        /// <summary>Follows camera reversals and varies the visible depth of the framing art on climbs.</summary>
        private void ScrollBands(float distance, float elevation)
        {
            foreach (var band in sceneryBands)
            {
                float x = band.width * .5f - Mathf.Repeat(distance * band.depth, band.width);
                float y = band.y + Mathf.Clamp(elevation * 2, -20, 20) * band.depth;
                band.left.transform.localPosition = At(x, y);
                band.right.transform.localPosition = At(x + band.width, y);
            }
        }

        /// <summary>Creates the reusable sprite strip for one scrolling scenery layer.</summary>
        private SpriteRenderer[] CreateTiles(string name, Sprite sprite, int height, int order)
        {
            var tiles = new SpriteRenderer[4];
            for (int index = 0; index < tiles.Length; index++)
                tiles[index] = Mark(world, name + " " + index, sprite, TileWidth, height, order,
                    new Color32(45, 56, 70, 180));
            return tiles;
        }

        /// <summary>Projects a parallax strip using the stage camera or a free-scrolling stage clock.</summary>
        private static void ScrollLayer(SpriteRenderer[] tiles, float y, float depth, Point center, float? scroll)
        {
            var offset = StripOffset(y, depth, center);
            ScrollTiles(tiles, offset.y, scroll ?? offset.x);
        }

        /// <summary>Keep the bottoms of short scenery strips near the floor during long climbs and dives.</summary>
        internal static Vector2 StripOffset(float y, float depth, Point center) =>
            new Vector2(center.X * Ppu * depth, y + Mathf.Clamp(center.Y * 5, -45, 45) * depth);

        /// <summary>Positions the reusable tiles at the layer’s wrapped horizontal offset.</summary>
        private static void ScrollTiles(SpriteRenderer[] tiles, float y, float scroll)
        {
            float wrapped = Mathf.Repeat(scroll, TileWidth);
            for (int index = 0; index < tiles.Length; index++)
                tiles[index].transform.localPosition = At(-TileWidth / 2 + index * TileWidth - wrapped, y);
        }

        /// <summary>Uses the whole travel distance to index the authored strips and only reuses offscreen positions.</summary>
        private void ScrollPanorama(float scroll)
        {
            int firstPanel = Mathf.FloorToInt(scroll / TileWidth) - 1;
            ScrollTiles(panoramaTiles, 720 - PanoramaHeight / 2, scroll);
            for (int index = 0; index < panoramaTiles.Length; index++)
            {
                int panel = firstPanel + index;
                var tile = panoramaTiles[index];
                var sprite = panel >= 0 && panel < panoramaPanels.Count ? panoramaPanels[panel] : null;
                tile.enabled = sprite != null;
                if (sprite == null || tile.sprite == sprite) continue;
                tile.sprite = sprite;
                tile.color = new Color32(211, 211, 227, 255);
                Size(tile, TileWidth, PanoramaHeight);
            }
        }

        /// <summary>Eases onto the final vista and keeps it framed during a long boss fight.</summary>
        internal static float PanoramaTravel(float scroll, int panelCount)
        {
            int limit = Mathf.Max(0, panelCount * TileWidth - PlayfieldWidth);
            float ease = Mathf.Min(TileWidth, limit);
            if (ease == 0) return 0;
            float start = limit - ease;
            if (scroll <= start) return scroll;
            float fraction = Mathf.Clamp01((scroll - start) / (2 * ease));
            return start + ease * fraction * (2 - fraction);
        }

        /// <summary>Creates a sized sprite with the requested sorting order and a fallback for missing artwork.</summary>
        private SpriteRenderer Mark(Transform parent, string name, Sprite sprite, int w, int h, int order, Color fallback)
        {
            var mark = Child(parent, name).gameObject.AddComponent<SpriteRenderer>();
            mark.sprite = sprite ? sprite : square;
            mark.color = sprite ? Color.white : fallback;
            mark.sharedMaterial = art.unlit;
            mark.sortingOrder = order;
            Size(mark, w, h);
            return mark;
        }

        /// <summary>Moves the lights with the stage clock. Reduced flashes keeps a steady brightness.</summary>
        private void DrawDiscoLights(IGardenWorldView run)
        {
            float beat = run.Tick * theme.lightingBpm / (60 * GardenTuning.Hz);
            float pulse = reduceFlashes ? 0 : Mathf.Cos(beat * 2 * Mathf.PI);
            var lights = Actor(theme.ribbons, "Dance floor", theme.ribbons, 1360, 720, -3, Color.white);
            lights.transform.localPosition = At(640 + 35 * Mathf.Sin(beat * .4f), 360);
            lights.color = new Color(1, 1, 1, .42f + .05f * pulse);
            var disc = Actor(theme.disc, "Disco sun", theme.disc, 282, 282, -17, Color.white);
            var center = run.CameraTravel ?? Point.Zero;
            disc.transform.localPosition = At(555 + 115 * Mathf.Cos(center.X * .12f), 158 + center.Y * 3);
            disc.transform.localRotation = Quaternion.Euler(0, 0, -beat * 5);
            disc.color = new Color(1, 1, 1, .28f + .03f * pulse);
        }

        /// <summary>Spins the outer rays independently and marks the next safe lane before the wave launches.</summary>
        private void DrawSolarBloom(SpriteRenderer face, IFlowerView bloom, int tick, float charge)
        {
            int diameter = Mathf.RoundToInt(bloom.Radius * 2.25f);
            Size(face, diameter, diameter);
            face.transform.localRotation = Quaternion.Euler(0, 0, (bloom.InSecondPhase ? 8 : 4) * Mathf.Sin(tick * .05f));
            if (theme.solarCorona)
            {
                var rays = Actor("solar-rays", "Solar corona", theme.solarCorona, 512, 512, 9, Color.white);
                rays.transform.localPosition = face.transform.localPosition;
                rays.transform.localRotation = Quaternion.Euler(0, 0, tick * (bloom.InSecondPhase ? -.6f : .35f));
                int span = bloom.InSecondPhase ? 540 : 510;
                Size(rays, span, span, 1 + .045f * charge);
            }
            if (theme.solarGate && bloom.SolarGap is int gap && bloom.TicksUntilVolley <= 42)
            {
                var gate = Actor("solar-gap", "Solar wave opening", theme.solarGate, 48, 84, 29, Color.white);
                gate.transform.localPosition = At(bloom.Position.X - 222, gap);
                Size(gate, 48, 84, 1 - .22f * charge);
            }
        }

        /// <summary>Scales a sprite to its target dimensions in playfield pixels.</summary>
        private static void Size(SpriteRenderer mark, int w, int h, float scale = 1)
        {
            var sprite = mark.sprite;
            float units = scale * sprite.pixelsPerUnit / Ppu;
            mark.transform.localScale = new Vector3(w * units / sprite.rect.width, h * units / sprite.rect.height, 1);
        }

        /// <summary>Creates a named child using the parent’s local coordinate system.</summary>
        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        /// <summary>Offsets an artist-defined sprite pivot so its rectangle stays centered on the authored bounds.</summary>
        internal static Vector2 PivotOffset(Sprite sprite, Vector2 size) =>
            (sprite.pivot / sprite.rect.size - Vector2.one * .5f) * size;

        /// <summary>Converts top-left playfield pixels to centered Unity world units.</summary>
        internal static Vector3 At(float x, float y) => new Vector3((x - 640) / Ppu, (360 - y) / Ppu);

        /// <summary>Draws the locked lane at its collision width, then lights the full strip for the live shot.</summary>
        private void DrawRail(IFlowerView warden, float lane)
        {
            int width = Mathf.CeilToInt(warden.RailMuzzleX);
            railBand.enabled = railCore.enabled = true;
            railBand.transform.localPosition = railCore.transform.localPosition = At(width / 2f, lane);
            Size(railBand, width, 2 * GardenTuning.RailHalfHeight);
            Size(railCore, width, warden.RailLive ? 7 : 2);
            float charge = 1f - Mathf.Clamp01((float)warden.TicksUntilVolley / GardenTuning.RailChargeTicks);
            railBand.color = warden.RailLive ? new Color32(255, 102, 60, (byte)(reduceFlashes ? 150 : 245)) :
                Color.Lerp(new Color32(243, 148, 54, 55), new Color32(255, 159, 64, 135), charge);
            railCore.color = warden.RailLive && !reduceFlashes ? Color.white : new Color32(255, 196, 90, 235);
        }

        /// <summary>Hides a sprite immediately and schedules its GameObject for destruction.</summary>
        private static void Remove(SpriteRenderer mark)
        {
            mark.gameObject.SetActive(false);
            Object.Destroy(mark.gameObject);
        }

        /// <summary>Releases the meshes, material, and fallback sprite created for this field.</summary>
        public void Dispose()
        {
            flightRig?.Dispose();
            Object.Destroy(square);
        }
    }
}
