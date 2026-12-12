using System;
using UnityEngine;
using UnityEngine.InputSystem;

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
        bool CapturePressed { get; }

        /// <summary>Enables flight controls and suppresses buttons held across the transition from a menu.</summary>
        void EnterFlight();

        /// <summary>Disables the gameplay map and discards unconsumed button presses.</summary>
        void LeaveFlight();

        /// <summary>Samples frame-level button edges and retains short taps until the next simulation tick.</summary>
        void Sample();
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
        private bool touchPause;
        public bool PausePressed => touchPause || (!blockPause && pause.WasPressedThisFrame());
        public bool CapturePressed => capture.WasPressedThisFrame();

        /// <summary>Clones the gameplay action map so its lifetime is independent of menu input.</summary>
        internal GardenInput(InputActionAsset asset, IBindingStore store = null, TouchFlight screen = null)
        {
            touch = screen ?? new TouchFlight();
            // Clone() regenerates binding IDs, which would invalidate saved overrides on the next launch.
            gameplay = InputActionMap.FromJson(asset.FindActionMap("Gameplay", true).ToJson())[0];
            bindings = new ControlBindings(gameplay, store);
            move = gameplay.FindAction("Move", true);
            fire = gameplay.FindAction("Fire", true);
            bomb = gameplay.FindAction("Ground Bomb", true);
            release = gameplay.FindAction("Prism Release", true);
            pause = gameplay.FindAction("Pause", true);
            capture = gameplay.FindAction("Screenshot", true);
        }

        /// <inheritdoc/>
        public void EnterFlight()
        {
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
            gameplay.Disable();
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

        /// <summary>Releases the cloned gameplay action map.</summary>
        public void Dispose()
        {
            bindings.Dispose();
            gameplay.Dispose();
        }
    }
}
