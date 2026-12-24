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
        private ControlPrompts prompts;
        private IAudioSettings audioSettings;
        private IDisplaySettings displaySettings;
        private GardenPercentSlider hudSlider;
        [SerializeField, Tooltip("Reusable percentage slider for audio and display settings.")]
        private GardenPercentSlider volumeSliderPrefab;
        private readonly List<GardenPercentSlider> volumeSliders = new();
        private GameObject settingsButton;
        internal Action<string> LanguageSelected { private get; set; }
        private bool followsSystem;
        private GameObject languageArrow;
        private const int LanguageIndex = 4;
        [SerializeField, Tooltip("Width of control-binding rows in reference pixels.")] private float settingsButtonWidth = 530;
        [SerializeField, Tooltip("Heading size for the denser control-binding pages.")] private int settingsTitleSize = 64;
        private int titleSize;
        private float buttonWidth;

        /// <inheritdoc/>
        public void SetSettings(IControlBindings bindings, IAudioSettings audio, IDisplaySettings display)
        {
            controls = bindings;
            prompts = gameObject.AddComponent<ControlPrompts>();
            prompts.Initialize(hint, bindings);
            prompts.Changed = RefreshPrompts;
            audioSettings = audio;
            displaySettings = display;
        }

        /// <summary>Refreshes the connected controller's legends and shows touch controls only during flight.</summary>
        private void RefreshPrompts()
        {
            foreach (var button in buttons) button.RefreshBinding(prompts.Family);
            if (records && records.isActiveAndEnabled) records.SetPrompts(prompts);
            ShowTouch(hud.activeSelf && prompts.Touch);
        }

        /// <summary>Offers independent keyboard and controller profiles and returns focus to Settings on exit.</summary>
        private void Settings(Action leave, int focus = 0)
        {
            /// <summary>Returns to the originating menu with its Settings button selected.</summary>
            void Back()
            {
                leave();
                navigation.SetSelectedGameObject(settingsButton);
            }
            string current = followsSystem ? text["settings.system"] : text["settings.native"];
            Show(text["settings.options"], text["menu.settings"], text.FromSource(displaySettings.Message ?? controls.LoadMessage) ?? text["settings.choose"], Back,
                new (string, Action)[] { (text["settings.keyboard"], () => BindingPage(false, false, leave)),
                    (text["settings.controller"], () => BindingPage(true, false, leave)), (text["settings.audio"], () => AudioPage(leave)),
                    (text["settings.display"], () => DisplayPage(leave)),
                    (text["settings.language"] + "    ·    " + current, () => Languages(leave)),
                    (text["menu.back"], Back) }, settings: true, focus: focus);
            if (!languageArrow)
            {
                languageArrow = new GameObject("Dropdown arrow", typeof(RectTransform));
                var rect = (RectTransform)languageArrow.transform;
                rect.SetParent(buttons[LanguageIndex].transform, false);
                rect.anchorMin = rect.anchorMax = new Vector2(1, .5f);
                rect.anchoredPosition = new Vector2(-26, 0);
                foreach (int side in new[] { -1, 1 })
                {
                    var stroke = new GameObject("Chevron", typeof(RectTransform)).AddComponent<Image>();
                    stroke.rectTransform.SetParent(rect, false);
                    stroke.rectTransform.sizeDelta = new Vector2(13, 4);
                    stroke.rectTransform.anchoredPosition = new Vector2(side * 4, 0);
                    stroke.rectTransform.localRotation = Quaternion.Euler(0, 0, side * 45);
                    stroke.color = RecordCarousel.Orange;
                    stroke.raycastTarget = false;
                }
            }
            languageArrow.SetActive(true);
        }

        /// <summary>List each installed language in its own script and commit only on selection.</summary>
        private void Languages(Action leave)
        {
            var anchor = (RectTransform)buttons[LanguageIndex].transform;
            LanguageDropdown list = null;

            /// <summary>Dismiss the list without changing the profile.</summary>
            void Close()
            {
                list.gameObject.SetActive(false);
                Destroy(list.gameObject);
                navigation.SetSelectedGameObject(anchor.gameObject);
            }

            /// <summary>Rebuild the settings page using the newly applied catalog.</summary>
            void Select(string locale)
            {
                Close();
                var prefs = displaySettings.Current;
                prefs.language = locale;
                displaySettings.Change(prefs);
                LanguageSelected(locale);
                Settings(leave, LanguageIndex);
            }

            list = LanguageDropdown.Open(overlay.rectTransform, anchor, Close);
            list.Add(firstChoice, text["settings.system"], hint.font, () => Select(null));
            int focus = 0, index = 0;
            foreach (string tag in GameText.Supported)
            {
                string name = GameText.NativeName(Resources.Load<TextAsset>("Localization/" + tag)?.text);
                if (name == null) continue;
                index++;
                if (!followsSystem && tag == text.Locale) focus = index;
                list.Add(firstChoice, name, LanguageFont(tag, out _, out _), () => Select(tag));
            }
            list.Focus(focus);
        }

        /// <summary>Shows the HUD scale slider and two independent effects switches.</summary>
        private void DisplayPage(Action leave, int focus = 0)
        {
            var prefs = displaySettings.Current;
            Action back = () => Settings(leave, 3);
            Show(text.Upper(text["menu.settings"]), text["settings.display"],
                text.FromSource(displaySettings.Message) ?? text["settings.displayHelp"], back,
                new (string, Action)[] {
                    (text.Format("settings.flashes", text[prefs.reduceFlashes ? "settings.on" : "settings.off"]), () =>
                    {
                        var current = displaySettings.Current;
                        current.reduceFlashes = !current.reduceFlashes;
                        displaySettings.Change(current);
                        DisplayPage(leave, 1);
                    }),
                    (text.Format("settings.shake", text[prefs.screenShake ? "settings.on" : "settings.off"]), () =>
                    {
                        var current = displaySettings.Current;
                        current.screenShake = !current.screenShake;
                        displaySettings.Change(current);
                        DisplayPage(leave, 2);
                    }),
                    (text["menu.back"], back)
                }, settings: true, focus: Math.Max(0, focus - 1));
            if (!hudSlider)
            {
                hudSlider = Instantiate(volumeSliderPrefab, firstChoice.transform.parent);
                ApplySliderFont(hudSlider);
                hudSlider.Initialize(text, text["settings.scale"], settingsButtonWidth, DisplayPreferences.MinScale, DisplayPreferences.MaxScale);
                hudSlider.transform.SetAsFirstSibling();
            }
            hudSlider.Open(prefs.hudPercent, back, ChangeHudScale);
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            if (focus == 0) navigation.SetSelectedGameObject(hudSlider.gameObject);
        }

        /// <summary>New slider instances come from a separate prefab outside the localized canvas.</summary>
        private void ApplySliderFont(GardenPercentSlider slider)
        {
            foreach (var label in slider.GetComponentsInChildren<Text>(true))
            {
                label.font = hint.font;
                if (text.HasTranslations) FitCaption(label);
            }
        }

        /// <summary>Applies the slider's percentage while preserving the two current effects switches.</summary>
        private void ChangeHudScale()
        {
            var current = displaySettings.Current;
            current.hudPercent = hudSlider.Percent;
            displaySettings.Change(current);
            prompts.Show(text.FromSource(displaySettings.Message) ?? text["settings.displayHelp"]);
        }

        /// <summary>Opens the three volume rows above Back and focuses the master slider.</summary>
        private void AudioPage(Action leave)
        {
            Action back = () => Settings(leave, 2);
            Show(text.Upper(text["menu.settings"]), text["settings.audio"],
                text.FromSource(audioSettings.SettingsMessage) ?? text["settings.audioHelp"], back,
                new (string, Action)[] { (text["menu.back"], back) }, settings: true);
            if (volumeSliders.Count == 0)
            {
                foreach (string label in new[] { text["settings.master"], text["settings.music"], text["settings.effects"] })
                {
                    var slider = Instantiate(volumeSliderPrefab, firstChoice.transform.parent);
                    ApplySliderFont(slider);
                    slider.Initialize(text, label, settingsButtonWidth);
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
            prompts.Show(text.FromSource(audioSettings.SettingsMessage) ?? text["settings.audioHelp"]);
        }

        /// <summary>Shows the current assignments for a single device and group of actions.</summary>
        private void BindingPage(bool pad, bool movement, Action leave, string message = null, int focus = 0)
        {
            var options = new List<(string, Action)>();
            Action back = movement ? () => BindingPage(pad, false, leave, focus: ActionCount(pad)) : () => Settings(leave, pad ? 1 : 0);
            var rows = controls.Rows.Where(row => row.Gamepad == pad && row.Movement == movement).ToList();
            foreach (var row in rows)
            {
                int index = options.Count;
                options.Add((text.FromSource(row.Label) + " ", () => Listen(row,
                    status => BindingPage(pad, movement, leave, status, index))));
            }
            if (!movement)
            {
                options.Add((text["settings.movement"], () => BindingPage(pad, true, leave)));
                if (pad)
                {
                    int rumbleIndex = options.Count;
                    string level = controls.RumbleLevel switch
                    {
                        0 => "settings.off", 1 => "settings.low", 2 => "settings.medium", _ => "settings.high"
                    };
                    options.Add((text.Format("settings.rumble", text[level]), () =>
                    {
                        string status = controls.CycleRumble() ? text["source.controls.saved"] : text["settings.rumbleFailed"];
                        BindingPage(true, false, leave, status, rumbleIndex);
                    }));
                }
                int resetIndex = options.Count;
                options.Add((text["settings.restore"], () => ConfirmReset(pad, status => BindingPage(pad, false, leave, status, resetIndex))));
            }
            options.Add((text["menu.back"], back));
            Show(text.Upper(text[pad ? "settings.controller" : "settings.keyboard"]),
                text[movement ? "settings.movement" : "settings.controls"],
                message ?? text["settings.rebind"], back, options, settings: true, focus: focus);
            for (int i = 0; i < rows.Count; i++) buttons[i].SetBinding(rows[i], prompts.Family);
        }

        /// <summary>Locates the movement button after this device's gameplay actions.</summary>
        private int ActionCount(bool pad) => controls.Rows.Count(row => row.Gamepad == pad && !row.Movement);

        /// <summary>Captures one input while suspending menu navigation and keeping pointer Cancel available.</summary>
        private void Listen(ControlBinding row, Action<string> back)
        {
            string prompt = !row.Gamepad ? "settings.keyPrompt" : row.Movement ? "settings.stick" : "settings.padPrompt";
            Show(text.Upper(text.FromSource(row.Label)), text["settings.listening"], text[prompt],
                controls.Cancel, new (string, Action)[] { (text["menu.cancel"], controls.Cancel) }, settings: true);
            navigation.sendNavigationEvents = false;
            controls.Listen(row, path =>
            {
                navigation.sendNavigationEvents = true;
                if (path == null) { back(text["settings.unchanged"]); return; }
                var other = controls.Conflict(row, path);
                if (other == null) { back(text.FromSource(controls.Apply(row, path, null))); return; }
                Action keep = () => back(text["settings.unchanged"]);
                Show(text["settings.conflict"], text["settings.swapTitle"],
                    text.Format("settings.swapHelp", $"[{other.Path}]", text.FromSource(other.Label), $"[{row.Path}]"),
                    keep, new (string, Action)[] { (text["menu.cancel"], keep),
                        (text["settings.swap"], () => back(text.FromSource(controls.Apply(row, path, other)))) }, settings: true);
            });
        }

        /// <summary>Confirms a device-scoped reset and keeps the other device's bindings intact.</summary>
        private void ConfirmReset(bool pad, Action<string> back)
        {
            Action keep = () => back(text["settings.keep"]);
            Show(text.Upper(text[pad ? "settings.controller" : "settings.keyboard"]), text["settings.resetTitle"], text["settings.resetHelp"],
                keep, new (string, Action)[] { (text["menu.cancel"], keep),
                    (text["settings.restore"], () => back(text.FromSource(controls.Reset(pad)))) }, settings: true);
        }
    }
}
