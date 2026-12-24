using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace SpaceGirl
{
    /// <summary>Independent pointer holds and short presses, shared by the flight surface and input sampler.</summary>
    internal sealed class TouchFlight
    {
        internal Vector2 Move;
        internal bool Firing, Bombing, FireTap, BombTap, ReleaseTap, PauseTap;

        /// <summary>Consumes edges while allowing the held buttons to keep firing.</summary>
        internal void ClearTaps() => FireTap = BombTap = ReleaseTap = PauseTap = false;

        /// <summary>Discards held input when a menu, focus loss or device switch interrupts flight.</summary>
        internal void Reset()
        {
            Move = Vector2.zero;
            Firing = Bombing = false;
            ClearTaps();
        }
    }

    /// <summary>Frame-level controls owned by the host, alongside tick-level pilot commands.</summary>
    internal interface IGardenControls : IFlightInput, IDisposable
    {
        IControlBindings Bindings { get; }
        bool PausePressed { get; }
        /// <summary>Remains set until flight stops, even if the active pad reconnects in the same frame.</summary>
        bool ControllerLost { get; }
        bool CapturePressed { get; }

        /// <summary>Enables flight controls and suppresses buttons held across the transition from a menu.</summary>
        void EnterFlight();

        /// <summary>Disables the gameplay map and discards unconsumed button presses.</summary>
        void LeaveFlight();

        /// <summary>Samples frame-level button edges and retains short taps until the next simulation tick.</summary>
        void Sample();

        /// <summary>Routes combat pulses to the pad controlling this flight.</summary>
        void Rumble(GardenEvent hit, double now);

        /// <summary>Expires motor commands even while the simulation is stopped.</summary>
        void UpdateRumble(double now);

        /// <summary>Silences both motors on interruption.</summary>
        void StopRumble();
    }

    /// <summary>Buffers short button taps until a simulation tick and gates held menu inputs.</summary>
    internal sealed class GardenInput : IGardenControls
    {
        private readonly InputActionMap gameplay;
        private readonly InputAction move, fire, bomb, release, pause, capture;
        private bool fireTap, bombTap, releaseTap, blockFire, blockBomb, blockRelease, blockPause;
        private readonly ControlBindings bindings;
        public IControlBindings Bindings => bindings;
        private readonly TouchFlight touch;
        private readonly IDisposable presses;
        private Gamepad activePad, rumblingPad;
        private double rumbleEnd;
        private float rumbleStrength;
        private bool touchPause;
        public bool ControllerLost { get; private set; }
        public bool PausePressed => touchPause || (!blockPause && pause.WasPressedThisFrame());
        public bool CapturePressed => capture.WasPressedThisFrame();

        /// <summary>Clones the gameplay action map so its lifetime is independent of menu input.</summary>
        internal GardenInput(InputActionAsset asset, IBindingStore store = null, TouchFlight screen = null)
        {
            touch = screen ?? new TouchFlight();
            // Clone() regenerates binding IDs, which would invalidate saved overrides on the next launch.
            gameplay = InputActionMap.FromJson(asset.FindActionMap("Gameplay", true).ToJson())[0];
            bindings = new ControlBindings(gameplay, store, PreviewRumble);
            move = gameplay.FindAction("Move", true);
            fire = gameplay.FindAction("Fire", true);
            bomb = gameplay.FindAction("Ground Bomb", true);
            release = gameplay.FindAction("Prism Release", true);
            pause = gameplay.FindAction("Pause", true);
            capture = gameplay.FindAction("Screenshot", true);
            presses = InputSystem.onAnyButtonPress.Call(TrackMenuInput);
            gameplay.actionTriggered += TrackFlightInput;
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        /// <summary>Remember the device that started or resumed flight and yield to touch controls.</summary>
        private void TrackMenuInput(InputControl control)
        {
            if (control.device is Touchscreen || (!gameplay.enabled && control.device is Keyboard or Gamepad or Mouse))
                activePad = control.device as Gamepad;
        }

        /// <summary>Follow bound commands, ignoring cancellations and small stick drift.</summary>
        private void TrackFlightInput(InputAction.CallbackContext context)
        {
            if (!context.performed) return;
            if (context.action == move && context.ReadValue<Vector2>().magnitude < .55f) return;
            activePad = context.control.device as Gamepad;
        }

        /// <summary>Latch loss before Unity can reconnect the device or select a spare pad.</summary>
        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change is not (InputDeviceChange.Removed or InputDeviceChange.Disconnected or InputDeviceChange.Disabled)) return;
            if (device == rumblingPad) StopRumble();
            if (device != activePad) return;
            activePad = null;
            ControllerLost = gameplay.enabled;
        }

        /// <inheritdoc/>
        public void Rumble(GardenEvent hit, double now)
        {
            if (activePad == null || !gameplay.enabled) return;
            (float bass, float buzz, double seconds) = hit.Cue switch
            {
                Cue.Graze when hit.TightGraze => (.03f, .13f, .035),
                Cue.Bomb => (.22f, .08f, .055),
                Cue.PrismRelease => (.32f, .52f, .12),
                Cue.Hurt => (.68f, .46f, .16),
                Cue.Burst when hit.Boss => (.85f, .58f, .32),
                Cue.Burst when hit.MidBoss => (.56f, .35f, .18),
                _ => default
            };
            if (seconds == 0 || (now < rumbleEnd && bass + buzz < rumbleStrength)) return;
            Pulse(activePad, bass, buzz, seconds, now);
        }

        /// <summary>Cancel the previous pulse immediately, including when the player selects Off.</summary>
        private void PreviewRumble()
        {
            StopRumble();
            Pulse(activePad ?? Gamepad.current, .6f, .4f, .15, Time.realtimeSinceStartupAsDouble);
        }

        /// <summary>Scale both motors equally while retaining each cue's duration and priority.</summary>
        private void Pulse(Gamepad pad, float bass, float buzz, double seconds, double now)
        {
            if (bindings.RumbleLevel == 0 || pad == null || !pad.enabled) return;
            if (rumblingPad != pad) StopRumble();
            rumblingPad = pad;
            rumbleEnd = now + seconds;
            rumbleStrength = bass + buzz;
            rumblingPad.SetMotorSpeeds(bass * bindings.RumbleScale, buzz * bindings.RumbleScale);
        }

        /// <inheritdoc/>
        public void UpdateRumble(double now)
        {
            if (rumblingPad != null && (now >= rumbleEnd || (gameplay.enabled && rumblingPad != activePad))) StopRumble();
        }

        /// <inheritdoc/>
        public void StopRumble()
        {
            if (rumblingPad == null) return;
            rumblingPad.ResetHaptics();
            rumblingPad = null;
            rumbleEnd = rumbleStrength = 0;
        }

        /// <inheritdoc/>
        public void EnterFlight()
        {
            StopRumble();
            gameplay.Enable();
            // Button actions normally skip initial state checks. Read bound controls here
            // so a held Submit or Cancel cannot leak into the new run.
            blockFire = Held(fire);
            blockBomb = Held(bomb);
            blockRelease = Held(release);
            blockPause = Held(pause);
        }

        /// <inheritdoc/>
        public void LeaveFlight()
        {
            StopRumble();
            gameplay.Disable();
            ControllerLost = false;
            touch.Reset();
            touchPause = false;
            fireTap = bombTap = releaseTap = false;
        }

        /// <inheritdoc/>
        public void Sample()
        {
            blockFire &= Held(fire);
            blockBomb &= Held(bomb);
            blockRelease &= Held(release);
            blockPause &= Held(pause);
            fireTap |= touch.FireTap || (!blockFire && fire.WasPressedThisFrame());
            bombTap |= touch.BombTap || (!blockBomb && bomb.WasPressedThisFrame());
            releaseTap |= touch.ReleaseTap || (!blockRelease && release.WasPressedThisFrame());
            touchPause = touch.PauseTap;
            touch.ClearTaps();
        }

        /// <inheritdoc/>
        public FlightCommand ReadTick(int tick)
        {
            var axis = touch.Move != Vector2.zero ? touch.Move : move.ReadValue<Vector2>();
            var command = new FlightCommand(new System.Numerics.Vector2(axis.x, -axis.y),
                touch.Firing || fireTap || (!blockFire && fire.IsPressed()),
                touch.Bombing || bombTap || (!blockBomb && bomb.IsPressed()),
                releaseTap);
            fireTap = bombTap = releaseTap = false;
            return command;
        }

        /// <summary>Checks bound buttons directly so held inputs are recognized immediately after enabling the map.</summary>
        private static bool Held(InputAction action)
        {
            foreach (var control in action.controls)
                if (control is UnityEngine.InputSystem.Controls.ButtonControl button && button.isPressed) return true;
            return false;
        }

        /// <summary>Releases device observers and the cloned gameplay action map.</summary>
        public void Dispose()
        {
            StopRumble();
            InputSystem.onDeviceChange -= OnDeviceChange;
            presses.Dispose();
            gameplay.actionTriggered -= TrackFlightInput;
            bindings.Dispose();
            gameplay.Dispose();
        }
    }
}
