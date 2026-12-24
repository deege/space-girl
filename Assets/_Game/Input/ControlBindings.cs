using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.InputSystem.InputActionRebindingExtensions;

namespace SpaceGirl
{
    /// <summary>One editable binding in the player's private action map.</summary>
    internal sealed class ControlBinding
    {
        internal readonly InputAction Action;
        internal readonly int Index;
        internal readonly bool Gamepad, Movement;
        internal readonly string Label;
        internal string ActionName => Action.name;
        internal string Path => Action.bindings[Index].effectivePath;
        internal string Display => InputControlPath.ToHumanReadableString(Path, InputControlPath.HumanReadableStringOptions.OmitDevice);

        /// <summary>Identifies the authored action, device, and composite part displayed in Settings.</summary>
        internal ControlBinding(InputAction action, int index, string label)
        {
            Action = action;
            Index = index;
            Label = label;
            Gamepad = action.bindings[index].path.StartsWith("<Gamepad>/", StringComparison.Ordinal);
            Movement = action.name == "Move";
        }
    }

    /// <summary>Supplies effective bindings and manages the capture, conflict and persistence lifecycle.</summary>
    internal interface IControlBindings
    {
        IReadOnlyList<ControlBinding> Rows { get; }
        string LoadMessage { get; }
        int RumbleLevel { get; }

        /// <summary>Applies and previews the next intensity. Returns whether it was saved.</summary>
        bool CycleRumble();

        /// <summary>Listens for a matching control, reporting its portable path or null on cancellation.</summary>
        void Listen(ControlBinding row, Action<string> done);

        /// <summary>Cancels the active capture.</summary>
        void Cancel();

        /// <summary>Finds a binding already using the proposed control.</summary>
        ControlBinding Conflict(ControlBinding row, string path);

        /// <summary>Commits a rebind and optionally swaps with the conflicting row.</summary>
        string Apply(ControlBinding row, string path, ControlBinding swap);

        /// <summary>Restores the selected device's default bindings.</summary>
        string Reset(bool gamepad);
    }

    internal sealed class ControlBindings : IControlBindings, IDisposable
    {
        private readonly InputActionMap map;
        private readonly IBindingStore store;
        private readonly Action previewRumble;
        private const int High = 3;
        public int RumbleLevel { get; private set; } = High;
        internal float RumbleScale => RumbleLevel / (float)High;
        private readonly List<ControlBinding> rows = new();
        private RebindingOperation listening;
        public IReadOnlyList<ControlBinding> Rows => rows;
        public string LoadMessage { get; }

        /// <summary>Enumerates both device schemes and restores saved overrides by their authored binding IDs.</summary>
        internal ControlBindings(InputActionMap map, IBindingStore store, Action previewRumble)
        {
            this.map = map;
            this.store = store;
            this.previewRumble = previewRumble;
            foreach (var action in map.actions)
            {
                int composite = 0;
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];
                    if (binding.isComposite) { composite++; continue; }
                    string label = action.name;
                    if (binding.isPartOfComposite)
                        label = "Move " + binding.name + (composite > 1 ? " (alternate)" : "");
                    else if (binding.path == "<Keyboard>/space" || binding.path == "<Gamepad>/dpad")
                        label += " (alternate)";
                    rows.Add(new ControlBinding(action, i, label));
                }
            }
            try
            {
                RumbleLevel = Math.Clamp(store?.LoadRumble(High) ?? High, 0, High);
            }
            catch (Exception e)
            {
                LoadMessage = "Could not read saved controls. Defaults are active.";
                Debug.LogWarning($"Could not load rumble: {e.Message}");
            }
            try
            {
                string saved = store?.Load();
                if (!string.IsNullOrEmpty(saved)) map.LoadBindingOverridesFromJson(saved);
            }
            catch (Exception e)
            {
                map.RemoveAllBindingOverrides();
                LoadMessage = "Could not read saved controls. Defaults are active.";
                Debug.LogWarning($"{LoadMessage} {e.Message}");
            }
        }

        /// <inheritdoc/>
        public bool CycleRumble()
        {
            RumbleLevel = (RumbleLevel + 1) % (High + 1);
            previewRumble();
            try
            {
                store?.SaveRumble(RumbleLevel);
                return true;
            }
            catch (Exception e)
            {
                // Respect Off for this session even when the profile is read-only.
                Debug.LogWarning($"Could not save rumble: {e.Message}");
                return false;
            }
        }

        /// <inheritdoc/>
        public void Listen(ControlBinding row, Action<string> done)
        {
            string path = null;
            string device = row.Gamepad ? "<Gamepad>" : "<Keyboard>";
            listening = row.Action.PerformInteractiveRebinding(row.Index)
                .WithExpectedControlType(row.Movement && row.Gamepad ? "Vector2" : "Button")
                .WithControlsHavingToMatchPath(device + "/*")
                .WithCancelingThrough(row.Gamepad ? "<Gamepad>/select" : "<Keyboard>/escape")
                .WithTimeout(10)
                .OnApplyBinding((op, _) =>
                {
                    var control = op.selectedControl;
                    path = device + control.path.Substring(control.device.path.Length);
                })
                .OnComplete(op => Finish(op, done, path))
                .OnCancel(op => Finish(op, done, null));
            if (!row.Movement && row.Gamepad)
                listening.WithControlsExcluding("<Gamepad>/*Stick/*").WithControlsExcluding("<Gamepad>/dpad/*");
            listening.Start();
        }

        /// <summary>Releases event hooks before returning control to the settings screen.</summary>
        private void Finish(RebindingOperation op, Action<string> done, string path)
        {
            listening = null;
            op.Dispose();
            done(path);
        }

        /// <inheritdoc/>
        public void Cancel() => listening?.Cancel();

        /// <inheritdoc/>
        public ControlBinding Conflict(ControlBinding row, string path) =>
            rows.Find(other => other != row && string.Equals(other.Path, path, StringComparison.OrdinalIgnoreCase));

        /// <inheritdoc/>
        public string Apply(ControlBinding row, string path, ControlBinding swap) => Commit(() =>
        {
            swap?.Action.ApplyBindingOverride(swap.Index, row.Path);
            row.Action.ApplyBindingOverride(row.Index, path);
        });

        /// <inheritdoc/>
        public string Reset(bool gamepad) => Commit(() =>
        {
            foreach (var row in rows)
                if (row.Gamepad == gamepad) row.Action.RemoveBindingOverride(row.Index);
        });

        /// <summary>Restores the previous live profile when persistence fails.</summary>
        private string Commit(Action change)
        {
            string previous = map.SaveBindingOverridesAsJson();
            try
            {
                change();
                store?.Save(map.SaveBindingOverridesAsJson());
                return "Controls saved.";
            }
            catch (Exception e)
            {
                map.LoadBindingOverridesFromJson(previous);
                Debug.LogWarning($"Could not save controls: {e.Message}");
                return "Could not save controls. Previous bindings restored.";
            }
        }

        /// <summary>Removes capture hooks when the scene unloads without reopening its UI.</summary>
        public void Dispose() { listening?.Dispose(); listening = null; }
    }
}
