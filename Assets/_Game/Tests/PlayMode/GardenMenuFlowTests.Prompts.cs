using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace SpaceGirl.Tests
{
    internal sealed partial class GardenMenuFlowTests
    {
        /// <summary>Reads the visible action artwork, excluding any previous row pending destruction.</summary>
        private string[] Glyphs() => Label("hint").GetComponentsInChildren<RawImage>()
            .Select(image => image.texture.name).ToArray();

        /// <summary>Allow the standalone window to settle before capturing at the target resolution.</summary>
        private static IEnumerator SetCaptureResolution()
        {
            Screen.SetResolution(1280, 800, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That((Screen.width, Screen.height), Is.EqualTo((1280, 800)));
        }

        /// <summary>Switches an open menu between devices and follows a new Fire key into pause.</summary>
        [UnityTest]
        public IEnumerator ControlGlyphsFollowDeviceAndRebinds()
        {
            if (!Application.isEditor) yield return SetCaptureResolution();
            yield return Tap(false, Key.F, GamepadButton.West);
            Assert.That(Glyphs(), Does.Contain("keyboard_return"));
            SaveFrame("KeyboardTitle");
            yield return null;
            yield return Tap(true, Key.None, GamepadButton.West);
            Assert.That(Glyphs(), Does.Contain("switch_buttons_down"));
            yield return Choose("Settings");
            yield return Choose("Keyboard");
            SaveFrame("KeyboardBindings");
            yield return null;
            yield return Choose("Fire ");
            yield return Tap(false, Key.F, GamepadButton.West);
            Assert.That(canvas.GetComponentsInChildren<RawImage>().Any(image =>
                image.enabled && image.texture && image.texture.name == "keyboard_f"), Is.True);
            yield return Choose("Back");
            yield return Choose("Back");
            yield return Choose("Play");
            yield return ConfirmCampaign(false);
            yield return Tap(false, Key.Escape, GamepadButton.Start);
            Assert.That(Glyphs(), Does.Contain("keyboard_f").And.Not.Contain("keyboard_z"));
            SaveFrame("KeyboardPause");
            yield return null;
            yield return Tap(true, Key.None, GamepadButton.West);
            Assert.That(Glyphs(), Does.Contain("switch_buttons_left").And.Contain("xbox_stick_l"));
            SaveFrame("ControllerPause");
            yield return null;
            InputSystem.RemoveDevice(gamepad);
            gamepad = null;
            yield return null;
            yield return null;
            Assert.That(Glyphs(), Does.Contain("keyboard_f"));
        }

        /// <summary>Returning from a phone interruption must not spend a heart before the player is ready.</summary>
        [UnityTest]
        public IEnumerator BackgroundingRequiresManualResume()
        {
            yield return PadChoose("Play");
            yield return ConfirmCampaign(true);
            var game = Game.GetComponent<GardenGame>();
            var world = game.FlightWorld;
            int tick = world.Tick;
            game.SendMessage("OnApplicationPause", true);
            game.SendMessage("OnApplicationPause", false);
            yield return null;
            yield return null;
            Assert.That(game.FlightWorld, Is.Null);
            Assert.That(world.Tick, Is.EqualTo(tick));
            Assert.That(Label("title").text, Is.EqualTo("Paused"));
            yield return PadChoose("Resume");
            Assert.That(game.FlightWorld, Is.SameAs(world));
            Assert.That(world.Tick, Is.GreaterThan(tick));
            Assert.That(game.Ranked, Is.True);
        }

        /// <summary>Loss freezes the current run until the player resumes with the reconnected pad or keyboard.</summary>
        [UnityTest]
        public IEnumerator ControllerLossPausesUntilManualResume()
        {
            yield return Tap(true, Key.Enter, GamepadButton.South);
            yield return ConfirmCampaign(true);
            var game = Game.GetComponent<GardenGame>();
            var world = game.FlightWorld;
            Assert.That(world, Is.Not.Null);
            int pausedAt = world.Tick;
            InputSystem.RemoveDevice(gamepad);
            yield return null;
            yield return null;
            Assert.That(game.FlightWorld, Is.Null);
            Assert.That(world.Tick, Is.EqualTo(pausedAt));
            Assert.That(Label("title").text, Is.EqualTo("Paused"));
            Assert.That(Glyphs(), Does.Contain("keyboard_z"));

            InputSystem.AddDevice(gamepad);
            yield return null;
            yield return null;
            Assert.That(game.FlightWorld, Is.Null);
            Assert.That(world.Tick, Is.EqualTo(pausedAt));
            yield return Tap(true, Key.Enter, GamepadButton.South);
            Assert.That(game.FlightWorld, Is.SameAs(world));
            Assert.That(world.Tick, Is.GreaterThan(pausedAt));
            yield return Tap(true, Key.X, GamepadButton.West);
            InputSystem.DisableDevice(gamepad);
            yield return null;
            yield return null;
            Assert.That(Label("title").text, Is.EqualTo("Paused"));
            Assert.That(game.FlightWorld, Is.Null);
            yield return Tap(false, Key.Enter, GamepadButton.South);
            Assert.That(game.FlightWorld, Is.SameAs(world));
        }

        /// <summary>Feeds real UI pointer events through the Boot canvas and presses two controls together.</summary>
        [UnityTest]
        public IEnumerator TouchButtonsDriveFlight()
        {
            if (!Application.isEditor) yield return SetCaptureResolution();
            var screen = InputSystem.AddDevice<Touchscreen>();
            try
            {
                var menu = canvas.GetComponentInChildren<GardenMenu>();
                yield return Finger(screen, 1, TouchPhase.Began, FirstChoice.transform);
                Assert.That(Glyphs(), Does.Contain("touch_tap"));
                yield return Finger(screen, 1, TouchPhase.Ended, FirstChoice.transform);
                var play = Label("Confirm heroine").transform;
                yield return Finger(screen, 2, TouchPhase.Began, play);
                yield return Finger(screen, 2, TouchPhase.Ended, play);
                var skip = Label("Skip").transform;
                yield return Finger(screen, 9, TouchPhase.Began, skip);
                yield return Finger(screen, 9, TouchPhase.Ended, skip);
                AssertFreshHud();
                var buttons = canvas.GetComponentsInChildren<FlightTouchButton>().ToDictionary(b => b.name, b => b.transform);
                Assert.That(buttons.Count, Is.EqualTo(5));
                var layer = (RectTransform)buttons["Move"].parent;
                menu.Layout(2556, 1179, new Rect(177, 63, 2202, 1116));
                Assert.That(layer.offsetMin.y, Is.EqualTo(63 * 720f / 1179).Within(.01f));
                Assert.That(layer.offsetMax.x, Is.Zero.Within(.01f));
                menu.Layout(2556, 1179, new Rect(0, 0, 2556, 1179));
                Assert.That(layer.offsetMin, Is.EqualTo(Vector2.zero));
                menu.Layout(Screen.width, Screen.height, Screen.safeArea);
                SaveFrame("TouchFlight");
                SaveFrame("Tablet", 2048, 2732);
                foreach (var target in buttons.Values)
                {
                    target.GetComponent<FlightTouchButton>().UsePhoneOpacity();
                    Assert.That(target.GetComponent<RawImage>().color.a, Is.EqualTo(.35f).Within(.01f));
                }
                SaveFrame("PhoneIdle", 720);
                yield return Finger(screen, 3, TouchPhase.Began, buttons["Move"], 45);
                yield return Finger(screen, 4, TouchPhase.Began, buttons["Fire"]);
                Assert.That(menu.Touch.Move.x, Is.GreaterThan(.5f));
                Assert.That(menu.Touch.Firing, Is.True);
                var fire = buttons["Fire"].GetComponent<RawImage>();
                Assert.That(fire.color.a, Is.EqualTo(.5f).Within(.01f));
                SaveFrame("PhoneHeld", 720);
                SaveFrame("PhoneWide", 1179, 2556, new Rect(177, 63, 2202, 1116));
                yield return Finger(screen, 4, TouchPhase.Ended, buttons["Fire"]);
                Assert.That(menu.Touch.Firing, Is.False);
                Assert.That(fire.color.a, Is.EqualTo(.35f).Within(.01f));
                Assert.That(menu.Touch.Move.x, Is.GreaterThan(.5f));
                yield return Finger(screen, 5, TouchPhase.Began, buttons["Pause"]);
                yield return null;
                Assert.That(Label("title").text, Is.EqualTo("Paused"));
                Assert.That(menu.Touch.Move, Is.EqualTo(Vector2.zero));
                Assert.That(canvas.GetComponentsInChildren<FlightTouchButton>(), Is.Empty);
                Assert.That(Glyphs(), Does.Contain("touch_tap_hold"));
                SaveFrame("TouchPause");
                yield return Finger(screen, 5, TouchPhase.Ended, buttons["Pause"]);
                yield return Finger(screen, 3, TouchPhase.Ended, buttons["Move"]);
                yield return Choose("Settings");
                yield return Choose("Language");
                yield return Choose("Français");
                yield return Choose("Retour");
                yield return Finger(screen, 6, TouchPhase.Began, FirstChoice.transform);
                yield return Finger(screen, 6, TouchPhase.Ended, FirstChoice.transform);
                yield return null;
                Assert.That(canvas.GetComponentsInChildren<FlightTouchButton>().SelectMany(b => b.GetComponentsInChildren<Text>())
                    .Select(label => label.text), Is.SupersetOf(new[] { "Tirer", "Bombe", "Prisme" }));
            }
            finally { InputSystem.RemoveDevice(screen); }
        }

        /// <summary>Touches a target at its screen position, optionally offset from the center of the stick.</summary>
        private static IEnumerator Finger(Touchscreen screen, int id, TouchPhase phase, Transform target, float x = 0)
        {
            InputSystem.QueueStateEvent(screen, new TouchState
            {
                touchId = id, phase = phase,
                position = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(Vector3.right * x))
            });
            yield return null;
            yield return null;
        }
    }
}
