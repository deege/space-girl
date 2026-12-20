using System.Collections;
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
        private CampaignFailure Failure => canvas.GetComponentInChildren<CampaignFailure>();

        /// <summary>Advance a stationary pilot through the real damage and recovery rules on the current stage.</summary>
        private IEnumerator LoseAttempt()
        {
            var game = Game.GetComponent<GardenGame>();
            var world = (GardenEncounter)game.FlightWorld;
            var idle = new RestingPilot();
            while (world.Hearts > 0 && !world.Cleared && world.Tick < 20000) world.Step(idle);
            Assert.That(world.Hearts, Is.Zero);
            while (game.FlightTick.HasValue) yield return null;
        }

        /// <summary>Resume a saved score, then watch the whole one-shot presentation on the scorecard.</summary>
        [UnityTest]
        public IEnumerator CampaignFailurePreview()
        {
            var save = StageEntry.Starter.Checkpoint("chrome-canyon");
            save.heroine = nameof(Heroine.DiscoQueen);
            save.score = 7450;
            slot.Current = save;
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return PadChoose("Continue");
            Assert.That(Failure, Is.Null);
            Assert.That(Label("score").text, Does.Contain("007450"));
            yield return LoseAttempt();
            if (System.Environment.GetCommandLineArgs().Contains("-sg-replay"))
            {
                yield return new WaitForSecondsRealtime(3.2f);
                Assert.That(Failure, Is.Null);
                Assert.That(Label("levelStats").isActiveAndEnabled, Is.True);
                yield break;
            }
            Assert.That(Failure, Is.Null);
            yield return new WaitForSecondsRealtime(.28f);
            Assert.That(Label("score").isActiveAndEnabled, Is.True);
            Assert.That(Label("score").text, Does.Contain("007450"));
            Assert.That(FirstChoice, Is.Null);
            Assert.That(Game.GetComponentsInChildren<SpriteRenderer>().Any(s =>
                s.enabled && s.name == "Combat FX" && s.sprite.name == "Nova"), Is.True);
            SaveFrame("PilotBurst-720", 720);
            SaveFrame("PilotBurst-800");
            float deadline = Time.realtimeSinceStartup + 2;
            while (!Failure && Time.realtimeSinceStartup < deadline) yield return null;
            var shot = Failure;
            Assert.That(shot, Is.Not.Null);
            Assert.That(shot.transform.Find("Evil DJ").GetComponent<RawImage>().isActiveAndEnabled, Is.True);
            Assert.That(Label("campaignStats").text, Does.Contain("7,450"));
            Assert.That(shot.transform.Find("Screen/Transmission").GetComponent<Image>().sprite.name, Is.EqualTo("RunEndedDiscoQueen"));
            var snow = shot.transform.Find("Static").GetComponent<RawImage>();
            var line = shot.transform.Find("Carrier").GetComponent<Image>();
            foreach (var (time, frame) in new[] { (.1f, "Transmission"), (.26f, "Static"), (.5f, "Carrier"), (.74f, "SignalLost"), (1f, "StillDancing") })
            {
                while (shot.Progress < time) yield return null;
                if (time < 1) Assert.That(FirstChoice, Is.Null);
                else yield return WaitForFailureChoices();
                if (frame == "Static")
                {
                    Assert.That(snow.color.a, Is.EqualTo(1));
                    Assert.That(snow.uvRect.yMin * snow.texture.height, Is.GreaterThanOrEqualTo(32));
                    Assert.That(snow.uvRect.yMax * snow.texture.height, Is.LessThanOrEqualTo(192));
                    Assert.That(snow.transform.localScale.y, Is.EqualTo(1));
                }
                if (frame == "Carrier")
                {
                    Assert.That(snow.transform.localScale.y, Is.Zero);
                    Assert.That(line.enabled, Is.True);
                    Assert.That(line.color, Is.EqualTo(Color.white));
                }
                SaveFrame(frame + "-720", 720);
                SaveFrame(frame + "-800");
            }
            var eye = shot.transform.Find("Glance");
            var still = eye.localPosition;
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(eye.localPosition, Is.EqualTo(still));
            Assert.That(line.enabled, Is.False);
            Assert.That(snow.transform.localScale.y, Is.Zero);
            Assert.That(shot.transform.Find("Screen/Transmission").GetComponent<Image>().color.a, Is.Zero);
            Assert.That(shot.transform.Find("Screen").GetComponent<Image>().color, Is.EqualTo(Color.black));
            yield return Tap(true, Key.None, GamepadButton.East);
            Assert.That(Failure, Is.Null);
            Assert.That(slot.Current, Is.SameAs(save));
            yield return PadChoose("Continue");
            Assert.That(Failure, Is.Null);
            Assert.That(Label("score").text, Does.Contain("007450"));
        }

        /// <summary>Wait for the portrait to settle and the normal results focus to appear.</summary>
        private IEnumerator WaitForFailureChoices()
        {
            float deadline = Time.realtimeSinceStartup + 6;
            while (!FirstChoice && Time.realtimeSinceStartup < deadline)
            {
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.Null);
                yield return null;
            }
            Assert.That(Failure, Is.Not.Null);
            Assert.That(Failure.Progress, Is.EqualTo(1));
            Assert.That(FirstChoice, Is.Not.Null);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(FirstChoice.gameObject));
        }

        /// <summary>Hold submit through the loss, then retry twice and leave on the third attempt.</summary>
        [UnityTest]
        public IEnumerator CampaignFailureRetryAfterVignette()
        {
            var store = new EasySaveRunStore(profile);
            var game = Game.GetComponent<GardenGame>();
            game.SaveStore = store;
            yield return Choose("Play");
            yield return ConfirmCampaign(false);
            var music = Game.GetComponents<AudioSource>().Single(source => source.loop);
            foreach (bool pad in new[] { false, true })
            {
                if (pad) InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.South));
                else InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                yield return null;
                yield return LoseAttempt();
                yield return WaitForFailureChoices();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.QueueStateEvent(gamepad, new GamepadState());
                yield return null;
                yield return Tap(pad, Key.RightArrow, GamepadButton.DpadRight);
                Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text, Is.EqualTo("Retry Level"));
                yield return Tap(pad, Key.Enter, GamepadButton.South);
                Assert.That(game.FlightTick, Is.Not.Null);
                AssertFreshHud();
                Assert.That(Failure, Is.Null);
                Assert.That(music.clip.name, Is.EqualTo("Midnight Garden"));
                Assert.That(Game.GetComponents<AudioSource>().Count(s => s.isPlaying && s != music), Is.Zero);
                yield return new WaitForSecondsRealtime(1.1f);
                Assert.That(Failure, Is.Null);
                Assert.That(game.FlightTick, Is.Not.Null);
                Assert.That(Game.transform.Find("Midnight Garden/Space Girl").gameObject.activeSelf, Is.True);
            }
            yield return LoseAttempt();
            yield return WaitForFailureChoices();
            yield return Tap(false, Key.Enter, GamepadButton.South);
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.That(Label("title").text, Is.EqualTo("Space Girl"));
            Assert.That(canvas.GetComponentsInChildren<CampaignFailure>(true), Is.Empty);
            Assert.That(Game.GetComponents<AudioSource>().Count(s => s.isPlaying && s != music), Is.Zero);
            Assert.That(store.Load(), Is.Null);
            Assert.That(store.LoadLedger().clears, Is.Empty);
            Assert.That(new ArcadeScores(profile).Read("midnight-garden", "Normal"), Is.Empty);
        }

        /// <summary>Only the terminal heart opens campaign results. A boss rehearsal retains ordinary results.</summary>
        [UnityTest]
        public IEnumerator CampaignFailureOnlyOnLastHeart()
        {
            yield return Choose("Play");
            yield return ConfirmCampaign(false);
            var game = Game.GetComponent<GardenGame>();
            var world = (GardenEncounter)game.FlightWorld;
            while (world.Hearts == 3 && world.Tick < 1500) yield return null;
            Assert.That(world.Hearts, Is.EqualTo(2));
            Assert.That(Failure, Is.Null);
            while (game.FlightTick is int tick && tick < 3600) yield return null;
            Assert.That(Failure, Is.Null);
            yield return Tap(false, Key.RightArrow, GamepadButton.DpadRight);
            yield return Tap(false, Key.Enter, GamepadButton.South);
            Assert.That(FirstChoice, Is.Null);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(Failure, Is.Not.Null);
            yield return Tap(false, Key.Escape, GamepadButton.East);
            yield return WaitForFailureChoices();
            Assert.That(Label("levelStats").text.Split('\n')[4], Is.EqualTo("3"));
            Assert.That(Label("campaignStats").isActiveAndEnabled, Is.True);
            yield return Tap(false, Key.Escape, GamepadButton.East);
            yield return PadChoose("Arcade");
            yield return PadChoose("Boss Revue");
            yield return PadChoose("Side A  /  01–05");
            yield return PadChoose("Midnight Garden");
            yield return PadChoose("Solar Bloom");
            yield return Tap(true, Key.Enter, GamepadButton.South);
            yield return LoseAttempt();
            yield return new WaitForSecondsRealtime(3.2f);
            Assert.That(Failure, Is.Null);
            Assert.That(Label("levelStats").isActiveAndEnabled, Is.True);
        }
    }
}
