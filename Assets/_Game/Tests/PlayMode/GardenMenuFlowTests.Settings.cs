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
            yield return Tap(false, Key.P, GamepadButton.South);
            Assert.That(Label("title").text, Is.EqualTo("Paused"));
            yield return Choose("Resume");
            yield return Tap(true, Key.None, GamepadButton.RightShoulder);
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
            yield return Choose("Fire ");
            yield return Tap(false, Key.Escape, GamepadButton.South);
            Assert.That(Label("hint").text, Is.EqualTo("Binding unchanged."));
            yield return Choose("Fire ");
            yield return Tap(false, Key.X, GamepadButton.South);
            yield return Choose("Swap");
            var store = new EasySaveBindingStore(profile);
            Assert.That(store.Load().ToLowerInvariant(), Does.Contain("<keyboard>/x"));
            yield return Choose("Restore defaults");
            yield return Choose("Restore defaults");
            Assert.That(store.Load().ToLowerInvariant(), Does.Not.Contain("<keyboard>/x"));
        }
    }
}
