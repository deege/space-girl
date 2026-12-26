using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SpaceGirl.Tests
{
    internal sealed partial class GardenMenuFlowTests
    {
        /// <summary>Submits the matching visible uGUI button with a device through the UI action map.</summary>
        private IEnumerator Choose(string prefix, bool pad = false)
        {
            var choice = canvas.GetComponentsInChildren<Button>().First(b =>
                b.GetComponentInChildren<Text>().text.StartsWith(prefix, StringComparison.Ordinal));
            EventSystem.current.SetSelectedGameObject(choice.gameObject);
            yield return Tap(pad, Key.Enter, GamepadButton.South);
        }

        /// <summary>Cancel without changing the profile, then select a native script and restore it across Boot.</summary>
        [UnityTest]
        public IEnumerator LanguageDropdownPersistsAndCancels()
        {
            yield return Choose("Settings");
            yield return Choose("Language", true);
            var events = EventSystem.current;
            Assert.That(events.currentSelectedGameObject.name, Is.EqualTo("System default"));
            yield return Tap(true, Key.None, GamepadButton.DpadDown);
            Assert.That(events.currentSelectedGameObject.name, Is.EqualTo("Български"));
            yield return Tap(false, Key.Escape, GamepadButton.East);
            Assert.That(events.currentSelectedGameObject.GetComponentInChildren<Text>().text, Does.StartWith("Language"));
            Assert.That(new EasySaveDisplayStore(profile).Load().language, Is.Null.Or.Empty);
            Assert.That(Label("title").text, Is.EqualTo("Settings"));
            yield return Choose("Language");
            yield return Choose("日本語", true);
            Assert.That(Label("title").text, Is.EqualTo("設定"));
            Assert.That(new EasySaveDisplayStore(profile).Load().language, Is.EqualTo("ja"));
            yield return Tap(false, Key.Escape, GamepadButton.East);
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return Choose("設定");
            yield return Choose("言語");
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("日本語"));
            yield return Choose("English");
            Assert.That(Label("title").text, Is.EqualTo("Settings"));
            yield return Choose("Language");
            yield return Choose("System default");
            Assert.That(new EasySaveDisplayStore(profile).Load().language, Is.Null.Or.Empty);
        }

        /// <summary>Change the active catalog from pause and check that the existing run and carousel both update.</summary>
        [UnityTest]
        public IEnumerator LanguageDropdownUpdatesPausedFlight()
        {
            yield return Choose("Play");
            yield return ConfirmCampaign(false);
            yield return Tap(true, Key.None, GamepadButton.Start);
            yield return Choose("Settings");
            yield return Choose("Language");
            yield return Choose("Deutsch");
            yield return Choose("Zurück");
            yield return Choose("Weiter");
            Assert.That(Label("score").text, Does.Contain("Punkte"));
            yield return Tap(true, Key.None, GamepadButton.Start);
            yield return Choose("Hauptmenü");
            yield return Choose("Spielen");
            Assert.That(Label("Record title").text, Is.EqualTo("Wähle deine Heldin"));
        }

        /// <summary>Adjusts each channel using the D-pad, reloads the disk profile, and checks menu and flight gains.</summary>
        [UnityTest]
        public IEnumerator AudioSlidersPersistControllerMix()
        {
            yield return PadChoose("Settings");
            yield return PadChoose("Audio");
            var sliders = canvas.GetComponentsInChildren<GardenPercentSlider>();
            Assert.That(sliders.Select(s => s.Percent), Is.EqualTo(new[] { 100, 100, 100 }));
            var sources = Game.GetComponents<AudioSource>();
            var music = sources.Single(source => source.loop);
            var effects = sources.Where(source => source != music && source.volume > 0).ToArray();
            Assert.That(effects, Is.Not.Empty);
            var library = Resources.FindObjectsOfTypeAll<SoundLibrary>().Single();
            Assert.That(music.clip, Is.SameAs(library.menu.Clip));
            float menuVolume = .24f * library.menu.Gain;
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(sliders[0].gameObject));
            yield return Tap(true, Key.None, GamepadButton.DpadLeft);
            Assert.That(music.volume, Is.EqualTo(menuVolume * .95f).Within(.0001f));
            Assert.That(effects.Select(source => source.volume), Is.All.EqualTo(.95f).Within(.0001f));
            yield return Tap(true, Key.None, GamepadButton.DpadDown);
            yield return Tap(true, Key.None, GamepadButton.DpadLeft);
            yield return Tap(true, Key.None, GamepadButton.DpadLeft);
            Assert.That(music.volume, Is.EqualTo(menuVolume * .95f * .9f).Within(.0001f));
            Assert.That(effects.Select(source => source.volume), Is.All.EqualTo(.95f).Within(.0001f));
            yield return Tap(true, Key.None, GamepadButton.DpadDown);
            yield return Tap(true, Key.None, GamepadButton.DpadLeft);
            yield return Tap(true, Key.None, GamepadButton.DpadLeft);
            Assert.That(effects.Select(source => source.volume), Is.All.EqualTo(.95f * .9f).Within(.0001f));
            Assert.That(music.volume, Is.EqualTo(menuVolume * .95f * .9f).Within(.0001f));
            yield return Tap(true, Key.None, GamepadButton.DpadUp);
            yield return Tap(true, Key.None, GamepadButton.DpadRight);
            Assert.That(sliders[1].Percent, Is.EqualTo(95));
            yield return Tap(true, Key.None, GamepadButton.DpadLeft);
            yield return Tap(true, Key.None, GamepadButton.DpadLeft);
            Assert.That(sliders.Select(s => s.Percent), Is.EqualTo(new[] { 95, 85, 90 }));
            yield return Tap(true, Key.None, GamepadButton.East);
            Assert.That(Label("title").text, Is.EqualTo("Settings"));
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text, Is.EqualTo("Audio"));

            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            var restored = Game.GetComponents<AudioSource>();
            music = restored.Single(source => source.loop);
            Assert.That(music.volume, Is.EqualTo(menuVolume * .95f * .85f).Within(.0001f));
            yield return PadChoose("Play");
            yield return ConfirmCampaign(true);
            var garden = Resources.FindObjectsOfTypeAll<CampaignStage>().First(stage => stage.stageId == "midnight-garden");
            Assert.That(music.volume, Is.EqualTo(.43f * garden.musicLevel * .01f * .95f * .85f).Within(.0001f));
            yield return Tap(true, Key.None, GamepadButton.Start);
            yield return PadChoose("Settings");
            yield return PadChoose("Audio");
            sliders = canvas.GetComponentsInChildren<GardenPercentSlider>();
            Assert.That(sliders.Select(s => s.Percent), Is.EqualTo(new[] { 95, 85, 90 }));
            sliders[0].value = 0;
            Assert.That(restored.All(source => source.volume == 0), Is.True);
        }

        /// <summary>Changes display options with the D-pad, reloads them, then observes two real player hits.</summary>
        [UnityTest]
        public IEnumerator DisplayControllerSettingsPersistAndApplyToFlight()
        {
            yield return PadChoose("Settings");
            yield return PadChoose("Display");
            var slider = canvas.GetComponentInChildren<GardenPercentSlider>();
            Assert.That(slider.Percent, Is.EqualTo(100));
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(slider.gameObject));
            yield return Tap(true, Key.None, GamepadButton.DpadLeft);
            Assert.That(slider.Percent, Is.EqualTo(95));
            yield return Tap(true, Key.None, GamepadButton.DpadDown);
            yield return Tap(true, Key.None, GamepadButton.South);
            yield return Tap(true, Key.None, GamepadButton.DpadDown);
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text, Does.EndWith("On"));
            Assert.That(File.Exists(Path.Combine(profile, "Display.es3")), Is.True);
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return PadChoose("Play");
            yield return ConfirmCampaign(true);
            var hud = canvas.GetComponentsInChildren<RectTransform>().Single(r => r.name == "Flight HUD");
            Assert.That(hud.localScale.x, Is.EqualTo(.95f).Within(.0001f));
            Assert.That(hud.rect.width * hud.localScale.x,
                Is.EqualTo(((RectTransform)hud.parent).rect.width).Within(.1f));
            yield return CheckReducedFlashHit(true);
            yield return Tap(true, Key.None, GamepadButton.Start);
            yield return PadChoose("Settings");
            yield return PadChoose("Display");
            Assert.That(canvas.GetComponentInChildren<GardenPercentSlider>().Percent, Is.EqualTo(95));
            yield return Tap(true, Key.None, GamepadButton.DpadDown);
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text, Does.EndWith("On"));
            yield return Tap(true, Key.None, GamepadButton.DpadDown);
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text, Does.EndWith("On"));
            yield return Tap(true, Key.None, GamepadButton.South);
            yield return Tap(true, Key.None, GamepadButton.East);
            yield return Tap(true, Key.None, GamepadButton.East);
            yield return PadChoose("Retry");
            yield return CheckReducedFlashHit(false);
            Assert.That(new EasySaveDisplayStore(profile).Load().screenShake, Is.False);

            var world = Game.transform.Find("Midnight Garden");
            float deadline = Time.realtimeSinceStartup + 10;
            var title = Label("title");
            while (!title.isActiveAndEnabled && Time.realtimeSinceStartup < deadline)
            {
                Assert.That((Vector2)world.localPosition, Is.EqualTo(Vector2.zero));
                yield return null;
            }
            Assert.That(Label("kicker").text, Is.EqualTo("RUN ENDED"));
            var failure = canvas.GetComponentInChildren<CampaignFailure>();
            Assert.That(failure, Is.Not.Null);
            var carrier = failure.transform.Find("Carrier").GetComponent<Image>();
            var snow = failure.transform.Find("Static").GetComponent<RawImage>();
            var patch = snow.uvRect;
            while (failure.Progress < .65f)
            {
                Assert.That(carrier.enabled, Is.False);
                Assert.That(snow.uvRect, Is.EqualTo(patch));
                yield return null;
            }
        }

        /// <summary>Waits for the first aimed seed and samples the pilot, hit marker, and playfield until shake settles.</summary>
        private IEnumerator CheckReducedFlashHit(bool shakeExpected)
        {
            var world = Game.transform.Find("Midnight Garden");
            var pilot = world.Find("Space Girl");
            var pilotArt = pilot.Find("Drawn heroine").GetComponent<SpriteRenderer>();
            var hitbox = pilot.Find("Torso hitbox").GetComponent<SpriteRenderer>();
            var hearts = Label("hearts");
            float deadline = Time.realtimeSinceStartup + 15;
            while (FilledSlots(hearts) != 2 && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(FilledSlots(hearts), Is.EqualTo(2));
            float peak = 0;
            float until = Time.time + .45f;
            do
            {
                peak = Mathf.Max(peak, ((Vector2)world.localPosition).magnitude);
                Assert.That(pilotArt.enabled && pilotArt.gameObject.activeInHierarchy && pilotArt.color.a == 1 && hitbox.enabled, Is.True);
                Assert.That(hitbox.color.g, Is.GreaterThan(hitbox.color.r));
                yield return null;
            } while (Time.time < until);
            if (shakeExpected) Assert.That(peak, Is.InRange(.001f, .04f));
            else Assert.That(peak, Is.Zero);
            Assert.That((Vector2)world.localPosition, Is.EqualTo(Vector2.zero));
        }

        /// <summary>Older control profiles default to High. Off survives binding resets and a fresh Boot.</summary>
        [UnityTest]
        public IEnumerator ControllerRumblePersistsAcrossBoot()
        {
            var store = new EasySaveBindingStore(profile);
            yield return Choose("Settings");
            yield return Choose("Keyboard");
            yield return Choose("Pause");
            yield return Tap(false, Key.P, GamepadButton.South);
            Assert.That(store.Load(), Is.Not.Empty);
            Assert.That(store.LoadRumble(-1), Is.EqualTo(-1));
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return Choose("Settings");
            yield return Choose("Controller", true);
            Assert.That(canvas.GetComponentsInChildren<Button>().Select(b => b.GetComponentInChildren<Text>().text),
                Does.Contain("Controller rumble    ·    High"));
            yield return Choose("Controller rumble", true);
            foreach (string level in new[] { "Off", "Low", "Medium", "High" })
            {
                Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text,
                    Does.EndWith(level));
                yield return Tap(true, Key.None, GamepadButton.South);
            }
            yield return Choose("Restore defaults");
            yield return Choose("Restore defaults");
            Assert.That(store.LoadRumble(3), Is.Zero);
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return Choose("Settings");
            yield return Choose("Controller");
            yield return Choose("Controller rumble");
            Assert.That(store.LoadRumble(3), Is.EqualTo(1));
        }

        /// <summary>Rebinds both devices, reopens Boot from disk and pauses flight with each new binding.</summary>
        [UnityTest]
        public IEnumerator SettingsPersistBothDevicesAcrossBoot()
        {
            yield return Choose("Settings");
            yield return Choose("Keyboard");
            yield return Choose("Pause");
            Assert.That(Label("title").text, Is.EqualTo("Listening…"));
            yield return Tap(true, Key.None, GamepadButton.RightShoulder);
            Assert.That(Label("title").text, Is.EqualTo("Listening…"));
            yield return Tap(false, Key.P, GamepadButton.South);
            Assert.That(Label("hint").text, Is.EqualTo("Controls saved."));
            yield return Choose("Back");
            yield return Choose("Controller", true);
            yield return Choose("Pause", true);
            yield return Tap(true, Key.None, GamepadButton.RightShoulder);
            Assert.That(Label("hint").text, Is.EqualTo("Controls saved."));
            Assert.That(File.Exists(Path.Combine(profile, "Controls.es3")), Is.True);

            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return Choose("Play");
            yield return ConfirmCampaign(false);
            yield return Tap(false, Key.P, GamepadButton.South);
            Assert.That(Label("title").text, Is.EqualTo("Paused"));
            var game = Game.GetComponent<GardenGame>();
            yield return Choose("Resume");
            Assert.That(Label("title").isActiveAndEnabled, Is.False);
            int? resumed = game.FlightTick;
            Assert.That(resumed, Is.Not.Null);
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(game.FlightTick, Is.GreaterThan(resumed.Value));
            yield return Tap(true, Key.None, GamepadButton.RightShoulder);
            Assert.That(game.FlightTick, Is.Null);
            Assert.That(Label("title").isActiveAndEnabled, Is.True);
            Assert.That(Label("title").text, Is.EqualTo("Paused"));
        }

        /// <summary>Rejects incidental device input, allows cancellation and swaps conflicting keys only on confirmation.</summary>
        [UnityTest]
        public IEnumerator SettingsSwapCancelAndReset()
        {
            yield return Choose("Settings");
            yield return Choose("Keyboard");
            yield return Choose("Fire ");
            yield return Tap(false, Key.X, GamepadButton.South);
            Assert.That(Label("title").text, Is.EqualTo("Swap controls?"));
            yield return Choose("Cancel");
            AssertBindings("z", "x");
            yield return Choose("Fire ");
            yield return Tap(false, Key.Escape, GamepadButton.South);
            Assert.That(Label("hint").text, Is.EqualTo("Binding unchanged."));
            yield return Choose("Fire ");
            yield return Tap(false, Key.X, GamepadButton.South);
            yield return Choose("Swap");
            AssertBindings("x", "z");
            yield return Choose("Restore defaults");
            yield return Choose("Restore defaults");
            AssertBindings("z", "x");

            /// <summary>Check each primary key on its own row and on a fresh map loaded from disk.</summary>
            void AssertBindings(string fire, string bomb)
            {
                var asset = Resources.FindObjectsOfTypeAll<InputActionAsset>().First(a => a.name == "GardenControls");
                using var input = new GardenInput(asset, new EasySaveBindingStore(profile));
                foreach (var (action, key) in new[] { ("Fire", fire), ("Ground Bomb", bomb) })
                {
                    var row = input.Bindings.Rows.Single(r => !r.Gamepad && r.Label == action);
                    Assert.That(row.Path, Is.EqualTo("<Keyboard>/" + key).IgnoreCase, action);
                    var button = canvas.GetComponentsInChildren<Button>().Single(b => b.GetComponentInChildren<Text>().text == action + " ");
                    var glyph = button.transform.Find("Binding").GetComponent<RawImage>();
                    Assert.That(glyph.isActiveAndEnabled, Is.True, action);
                    Assert.That(glyph.texture.name, Is.EqualTo("keyboard_" + key), action);
                }
            }
        }
    }
}
