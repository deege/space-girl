using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SpaceGirl.Tests
{
    internal sealed partial class GardenMenuFlowTests
    {
        /// <summary>Confirms a campaign record and explicitly skips the sleeve in existing flight tests.</summary>
        private IEnumerator ConfirmCampaign(bool pad)
        {
            yield return Tap(pad, Key.Enter, GamepadButton.South);
            Assert.That(canvas.GetComponentInChildren<CampaignOpening>(), Is.Not.Null);
            yield return Tap(pad, Key.Enter, GamepadButton.South);
        }

        /// <summary>Watch a non-default heroine through all three cuts and capture the first controllable frame.</summary>
        [UnityTest]
        public IEnumerator OpeningPlaysIntoGarden()
        {
            var game = Game.GetComponent<GardenGame>();
            var music = Game.GetComponents<AudioSource>().Single(source => source.loop);
            var theme = music.clip;
            yield return Choose("Play");
            yield return Tap(false, Key.RightArrow, GamepadButton.DpadRight);
            yield return Tap(false, Key.Enter, GamepadButton.South);
            var opening = canvas.GetComponentInChildren<CampaignOpening>();
            Assert.That(opening, Is.Not.Null);
            float began = Time.unscaledTime - opening.Elapsed;
            foreach (var (time, layer) in new[] { (2.4f, "Earth"), (6f, "Mirror cage"), (9.5f, "Heroine") })
            {
                while (opening && opening.Elapsed < time) yield return null;
                Assert.That(game.FlightTick, Is.Null);
                Assert.That(music.clip, Is.SameAs(theme));
                Assert.That(opening.transform.Find(layer).GetComponent<Graphic>().enabled, Is.True);
                foreach (var part in new[] { "Evil DJ", "Turntables", "Bandstand", "Spill" })
                    Assert.That(opening.transform.Find(part).GetComponent<RawImage>().enabled, Is.EqualTo(layer == "Mirror cage"), part);
                if (layer == "Heroine")
                    Assert.That(opening.transform.Find(layer).GetComponent<Image>().sprite.name, Does.StartWith("DiscoQueen-"));
                CaptureOpening(layer);
            }
            while (opening && opening.Elapsed < 13) yield return null;
            Assert.That(Time.unscaledTime - began, Is.EqualTo(12).Within(.35f));
            Assert.That(game.FlightTick, Is.EqualTo(0));
            Assert.That(game.FlightWorld.Torso, Is.EqualTo(new System.Numerics.Vector2(220, 360)));
            Assert.That(music.clip.name, Is.EqualTo("Midnight Garden"));
            AssertFreshHud();
            CaptureOpening("Playable");
        }

        /// <summary>Use the same rendered Boot frame for the wide and Deck-sized checks.</summary>
        private static void CaptureOpening(string shot)
        {
            if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SPACE_GIRL_PLAYTEST_CAPTURES"))) return;
            SaveFrame(shot + "-720", 720);
            SaveFrame(shot + "-800");
        }

        /// <summary>Check the opening mix and reduced lighting using the saved display and audio profiles.</summary>
        [UnityTest]
        public IEnumerator OpeningHonorsReducedFlashesAndMute()
        {
            new EasySaveDisplayStore(profile).Save(new DisplayPreferences(100, true, false));
            new EasySaveAudioStore(profile).Save(new AudioLevels(100, 0, 100));
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return Choose("Play");
            yield return Tap(true, Key.None, GamepadButton.South);
            var opening = canvas.GetComponentInChildren<CampaignOpening>();
            while (opening && opening.Elapsed < 6) yield return null;
            Assert.That(opening.transform.Find("Reflection").GetComponent<RawImage>().enabled, Is.False);
            var light = opening.transform.Find("Spot");
            var rotation = light.localRotation;
            var decks = opening.transform.Find("Turntables");
            var deckPosition = decks.localPosition;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(light.localRotation, Is.EqualTo(rotation));
            Assert.That(decks.localPosition, Is.EqualTo(deckPosition));
            var music = Game.GetComponents<AudioSource>().Single(source => source.loop);
            Assert.That(music.volume, Is.Zero);
            yield return Tap(false, Key.Escape, GamepadButton.East);
            Assert.That(music.volume, Is.Zero);
            AssertFreshHud();
        }

        /// <summary>Check the separate effects fader and skip while the motor is winding down.</summary>
        [UnityTest]
        public IEnumerator OpeningSkipCutsOffPowerDown()
        {
            new EasySaveAudioStore(profile).Save(new AudioLevels(80, 0, 50));
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return Choose("Play");
            yield return Tap(false, Key.Enter, GamepadButton.South);
            var opening = canvas.GetComponentInChildren<CampaignOpening>();
            var effects = Game.GetComponents<AudioSource>().Where(source => !source.loop);
            Assert.That(effects.Any(source => source.isPlaying), Is.False);
            while (opening && opening.Elapsed < 2.6f) yield return null;
            var motor = effects.Single(source => source.isPlaying);
            Assert.That(motor.volume, Is.EqualTo(.4f).Within(.001f));
            yield return Tap(true, Key.None, GamepadButton.South);
            Assert.That(motor.isPlaying, Is.False);
            AssertFreshHud();
        }

        /// <summary>Hold both weapons across a first-shot skip, then verify fresh presses still work.</summary>
        [UnityTest]
        public IEnumerator OpeningSkipsOnBothDevices()
        {
            var game = Game.GetComponent<GardenGame>();
            foreach (bool pad in new[] { false, true })
            {
                yield return Choose("Play", pad);
                yield return Tap(pad, Key.Enter, GamepadButton.South);
                var opening = canvas.GetComponentInChildren<CampaignOpening>();
                Assert.That(opening.Elapsed, Is.LessThan(1));
                var glyph = Label("Skip").GetComponentInChildren<RawImage>().texture.name;
                Assert.That(glyph, Is.EqualTo(pad ? "switch_buttons_down" : "keyboard_return"));
                if (pad) InputSystem.QueueStateEvent(gamepad, new GamepadState()
                    .WithButton(GamepadButton.South).WithButton(GamepadButton.West));
                else InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter, Key.Z, Key.X));
                yield return new WaitForSecondsRealtime(.2f);
                Assert.That(game.FlightTick, Is.GreaterThan(0));
                Assert.That(game.FlightWorld.Shots, Is.Empty);
                Assert.That(canvas.GetComponentInChildren<CampaignOpening>(), Is.Null);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.QueueStateEvent(gamepad, new GamepadState());
                yield return null;
                yield return null;
                yield return Tap(pad, Key.Z, GamepadButton.South);
                Assert.That(game.FlightWorld.Shots.Any(shot => shot.Kind == ShotKind.Bolt), Is.True);
                yield return Tap(pad, Key.X, GamepadButton.West);
                Assert.That(game.FlightWorld.Shots.Any(shot => shot.Kind == ShotKind.Bomb), Is.True);
                yield return Tap(pad, Key.Escape, GamepadButton.Start);
                yield return Choose("Main Menu", pad);
            }
        }
    }
}
