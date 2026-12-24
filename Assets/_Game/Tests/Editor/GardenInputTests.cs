using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SpaceGirl.Tests
{
    /// <summary>Exercises the imported gameplay map through synthetic Input System devices.</summary>
    internal sealed class GardenInputTests : InputTestFixture
    {
        private sealed class PulsePad : Gamepad
        {
            internal float Bass, Buzz;

            /// <inheritdoc/>
            public override void SetMotorSpeeds(float lowFrequency, float highFrequency) =>
                (Bass, Buzz) = (lowFrequency, highFrequency);

            /// <inheritdoc/>
            public override void ResetHaptics() => Bass = Buzz = 0;
        }

        /// <summary>Only the pilot's pad pulses. Weaker hits cannot shorten a heavy hit or survive pause.</summary>
        [Test]
        public void RumbleFollowsPilotAndExpiresWithoutSimulationTicks()
        {
            InputSystem.RegisterLayout<PulsePad>();
            var pad = InputSystem.AddDevice<PulsePad>();
            var spare = InputSystem.AddDevice<PulsePad>();
            using var input = new GardenInput(AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/_Game/Input/GardenControls.inputactions"));
            input.EnterFlight();
            Press(pad.buttonSouth);
            input.Rumble(new GardenEvent(Cue.Hurt, default, null), 1);
            float strength = pad.Bass;
            Assert.That(strength, Is.Positive);
            Assert.That(spare.Bass, Is.Zero);
            input.Rumble(new GardenEvent(Cue.Bomb, default, null), 1.01);
            input.UpdateRumble(1.1);
            Assert.That(pad.Bass, Is.EqualTo(strength));
            input.UpdateRumble(1.2);
            Assert.That(pad.Bass, Is.Zero);
            input.Rumble(new GardenEvent(Cue.Burst, default, null, boss: true), 2);
            Assert.That(pad.Bass, Is.Positive);
            input.LeaveFlight();
            Assert.That(pad.Bass, Is.Zero);
        }

        /// <summary>Preview each setting in a menu and compare both motors to the original damage pulse.</summary>
        [Test]
        public void RumbleSettingScalesBothMotorsAndOffStopsImmediately()
        {
            InputSystem.RegisterLayout<PulsePad>();
            var pad = InputSystem.AddDevice<PulsePad>();
            using var input = new GardenInput(AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/_Game/Input/GardenControls.inputactions"));
            var hurt = new GardenEvent(Cue.Hurt, default, null);
            Assert.That(input.Bindings.RumbleLevel, Is.EqualTo(3));
            foreach (int level in new[] { 0, 1, 2, 3 })
            {
                input.Bindings.CycleRumble();
                float scale = level / 3f;
                Assert.That(pad.Bass, Is.EqualTo(.6f * scale).Within(.001));
                Assert.That(pad.Buzz, Is.EqualTo(.4f * scale).Within(.001));
                input.UpdateRumble(double.MaxValue);
                Assert.That((pad.Bass, pad.Buzz), Is.EqualTo((0f, 0f)));
                input.EnterFlight();
                Press(pad.buttonSouth);
                input.Rumble(hurt, 1);
                Assert.That(pad.Bass, Is.EqualTo(.68f * scale).Within(.001));
                Assert.That(pad.Buzz, Is.EqualTo(.46f * scale).Within(.001));
                if (level == 3)
                {
                    input.Bindings.CycleRumble();
                    Assert.That((pad.Bass, pad.Buzz), Is.EqualTo((0f, 0f)));
                }
                Release(pad.buttonSouth);
                input.LeaveFlight();
            }
        }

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

        /// <summary>Loss without button-up events requests a pause and leaves no held controls after resume.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void GamepadLossClearsHeldFlightControls(bool unplug)
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            using var input = new GardenInput(AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/_Game/Input/GardenControls.inputactions"));
            input.EnterFlight();
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = UnityEngine.Vector2.right }
                .WithButton(GamepadButton.South).WithButton(GamepadButton.West).WithButton(GamepadButton.North));
            InputSystem.Update();
            input.Sample();
            var held = input.ReadTick(0);
            Assert.That(held.Movement.X, Is.Positive);
            Assert.That(held.Fire && held.Bomb && held.Release, Is.True);
            // Buffer a second Prism tap between ticks so the pause must discard it.
            Release(pad.buttonNorth);
            Press(pad.buttonNorth);
            input.Sample();

            if (unplug)
            {
                var removal = DeviceRemoveEvent.Create(pad.deviceId);
                InputSystem.QueueEvent(ref removal);
            }
            else InputSystem.DisableDevice(pad);
            InputSystem.Update();
            input.Sample();
            Assert.That(input.ControllerLost, Is.True);
            input.LeaveFlight();
            if (unplug) pad = InputSystem.AddDevice<Gamepad>();
            else InputSystem.EnableDevice(pad);
            input.EnterFlight();
            InputSystem.Update();
            input.Sample();
            Assert.That(input.ControllerLost, Is.False);
            var idle = input.ReadTick(1);
            Assert.That(idle.Movement, Is.EqualTo(System.Numerics.Vector2.Zero));
            Assert.That(idle.Fire || idle.Bomb || idle.Release, Is.False);
            Press(keyboard.aKey);
            input.Sample();
            Assert.That(input.ReadTick(2).Movement.X, Is.Negative);
            Release(keyboard.aKey);
            Press(pad.buttonSouth);
            input.Sample();
            Assert.That(input.ReadTick(3).Fire, Is.True);
        }

        /// <summary>Only the last device used for flight can interrupt play, even if it reconnects before sampling.</summary>
        [Test]
        public void ControllerLossFollowsTheActivePilot()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var first = InputSystem.AddDevice<Gamepad>();
            var second = InputSystem.AddDevice<Gamepad>();
            using var input = new GardenInput(AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                "Assets/_Game/Input/GardenControls.inputactions"));
            input.EnterFlight();
            Press(first.buttonSouth);
            Release(first.buttonSouth);
            Press(keyboard.aKey);
            Release(keyboard.aKey);
            InputSystem.RemoveDevice(first);
            input.Sample();
            Assert.That(input.ControllerLost, Is.False);

            Set(second.leftStick, UnityEngine.Vector2.right);
            Set(second.leftStick, UnityEngine.Vector2.zero);
            InputSystem.AddDevice(first);
            InputSystem.RemoveDevice(first);
            input.Sample();
            Assert.That(input.ControllerLost, Is.False);
            InputSystem.DisableDevice(second);
            InputSystem.EnableDevice(second);
            input.Sample();
            Assert.That(input.ControllerLost, Is.True);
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
