using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceGirl.Tests
{
    internal sealed partial class GardenMenuFlowTests
    {
        /// <summary>Floating rewards leave an unrelated notice intact and expire even after combat stops.</summary>
        [UnityTest]
        public IEnumerator RewardsLeaveNoticeBarAlone()
        {
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var run = new GardenEncounter(new GardenStageData(), StageEntry.Starter);
            menu.Flight();
            menu.Read(run);
            menu.Feedback(new GardenEvent(Cue.PrismCycle, run.Torso, "Sunburst"), run);
            Assert.That(Label("notice").text, Is.Not.Empty);
            menu.Feedback(new GardenEvent(Cue.Power, run.Torso, "Sunburst", prismLevel: 1), run);
            Assert.That(Label("notice").text, Is.Empty);
            menu.Flight();
            menu.Feedback(new GardenEvent(Cue.PrismCycle, run.Torso, "Sunburst"), run);
            menu.Notify("Keep this notice");
            var labels = canvas.GetComponentsInChildren<Text>().Where(t => t.name == "Reward").ToArray();
            Assert.That(labels.Length, Is.EqualTo(3));
            menu.Feedback(new GardenEvent(Cue.Burst, run.Torso, "small", killPoints: 1999), run);
            menu.Feedback(new GardenEvent(Cue.Power, run.Torso, "green-power", atCap: true), run);
            Assert.That(labels.Any(t => t.enabled), Is.False);
            menu.Feedback(new GardenEvent(Cue.Burst, run.Torso, "match", 500, killPoints: 1500), run);
            Assert.That(labels.Single(t => t.enabled).text, Is.EqualTo($"MATCH!  +{2000:N0}"));
            menu.Feedback(new GardenEvent(Cue.Extend, run.Torso, "heart"), run);
            menu.Feedback(new GardenEvent(Cue.Power, run.Torso, "Sunburst", prismLevel: 1), run);
            Assert.That(labels.All(t => t.enabled && !t.raycastTarget), Is.True);
            Assert.That(Label("notice").text, Is.EqualTo("Keep this notice"));
            yield return new WaitForSecondsRealtime(1.25f);
            Assert.That(labels.Any(t => t.enabled), Is.False);
        }

        /// <summary>One label per reward, including the last record and the first pickup at each cap.</summary>
        [UnityTest]
        public IEnumerator SpecialRewardsReplaceOrdinaryFeedback()
        {
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var run = new GardenEncounter(new GardenStageData(), StageEntry.Starter);
            run.SetPreviewLoadout(GardenTuning.MaxPower, PrismKind.Groundwave, GardenTuning.ChargeCap, 0);
            var labels = canvas.GetComponentsInChildren<Text>(true).Where(t => t.name == "Reward").ToArray();
            var cases = new (GardenEvent cue, string expected)[]
            {
                (new GardenEvent(Cue.Record, run.Torso, "lp", 2500, recordNumber: 2), $"VINYL  +{2500:N0}"),
                (new GardenEvent(Cue.Record, run.Torso, "lp", 12500, recordNumber: GardenTuning.AlbumSize), "PERFECT ALBUM  +10,000"),
                (new GardenEvent(Cue.Burst, run.Torso, "target", 500, killPoints: 100, matchedPrism: PrismKind.Groundwave), "MATCH!  +600"),
                (new GardenEvent(Cue.Power, run.Torso, "green-power"), "MAX POWER!"),
                (new GardenEvent(Cue.Power, run.Torso, "Groundwave", prismLevel: GardenTuning.ChargeCap), "FULL CHARGE!")
            };
            foreach (var (cue, expected) in cases)
            {
                menu.Flight();
                menu.Read(run);
                menu.Notify("Keep this notice");
                menu.Feedback(cue, run);
                yield return null;
                var reward = labels.Single(t => t.enabled);
                Assert.That(reward.text, Is.EqualTo(expected));
                Assert.That(reward.cachedTextGenerator.lineCount, Is.EqualTo(1));
                Assert.That(reward.GetComponentInChildren<RawImage>().enabled, Is.EqualTo(cue.RecordNumber == 2));
                Assert.That(Label("notice").text, Is.EqualTo("Keep this notice"));
                if (cue.MatchedPrism.HasValue) Assert.That(reward.color, Is.EqualTo(Color.cyan));
                yield return new WaitForSecondsRealtime(.16f);
                SaveFrame("Reward-" + cue.Source + cue.RecordNumber);
            }
            menu.Flight();
            menu.Feedback(new GardenEvent(Cue.Power, run.Torso, "Groundwave", prismLevel: GardenTuning.ChargeCap, atCap: true), run);
            Assert.That(labels.Any(t => t.enabled), Is.False);
        }

        /// <summary>Upper-edge rewards clear the actor and leave room for the initial pop at either HUD scale.</summary>
        [UnityTest]
        public IEnumerator RewardsClearUpperFlightLane()
        {
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var run = new GardenEncounter(new GardenStageData(), StageEntry.Starter);
            var labels = canvas.GetComponentsInChildren<Text>(true).Where(t => t.name == "Reward").ToArray();
            foreach (var (height, scale) in new[] { (800, 100), (720, 115) })
            {
                menu.Layout(1280, height);
                menu.ScaleHud(scale);
                foreach (int x in new[] { 80, 510, 1200 })
                {
                    var point = new System.Numerics.Vector2(x, 120);
                    foreach (var cue in new[]
                    {
                        new GardenEvent(Cue.Record, point, "lp", 500, recordNumber: 1),
                        new GardenEvent(Cue.Rescue, point, "cream"),
                        new GardenEvent(Cue.Power, point, "green-power"),
                        new GardenEvent(Cue.Power, point, "Sunburst", prismLevel: 1),
                        new GardenEvent(Cue.Power, point, "Groundwave", prismLevel: GardenTuning.ChargeCap),
                        new GardenEvent(Cue.Burst, point, "match", 500, matchedPrism: PrismKind.StarLance),
                        new GardenEvent(Cue.Burst, point, "large", killPoints: 2500),
                        new GardenEvent(Cue.Burst, point, "mid", midBoss: true, killPoints: 1500),
                        new GardenEvent(Cue.Burst, point, "boss", boss: true, killPoints: 5000)
                    })
                    {
                        menu.Flight();
                        menu.Feedback(cue, run);
                        var label = labels.Single(t => t.enabled);
                        var center = label.rectTransform.anchoredPosition * (scale / 100f);
                        Assert.That(Mathf.Abs(center.x + 640 - x), Is.GreaterThan(210), cue.Source);
                        Assert.That(Mathf.Abs(center.x), Is.LessThanOrEqualTo(410), cue.Source);
                        Assert.That(center.y, Is.LessThan(360 - point.Y - 46), cue.Source);
                        Assert.That(Label("notice").text, Is.Empty);
                    }
                }
                yield return null;
            }
        }

        /// <summary>Render the expanding Glam Rock Sunburst with the shield cel from the shared attack sheet.</summary>
        [UnityTest]
        public IEnumerator SunburstUsesTheAlbumShield()
        {
            yield return Choose("Play");
            yield return ConfirmCampaign(false);
            var run = (GardenEncounter)Game.GetComponent<GardenGame>().FlightWorld;
            run.SetPreviewLoadout(1, PrismKind.Sunburst, GardenTuning.ChargeCap, 0);
            yield return Tap(false, Key.C, GamepadButton.North);
            var pulse = Game.GetComponentsInChildren<SpriteRenderer>().Single(mark => mark.name == "Sunburst radius");
            Assert.That(pulse.enabled, Is.True);
            Assert.That(pulse.sprite.texture, Is.EqualTo(Resources.FindObjectsOfTypeAll<ShortGardenArt>().Single().attacks));
            Assert.That(pulse.sprite.rect, Is.EqualTo(new Rect(6 * 64, 64, 64, 64)));
            Assert.That(pulse.bounds.size.x, Is.Positive);
        }

        /// <summary>Checks that the five scenery depths tile seamlessly and move faster nearer the camera.</summary>
        [UnityTest]
        public IEnumerator LayeredSceneryTracksFlight()
        {
            yield return Choose("Play");
            yield return ConfirmCampaign(false);
            var stage = Resources.FindObjectsOfTypeAll<CampaignStage>().First(s => s.stageId == "midnight-garden");
            var art = stage.scenery;
            var sprites = new[] { art.skyDetails, art.skyline, art.foreground, art.overhead, art.nearEdge };
            var marks = Game.GetComponentsInChildren<SpriteRenderer>();
            var sky = marks.Single(m => m.sprite == art.sky);
            var panel = marks.First(m => m.enabled && m.sprite == art.panoramas[0].panels[0]);
            Assert.That(art.gardenMotion, Is.Not.Null);
            Assert.That(art.gardenMotion.isSupported, Is.True);
            Assert.That(sky.sharedMaterial.shader, Is.EqualTo(art.gardenMotion));
            Assert.That(panel.sharedMaterial.shader, Is.EqualTo(art.gardenMotion));
            Assert.That(marks.Where(m => m.sprite == art.foreground).All(m => m.sharedMaterial == panel.sharedMaterial));
            Assert.That(sky.sharedMaterial.GetFloat("_Moon"), Is.EqualTo(1));
            Assert.That(panel.sharedMaterial.GetFloat("_Moon"), Is.Zero);
            float seconds = sky.sharedMaterial.GetFloat("_GardenSeconds");
            var left = new List<Transform>();
            foreach (var sprite in sprites)
            {
                Assert.That(sprite, Is.Not.Null);
                var tiles = marks.Where(m => m.sprite == sprite).OrderBy(m => m.transform.localPosition.x).ToArray();
                Assert.That(tiles.Length, Is.EqualTo(2), sprite.name);
                Assert.That(tiles[1].bounds.min.x, Is.EqualTo(tiles[0].bounds.max.x).Within(.001f), sprite.name);
                left.Add(tiles[0].transform);
            }
            var start = left.Select(t => t.localPosition.x).ToArray();
            var host = Game.GetComponent<GardenGame>();
            int tick = host.FlightTick.Value;
            while (host.FlightTick < tick + 12) yield return null;
            Assert.That(sky.sharedMaterial.GetFloat("_GardenSeconds"), Is.GreaterThan(seconds));
            Assert.That(panel.sharedMaterial.GetFloat("_GardenSeconds"), Is.EqualTo(sky.sharedMaterial.GetFloat("_GardenSeconds")));
            float previous = 0;
            for (int i = 0; i < left.Count; i++)
            {
                float distance = start[i] - left[i].localPosition.x;
                Assert.That(distance, Is.GreaterThan(previous), sprites[i].name);
                previous = distance;
            }
        }

        /// <summary>Checks the temporary red hit, then a second bolt that scatters petals and clears the sprite layers.</summary>
        [UnityTest]
        public IEnumerator FirstHitTurnsEnemyRed()
        {
            if (!Application.isEditor) Screen.SetResolution(1280, 800, FullScreenMode.Windowed);
            yield return Choose("Play");
            yield return ConfirmCampaign(false);
            var game = Game.GetComponent<GardenGame>();
            float previous = Time.captureDeltaTime;
            try
            {
                Time.captureFramerate = GardenTuning.Hz;
                while (game.FlightTick < 65) yield return null;
                var flower = Game.transform.Find("Midnight Garden/PetalPunk").GetComponent<SpriteRenderer>();
                var idle = flower.sprite;
                while (game.FlightTick < 71) yield return null;
                Assert.That(flower.sprite, Is.Not.SameAs(idle), "Petals should turn before the first hit.");
                Vector3 size = flower.transform.localScale;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Z));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                while (game.FlightTick < 140 && flower.color == Color.white) yield return null;
                Assert.That(flower.color.g, Is.LessThan(.4f));
                Assert.That(flower.transform.localScale, Is.EqualTo(size), "Recoil keeps the Petal Punk's silhouette.");
                Assert.That(Quaternion.Angle(flower.transform.localRotation, Quaternion.identity), Is.GreaterThan(1));
                if (!Application.isBatchMode) SaveFrame("Garden-recoil");
                int recovery = game.FlightTick.Value + 15;
                while (game.FlightTick < recovery) yield return null;
                Assert.That(flower.transform.localScale, Is.EqualTo(size));
                Assert.That(flower.color, Is.EqualTo(Color.white));
                if (!Application.isBatchMode) SaveFrame("Garden-restored");

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Z));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                while (game.FlightTick < 205 && flower) yield return null;
                Assert.That(flower == null, Is.True);
                int explosion = game.FlightTick.Value;
                while (game.FlightTick < explosion + 5) yield return null;
                var layers = Game.GetComponentsInChildren<SpriteRenderer>().Where(s => s.name == "Combat FX").ToArray();
                var ring = layers.Single(s => s.enabled && s.sprite.name == "Aftershock");
                Assert.That(ring.bounds.size.x, Is.GreaterThan(1.2f));
                var petals = layers.Where(s => s.enabled && s.sprite.name == "Petal").ToArray();
                Assert.That(petals.Length, Is.GreaterThanOrEqualTo(5));
                float spread = petals.Max(s => s.transform.localPosition.x) - petals.Min(s => s.transform.localPosition.x);
                if (!Application.isBatchMode) SaveFrame("Garden-impact");
                while (game.FlightTick < explosion + 14) yield return null;
                petals = layers.Where(s => s.enabled && s.sprite.name == "Petal").ToArray();
                Assert.That(petals.Max(s => s.transform.localPosition.x) - petals.Min(s => s.transform.localPosition.x),
                    Is.GreaterThan(spread));
                if (!Application.isBatchMode) SaveFrame("Garden-scatter");
                while (game.FlightTick < explosion + 33) yield return null;
                Assert.That(layers.Any(s => s.enabled && s.sprite.name == "Petal"), Is.False);
            }
            finally
            {
                Time.captureDeltaTime = previous;
            }
        }

        /// <summary>Checks the opening music formations and the distinct silhouettes of incoming shots.</summary>
        [UnityTest]
        public IEnumerator GardenMusicPatrolsUseTheirOwnArt()
        {
            if (!Application.isEditor) Screen.SetResolution(1280, 800, FullScreenMode.Windowed);
            yield return Choose("Play");
            yield return ConfirmCampaign(false);
            var game = Game.GetComponent<GardenGame>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Z, Key.X));
            var widths = new List<float>();
            foreach (var (arrival, actor, sprite) in new[]
            {
                (215, GardenPatrol.Skate, "SunSkate"), (367, GardenPatrol.Bell, "BellBloom"),
                (432, GardenPatrol.Tape, "TapeWasp"), (442, "FlarePod", "FlarePod"),
                (472, "Seed", "FlareSeed"), (510, "Seed", "Ricochet"),
                (563, GardenPatrol.Enemy, "LanternMidge"), (720, "Seed", "Comet"),
                (825, "RibbonWorm", "RibbonWorm"), (860, GardenPatrol.Vinyl, "VinylFly"), (902, "Seed", "Ripple")
            })
            {
                while (game.FlightTick < arrival) yield return null;
                var marks = Game.transform.Find("Midnight Garden").GetComponentsInChildren<SpriteRenderer>();
                var matches = marks.Where(m => m.enabled && m.name == actor && m.sprite.name == sprite).ToArray();
                Assert.That(matches, Is.Not.Empty, sprite);
                if (actor == "RibbonWorm")
                    Assert.That(marks.Count(m => m.enabled && m.sprite && m.sprite.texture == matches[0].sprite.texture &&
                        m.sprite.rect.x < 3 * m.sprite.rect.width), Is.EqualTo(10));
                if (actor == "FlarePod")
                    Assert.That(marks.Count(m => m.enabled && m.sprite && m.sprite.name == "FlareSeed" && m.name == "Combat FX"),
                        Is.EqualTo(3), "Three seeds should appear inside the charging pod.");
                if (sprite == "FlareSeed")
                    Assert.That(matches.Length, Is.EqualTo(3), "The pod should launch the same three seeds it displayed.");
                if (actor != "Seed" && actor != "FlarePod" && actor != "RibbonWorm")
                {
                    Assert.That(matches[0].sprite.texture.name, Is.EqualTo("EnemyPoses"), sprite);
                    var scale = matches[0].transform.localScale;
                    Assert.That(matches.All(m => m.transform.localScale == scale), Is.True, sprite);
                    widths.Add(matches[0].sprite.bounds.size.x * scale.x);
                }
                if (actor == GardenPatrol.Skate)
                    Assert.That(matches.Select(m => m.sprite.rect.x).Distinct().Count(), Is.GreaterThan(1),
                        "Staggered arrivals should be at different points in their wingbeats.");
                if (!Application.isBatchMode) SaveFrame("Garden-" + sprite);
            }
            Assert.That(widths.Max(), Is.GreaterThan(widths.Min() * 1.5f), "Garden flyer size range");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        /// <summary>Practice retains the last-heart burst, timed defeat message and keyboard return home.</summary>
        [UnityTest]
        public IEnumerator KeyboardDefeatReturnsThroughStats()
        {
            if (!Application.isEditor) Screen.SetResolution(1280, 800, FullScreenMode.Windowed);
            new EasySavePracticeStore(profile).Unlock("midnight-garden");
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return Choose("Practice");
            yield return Choose("Midnight Garden");
            yield return Tap(false, Key.Enter, GamepadButton.South);
            yield return Choose("Normal");
            var game = Game.GetComponent<GardenGame>();
            while (game.FlightTick is int tick)
            {
                Assert.That(tick, Is.LessThan(3600));
                yield return null;
            }
            var pilot = Game.transform.Find("Midnight Garden/Space Girl").gameObject;
            var title = Label("title");
            var stats = Label("levelStats");
            float deadline = Time.realtimeSinceStartup + 6;
            while (pilot.activeSelf && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(pilot.activeSelf, Is.False);
            Assert.That(((Vector2)pilot.transform.parent.localPosition).magnitude, Is.GreaterThan(.05f));
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(title.isActiveAndEnabled, Is.False);
            Assert.That(Game.GetComponentsInChildren<SpriteRenderer>().Any(s =>
                s.enabled && s.name == "Combat FX" && s.sprite.name == "Nova"), Is.True);
            SaveFrame("Pilot-burst");
            while (!title.isActiveAndEnabled && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(title.text, Is.EqualTo("DEFEATED"));
            Assert.That((Vector2)pilot.transform.parent.localPosition, Is.EqualTo(Vector2.zero));
            Assert.That(stats.isActiveAndEnabled, Is.False);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.Null);
            yield return Tap(true, Key.Enter, GamepadButton.South);
            Assert.That(title.text, Is.EqualTo("DEFEATED"));
            SaveFrame("Defeated");
            while (!stats.isActiveAndEnabled && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(stats.isActiveAndEnabled, Is.True);
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text, Is.EqualTo("Main Menu"));
            SaveFrame("Defeat-stats");
            Assert.That(Label("levelStats").text.Split('\n')[4], Is.EqualTo("3"));
            Assert.That(Label("campaignStats").isActiveAndEnabled, Is.False);
            Assert.That(canvas.GetComponentInChildren<CampaignFailure>(), Is.Null);
            yield return Tap(false, Key.Enter, GamepadButton.South);
            Assert.That(Label("title").text, Is.EqualTo("Space Girl"));
            Assert.That(pilot.activeSelf, Is.True);
            Assert.That(Label("levelStats").isActiveAndEnabled, Is.False);
            Assert.That(slot.Current, Is.Null);
        }

        /// <summary>Checks that one fresh press opens the frozen stats with Main Menu selected.</summary>
        private IEnumerator ViewEndStats(string outcome, bool pad = true)
        {
            // The controller's Fire button also submits menu choices.
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            yield return null;
            yield return null;
            Assert.That(Label("title").text, Is.EqualTo(outcome));
            Assert.That(Label("levelStats").isActiveAndEnabled, Is.False);
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text, Is.EqualTo("View Stats"));
            SaveFrame(outcome);
            yield return null;
            yield return Tap(pad, Key.Enter, GamepadButton.South);
            Assert.That(Label("levelStats").isActiveAndEnabled, Is.True);
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text, Is.EqualTo("Main Menu"));
        }

        /// <summary>Resume Saturn from Boot and render the approach, all three forks and both bosses.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator SaturnFromStardustToAscendant() =>
            FlyLateStage("saturn-disco", "LEVEL 8 · SATURN’S ROLLER DISCO", "Saturn",
                new[] { 382, 1130, 2490, 4230, 6630, 6820, 8110, 8310, 8570, 9520, 10800, 13120, 14660, 14785 });

        /// <summary>Resume at the factory and render the pressing line, conveyor and both boss fights.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator SunFactoryFromDayShiftToLadySol() =>
            FlyLateStage("sun-factory", "LEVEL 9 · THE SUN FACTORY", "Factory",
                new[] { 380, 473, 703, 950, 1090, 1512, 1546, 1640, 2905, 3650, 4630, 5460, 7383, 8750, 9760, 10475, 11690, 12500, 14615, 14650, 14678, 14721, 14798, 14874, 14910, 14951 });

        /// <summary>Read the authored route or its copy packaged with the test player.</summary>
        private static FlightReplay CampaignReplay()
        {
            string path = Application.isEditor ? "Tools/Playtests/Campaign.json" :
                Path.Combine(Application.streamingAssetsPath, "Campaign.json");
            return JsonUtility.FromJson<FlightReplay>(File.ReadAllText(path));
        }

        /// <summary>Carry each cleared stage's exit kit into the next replay.</summary>
        private static StageEntry ReplayEntrance(FlightReplay replay, IEnumerable<string> stagesToClear)
        {
            var stages = Resources.FindObjectsOfTypeAll<CampaignStage>();
            var entry = StageEntry.Starter;
            foreach (string id in stagesToClear)
            {
                var lead = new GardenEncounter(stages.Single(s => s.stageId == id).Load(), entry);
                var controls = replay.Open(id);
                while (lead.Tick < 20000 && lead.Hearts > 0 && !lead.Cleared) lead.Step(controls);
                Assert.That(lead.Cleared, Is.True, id);
                entry = lead.Result.Exit;
            }
            return entry;
        }

        /// <summary>Advance the simulation and hold the same controls while the camera renders the requested frame.</summary>
        private IEnumerator RenderReplayFrame(GardenEncounter world, IFlightInput pilot, GardenMenu menu, int frame)
        {
            while (world.Tick < frame && world.Hearts > 0 && !world.Cleared)
            {
                world.Step(pilot);
                foreach (var evt in world.Events)
                    if (evt.Cue is Cue.Section or Cue.MidBossEnter or Cue.BossEnter)
                        menu.Feedback(evt, world);
            }
            var cmd = pilot.ReadTick(world.Tick);
            var pad = new GamepadState { leftStick = new Vector2(cmd.Movement.X, -cmd.Movement.Y) };
            if (cmd.Fire) pad = pad.WithButton(GamepadButton.South);
            if (cmd.Bomb) pad = pad.WithButton(GamepadButton.West);
            InputSystem.QueueStateEvent(gamepad, pad);
            yield return null;
            yield return null;
            Assert.That(world.Tick, Is.GreaterThanOrEqualTo(frame));
        }

        /// <summary>Carry the recorded loadout into Continue and inspect frames during stable controller inputs.</summary>
        private IEnumerator FlyLateStage(string stageId, string title, string prefix, int[] frames)
        {
            var replay = CampaignReplay();
            var entry = ReplayEntrance(replay, replay.stages.TakeWhile(track => track.stageId != stageId).Select(track => track.stageId));
            slot.Current = entry.Checkpoint(stageId);
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            float previous = Time.captureDeltaTime;
            try
            {
                Time.captureFramerate = GardenTuning.Hz;
                yield return PadChoose("Continue");
                Assert.That(Label("stage-name").text, Is.EqualTo(title));
                var game = Game.GetComponent<GardenGame>();
                var menu = Object.FindAnyObjectByType<GardenMenu>();
                var world = (GardenEncounter)game.FlightWorld;
                var pilot = replay.Open(stageId);
                Assert.That(world.Tick, Is.LessThan(22));
                // Render during steady input so the pad handoff cannot extend a short dodge.
                foreach (int frame in frames)
                {
                    yield return RenderReplayFrame(world, pilot, menu, frame);
                    if (frame == 382)
                    {
                        var marks = Game.GetComponentsInChildren<SpriteRenderer>().Where(mark => mark.enabled && mark.sprite);
                        Assert.That(marks.Any(mark => mark.sprite.texture.name == "Stardust"), Is.True);
                        var beams = marks.Where(mark => mark.sprite.texture.name == "MirrorTurn" &&
                            mark.color.a is > 0 and < .5f).Select(mark => mark.sortingOrder);
                        Assert.That(beams.Distinct(), Is.EquivalentTo(new[] { -13, -15 }));
                    }
                    if (frame is 8110 or 9520 or 10800)
                        Assert.That(world.Islands.Any(island => island.Prop == "divider"), Is.True);
                    if (frame == 703 || frame == 8750)
                    {
                        var sheets = Game.GetComponentsInChildren<SpriteRenderer>()
                            .Where(mark => mark.enabled && mark.sprite).Select(mark => mark.sprite.texture.name);
                        Assert.That(sheets, Does.Contain("ShiftCrew"));
                        Assert.That(sheets, Does.Contain(frame == 703 ? "Machinery" : "Conveyor"));
                    }
                    if (frame is 14721 or 14910)
                    {
                        var pattern = frame == 14721 ? SeedPattern.Kiss : SeedPattern.Heart;
                        Assert.That(world.Shots.Count(shot => shot.Pattern == pattern), Is.EqualTo(frame == 14721 ? 1 : 18));
                        var marks = Game.GetComponentsInChildren<SpriteRenderer>().Where(mark =>
                            mark.enabled && mark.sprite && mark.sprite.texture.name == "SolarLight");
                        Assert.That(marks.Any(mark => mark.sortingOrder == 32), Is.True);
                        Assert.That(marks.Any(mark => mark.sortingOrder == -13), Is.True);
                    }
                    var file = Path.Combine(Application.temporaryCachePath, $"{prefix}-{frame}.png");
                    Assert.That(CaptureOffscreen(file), Is.EqualTo((1280, 800)));
                    TestContext.WriteLine(file);
                }
                Assert.That(world.BossHealth, Is.Positive);
            }
            finally { Time.captureDeltaTime = previous; }
        }

        /// <summary>Resume the race from Boot and check the five sections, both bosses and the imported racers.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator BalloonRaceFromStartingLineToBaron()
        {
            var replay = CampaignReplay();
            var entry = ReplayEntrance(replay, new[] { "midnight-garden", "chrome-canyon" });
            slot.Current = entry.Checkpoint("balloon-race");
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            float previous = Time.captureDeltaTime;
            try
            {
                Time.captureFramerate = GardenTuning.Hz;
                yield return PadChoose("Continue");
                Assert.That(Label("stage-name").text, Is.EqualTo("LEVEL 3 · THE GREAT BALLOON RACE"));
                var game = Game.GetComponent<GardenGame>();
                var menu = Object.FindAnyObjectByType<GardenMenu>();
                var world = (GardenEncounter)game.FlightWorld;
                var pilot = replay.Open("balloon-race");
                // The menu releases the pad before the first recorded shot.
                Assert.That(world.Tick, Is.LessThan(28));
                var sections = new HashSet<string>();
                foreach (int frame in new[] { 344, 810, 2280, 3100, 3380, 4480, 5230, 6580, 8200, 8270, 8980, 10100, 11730, 12400, 13470 })
                {
                    yield return RenderReplayFrame(world, pilot, menu, frame);
                    sections.Add(world.Section.Id);
                    if (frame == 6580 || frame == 13470)
                    {
                        Assert.That(world.BossHealth, Is.Positive);
                        int faces = game.GetComponentsInChildren<SpriteRenderer>().Count(mark =>
                            mark.enabled && mark.sprite && mark.sprite.name.StartsWith("Baron-"));
                        Assert.That(faces, Is.EqualTo(frame == 6580 ? 0 : 1));
                    }
                    if (frame == 344)
                        Assert.That(Game.GetComponentsInChildren<SpriteRenderer>().Any(mark =>
                            mark.enabled && mark.sprite && mark.sprite.texture.name == "Racers"), Is.True);
                    var file = Path.Combine(Application.temporaryCachePath, $"BalloonRace-{frame}.png");
                    Assert.That(CaptureOffscreen(file), Is.EqualTo((1280, 800)));
                    TestContext.WriteLine(file);
                }
                Assert.That(sections.Count, Is.EqualTo(5));
            }
            finally { Time.captureDeltaTime = previous; }
        }

        /// <summary>Checks the Ocean swim and reef rows, lightning shots and pearl fans through Boot.</summary>
        [UnityTest, Timeout(360000)]
        public IEnumerator OceanSchoolsAndElectricEels()
        {
            slot.Current = StageEntry.Practice(2, PrismKind.StarLance).Checkpoint("sky-ocean");
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return PadChoose("Continue");
            var stage = Resources.FindObjectsOfTypeAll<CampaignStage>().Single(s => s.stageId == "sky-ocean");
            var art = stage.scenery;
            var rows = art.enemyRows.Select(row => row.enemy).ToArray();
            var seen = new HashSet<string>();
            bool spark = false, pearl = false;
            var world = Game.transform.Find("Midnight Garden");
            var track = CampaignReplay().stages.Single(s => s.stageId == stage.stageId);
            var game = Game.GetComponent<GardenGame>();
            var flight = FlyWithGamepad(game, track, false);
            float previousInterval = Time.captureDeltaTime;
            try
            {
                Time.captureFramerate = GardenTuning.Hz;
                while (flight.MoveNext())
                {
                    if (game.FlightTick % 30 == 0)
                        foreach (var mark in world.GetComponentsInChildren<SpriteRenderer>())
                        {
                            if (!mark.enabled || !mark.sprite) continue;
                            if (mark.name == "Seed" && mark.sprite == art.electricSpark) spark = true;
                            if (mark.name == "Seed" && mark.sprite == art.pearl) pearl = true;
                            if (mark.sprite.texture != art.enemyPoses || !seen.Add(mark.name)) continue;
                            int row = (int)((art.enemyPoses.height - mark.sprite.rect.center.y) / (art.enemyPoses.width / 12));
                            Assert.That(rows[row], Is.EqualTo(mark.name));
                        }
                    yield return flight.Current;
                }
            }
            finally { Time.captureDeltaTime = previousInterval; }
            Assert.That(seen, Is.EquivalentTo(rows));
            Assert.That(spark, Is.True);
            Assert.That(pearl, Is.True);
            Assert.That(slot.Current.stageId, Is.EqualTo("electric-city"));
        }

        /// <summary>Checks the friendly beam, battery warning, live strip and harmless fragments through Boot.</summary>
        [UnityTest]
        public IEnumerator ChromeCutterTelegraphsBeforeFiring()
        {
            if (!Application.isEditor) Screen.SetResolution(1280, 800, FullScreenMode.Windowed);
            slot.Current = StageEntry.Practice(3, PrismKind.StarLance).Checkpoint("chrome-canyon");
            slot.Current.heroine = nameof(Heroine.SpaceRacer);
            slot.Current.kittens = 3;
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return PadChoose("Continue");
            var host = Game.GetComponent<GardenGame>();
            var world = Game.transform.Find("Midnight Garden");
            var kittens = world.GetComponentsInChildren<SpriteRenderer>().Where(m => m.name == "Rescued kitten").ToArray();
            Assert.That(kittens.Length, Is.EqualTo(3));
            int poseDeadline = host.FlightTick.Value + 8 * (GardenTuning.Hz / 12);
            var firstPoses = kittens.Select(m => m.sprite).ToArray();
            Assert.That(firstPoses.All(s => s.texture.name == "SpaceKittens"), Is.True);
            Assert.That(firstPoses.Select(s => s.rect.y), Is.EqualTo(new[] { 192f, 96f, 0f }));
            if (!Application.isBatchMode) SaveFrame("Three-kittens");
            var band = world.Find("Marked rail lane").GetComponent<SpriteRenderer>();
            var core = world.Find("Railgun center").GetComponent<SpriteRenderer>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Z, Key.C));
            var animated = new HashSet<SpriteRenderer>();
            bool beam = false, warning = false, live = false, decay = false;
            bool climbed = false, dived = false;
            while (host.FlightTick is int tick && tick < 1400 && !decay)
            {
                // Pass the kite formation high, then duck under the ledge guard without bombing the cutter.
                if (!climbed && tick >= 500)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Z, Key.UpArrow));
                    climbed = true;
                }
                if (!dived && tick >= 800)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Z, Key.DownArrow));
                    dived = true;
                }
                yield return null;
                if (tick < poseDeadline)
                    for (int index = 0; index < kittens.Length; index++)
                        if (kittens[index].sprite != firstPoses[index]) animated.Add(kittens[index]);
                if (!beam && tick >= 24)
                {
                    var laser = world.Find("Prism effect").GetComponent<SpriteRenderer>();
                    Assert.That(laser.enabled, Is.True);
                    Assert.That(laser.sprite.texture.name, Is.EqualTo("Attacks"));
                    Assert.That(laser.sprite.rect, Is.EqualTo(new Rect(11 * 64, 64, 64, 64)));
                    Assert.That(world.Find("Kitten bolt"), Is.Not.Null);
                    if (!Application.isBatchMode) SaveFrame("Laser-Line");
                    beam = true;
                }
                if (!warning && core.enabled && core.sprite.name == "Warning")
                {
                    if (!Application.isBatchMode) SaveFrame("Cutter-warning");
                    warning = true;
                }
                if (!live && band.enabled && band.sprite.name == "Rail")
                {
                    Assert.That(warning, Is.True);
                    Assert.That(Mathf.Abs(band.transform.right.y), Is.GreaterThan(.02f));
                    Assert.That(core.transform.rotation, Is.EqualTo(band.transform.rotation));
                    float thickness = band.sprite.bounds.size.y * band.transform.lossyScale.y * 100;
                    Assert.That(thickness, Is.EqualTo(2 * GardenTuning.RailHalfHeight).Within(.1f));
                    if (!Application.isBatchMode) SaveFrame("Cutter-live");
                    live = true;
                }
                if (live && !band.enabled)
                {
                    decay = world.GetComponentsInChildren<SpriteRenderer>().Any(m => m.enabled && m.sprite && m.sprite.name == "Decay");
                    if (!Application.isBatchMode) SaveFrame("Cutter-decay");
                }
            }
            Assert.That(animated.Count, Is.EqualTo(kittens.Length), "Expected each kitten to move within one pose cycle.");
            Assert.That(beam && warning && live && decay, Is.True);
        }

        /// <summary>Flies the campaign by gamepad, reloads the Prism checkpoint, and checks the final clear and Practice kit.</summary>
        [UnityTest, Timeout(3300000)]
        public IEnumerator GamepadFliesCampaignAcrossSavedPrismEntrance()
        {
            if (!Application.isEditor) Screen.SetResolution(1280, 800, FullScreenMode.Windowed);
            campaignStore = new EasySaveRunStore(profile);
            Game.GetComponent<GardenGame>().SaveStore = campaignStore;
            var tracks = CampaignReplay().stages;
            string[] names = { "Midnight Garden", "Chrome Canyon", "The Great Balloon Race", "The Sky Is an Ocean", "The Electric City", "Pinball Paradise", "The Haunted Drive-In", "Saturn’s Roller Disco", "The Sun Factory", "Inside the Prism" };
            var reached = new List<string>();
            string[] previousHud = null;
            for (int index = 0; index < tracks.Length; index++)
            {
                var track = tracks[index];
                bool final = index == tracks.Length - 1;
                if (final)
                {
                    yield return SceneManager.UnloadSceneAsync(boot);
                    yield return LoadBoot();
                }
                var game = Game.GetComponent<GardenGame>();
                string button = index == 0 ? "Play" : final ? "Continue" : "Next Level";
                Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text, Is.EqualTo(button));
                if (index == 0)
                {
                    yield return PadChoose(button);
                    yield return ConfirmCampaign(true);
                }
                else
                {
                    // Release Submit before flight enables Fire. Two routes shoot on tick zero.
                    InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.South));
                    InputSystem.QueueStateEvent(gamepad, new GamepadState());
                    yield return null;
                    Assert.That(game.FlightTick, Is.Zero, track.stageId);
                }
                Assert.That(Label("stage-name").text, Is.EqualTo($"LEVEL {index + 1} · {names[index].ToUpperInvariant()}"));
                var pilot = Game.transform.Find("Midnight Garden/Space Girl/Drawn heroine").GetComponent<SpriteRenderer>();
                Assert.That(pilot.sprite.name, Does.StartWith("GlamRock-"));
                if (previousHud != null) Assert.That(FlightCounters(), Is.EqualTo(previousHud));
                SaveFrame(track.stageId);
                var encounter = (GardenEncounter)game.FlightWorld;
                yield return FlyWithGamepad(game, track, track.stageId == "chrome-canyon");
                Assert.That(encounter.Cleared, Is.True, $"{track.stageId} stopped at tick {encounter.Tick}");
                if (final)
                {
                    Assert.That(canvas.GetComponentInChildren<CampaignEnding>(), Is.Not.Null);
                    InputSystem.QueueStateEvent(gamepad, new GamepadState());
                    yield return null;
                    yield return Tap(true, Key.None, GamepadButton.South);
                    yield return ViewEndStats("Victory");
                }
                Assert.That(Label("title").text, Is.EqualTo(names[index]));
                Assert.That(Label("kicker").text, Is.EqualTo(final ? "CAMPAIGN CLEAR" : "LEVEL CLEAR"));
                var levelRows = Label("levelStats").text.Split('\n');
                var campaignRows = Label("campaignStats").text.Split('\n');
                Assert.That(Label("campaignStats").isActiveAndEnabled, Is.True);
                Assert.That(campaignRows.Length, Is.EqualTo(8));
                Assert.That(levelRows[6], Does.Contain("%"));
                if (index == 0)
                {
                    Assert.That(campaignRows.Skip(1), Is.EqualTo(levelRows.Skip(1)));
                    Assert.That(Label("hint").text, Does.Contain("First Light unlocked"));
                }
                else Assert.That(campaignRows[1], Is.Not.EqualTo(levelRows[1]));
                Assert.That(campaignStore.Load()?.stageId, Is.EqualTo(final ? null : tracks[index + 1].stageId));
                reached.Add(track.stageId);
                Assert.That(new EasySavePracticeStore(profile).Load(), Is.EquivalentTo(reached));
                SaveFrame(track.stageId + "-stats");
                previousHud = FlightCounters();
                InputSystem.QueueStateEvent(gamepad, new GamepadState());
                yield return null;
                yield return null;
            }
            yield return PadChoose("Main Menu");
            Assert.That(Label("title").text, Is.EqualTo("Space Girl"));
            Assert.That(Label("levelStats").isActiveAndEnabled, Is.False);
            yield return PadChoose("Practice");
            yield return PadChoose("Inside the Prism");
            yield return Tap(true, Key.Enter, GamepadButton.South);
            yield return PadChoose("Normal");
            Assert.That(Label("stage-name").text, Is.EqualTo("PRACTICE · NORMAL · INSIDE THE PRISM"));
            Assert.That(Label("prism").text, Does.Contain("StarLance Lv 1"));
            Assert.That(Label("score").text, Does.Contain("000000"));
            var ledger = ((ICampaignProgressStore)campaignStore).LoadLedger();
            Assert.That(ledger.clears.Select(clear => clear.stageId), Is.EqualTo(tracks.Select(track => track.stageId)));
            Assert.That(ledger.clears.Select(clear => clear.runId).Distinct().Count(), Is.EqualTo(1));
            Assert.That(ledger.clears.All(clear => clear.hasWeaponAccuracy && clear.accuracy.IsValid()), Is.True);
            Assert.That(ledger.unlocked, Is.SupersetOf(new[] { CampaignClearLedger.FirstLight,
                CampaignClearLedger.HighTide, CampaignClearLedger.Campaign, CampaignClearLedger.OneCredit }));
            Assert.That(ledger.Leaders("Normal").Single().totalScore, Is.EqualTo(ledger.clears.Sum(c => c.score)));
        }

        /// <summary>Reads the exact HUD values that must survive a stage change or a disk checkpoint.</summary>
        private string[] FlightCounters() => new[]
        {
            Label("score").text, Label("prism").text, FilledSlots(Label("hearts")).ToString(),
            FilledSlots(Label("power")).ToString(), FilledSlots(Label("kittens")).ToString()
        };

        /// <summary>Queues real gamepad states through the gameplay action map and verifies the rendered Canyon cues.</summary>
        private IEnumerator FlyWithGamepad(GardenGame game, FlightReplay.Track track, bool canyon, int stopAt = int.MaxValue)
        {
            int sync = QualitySettings.vSyncCount;
            float interval = Time.captureDeltaTime;
            try
            {
                // Queue precisely one controller sample per tick, independent of the batch display's refresh rate.
                if (Application.isBatchMode) QualitySettings.vSyncCount = 0;
                Time.captureFramerate = GardenTuning.Hz;
                var flight = PlayTrack(game, track, canyon, stopAt);
                while (flight.MoveNext()) yield return flight.Current;
            }
            finally
            {
                Time.captureDeltaTime = interval;
                if (Application.isBatchMode) QualitySettings.vSyncCount = sync;
            }
        }

        /// <summary>Check the authored route and its visible cues in a deterministic frame loop.</summary>
        private IEnumerator PlayTrack(GardenGame game, FlightReplay.Track track, bool canyon, int stopAt)
        {
            bool ocean = track.stageId == "sky-ocean";
            bool city = track.stageId == "electric-city";
            var notice = city || ocean || canyon ? Label("notice") : null;
            var rewards = city ? canvas.GetComponentsInChildren<Text>().Where(t => t.name == "Reward").ToArray() : null;
            var rail = game.transform.Find("Midnight Garden/Railgun center").GetComponent<SpriteRenderer>();
            var camera = game.GetComponent<Camera>();
            Vector3? viaduct = null, shaft = null, foundry = null, arena = null;
            IFlowerView lockedWarden = null;
            float lockedY = 0;
            long hitsAtLock = 0;
            bool released = false, dodged = false, rescued = false, sawPatrol = false;
            bool firstRailTell = false, armedRailTell = false;
            int index = -1, gardenCapture = 0, canyonCapture = 0;
            int[] canyonTicks = { 352, 480, 612, 860, 1010, 1260, 2490, 2550, 2685, 2725, 5560, 9400, 13090 };
            int[] sectionTicks = { 600, 3800, 7100, 10800, 13150, 14100, 14700, 14930, 15150 };
            while (game.FlightTick is int tick && tick < stopAt)
            {
                Assert.That(tick, Is.LessThan(20000), track.stageId);
                bool release = false;
                while (index + 1 < track.commands.Length && track.commands[index + 1].tick <= tick)
                    release |= track.commands[++index].release;
                var state = new GamepadState();
                if (index >= 0)
                {
                    var cmd = track.commands[index];
                    state.leftStick = new Vector2(cmd.x, -cmd.y);
                    if (cmd.fire) state = state.WithButton(GamepadButton.South);
                    if (cmd.bomb) state = state.WithButton(GamepadButton.West);
                    if (release) state = state.WithButton(GamepadButton.North);
                }
                if (track.stageId == "midnight-garden" && gardenCapture < sectionTicks.Length &&
                    tick >= sectionTicks[gardenCapture])
                    SaveFrame("Garden-" + sectionTicks[gardenCapture++]);
                if (canyon)
                {
                    var center = camera.transform.position;
                    if (canyonCapture < canyonTicks.Length && tick >= canyonTicks[canyonCapture])
                        SaveFrame("Canyon-" + canyonTicks[canyonCapture++]);
                    if (!viaduct.HasValue && tick >= 2320) { viaduct = center; SaveFrame("viaduct"); }
                    if (!shaft.HasValue && tick >= 2950)
                    {
                        shaft = center;
                        Assert.That(center.x + center.y, Is.EqualTo(42).Within(.02f));
                        Assert.That(game.GetComponentsInChildren<SpriteRenderer>().Any(sprite =>
                            sprite.enabled && sprite.sprite && sprite.sprite.name == "DropShaft" &&
                            Mathf.Abs(Mathf.DeltaAngle(sprite.transform.eulerAngles.z, -45)) < .01f), Is.True);
                        var walls = game.GetComponentsInChildren<SpriteRenderer>().Where(sprite =>
                            sprite.enabled && sprite.sprite && sprite.sprite.name == "Shaft wall").ToArray();
                        Assert.That(walls.Length, Is.GreaterThanOrEqualTo(20));
                        var lamps = game.GetComponentsInChildren<SpriteRenderer>().Where(sprite =>
                            sprite.enabled && sprite.sprite && sprite.sprite.name == "Rim lamp").ToArray();
                        Assert.That(lamps.Length, Is.EqualTo(walls.Length * 4));
                        Assert.That(lamps.Any(lamp => Mathf.Abs(Mathf.DeltaAngle(lamp.transform.eulerAngles.z, 45)) < .01f), Is.True);
                        Assert.That(lamps.Any(lamp => Mathf.Abs(Mathf.DeltaAngle(lamp.transform.eulerAngles.z, -45)) < .01f), Is.True);
                        SaveFrame("descent");
                    }
                    if (!foundry.HasValue && tick >= 3510) { foundry = center; SaveFrame("foundry"); }
                    var warden = game.transform.Find("Midnight Garden/SwitchyardWarden");
                    // FlightTick is the next input tick. The camera shows the last completed sample.
                    if (!arena.HasValue && tick - 1 >= 13440) arena = center;
                    if (arena.HasValue) Assert.That(center, Is.EqualTo(arena.Value), "Camera drifted during the finale.");
                    if (warden && rail.enabled && rail.color != Color.white)
                    {
                        if (lockedWarden == null)
                        {
                            var run = (GardenEncounter)game.FlightWorld;
                            lockedWarden = run.Flowers.Single(f => f.Enemy == "SwitchyardWarden");
                            Assert.That(lockedWarden.RailLive, Is.False);
                            Assert.That(lockedWarden.RailLaneY, Is.EqualTo(run.Torso.Y));
                            lockedY = run.Torso.Y;
                            hitsAtLock = run.Result.Level.HitsTaken;
                        }
                        string sprite = warden.GetComponent<SpriteRenderer>().sprite.name;
                        if (!firstRailTell && sprite == "SwitchyardWarden")
                        {
                            firstRailTell = true;
                            SaveFrame("warden-warning");
                        }
                        if (!armedRailTell && sprite == "SwitchyardWardenArmed")
                        {
                            armedRailTell = true;
                            SaveFrame("warden-armed-warning");
                        }
                    }
                    if (!dodged && lockedWarden != null)
                    {
                        Assert.That(lockedWarden.RailLaneY, Is.EqualTo(lockedY));
                        if (lockedWarden.RailLive)
                        {
                            var run = (GardenEncounter)game.FlightWorld;
                            Assert.That(rail.enabled && rail.color == Color.white, Is.True);
                            var offset = run.Torso - lockedWarden.RailMuzzle;
                            var direction = lockedWarden.RailDirection;
                            float distance = Mathf.Abs(offset.X * direction.Y - offset.Y * direction.X);
                            Assert.That(distance, Is.GreaterThan(GardenTuning.RailHalfHeight + GardenEncounter.TorsoRadius));
                            Assert.That(run.Result.Level.HitsTaken, Is.EqualTo(hitsAtLock));
                            if (lockedWarden.TicksSinceVolley == GardenTuning.RailLiveTicks - 1)
                            {
                                dodged = true;
                                SaveFrame("warden-dodge");
                            }
                        }
                    }
                }
                if (!sawPatrol && tick >= 320)
                {
                    string enemy = track.stageId switch
                    {
                        "pinball-paradise" => "HotQuarter",
                        "haunted-drive-in" => "BooCrew",
                        "saturn-disco" => "MoonMod",
                        "sun-factory" => "SunSpark",
                        "inside-the-prism" => "Tripwing",
                        _ => "Patrol"
                    };
                    var patrol = game.transform.Find("Midnight Garden/" + enemy);
                    if (patrol && Camera.main.WorldToViewportPoint(patrol.position).x is > .05f and < .85f)
                    {
                        Assert.That(patrol.GetComponent<SpriteRenderer>().sprite, Is.Not.Null);
                        sawPatrol = true;
                        SaveFrame(track.stageId + "-patrol");
                    }
                }
                // A full team converts the next rescue into a score bonus.
                if (city && !rescued)
                    rescued = rewards.Any(t => t.enabled &&
                        (t.text == "♥ KITTEN RESCUED" || t.text.StartsWith("♥ KITTEN RESCUED +")));
                if (!released && notice)
                    released = city ? notice.text.StartsWith("SPECTRUM BREAK  +") && !notice.text.EndsWith("+0") :
                        notice.text == (ocean ? "STARLANCE RELEASED" : "GROUNDWAVE RELEASED");
                InputSystem.QueueStateEvent(gamepad, state);
                yield return null;
            }
            Assert.That(sawPatrol, Is.True, track.stageId);
            if (city)
            {
                Assert.That(rescued, Is.True, "Rescue the kitten with the gamepad.");
                Assert.That(released, Is.True, "Convert a volley with the gamepad.");
            }
            if (ocean)
                Assert.That(released, Is.True, "The gamepad north button must release a Star Lance.");
            if (!canyon) yield break;
            Assert.That(arena.HasValue && viaduct.HasValue && shaft.HasValue && foundry.HasValue, Is.True);
            Assert.That(shaft.Value.y, Is.LessThan(viaduct.Value.y));
            Assert.That(foundry.Value.y, Is.LessThan(shaft.Value.y));
            Assert.That(foundry.Value.x, Is.GreaterThan(viaduct.Value.x));
            Assert.That(released, Is.True, "The gamepad north button must spend a Groundwave charge.");
            Assert.That(dodged, Is.True, "The pilot must leave a locked lane before the shot ends.");
            Assert.That(firstRailTell && armedRailTell, Is.True, "Both Warden appearances must show a locked-lane warning.");
        }

        /// <summary>Saves a rendered test-player frame for visual review of the campaign flow.</summary>
        private static (int width, int height) SaveFrame(string name, int? height = null, int? width = null, Rect? safeArea = null)
        {
            string directory = System.Environment.GetEnvironmentVariable("SPACE_GIRL_PLAYTEST_CAPTURES");
            if (Application.isEditor && (!Application.isBatchMode || string.IsNullOrEmpty(directory))) return default;
            directory ??= Path.Combine(Application.temporaryCachePath, "CampaignGamepad");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, name + ".png");
            var pixels = (Screen.width, Screen.height);
            if (Application.isBatchMode || height.HasValue || width.HasValue || safeArea.HasValue)
                pixels = CaptureOffscreen(path, height ?? 800, width ?? 1280, safeArea);
            else ScreenCapture.CaptureScreenshot(path);
            TestContext.WriteLine($"Captured {path}");
            return pixels;
        }

        /// <summary>Renders Boot and its overlay for simulated layouts and batch captures.</summary>
        private static (int width, int height) CaptureOffscreen(string path, int height = 800, int width = 1280, Rect? safeArea = null)
        {
            var host = Object.FindAnyObjectByType<GardenGame>();
            var camera = host.GetComponent<Camera>();
            var overlay = Object.FindAnyObjectByType<GardenMenu>().GetComponentInParent<Canvas>();
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(width, height, 24);
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            var original = camera.targetTexture;
            var viewport = camera.rect;
            var distance = overlay.planeDistance;
            var scale = overlay.scaleFactor;
            int order = overlay.sortingOrder;
            try
            {
                camera.targetTexture = target;
                camera.rect = new Rect(0, 0, 1, 1);
                overlay.renderMode = RenderMode.ScreenSpaceCamera;
                overlay.worldCamera = camera;
                overlay.planeDistance = camera.nearClipPlane + 1;
                overlay.scaleFactor = Mathf.Min(width / 1280f, height / 720f);
                overlay.sortingOrder = 100;
                host.Layout(target.width, target.height, safeArea);
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                File.WriteAllBytes(path, image.EncodeToPNG());
                return (camera.pixelWidth, camera.pixelHeight);
            }
            finally
            {
                overlay.renderMode = RenderMode.ScreenSpaceOverlay;
                overlay.worldCamera = null;
                overlay.planeDistance = distance;
                overlay.scaleFactor = scale;
                overlay.sortingOrder = order;
                camera.targetTexture = original;
                camera.rect = viewport;
                host.Layout(Screen.width, Screen.height, Screen.safeArea);
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(image);
            }
        }
    }
}
