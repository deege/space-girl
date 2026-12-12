using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;

namespace SpaceGirl.Tests
{
    /// <summary>Exercises the imported gameplay map through synthetic Input System devices.</summary>
    internal sealed class GardenInputTests : InputTestFixture
    {
        /// <summary>Checks the installed artwork against every default path and the portable pad controls.</summary>
        [Test]
        public void DeviceGlyphsCoverFlightAndMenus()
        {
            using var input = new GardenInput(AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/_Game/Input/GardenControls.inputactions"));
            foreach (var family in new[] { "xbox", "playstation4", "playstation5", "switch", "steamdeck", "generic" })
            {
                foreach (var row in input.Bindings.Rows)
                    Assert.That(ControlGlyphs.Binding(row.Path, family), Is.Not.Null, family + row.Path);
                foreach (string button in new[] { "buttonEast", "select", "rightStick", "rightTrigger", "leftShoulder",
                             "leftStickPress", "rightStickPress", "dpad_horizontal", "dpad_vertical" })
                    Assert.That(ControlGlyphs.Load(ControlGlyphs.Pad(family, button)), Is.Not.Null, family + button);
            }
            Assert.That(ControlGlyphs.Pad("playstation5", "buttonSouth"), Is.EqualTo("playstation_button_cross"));
            Assert.That(ControlGlyphs.Pad("switch", "buttonSouth"), Is.EqualTo("switch_button_b"));
            Assert.That(ControlGlyphs.Pad("steamdeck", "start"), Is.EqualTo("steamdeck_button_options"));
        }

        /// <summary>Combines an analog drag, continuous fire and brief taps without carrying holds across pause.</summary>
        [Test]
        public void TouchHoldsAndTapsSurviveUntilTick()
        {
            var screen = new TouchFlight();
            using var input = new GardenInput(AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/_Game/Input/GardenControls.inputactions"), screen: screen);
            input.EnterFlight();
            screen.Move = UnityEngine.Vector2.up;
            screen.Firing = screen.BombTap = screen.ReleaseTap = true;
            input.Sample();
            input.Sample();
            var first = input.ReadTick(0);
            Assert.That(first.Movement.Y, Is.EqualTo(-1));
            Assert.That(first.Fire && first.Bomb && first.Release, Is.True);
            var next = input.ReadTick(1);
            Assert.That(next.Fire && !next.Bomb && !next.Release, Is.True);
            screen.PauseTap = true;
            input.Sample();
            Assert.That(input.PausePressed, Is.True);
            input.LeaveFlight();
            input.EnterFlight();
            Assert.That(input.PausePressed || input.ReadTick(2).Fire, Is.False);
        }

        /// <summary>Captures movement on each device, reconnects a gamepad and resets just the keyboard layout.</summary>
        [Test]
        public void MovementRebindsSurviveGamepadReplacementAndDeviceReset()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            using var input = new GardenInput(AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/_Game/Input/GardenControls.inputactions"));
            var controls = input.Bindings;
            var up = controls.Rows.Single(row => row.Path == "<Keyboard>/w");
            var stick = controls.Rows.Single(row => row.Path == "<Gamepad>/leftStick");

            string captured = null;
            controls.Listen(up, path => captured = path);
            Press(keyboard.iKey);
            currentTime += .2;
            InputSystem.Update();
            Assert.That(captured, Is.EqualTo("<Keyboard>/i"));
            controls.Apply(up, captured, null);
            Release(keyboard.iKey);

            captured = null;
            controls.Listen(stick, path => captured = path);
            Set(pad.rightStick, UnityEngine.Vector2.right);
            currentTime += .2;
            InputSystem.Update();
            Assert.That(captured, Is.EqualTo("<Gamepad>/rightStick"));
            controls.Apply(stick, captured, null);
            InputSystem.RemoveDevice(pad);
            pad = InputSystem.AddDevice<Gamepad>();

            input.EnterFlight();
            Press(keyboard.iKey);
            Assert.That(input.ReadTick(0).Movement.Y, Is.LessThan(0));
            Release(keyboard.iKey);
            input.LeaveFlight();
            controls.Reset(false);
            input.EnterFlight();
            Press(keyboard.iKey);
            Assert.That(input.ReadTick(1).Movement.Y, Is.Zero);
            Release(keyboard.iKey);
            Press(keyboard.wKey);
            Assert.That(input.ReadTick(2).Movement.Y, Is.LessThan(0));
            Release(keyboard.wKey);
            Set(pad.rightStick, UnityEngine.Vector2.right);
            Assert.That(input.ReadTick(3).Movement.X, Is.GreaterThan(0));
        }

        /// <summary>Checks that holding or releasing the screenshot key produces no additional capture.</summary>
        [Test]
        public void TopRowZeroOnlyRequestsCaptureOnPress()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            using var input = new GardenInput(AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/_Game/Input/GardenControls.inputactions"));
            input.EnterFlight();
            Press(keyboard.digit0Key);
            Assert.That(input.CapturePressed, Is.True);
            InputSystem.Update();
            Assert.That(input.CapturePressed, Is.False);
            Release(keyboard.digit0Key);
            Assert.That(input.CapturePressed, Is.False);
            Press(keyboard.digit0Key);
            Assert.That(input.CapturePressed, Is.True);
        }

        /// <summary>Checks that a quick Prism press survives between ticks and is consumed exactly once.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void PrismReleaseUsesOneBufferedPress(bool controller)
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            var button = controller ? pad.buttonNorth : keyboard.cKey;
            using var input = new GardenInput(AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/_Game/Input/GardenControls.inputactions"));
            input.EnterFlight();
            Press(button);
            input.Sample();
            Release(button);
            input.Sample();
            Assert.That(input.ReadTick(0).Release, Is.True);
            Assert.That(input.ReadTick(1).Release, Is.False);
            Press(button);
            input.Sample();
            Assert.That(input.ReadTick(2).Release, Is.True);
            Assert.That(input.ReadTick(3).Release, Is.False);
        }

        /// <summary>Checks menu input gating, buffered taps, held weapons, and re-entry with either device.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void HeldSubmitIsGatedAndNewPressFires(bool controller)
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            var fire = controller ? pad.buttonSouth : keyboard.spaceKey;
            var bomb = controller ? pad.buttonWest : keyboard.xKey;
            using var input = new GardenInput(AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/_Game/Input/GardenControls.inputactions"));
            Press(fire);
            input.EnterFlight();
            InputSystem.Update();
            input.Sample();
            Assert.That(input.ReadTick(0).Fire, Is.False);
            Release(fire);
            input.Sample();
            Press(fire);
            input.Sample();
            Release(fire);
            input.Sample();
            Assert.That(input.ReadTick(1).Fire, Is.True);
            Assert.That(input.ReadTick(2).Fire, Is.False);
            Press(bomb);
            input.Sample();
            Assert.That(input.ReadTick(3).Bomb, Is.True);
            Assert.That(input.ReadTick(4).Bomb, Is.True);
            input.LeaveFlight();
            input.EnterFlight();
            input.Sample();
            Assert.That(input.ReadTick(0).Bomb, Is.False);
        }
    }
}
