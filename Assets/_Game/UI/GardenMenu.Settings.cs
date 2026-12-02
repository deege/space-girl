using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGirl
{
    internal sealed partial class GardenMenu
    {
        private IControlBindings controls;
        private IAudioSettings audioSettings;
        private IDisplaySettings displaySettings;
        private GardenPercentSlider hudSlider;
        [SerializeField, Tooltip("Reusable percentage slider for audio and display settings.")]
        private GardenPercentSlider volumeSliderPrefab;
        private readonly List<GardenPercentSlider> volumeSliders = new();
        private const string AudioHelp = "Up / down to choose   •   Left / right to adjust";
        [SerializeField, Tooltip("Width of control-binding rows in reference pixels.")] private float settingsButtonWidth = 530;
        [SerializeField, Tooltip("Heading size for the denser control-binding pages.")] private int settingsTitleSize = 64;
        private int titleSize;
        private float buttonWidth;

        /// <inheritdoc/>
        public void SetSettings(IControlBindings bindings, IAudioSettings audio, IDisplaySettings display)
        {
            controls = bindings;
            audioSettings = audio;
            displaySettings = display;
        }

        /// <summary>Shows both primary device bindings in gameplay prompts.</summary>
        private string BindingHint(string action) => string.Join(" / ", controls.Rows
            .Where(row => row.ActionName == action).GroupBy(row => row.Gamepad).Select(group => group.First().Display));

        /// <summary>Displays current gameplay assignments alongside the fixed menu controls.</summary>
        private string ControlHelp() =>
            $"Fire  {BindingHint("Fire")}    •    Ground Bomb  {BindingHint("Ground Bomb")}    •    Prism  {BindingHint("Prism Release")}\n" +
            $"Pause  {BindingHint("Pause")}    •    Select  Enter / pad south    •    Settings for movement and bindings";

        /// <summary>Offers independent keyboard and controller profiles and returns focus to Settings on exit.</summary>
        private void Settings(Action leave, int focus = 0)
        {
            /// <summary>Returns to the originating menu with its Settings button selected.</summary>
            void Back()
            {
                leave();
                var settings = buttons.Find(button => button.gameObject.activeSelf && button.GetComponentInChildren<UnityEngine.UI.Text>().text == "Settings");
                if (settings) navigation.SetSelectedGameObject(settings.gameObject);
            }
            Show("OPTIONS", "Settings", controls.LoadMessage ?? "Choose what to adjust.", Back,
                new (string, Action)[] { ("Keyboard", () => BindingPage(false, false, leave)),
                    ("Controller", () => BindingPage(true, false, leave)), ("Audio", () => AudioPage(leave)),
                    ("Display", () => DisplayPage(leave)), ("Back", Back) }, settings: true, focus: focus);
        }

        /// <summary>Shows the HUD scale slider and two independent effects switches.</summary>
        private void DisplayPage(Action leave, int focus = 0)
        {
            var prefs = displaySettings.Current;
            Action back = () => Settings(leave, 3);
            Show("SETTINGS", "Display", displaySettings.Message ?? DisplayHelp, back,
                new (string, Action)[] {
                    ($"Reduce flashes    ·    {(prefs.reduceFlashes ? "On" : "Off")}", () =>
                    {
                        var current = displaySettings.Current;
                        current.reduceFlashes = !current.reduceFlashes;
                        displaySettings.Change(current);
                        DisplayPage(leave, 1);
                    }),
                    ($"Screen shake    ·    {(prefs.screenShake ? "On" : "Off")}", () =>
                    {
                        var current = displaySettings.Current;
                        current.screenShake = !current.screenShake;
                        displaySettings.Change(current);
                        DisplayPage(leave, 2);
                    }),
                    ("Back", back)
                }, settings: true, focus: Math.Max(0, focus - 1));
            if (!hudSlider)
            {
                hudSlider = Instantiate(volumeSliderPrefab, firstChoice.transform.parent);
                hudSlider.Initialize("HUD scale", settingsButtonWidth, DisplayPreferences.MinScale, DisplayPreferences.MaxScale);
                hudSlider.transform.SetAsFirstSibling();
            }
            hudSlider.Open(prefs.hudPercent, back, ChangeHudScale);
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            if (focus == 0) navigation.SetSelectedGameObject(hudSlider.gameObject);
        }

        private const string DisplayHelp = "Left / right to resize   •   Select to switch on or off";

        /// <summary>Applies the slider's percentage while preserving the two current effects switches.</summary>
        private void ChangeHudScale()
        {
            var current = displaySettings.Current;
            current.hudPercent = hudSlider.Percent;
            displaySettings.Change(current);
            hint.text = displaySettings.Message ?? DisplayHelp;
        }

        /// <summary>Opens the three volume rows above Back and focuses the master slider.</summary>
        private void AudioPage(Action leave)
        {
            Action back = () => Settings(leave, 2);
            Show("SETTINGS", "Audio", audioSettings.SettingsMessage ?? AudioHelp, back,
                new (string, Action)[] { ("Back", back) }, settings: true);
            if (volumeSliders.Count == 0)
            {
                foreach (string label in new[] { "Master", "Music", "Sound effects" })
                {
                    var slider = Instantiate(volumeSliderPrefab, firstChoice.transform.parent);
                    slider.Initialize(label, settingsButtonWidth);
                    slider.transform.SetSiblingIndex(volumeSliders.Count);
                    volumeSliders.Add(slider);
                }
            }
            var levels = audioSettings.Levels;
            volumeSliders[0].Open(levels.master, back, ChangeVolume);
            volumeSliders[1].Open(levels.music, back, ChangeVolume);
            volumeSliders[2].Open(levels.effects, back, ChangeVolume);
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            navigation.SetSelectedGameObject(volumeSliders[0].gameObject);
        }

        /// <summary>Updates the mix and reports a persistence error beside the sliders when needed.</summary>
        private void ChangeVolume()
        {
            audioSettings.SetLevels(new AudioLevels(volumeSliders[0].Percent, volumeSliders[1].Percent, volumeSliders[2].Percent));
            hint.text = audioSettings.SettingsMessage ?? AudioHelp;
        }

        /// <summary>Shows the current assignments for a single device and group of actions.</summary>
        private void BindingPage(bool pad, bool movement, Action leave, string message = null, int focus = 0)
        {
            var options = new List<(string, Action)>();
            Action back = movement ? () => BindingPage(pad, false, leave, focus: ActionCount(pad)) : () => Settings(leave, pad ? 1 : 0);
            foreach (var row in controls.Rows)
            {
                if (row.Gamepad != pad || row.Movement != movement) continue;
                int index = options.Count;
                options.Add(($"{row.Label}    ·    {row.Display}", () => Listen(row,
                    status => BindingPage(pad, movement, leave, status, index))));
            }
            if (!movement)
            {
                options.Add(("Movement", () => BindingPage(pad, true, leave)));
                int resetIndex = options.Count;
                options.Add(("Restore defaults", () => ConfirmReset(pad, status => BindingPage(pad, false, leave, status, resetIndex))));
            }
            options.Add(("Back", back));
            Show(pad ? "CONTROLLER" : "KEYBOARD", movement ? "Movement" : "Gameplay controls",
                message ?? "Select a binding to change it.", back, options, settings: true, focus: focus);
        }

        /// <summary>Locates the movement button after this device's gameplay actions.</summary>
        private int ActionCount(bool pad) => controls.Rows.Count(row => row.Gamepad == pad && !row.Movement);

        /// <summary>Captures one input while suspending menu navigation and keeping pointer Cancel available.</summary>
        private void Listen(ControlBinding row, Action<string> back)
        {
            string device = row.Gamepad ? "controller" : "keyboard";
            string cancel = row.Gamepad ? "View / Select" : "Esc";
            string prompt = row.Gamepad && row.Movement ? "Move a stick or press the D-pad" : $"Press a new {device} control";
            Show(row.Label.ToUpperInvariant(), "Listening…", $"{prompt}. {cancel} cancels. Listening for 10 seconds.",
                controls.Cancel, new (string, Action)[] { ("Cancel", controls.Cancel) }, settings: true);
            navigation.sendNavigationEvents = false;
            controls.Listen(row, path =>
            {
                navigation.sendNavigationEvents = true;
                if (path == null) { back("Binding unchanged."); return; }
                var other = controls.Conflict(row, path);
                if (other == null) { back(controls.Apply(row, path, null)); return; }
                Action keep = () => back("Binding unchanged.");
                Show("BINDING CONFLICT", "Swap controls?", $"{other.Display} is assigned to {other.Label}. Swap it with {row.Display}?",
                    keep, new (string, Action)[] { ("Cancel", keep), ("Swap", () => back(controls.Apply(row, path, other))) }, settings: true);
            });
        }

        /// <summary>Confirms a device-scoped reset and keeps the other device's bindings intact.</summary>
        private void ConfirmReset(bool pad, Action<string> back)
        {
            Action keep = () => back("Bindings unchanged.");
            Show(pad ? "CONTROLLER" : "KEYBOARD", "Restore defaults?", "Restore the factory bindings for this device?",
                keep, new (string, Action)[] { ("Cancel", keep), ("Restore defaults", () => back(controls.Reset(pad))) }, settings: true);
        }
    }
}
