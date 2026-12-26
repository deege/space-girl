using System;
using System.Collections;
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
        [Tooltip("Spinning vinyl collectible on the optional route.")] public Sprite goldRecord;
        [Tooltip("Four charge faces share the Power Prism's 40 px footprint and collision rule.")]
        public Sprite sunburst, groundwave, starLance, spectrumBreak;
        [Tooltip("Icon shown until the kitten is rescued.")] public Sprite kitten;
        [Tooltip("Tabby, white and black kitten rows, each with eight flight poses followed by a blink.")]
        public Texture2D kittenFlight;
        [Tooltip("Painted flight frames in playback order, pivoted on the chest star.")]
        public Sprite[] flightFrames;
        public Sprite torsoMark;
        public Sprite bolt, bomb, seed, impact;
        [Tooltip("Six columns of combat marks, laser strips, Prism artwork and flying debris.")]
        public Texture2D combatFX;
        [Tooltip("Hostile shots with accelerating, weaving, bouncing and spinning paths.")]
        public Sprite comet, ripple, ricochet, pinwheel;

        [Tooltip("Shield rim, collectible star and chain lightning strip.")]
        public Sprite ring, bonusStar, arc;
        [Tooltip("Unlit 2D sprite material and transverse rainbow cape fabric material.")]
        public Material unlit, capeMaterial;
        [Tooltip("Optional animated 3D heroine shader for the Garden playtest.")]
        public Shader flightInk;

        /// <summary>Matches each path to a silhouette while supporting scenes with only the standard seed.</summary>
        internal Sprite Seed(SeedPattern pattern, Sprite electricSpark = null)
        {
            var sprite = pattern switch
            {
                SeedPattern.Comet => comet,
                SeedPattern.Wave => ripple,
                SeedPattern.Spark => electricSpark ? electricSpark : ripple,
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
        void Render(IGardenWorldView run, float bank, float? musicSeconds = null);

        /// <summary>Finish any remaining boss effects over the last rendered playfield before showing results.</summary>
        IEnumerator FinishBoss(int tick);

        /// <summary>Replaces the pilot with a final burst while the encounter stays frozen.</summary>
        IEnumerator ExplodePilot(IGardenWorldView run);

        /// <summary>Creates a short-lived visual at the position of a confirmed encounter cue.</summary>
        void Feedback(GardenEvent hit, int tick);
    }

    /// <summary>Renders the Garden simulation in world space at 100 playfield pixels per Unity unit.</summary>
    internal sealed partial class GardenField : IGardenField
    {
        private int shakeUntil, shakeDuration;
        private float shakeStrength;
        private bool reduceFlashes, screenShake;
        private const float Ppu = 100;
        // Scale both landmark placement and parallax so landmarks keep their original arrival cues.
        private const float LandmarkDepth = .45f;
        private const int TileWidth = 640, PanoramaHeight = 540, PlayfieldWidth = 1280;
        private readonly Camera camera;
        private readonly Transform world, pilot, routeScenery;
        private readonly SpriteRenderer player, prize, scenery, landmark, hitbox, pulse;
        private readonly SpriteRenderer railBand, railCore;
        private readonly SpriteRenderer[] farTiles, middleTiles, panoramaTiles, groundTiles;
        private static readonly int GardenSeconds = Shader.PropertyToID("_GardenSeconds");
        private Material moonMaterial, flowerMaterial;
        private readonly MaterialPropertyBlock panelTexture = new();
        private bool animateGarden;
        private readonly List<Sprite> panoramaPanels = new List<Sprite>();
        private readonly List<float> panoramaJoins = new List<float>();
        private readonly HashSet<string> panoramaSections = new HashSet<string>();
        private bool completePanorama;
        private readonly List<SpriteRenderer> routeLandmarks = new();
        private readonly List<(SpriteRenderer left, SpriteRenderer right, float width, float y, float depth)> sceneryBands = new();
        private readonly GardenArt art;
        private StageArt theme;
        private readonly Sprite square;
        private readonly Sprite[,] kittenFrames = new Sprite[3, 9];
        private readonly List<object> kittenSlots = new();
        private readonly List<(SpriteRenderer mark, Point origin, int fired)> companions = new(3);
        private int cheerStart = -100;
        private readonly FlightCape flightCape;
        private readonly IllustratedPilot illustrated;
        private readonly GardenFlightRig flightRig;
        private readonly Vector3 cameraStart;
        private readonly Dictionary<object, SpriteRenderer> actors = new Dictionary<object, SpriteRenderer>();
        private readonly HashSet<object> visible = new HashSet<object>();
        private readonly List<object> expired = new List<object>();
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
            SliceKittens();
            SliceEffects();
            pulse = Mark(world, "Sunburst radius", Print(Fx.Sun), 1, 1, 16, new Color32(255, 184, 66, 100));
            pulse.gameObject.SetActive(false);
            railBand = Mark(world, "Marked rail lane", null, 1, 1, 13, Color.white);
            railCore = Mark(world, "Railgun center", null, 1, 1, 14, Color.white);
            Attract(sceneryArt);
        }

        /// <summary>Slices each coat once, keeping the same pivot for every pose and support shot.</summary>
        private void SliceKittens()
        {
            var sheet = art.kittenFlight;
            int width = sheet.width / kittenFrames.GetLength(1);
            int height = sheet.height / kittenFrames.GetLength(0);
            for (int row = 0; row < kittenFrames.GetLength(0); row++)
            for (int frame = 0; frame < kittenFrames.GetLength(1); frame++)
            {
                var rect = new Rect(frame * width, sheet.height - (row + 1) * height, width, height);
                kittenFrames[row, frame] = Sprite.Create(sheet, rect, Vector2.one * .5f, Ppu, 0, SpriteMeshType.FullRect);
            }
        }

        /// <summary>Offsets each kitten's paddle cycle and substitutes a blink for pose three every fourth loop.</summary>
        private Sprite KittenFrame(int index, int tick)
        {
            int pose = (tick / (GardenTuning.Hz / 12) + index * 11) % 32;
            return kittenFrames[index % kittenFrames.GetLength(0), pose == 27 ? 8 : pose % 8];
        }

        /// <summary>Rock back on a volley, then take turns somersaulting after the boss falls.</summary>
        private void AnimateKittens(int tick)
        {
            for (int index = 0; index < companions.Count; index++)
            {
                var (mark, point, fired) = companions[index];
                float side = index == 1 ? -1 : 1;
                float recoil = Mathf.Clamp01((tick - fired) / 14f);
                float tilt = 37 * Mathf.Sin(recoil * Mathf.PI * 2) * (1 - recoil);
                int age = tick - cheerStart - 6 * index;
                if (age is >= 0 and < 36)
                {
                    float t = age / 36f;
                    float hop = 4 * t * (1 - t);
                    point.Y += (point.Y < 72 ? 1 : -1) * 38 * hop;
                    tilt = reduceFlashes ? 24 * hop : 360 * Mathf.SmoothStep(0, 1, t);
                    if (!reduceFlashes)
                        Layer(Fx.Twinkle, point + new Point(22, -21), 32, 32, age * 5, hop, 20);
                }
                mark.sprite = KittenFrame(index, tick);
                mark.transform.localPosition = At(point.X, point.Y);
                mark.transform.localRotation = Quaternion.Euler(0, 0, side * tilt);
            }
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

        /// <summary>Starts a presentation-only kick measured in playfield pixels on the caller's clock.</summary>
        private void StartShake(int tick, int duration, float pixels)
        {
            if (!screenShake) return;
            shakeUntil = tick + duration;
            shakeDuration = duration;
            shakeStrength = pixels / Ppu;
        }

        /// <summary>Moves the rendered playfield for a brief, decaying hit reaction.</summary>
        private void UpdateShake(int tick)
        {
            if (shakeUntil == 0) return;
            int remaining = shakeUntil - tick;
            if (remaining <= 0) { ClearShake(); return; }
            int age = shakeDuration - remaining;
            float strength = shakeStrength * remaining / shakeDuration;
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
            SetBackdrop(theme.landscape);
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
            if (!shortArt && (completePanorama || theme.cameraPath || theme.driveInParts))
            {
                AddBand(theme.skyDetails, -4, .09f, -19);
                AddBand(theme.skyline, 728, .32f, -14);
                AddBand(theme.foreground, 738, .82f, -2);
                AddBand(theme.overhead, -24, .91f, 1);
                AddBand(theme.nearEdge, 752, 1, 2);
            }
            if (theme.cameraPath)
                foreach (var item in theme.cameraPath.landmarks)
                {
                    if (!item.sprite) continue;
                    var mark = Mark(routeScenery, item.sprite.name, item.sprite, Mathf.RoundToInt(item.size.x * Ppu),
                        Mathf.RoundToInt(item.size.y * Ppu), -10 + item.layer, Color.white);
                    mark.color = new Color32(160, 164, 184, 255);
                    if (theme.refraction) mark.color = new Color(1, 1, 1, .24f);
                    mark.transform.localPosition = ProjectLandmark(item.position, Vector2.zero) + PivotOffset(mark.sprite, item.size);
                    routeLandmarks.Add(mark);
                }
            var backdrop = shortArt ? shortArt.night : panoramaPanels.Count > 0 && theme.sky ? theme.sky : theme.landscape;
            SetBackdrop(backdrop);
        }

        /// <summary>Preserves the authored stage colors when moving between gameplay and the menu.</summary>
        private void SetBackdrop(Sprite backdrop)
        {
            animateGarden = theme.gardenMotion && backdrop == theme.sky;
            if (animateGarden && !moonMaterial)
            {
                moonMaterial = new Material(theme.gardenMotion);
                moonMaterial.SetFloat("_Moon", 1);
                flowerMaterial = new Material(theme.gardenMotion);
            }
            scenery.sharedMaterial = animateGarden ? moonMaterial : art.unlit;
            foreach (var tile in panoramaTiles) tile.sharedMaterial = animateGarden ? flowerMaterial : art.unlit;
            foreach (var band in sceneryBands)
                if (band.left.sprite == theme.foreground)
                    band.left.sharedMaterial = band.right.sharedMaterial = animateGarden ? flowerMaterial : art.unlit;
            scenery.sprite = backdrop ? backdrop : square;
            scenery.color = backdrop ? Color.white : new Color32(16, 20, 34, 255);
            Size(scenery, 1304, 720);
        }

        /// <summary>Rebinds reusable scenery renderers when the campaign changes its stage art.</summary>
        private void ApplyScenery(StageArt next, FlightCels album)
        {
            illustrated.Reset(album);
            player.transform.parent.gameObject.SetActive(album == null);
            foreach (var tile in farTiles) tile.enabled = true;
            theme = next;
            BindEnemyPoses();
            BindBossParts();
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
                tile.color = strip ? Color.white : Color.clear;
                Size(tile, TileWidth, height);
            }
        }

        /// <summary>Removes actor and impact visuals and resets the cape for a fresh run.</summary>
        private void ClearActors()
        {
            ClearShake();
            pilot.gameObject.SetActive(true);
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
            ResetEffects();
            railBand.enabled = railCore.enabled = false;
            flightCape.Clear();
        }

        /// <summary>Places and banks the pilot around the torso pivot and samples the current flight pose.</summary>
        private void SetPilot(float x, float y, float bank, int tick, bool blink = false, Color? tint = null)
        {
            pilot.localPosition = At(x, y);
            pilot.localRotation = Quaternion.Euler(0, 0, -bank);
            flightRig?.Pose(tick, bank, !blink, tint ?? Color.white);
            var frame = art.FlightFrame(tick);
            player.sprite = frame ? frame : square;
        }

        /// <inheritdoc/>
        public void Render(IGardenWorldView run, float bank, float? musicSeconds = null)
        {
            // The camera carries the playfield forward through world space.
            var travel = run.CameraTravel;
            if (travel is Point center)
            {
                var offset = new Vector3(center.X, center.Y);
                camera.transform.position = cameraStart + offset;
                routeScenery.localPosition = -offset * LandmarkDepth;
            }
            else camera.transform.position = cameraStart + Vector3.right * (run.Tick * 4.4f / GardenTuning.Hz);
            UpdateShake(run.Tick);
            hitbox.enabled = true;
            hitbox.color = reduceFlashes && run.Protected ? new Color32(95, 211, 194, 255) :
                art.torsoMark ? Color.white : Color.clear;
            visible.Clear();
            var section = run.Section;
            float skyX = 640 - 11 * Mathf.Sin(run.SkyPhase);
            scenery.transform.localPosition = At(skyX, 360);
            if (animateGarden)
            {
                float seconds = run.Tick / (float)GardenTuning.Hz;
                moonMaterial.SetFloat(GardenSeconds, seconds);
                flowerMaterial.SetFloat(GardenSeconds, seconds);
            }
            var centerOffset = new Point(run.GroundScroll / Ppu, travel?.Y ?? 0);
            BeginEffects();
            if (theme.lightingBpm > 0 && theme.disc && theme.ribbons) DrawDiscoLights(run);
            ScrollBands(run.GroundScroll, centerOffset.Y, musicSeconds, run.Tick);
            ScrollLayer(farTiles, 560, .18f, centerOffset, travel.HasValue ? null : run.FarScroll);
            ScrollLayer(middleTiles, 600, .48f, centerOffset, travel.HasValue ? null : run.MiddleScroll);
            ScrollPanorama(completePanorama ? PanoramaTravel(run.MiddleScroll, panoramaPanels.Count) : run.MiddleScroll);
            ScrollLayer(groundTiles, 675, 1, centerOffset, run.GroundScroll);
            bool showLandmark = !travel.HasValue && section != null && !panoramaSections.Contains(section.Id);
            landmark.gameObject.SetActive(showLandmark);
            if (showLandmark)
            {
                landmark.transform.localPosition = At(1320 - (run.Tick - section.StartTick) * section.LandmarkRate * 2.5f,
                    section.LandmarkY);
                Size(landmark, section.LandmarkSize, section.LandmarkSize * 3 / 5);
            }
            int sinceHit = run.Tick - hurtTick;
            bool blink = !reduceFlashes && run.Protected && sinceHit >= 18 && (sinceHit - 18) % 16 < 8;
            Color pilotInk = HitTint(Color.white, sinceHit, 15);
            pilotInk.a = blink ? .48f : 1;
            // Rotate around the chest, leaving the collision point and steering unchanged.
            float recoil = sinceHit < 18 ? 24 * (1 - sinceHit / 18f) * Mathf.Cos(sinceHit * .29f) : 0;
            if (illustrated.Album != null)
            {
                pilot.localPosition = At(run.Torso.X, run.Torso.Y);
                pilot.localRotation = Quaternion.Euler(0, 0, recoil);
                illustrated.Render(run, pilotInk, sinceHit, reduceFlashes);
            }
            else
            {
                SetPilot(run.Torso.X, run.Torso.Y, bank - recoil, run.Tick, blink, pilotInk);
                flightCape.Render(run.Tick);
                player.color = pilotInk;
            }
            if (theme.raceParts) DrawCourse(run);
            foreach (int start in run.BubbleVentTicks)
            {
                if (start >= run.Tick) break;
                DrawBubbleVent(run.Tick - 1 - start);
            }
            if (run.Iris != null)
            {
                var iris = run.Iris;
                var eye = iris.Path[0].A;
                Layer(bossParts[4], eye, 110, 110, run.Tick * 2, Color.white, 13);
                Layer(bossParts[2], eye, 36, 49, 0, Color.white, 14);
                DrawBankShot(iris, run.Tick);
            }
            float shaft = DrawDropShaft(run);
            if (run.Pinball && pinParts[0]) DrawTable(run, musicSeconds, shaft);
            if (run.Passage != null && pressPanels[0]) DrawPressWalls(run);
            if (shaft < 1 && theme.lightingBpm > 0 && discoParts[0]) DrawFoundryLights(run);
            for (int i = heldKills.Count - 1; i >= 0; i--)
                if (run.Tick >= heldKills[i].until) heldKills.RemoveAt(i);
            var live = run.Flowers;
            for (int i = 0; i < live.Count + heldKills.Count; i++)
            {
                bool held = i >= live.Count;
                var flower = held ? heldKills[i - live.Count].pose : live[i];
                int remaining = held ? int.MaxValue : flower.TicksUntilVolley;
                float tell = Mathf.Clamp01(1 - (float)remaining / flower.WarningTicks);
                if (!held && flower.Beam != null) DrawBankShot(flower.Beam, run.Tick);
                if (flower.Boss) DrawBossRelease(flower, tell);
                if (flower.Act != null && bossParts[0])
                {
                    if (theme.solarLight) DrawSolarRings(skyX, flower.Age, flower.Act.Support ? .22f : .67f);
                    DrawBoss(flower);
                    continue;
                }
                if (flower.Enemy == "JetSquid")
                {
                    DrawJetSquid(flower);
                    continue;
                }
                if (flower.Machine != null)
                {
                    DrawMachine(flower);
                    continue;
                }
                if (flower.Tail.Count > 0 && flower.Enemy != "KiteViper")
                {
                    DrawWorm(flower);
                    continue;
                }
                if (flower.Enemy is "FlarePod" or "ForgePod")
                {
                    DrawFlarePod(flower, tell);
                    continue;
                }
                bool biting = remaining <= 30 || flower.TicksSinceVolley < 12 ||
                    (flower.Enemy == "EchoBud" && flower.TicksSinceVolley < 36);
                Sprite sprite = flower.Boss ? theme.boss : flower.Rooted ?
                    (biting || !theme.turretRest ? theme.turret : theme.turretRest) :
                    flower.Soloist && theme.soloist ? theme.soloist :
                    flower.Enemy == GardenPatrol.Skate ? theme.sunSkate :
                    flower.Enemy == GardenPatrol.Bell ? theme.bellBloom :
                    flower.Enemy == GardenPatrol.Vinyl && theme.vinylFly ? theme.vinylFly :
                    flower.Enemy == GardenPatrol.Tape && theme.tapeWasp ? theme.tapeWasp :
                    flower.Enemy == GardenPatrol.Enemy && theme.patrol ? theme.patrol : theme.flyer;
                var mark = Actor(flower, flower.Enemy, sprite, flower.Rooted ? 93 : 60,
                    flower.Rooted ? 104 : 57, 10, flower.Rooted ? new Color32(250, 135, 98, 255) : new Color32(255, 197, 55, 255));
                mark.transform.localPosition = At(flower.Position.X, flower.Position.Y);
                if (!held && flower.RailLaneY.HasValue && flower.RailMuzzle.X > 0) DrawRail(flower, run.Tick);
                if (flower.Boss)
                {
                    bool broken = flower.InSecondPhase && theme.bossPhaseTwo;
                    mark.sprite = broken ? theme.bossPhaseTwo : sprite ? sprite : square;
                    if (tell > 0) DrawBossCharge(flower, tell);
                    int diameter = flower.Solar ? Mathf.RoundToInt(flower.Radius * 2.25f) : 190;
                    float scale = !flower.Solar && flower.InSecondPhase ? 1.12f : 1;
                    Size(mark, diameter, diameter, scale);
                    if (flower.Enemy == "HollowSun")
                    {
                        int span = diameter + 80 + Mathf.RoundToInt(11 * Mathf.Sin(run.Tick * .08f));
                        Layer(bossParts[4], flower.Position, span, span, run.Tick * .76f, Color.white, 8);
                        Layer(bossParts[1], flower.Position, 235, 235, -run.Tick, Color.white, 9);
                    }
                    if (flower.Solar) DrawSolarBloom(mark, flower, run.Tick, tell);
                    else mark.transform.localRotation = Quaternion.Euler(0, 0, Shudder(flower));
                    DrawWear(flower, flower.Position, mark.transform.localEulerAngles.z);
                    mark.color = flower.InSecondPhase && !broken ? new Color32(255, 210, 168, 255) : Color.white;
                    DrawLook(flower, true, flower.Position, Mathf.RoundToInt(diameter * scale),
                        mark.transform.localEulerAngles.z, mark.color, 11);
                }
                else
                {
                    DrawEnemy(mark, flower, sprite, tell);
                    if (theme.raceParts) DrawRacer(mark, flower);
                    if (run.Pinball && pinParts[0]) DrawPinEnemy(flower);
                    if (theme.driveInParts) DrawDriveInEnemy(mark, flower);
                    DrawCityPatrol(flower, tell);
                }
                if (!held && !string.IsNullOrEmpty(flower.PrismTarget))
                {
                    var icon = flower.PrismTarget == nameof(PrismKind.Groundwave) ? art.groundwave : art.starLance;
                    var badge = Actor((flower, "target"), "Prism target", icon, 26, 26, 16, Color.white);
                    badge.transform.localPosition = At(flower.Position.X, flower.Position.Y - flower.Radius - 22);
                }
            }
            foreach (var island in run.Islands)
            {
                if (theme.driveInParts)
                {
                    DrawDriveInProp(island, run.Tick);
                    continue;
                }
                if (island.Arm != Point.Zero)
                {
                    float angle = -Mathf.Atan2(island.Arm.Y, island.Arm.X) * Mathf.Rad2Deg;
                    Layer(theme.turnstile, island.Position, island.Width, island.Height, angle, Color.white, 12);
                    continue;
                }
                if (theme.factoryParts)
                {
                    DrawFactoryMachine(island);
                    continue;
                }
                if (theme.ringRoad)
                {
                    DrawRingRoad(island);
                    continue;
                }
                var mark = Actor(island, "Solid floating island", theme.island, island.Width,
                    island.Height, 12, new Color32(230, 222, 184, 255));
                var islandCenter = (Vector2)At(island.Position.X, island.Position.Y);
                mark.transform.localPosition = islandCenter + PivotOffset(mark.sprite, new Vector2(island.Width, island.Height) / Ppu);
            }
            foreach (var record in run.Records)
            {
                var point = record.Position;
                var disc = Actor(record, "Gold record", art.goldRecord, 54, 54, 19, Color.yellow);
                disc.transform.localPosition = At(point.X, point.Y);
                disc.transform.localRotation = Quaternion.Euler(0, 0, -run.Tick * 2);
                float arc = run.Tick * .055f;
                var glint = point + new Point(Mathf.Cos(arc), Mathf.Sin(arc)) * 24;
                Layer(Fx.Twinkle, glint, 26, 26, 0, reduceFlashes ? .6f : 1, 20);
            }
            foreach (var rescue in run.Rescues)
            {
                var mark = Actor(rescue, "Kitten rescue", art.kitten, 42, 42, 19,
                    new Color32(246, 213, 163, 255));
                mark.transform.localPosition = At(rescue.Position.X, rescue.Position.Y);
            }
            companions.Clear();
            for (int index = 0; index < run.Kittens; index++)
            {
                var position = run.KittenPosition(index);
                if (index == kittenSlots.Count) kittenSlots.Add(new object());
                var frame = KittenFrame(index, run.Tick);
                var mark = Actor(kittenSlots[index], "Rescued kitten", frame, 64, 48, 19, Color.white);
                companions.Add((mark, position, index < run.KittenVolley.count ? run.KittenVolley.tick : -100));
            }
            foreach (var shot in run.Shots)
            {
                if (theme.refraction && shot.Kind == ShotKind.Seed && shot.Emitter is "HollowSun" or "PrismPyramid")
                {
                    int hue = (int)(shot.TravelTicks / 7) % Spectrum.Length;
                    float spin = shot.Pattern == SeedPattern.BankBall ? run.Tick * 5 : run.Tick * 2;
                    int span = shot.SeedRadius * 2 + 8;
                    Layer(Fx.DiscoTail, shot.Position - shot.Velocity * .045f, 30, 9,
                        -Mathf.Atan2(shot.Velocity.Y, shot.Velocity.X) * Mathf.Rad2Deg, .51f, 29);
                    Layer(bossParts[2], shot.Position, span, span, spin, Spectrum[hue], 31);
                    Layer(Fx.Twinkle, shot.Position, 12, 12, -spin, .85f, 32);
                    continue;
                }
                if (theme.prismShots && shot.Kind == ShotKind.Seed && shot.Emitter != null && UsesFlightMark(shot) &&
                    prismShots.TryGetValue(shot.Emitter, out var icon))
                {
                    DrawPrismShot(shot, icon, run.Tick);
                    continue;
                }
                if (theme.factoryParts && shot.Kind == ShotKind.Seed)
                {
                    DrawSolarShot(shot);
                    continue;
                }
                if (shot.Pattern == SeedPattern.Wing)
                {
                    DrawWing(shot);
                    continue;
                }
                if (shot.Pattern is SeedPattern.Moon or SeedPattern.Stardust)
                {
                    DrawSaturnShot(shot);
                    continue;
                }
                if (shot.Pattern is SeedPattern.FilmFrame or SeedPattern.FilmSpark or SeedPattern.Fang or SeedPattern.Stereo)
                {
                    DrawDriveInShot(shot);
                    continue;
                }
                if (theme.driveInParts && shot.GroundSource is "FlyingSaucer" or "PopcornPoltergeist")
                {
                    bool ray = shot.GroundSource == "FlyingSaucer";
                    Layer(driveInParts[ray ? 10 : 9], shot.Position, ray ? 35 : 23, ray ? 13 : 23,
                        ray ? 0 : shot.TravelTicks * 5, Color.white, 32);
                    continue;
                }
                if (shot.GroundSource != null && GroundSeed(shot.GroundSource) is Sprite groundSeed)
                {
                    DrawGroundSeed(shot, groundSeed);
                    continue;
                }
                bool seed = shot.Kind == ShotKind.Seed, bomb = shot.Kind == ShotKind.Bomb;
                int diameter = seed ? shot.SeedRadius * 2 + 4 : 0;
                bool wave = shot.Kind == ShotKind.Groundwave, lance = shot.Kind == ShotKind.Lance;
                bool kittenShot = shot.Kind == ShotKind.KittenBolt;
                var mark = Actor(shot, seed ? "Seed" : bomb ? "Ground Bomb" : wave ? "Groundwave" :
                    lance ? "Star Lance" : kittenShot ? "Kitten bolt" : "Bolt",
                    seed ? art.Seed(shot.Pattern, theme.electricSpark) : bomb ? art.bomb : art.bolt,
                    seed ? diameter : bomb ? 16 : wave ? 48 : lance ? 68 : kittenShot ? 13 : 23,
                    seed ? diameter : bomb ? 12 : wave ? 10 : lance ? 7 : 5, seed ? 32 : 25, Color.white);
                mark.transform.localPosition = At(shot.Position.X, shot.Position.Y);
                if (shot.Playback != null)
                {
                    DrawTapePath(shot.Playback, (int)shot.TravelTicks);
                    Layer(theme.tapeCue, shot.Position, 32, 32, 0, Color.white, 31);
                }
                if (shot.Pattern != SeedPattern.Straight)
                {
                    bool flare = shot.Pattern == SeedPattern.Comet;
                    Size(mark, flare ? diameter * 5 / 3 : diameter + 5, diameter);
                    float angle = -Mathf.Atan2(shot.Velocity.Y, shot.Velocity.X) * Mathf.Rad2Deg;
                    mark.transform.localRotation = Quaternion.Euler(0, 0, angle);
                }
                if (shot.BossShot) DrawBossTrail(shot, run.Tick);
                else if (!seed) DrawFriendly(mark, shot, run.Tick, run.Power);
                else if (shot.Pattern is SeedPattern.Sandbag or SeedPattern.Hoop)
                {
                    bool bag = shot.Pattern == SeedPattern.Sandbag;
                    mark.sprite = raceParts[bag ? 10 : 11];
                    mark.transform.localRotation = Quaternion.identity;
                    Size(mark, 28, bag ? 32 : 28);
                }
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
                pulse.sprite = illustrated.Album?.Shield ?? Print(Fx.Sun);
                int diameter = Mathf.RoundToInt(run.PulseRadius * (illustrated.Album == null ? 192f / 91 : 64f / 29));
                Size(pulse, diameter, diameter);
                pulse.color = new Color32(255, 255, 255, (byte)(reduceFlashes ? 85 : 210));
                for (int i = 0; i < 28; i++)
                {
                    float angle = run.Tick * .017f + i * Mathf.PI / 14;
                    var rim = run.PulseOrigin + new Point(Mathf.Cos(angle), Mathf.Sin(angle)) * run.PulseRadius;
                    int size = i % 2 == 0 ? 30 : 16;
                    Layer(Fx.Gold, rim, size, size, run.Tick * 3, reduceFlashes ? .42f : .92f, 17);
                }
            }
            DrawPowers(run);
            expired.Clear();
            foreach (var key in actors.Keys)
                if (!visible.Contains(key)) expired.Add(key);
            foreach (var key in expired)
            {
                Remove(actors[key]);
                actors.Remove(key);
            }
            FinishEffects(run.Tick);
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
        private void ScrollBands(float distance, float elevation, float? musicSeconds, int tick)
        {
            foreach (var band in sceneryBands)
            {
                float x = band.width * .5f - Mathf.Repeat(distance * band.depth, band.width);
                float y = band.y + Mathf.Clamp(elevation * 2, -20, 20) * band.depth;
                band.left.transform.localPosition = At(x, y);
                band.right.transform.localPosition = At(x + band.width, y);
                if (theme.skylinePulse > 0 && band.left.sprite == theme.skyline)
                    band.left.color = band.right.color = SkylineTint(musicSeconds);
                if (theme.solarLight && band.left.sprite == theme.skyline)
                {
                    // Sun centers in the two repeating copies of Smelters.svg.
                    float left = x - band.width * .5f;
                    float top = y - band.left.sprite.rect.height * .5f;
                    DrawSunGlow(left + 311, top + 233, band.width, 161, tick);
                    DrawSunGlow(left + 1232, top + 256, band.width, 129, tick + 84);
                }
                if (theme.mirrorTurn && band.left.sprite == theme.skyline)
                {
                    // Cable sockets in MirrorBall.svg, relative to the top left of the repeating strip.
                    float left = x - band.width * .5f;
                    float top = y - band.left.sprite.rect.height * .5f;
                    DrawSpotlights(left, top, band.width, tick);
                    DrawMirrorBall(left + 290, top + 149, band.width, 170, tick);
                    DrawMirrorBall(left + 1270, top + 120, band.width, 134, tick + 31);
                }
            }
        }

        /// <summary>Gently lifts the skyline on each beat, following the audio cursor across pauses and loops.</summary>
        private Color SkylineTint(float? musicSeconds)
        {
            if (reduceFlashes || !musicSeconds.HasValue || theme.lightingBpm <= 0) return Color.white;
            float beat = theme.SkylineBeat(musicSeconds.Value);
            float wave = .5f + .5f * Mathf.Cos(2 * Mathf.PI * beat);
            float light = 1 - theme.skylinePulse * (1 - wave * wave);
            return new Color(light, light, light, 1);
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

        /// <summary>Projects a landmark center about the camera without scaling the sprite or its pivot offset.</summary>
        internal static Vector2 ProjectLandmark(Vector2 position, Vector2 center) =>
            center + (position - center) * LandmarkDepth;

        /// <summary>Converts a projected Scene handle or drop position back to authored route coordinates.</summary>
        internal static Vector2 UnprojectLandmark(Vector2 position, Vector2 center) =>
            center + (position - center) / LandmarkDepth;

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
                // Bind the panel immediately, including the first render after changing targets.
                if (animateGarden)
                {
                    panelTexture.SetTexture("_MainTex", sprite.texture);
                    tile.SetPropertyBlock(panelTexture);
                }
                else tile.SetPropertyBlock(null);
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
            float beat = LightingBeat(run);
            float pulse = reduceFlashes ? 0 : Mathf.Cos(beat * 2 * Mathf.PI);
            if (theme.refraction)
            {
                DrawRefractions(beat, pulse);
                return;
            }
            var lights = Actor(theme.ribbons, "Dance floor", theme.ribbons, 1360, 720, -3, Color.white);
            lights.transform.localPosition = At(640 + 35 * Mathf.Sin(beat * .4f), 360);
            lights.color = new Color(1, 1, 1, .42f + .05f * pulse);
            var disc = Actor(theme.disc, "Disco sun", theme.disc, 282, 282, -17, Color.white);
            var center = run.CameraTravel ?? Point.Zero;
            disc.transform.localPosition = theme.discoRig ? At(640, 114) :
                At(555 + 115 * Mathf.Cos(center.X * .12f), 158 + center.Y * 3);
            disc.transform.localRotation = Quaternion.Euler(0, 0, -beat * 5);
            disc.color = new Color(1, 1, 1, .28f + .03f * pulse);
        }

        /// <summary>Counter-rotate the iris and its rim behind the combat plane, keeping the center dark.</summary>
        private void DrawRefractions(float beat, float pulse)
        {
            float phase = beat * .09f;
            var origin = new Point(640 + 230 * Mathf.Sin(phase), 185 + 28 * Mathf.Cos(phase * 2));
            Layer(theme.disc, origin, 360, 360, beat * 3, new Color(.57f, .5f, 1, .25f), -17);
            Layer(theme.disc, origin, 442, 442, -beat * 2, new Color(1, .35f, .65f, .13f), -18);
            float drift = Mathf.Sin(phase * 3);
            Layer(theme.ribbons, new Point(640, 360 + drift * 24), 1450, 800, drift * 3,
                new Color(1, 1, 1, .42f + pulse * .035f), -12);
        }

        /// <summary>Preview the active bank, current direction or returning attack before the volley.</summary>
        private void DrawBossCharge(IFlowerView boss, float charge)
        {
            var side = new Point(-55, boss.Bank * 49);
            float opacity = Mathf.Min(charge * 2, reduceFlashes ? .65f : 1);
            if (boss.Attack == "split-coil")
                Layer(Fx.Coil, boss.Position + side, 82, 82, boss.Age * 3, opacity, 14);
            else if (boss.Attack == "rail-salvo")
                Layer(Fx.Arc, boss.Position + side, 78, 78, 0, opacity, 14);
            else if (boss.Attack == "tide-wall")
                Layer(Fx.Wave, boss.Position + new Point(-78, boss.Bank * charge * 95), 98, 72, 0, opacity, 14);
            else if (boss.Attack == "diamond-bloom")
                Layer(boss.Bank < 0 ? Fx.Nova : Fx.Mirror, boss.Position, 205, 205, boss.Bank * charge * 90, opacity, 14);
        }

        /// <summary>Spins the outer rays independently and marks the next safe lane before the wave launches.</summary>
        private void DrawSolarBloom(SpriteRenderer face, IFlowerView bloom, int tick, float charge)
        {
            face.transform.localRotation = Quaternion.Euler(0, 0, (bloom.InSecondPhase ? 8 : 4) * Mathf.Sin(tick * .05f) + Shudder(bloom));
            if (theme.solarCorona)
            {
                var rays = Actor("solar-rays", "Solar corona", theme.solarCorona, 512, 512, 9, Color.white);
                rays.transform.localPosition = face.transform.localPosition;
                rays.transform.localRotation = Quaternion.Euler(0, 0, tick * (bloom.InSecondPhase ? -.6f : .35f));
                int span = bloom.Radius < 120 ? 256 : bloom.InSecondPhase ? 540 : 510;
                Size(rays, span, span, 1 + .045f * charge);
                // The outer petals fall away in groups of three, leaving gaps between the original rays.
                int lost = DamageTier(bloom.HealthFraction) * 3;
                float rotation = rays.transform.localEulerAngles.z;
                for (int i = lost; i < 12; i++)
                {
                    float angle = rotation + 150 * i;
                    var point = bloom.Position + BlastDirection(angle) * (span * .42f);
                    Layer(Fx.Petal, point, span / 6, span / 7, angle - 15, .95f, 9);
                }
            }
            if (theme.solarGate && bloom.SolarGap is int gap && bloom.TicksUntilVolley <= bloom.WarningTicks + 12)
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
            illustrated.Dispose();
            Object.Destroy(moonMaterial);
            Object.Destroy(flowerMaterial);
            ClearBossParts();
            ClearEnemyPoses();
            foreach (var frame in kittenFrames) Object.Destroy(frame);
            foreach (var sprite in prints) Object.Destroy(sprite);
            foreach (var sprite in groundwaveFrames) Object.Destroy(sprite);
            Object.Destroy(square);
        }
    }
}
