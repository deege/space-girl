using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceGirl
{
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
        public bool PausePressed => !blockPause && pause.WasPressedThisFrame();
        public bool CapturePressed => capture.WasPressedThisFrame();

        /// <summary>Clones the gameplay action map so its lifetime is independent of menu input.</summary>
        internal GardenInput(InputActionAsset asset, IBindingStore store = null)
        {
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
            fireTap = bombTap = releaseTap = false;
        }

        /// <inheritdoc/>
        public void Sample()
        {
            blockFire &= Held(fire);
            blockBomb &= Held(bomb);
            blockRelease &= Held(release);
            blockPause &= Held(pause);
            fireTap |= !blockFire && fire.WasPressedThisFrame();
            bombTap |= !blockBomb && bomb.WasPressedThisFrame();
            releaseTap |= !blockRelease && release.WasPressedThisFrame();
        }

        /// <inheritdoc/>
        public FlightCommand ReadTick(int tick)
        {
            var axis = move.ReadValue<Vector2>();
            var command = new FlightCommand(new System.Numerics.Vector2(axis.x, -axis.y),
                !blockFire && (fireTap || fire.IsPressed()), !blockBomb && (bombTap || bomb.IsPressed()),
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
