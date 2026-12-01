using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceGirl
{
    /// <summary>Buffers short button taps until a simulation tick and gates held menu inputs.</summary>
    internal sealed class GardenInput : IFlightInput, IDisposable
    {
        private readonly InputActionMap gameplay;
        private readonly InputAction move, fire, bomb, release, pause, capture;
        private bool fireTap, bombTap, releaseTap, blockFire, blockBomb, blockRelease, blockPause;
        internal bool PausePressed => !blockPause && pause.WasPressedThisFrame();
        internal bool CapturePressed => capture.WasPressedThisFrame();

        internal GardenInput(InputActionAsset bindings)
        {
            gameplay = bindings.FindActionMap("Gameplay", true).Clone();
            move = gameplay.FindAction("Move", true);
            fire = gameplay.FindAction("Fire", true);
            bomb = gameplay.FindAction("Ground Bomb", true);
            release = gameplay.FindAction("Prism Release", true);
            pause = gameplay.FindAction("Pause", true);
            capture = gameplay.FindAction("Screenshot", true);
        }

        internal void EnterFlight()
        {
            gameplay.Enable();
            // Button actions normally skip initial state checks. Read bound controls here
            // so a held Submit or Cancel cannot leak into the new run.
            blockFire = Held(fire);
            blockBomb = Held(bomb);
            blockRelease = Held(release);
            blockPause = Held(pause);
        }

        internal void LeaveFlight()
        {
            gameplay.Disable();
            fireTap = bombTap = releaseTap = false;
        }

        internal void Sample()
        {
            blockFire &= Held(fire);
            blockBomb &= Held(bomb);
            blockRelease &= Held(release);
            blockPause &= Held(pause);
            fireTap |= !blockFire && fire.WasPressedThisFrame();
            bombTap |= !blockBomb && bomb.WasPressedThisFrame();
            releaseTap |= !blockRelease && release.WasPressedThisFrame();
        }

        public FlightCommand ReadTick(int tick)
        {
            var axis = move.ReadValue<Vector2>();
            var command = new FlightCommand(new System.Numerics.Vector2(axis.x, -axis.y),
                !blockFire && (fireTap || fire.IsPressed()), !blockBomb && (bombTap || bomb.IsPressed()),
                releaseTap);
            fireTap = bombTap = releaseTap = false;
            return command;
        }

        private static bool Held(InputAction action)
        {
            foreach (var control in action.controls)
                if (control is UnityEngine.InputSystem.Controls.ButtonControl button && button.isPressed) return true;
            return false;
        }

        public void Dispose() => gameplay.Dispose();
    }
}
