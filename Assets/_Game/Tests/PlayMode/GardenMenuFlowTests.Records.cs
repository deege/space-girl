using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace SpaceGirl.Tests
{
    internal sealed partial class GardenMenuFlowTests
    {
        /// <summary>Checks all three record selections, animated flight, pause and cleanup through Boot.</summary>
        [UnityTest]
        public IEnumerator RecordFlightMagicFollowsThePilot()
        {
            var pilot = Game.transform.Find("Midnight Garden/Space Girl");
            var pose = pilot.Find("Drawn heroine").GetComponent<SpriteRenderer>();
            var arm = pilot.Find("Firing gesture").GetComponent<SpriteRenderer>();
            var cape = pilot.Find("Mirror cape").GetComponent<SpriteRenderer>();
            var trail = pilot.Find("Flight magic").GetComponent<MeshRenderer>();
            var mesh = trail.GetComponent<MeshFilter>().sharedMesh;
            foreach (var heroine in new[] { Heroine.GlamRock, Heroine.DiscoQueen, Heroine.SpaceRacer })
            {
                Assert.That(trail.enabled, Is.False);
                yield return PadChoose("Play");
                if (heroine != Heroine.GlamRock)
                    yield return Tap(true, Key.None, GamepadButton.DpadRight);
                yield return Tap(false, Key.Enter, GamepadButton.South);
                AssertFreshHud();
                Assert.That(pose.sprite.texture.name, Is.EqualTo(heroine.ToString()));
                Assert.That(pose.sprite.pivot, Is.EqualTo(new Vector2(236, 112)));
                Assert.That(arm.sortingOrder, Is.LessThan(pose.sortingOrder));
                Assert.That(cape.enabled, Is.EqualTo(heroine == Heroine.DiscoQueen));
                if (cape.enabled)
                {
                    Assert.That(cape.sortingOrder, Is.LessThan(arm.sortingOrder));
                    Assert.That(cape.sprite.pivot, Is.EqualTo(pose.sprite.pivot));
                }
                Assert.That(trail.enabled, Is.True);
                Assert.That(trail.sortingOrder, Is.LessThan(pose.sortingOrder));
                Assert.That(mesh.bounds.min.x, Is.LessThan(-1));
                var before = mesh.vertices;
                var cel = pose.sprite;
                yield return new WaitForSecondsRealtime(.23f);
                Assert.That(pose.sprite, Is.Not.EqualTo(cel));
                Assert.That(mesh.vertices, Is.Not.EqualTo(before));
                var directory = System.Environment.GetEnvironmentVariable("SPACE_GIRL_PLAYTEST_CAPTURES");
                if (!string.IsNullOrEmpty(directory))
                {
                    System.IO.Directory.CreateDirectory(directory);
                    CaptureOffscreen(System.IO.Path.Combine(directory, heroine + "-flight.png"));
                }
                var game = Game.GetComponent<GardenGame>();
                var origin = game.FlightWorld.Torso;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow, Key.Z));
                int deadline = game.FlightTick.Value + 60;
                while (game.FlightWorld.Torso.Y > origin.Y - 120 && game.FlightTick < deadline) yield return null;
                Assert.That(mesh.bounds.min.y, Is.LessThan(-.9f), "Wake extends below climbing boots");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.DownArrow, Key.Z));
                deadline = game.FlightTick.Value + 90;
                while (game.FlightWorld.Torso.Y < origin.Y && game.FlightTick < deadline) yield return null;
                Assert.That(mesh.bounds.max.y, Is.GreaterThan(.4f), "Wake curls above diving boots");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Tap(true, Key.None, GamepadButton.Start);
                var paused = mesh.vertices;
                yield return new WaitForSecondsRealtime(.12f);
                Assert.That(mesh.vertices, Is.EqualTo(paused));
                yield return PadChoose("Main Menu");
            }
        }

        /// <summary>Checks the longest results heading and checkpoint footer inside the shorter playfield frame.</summary>
        [UnityTest]
        public IEnumerator AlbumResultsFitWidescreen()
        {
            if (!Application.isEditor)
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(.4f);
            }
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var stage = new GardenEncounter(new GardenStageData(), StageEntry.Starter, heroine: Heroine.SpaceRacer);
            stage.SetPreviewLoadout(3, PrismKind.Groundwave, 2, 1);
            menu.Layout(1280, 720);
            menu.Results(stage.Result, true, true, "The Sky Is an Ocean", "The Electric City",
                () => { }, null, null, () => { }, "Checkpoint saved", null, PracticeDifficulty.Normal);
            yield return null;
            AssertMenuChoices("Quit Game", "Next Level", "Retry Level", "Main Menu");
            Canvas.ForceUpdateCanvases();
            var heading = Label("title");
            var hint = Label("hint");
            Assert.That(heading.cachedTextGenerator.lineCount, Is.EqualTo(1));
            Assert.That(hint.text, Does.Contain("Pile Driver"));
            var frame = heading.rectTransform.parent.parent.parent as RectTransform;
            var corners = new Vector3[4];
            hint.rectTransform.GetWorldCorners(corners);
            Assert.That(frame.InverseTransformPoint(corners[0]).y, Is.GreaterThanOrEqualTo(frame.rect.yMin));
            SaveFrame("Album-results");
            yield return null;
        }

        /// <summary>Checks campaign selection, independent Practice kits, and saved album recovery after a reload.</summary>
        [UnityTest]
        public IEnumerator AlbumSurvivesContinueAndPractice()
        {
            campaignStore = new EasySaveRunStore(profile);
            var save = StageEntry.Practice(2, PrismKind.Groundwave).Checkpoint("chrome-canyon");
            save.heroine = nameof(Heroine.SpaceRacer);
            campaignStore.Save(save);
            yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            if (!Application.isEditor)
            {
                Screen.SetResolution(1280, 800, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(.4f);
            }
            yield return PadChoose("Play");
            yield return Tap(true, Key.None, GamepadButton.East);
            yield return PadChoose("Continue");
            var pose = Game.transform.Find("Midnight Garden/Space Girl/Drawn heroine").GetComponent<SpriteRenderer>();
            Assert.That(pose.sprite.name, Does.StartWith("SpaceRacer-"));
            Assert.That(Label("prism").text, Does.Contain("Pile Driver Lv 1"));
            yield return Tap(true, Key.None, GamepadButton.Start);
            SaveFrame("Album-pause");
            yield return PadChoose("Settings");
            SaveFrame("Album-settings");
            yield return PadChoose("Audio");
            SaveFrame("Album-audio");
            yield return Tap(true, Key.None, GamepadButton.East);
            yield return Tap(true, Key.None, GamepadButton.East);
            yield return PadChoose("Main Menu");
            yield return PadChoose("Practice");
            yield return PadChoose("Chrome Canyon");
            yield return Tap(true, Key.None, GamepadButton.DpadRight);
            yield return Tap(true, Key.None, GamepadButton.South);
            Assert.That(Label("hint").text, Does.Contain("Bass Drop"));
            Assert.That(Label("hint").GetComponentInParent<UnityEngine.UI.Image>().color,
                Is.EqualTo((Color)RecordCarousel.Navy), "The Practice menu must hide the old attract scene.");
            SaveFrame("Album-difficulty");
            yield return PadChoose("Easy");
            Assert.That(pose.sprite.name, Does.StartWith("DiscoQueen-"));
            Assert.That(Label("prism").text, Does.Contain("Bass Drop Lv 1"));
            var arm = pose.transform.parent.Find("Firing gesture").GetComponent<SpriteRenderer>();
            var game = Game.GetComponent<GardenGame>();
            var resting = arm.sprite;
            InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.North));
            int deadline = game.FlightTick.Value + 24;
            while (arm.sprite == resting && game.FlightTick < deadline) yield return null;
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            Assert.That(arm.sprite, Is.Not.EqualTo(resting), "Bass Drop should animate the firing hand.");
            Assert.That(Label("prism").text, Does.Not.Contain("Bass Drop"));
            yield return Tap(true, Key.None, GamepadButton.Start);
            yield return PadChoose("Retry");
            Assert.That(pose.sprite.name, Does.StartWith("DiscoQueen-"));
            yield return Tap(true, Key.None, GamepadButton.Start);
            yield return PadChoose("Main Menu");
            yield return PadChoose("Continue");
            Assert.That(pose.sprite.name, Does.StartWith("SpaceRacer-"));
            Assert.That(campaignStore.Load().heroine, Is.EqualTo(save.heroine));
        }

#if !UNITY_EDITOR
        /// <summary>Runs all three records through the desktop player and checks the untouched campaign entrance.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator RecordCollectionDesktop()
        {
            if (!Application.isBatchMode)
            {
                Screen.SetResolution(1280, 800, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(.5f);
                Assert.That((Screen.width, Screen.height), Is.EqualTo((1280, 800)));
            }
            slot.Current = StageEntry.Starter.Checkpoint("chrome-canyon");
            foreach (var heroine in new[] { Heroine.GlamRock, Heroine.DiscoQueen, Heroine.SpaceRacer })
            {
                bool pad = heroine == Heroine.DiscoQueen;
                Game.GetComponent<GardenGame>().StartShortGarden();
                yield return null;
                if (heroine != Heroine.GlamRock)
                    yield return Tap(pad, Key.RightArrow, GamepadButton.DpadRight);
                yield return new WaitForSecondsRealtime(.35f);
                Assert.That(SaveFrame(heroine + "-sleeve"), Is.EqualTo((1280, 800)));
                yield return null;
                yield return Tap(pad, Key.Enter, GamepadButton.South);
                AssertFreshHud();
                var pilot = Game.transform.Find("Midnight Garden/Space Girl");
                var pose = pilot.Find("Drawn heroine").GetComponent<SpriteRenderer>();
                Assert.That(pose.sprite.name, Does.StartWith(heroine + "-0-"));
                yield return FlyRecord(heroine, pilot, pad);
                yield return ViewEndStats("Victory", pad);
                Assert.That(Label("kicker").text, Is.EqualTo("LEVEL CLEAR"), heroine.ToString());
                yield return PadChoose("Retry Level");
                AssertFreshHud();
                Assert.That(pose.sprite.name, Does.StartWith(heroine + "-0-"));
                yield return Tap(pad, Key.Escape, GamepadButton.Start);
                yield return PadChoose("Main Menu");
            }
            yield return PadChoose("Continue");
            Assert.That(Label("stage-name").text, Is.EqualTo("LEVEL 2 · CHROME CANYON"));
        }

        /// <summary>Steers between the same lanes at each speed while holding both attacks.</summary>
        private IEnumerator FlyRecord(Heroine heroine, Transform pilot, bool pad)
        {
            var game = Game.GetComponent<GardenGame>();
            var power = Label("power");
            bool upgraded = false;
            int capture = 460;
            while (game.FlightTick is int tick)
            {
                Assert.That(tick, Is.LessThan(2400));
                upgraded |= FilledSlots(power) == 2;
                float lane = tick < 480 ? 360 : tick < 705 ? 220 : tick < 915 ? 450 : tick < 1090 ? 250 : 360;
                float error = 360 - pilot.localPosition.y * 100 - lane;
                float direction = Mathf.Abs(error) > 12 ? Mathf.Sign(error) : 0;
                if (pad)
                {
                    var state = new GamepadState().WithButton(GamepadButton.South).WithButton(GamepadButton.West);
                    state.leftStick = Vector2.up * direction;
                    InputSystem.QueueStateEvent(gamepad, state);
                }
                else
                {
                    InputSystem.QueueStateEvent(keyboard, direction == 0 ? new KeyboardState(Key.Z, Key.X) :
                        new KeyboardState(Key.Z, Key.X, direction > 0 ? Key.UpArrow : Key.DownArrow));
                }
                if (tick >= capture && capture <= 535)
                {
                    SaveFrame(heroine + "-" + capture);
                    capture += 5;
                }
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            yield return null;
            Assert.That(upgraded, Is.True, heroine + " missed the Prism");
        }
#endif

        /// <summary>Checks forward and reverse poses, then waits for the first aimed seed with reduced flashes.</summary>
        [UnityTest]
        public IEnumerator RecordCarouselKeepsPilotVisibleOnHit()
        {
            new EasySaveDisplayStore(profile).Save(new DisplayPreferences(100, true, false));
            yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return PadChoose("Play");
            yield return Tap(false, Key.Enter, GamepadButton.South);
            var pilot = Game.transform.Find("Midnight Garden/Space Girl");
            var body = pilot.Find("Drawn heroine").GetComponent<SpriteRenderer>();
            var arm = pilot.Find("Firing gesture").GetComponent<SpriteRenderer>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow));
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(body.sprite.name, Does.StartWith("GlamRock-3-"));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftArrow));
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(body.sprite.name, Does.StartWith("GlamRock-4-"));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            float deadline = Time.realtimeSinceStartup + 15;
            while (!body.sprite.name.StartsWith("GlamRock-5-") && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(body.sprite.name, Does.StartWith("GlamRock-5-"));
            var game = Game.GetComponent<GardenGame>();
            int end = game.FlightTick.Value + 20;
            while (game.FlightTick < end)
            {
                Assert.That(body.enabled && arm.enabled, Is.True);
                Assert.That(body.color, Is.EqualTo(Color.white));
                Assert.That(arm.color, Is.EqualTo(Color.white));
                yield return null;
            }
        }

        /// <summary>Checks cancel, wraparound, input isolation, independent firing and retry through Boot.</summary>
        [UnityTest]
        public IEnumerator RecordCarouselSelectsAndRestores()
        {
            yield return PadChoose("Play");
            yield return Tap(false, Key.LeftArrow, GamepadButton.DpadLeft);
            Assert.That(Label("Confirm heroine").text, Does.EndWith("Space Racer"));
            yield return Tap(false, Key.Escape, GamepadButton.East);
            Assert.That(FirstChoice.GetComponentInChildren<UnityEngine.UI.Text>().text, Is.EqualTo("Play"));
            yield return PadChoose("Play");
            yield return Tap(true, Key.None, GamepadButton.DpadLeft);
            Assert.That(Label("Confirm heroine").text, Does.EndWith("Disco Queen"));
            yield return Tap(true, Key.None, GamepadButton.South);
            AssertFreshHud();
            var pilot = Game.transform.Find("Midnight Garden/Space Girl");
            var pose = pilot.Find("Drawn heroine").GetComponent<SpriteRenderer>();
            var arm = pilot.Find("Firing gesture").GetComponent<SpriteRenderer>();
            Assert.That(pilot.Find("Flight art").gameObject.activeSelf, Is.False);
            Assert.That(pose.sprite.name, Does.StartWith("DiscoQueen-0-"));
            Assert.That(Game.transform.Find("Midnight Garden/Bolt"), Is.Null);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow, Key.Z));
            var game = Game.GetComponent<GardenGame>();
            int end = game.FlightTick.Value + 22;
            bool overlap = false;
            while (game.FlightTick < end)
            {
                yield return null;
                overlap |= pose.sprite.name.StartsWith("DiscoQueen-1-") && arm.sprite.name != "DiscoQueen-6-0";
            }
            Assert.That(overlap, Is.True);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.DownArrow, Key.Z));
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(pose.sprite.name, Does.StartWith("DiscoQueen-2-"));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Tap(false, Key.Escape, GamepadButton.Start);
            yield return PadChoose("Retry");
            AssertFreshHud();
            Assert.That(pose.sprite.name, Does.StartWith("DiscoQueen-0-"));
            Assert.That(arm.sprite.name, Is.EqualTo("DiscoQueen-6-0"));
            yield return Tap(true, Key.None, GamepadButton.Start);
            yield return PadChoose("Main Menu");
            yield return PadChoose("Play");
            yield return Tap(true, Key.Enter, GamepadButton.South);
            Assert.That(pilot.Find("Flight art").gameObject.activeSelf, Is.False);
            Assert.That(pose.enabled && arm.enabled, Is.True);
            Assert.That(pose.sprite.name, Does.StartWith("DiscoQueen-"));
            Assert.That(slot.Current, Is.Null);
            var garden = Game.transform.Find("Midnight Garden");
            Assert.That(garden.Find("Garden").GetComponent<SpriteRenderer>().sprite.name, Is.EqualTo("GardenSky"));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Z));
            yield return new WaitForSecondsRealtime(.42f);
            SaveFrame("Album-Garden");
            var lanes = new System.Collections.Generic.HashSet<Rect>();
            foreach (var sprite in garden.GetComponentsInChildren<SpriteRenderer>())
                if (sprite.name == "Bolt") lanes.Add(sprite.sprite.rect);
            Assert.That(lanes.Count, Is.EqualTo(3), "Each fan lane should have its own color.");
        }
    }
}
