#if UNITY_EDITOR
using System.Collections;
using System.IO;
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
        private CampaignEnding Ending => canvas.GetComponentInChildren<CampaignEnding>();

        /// <summary>Fast-forward simulation only. Boot still owns the clear, persistence, input and presentation.</summary>
        private static void FinishRoute(GardenGame game, IFlightInput controls, string stage)
        {
            var world = (GardenEncounter)game.FlightWorld;
            while (world.Tick < 20000 && world.Hearts > 0 && !world.Cleared) world.Step(controls);
            Assert.That(world.Cleared, Is.True, $"{stage} {world.Heroine} tick {world.Tick}");
        }

        /// <summary>Run the authored Prism encounter on a disposable profile using the matching solo input track.</summary>
        private IEnumerator ClearPrism(Heroine heroine, bool practice = false)
        {
            const string id = "inside-the-prism";
            var stage = Resources.FindObjectsOfTypeAll<CampaignStage>().Single(s => s.stageId == id);
            var save = stage.PracticeEntry.Checkpoint(id);
            save.runId = System.Guid.NewGuid().ToString("N");
            save.recordsEligible = true;
            save.consecutive = 2;
            save.heroine = heroine.ToString();
            save.score = 7450;
            save.missingHistory = false;
            var store = new EasySaveRunStore(profile);
            store.Save(save);
            campaignStore = store;
            if (practice) new EasySavePracticeStore(profile).Unlock(id);
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            if (practice)
            {
                yield return PadChoose("Practice");
                yield return PadChoose("Inside the Prism");
                yield return Tap(true, Key.Enter, GamepadButton.South);
                yield return PadChoose("Normal");
            }
            else
            {
                // Start the solo track on the first flight frame, before the menu tap delay can consume inputs.
                InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.South));
                yield return null;
                InputSystem.QueueStateEvent(gamepad, new GamepadState());
            }
            var game = Game.GetComponent<GardenGame>();
            if (!practice) Assert.That(game.FlightTick, Is.EqualTo(0));
            var world = (GardenEncounter)game.FlightWorld;
            Assert.That(world.Heroine, Is.EqualTo(heroine));
            var solos = JsonUtility.FromJson<FlightReplay>(File.ReadAllText("Tools/Playtests/PrismSolos.json"));
            FinishRoute(game, solos.Open(heroine.ToString()), id);
            while (game.FlightTick.HasValue) yield return null;
            yield return null;
            Assert.That(Ending != null, Is.EqualTo(!practice));
            if (practice)
            {
                Assert.That(store.Load().score, Is.EqualTo(save.score));
                Assert.That(store.LoadLedger().clears, Is.Empty);
                Assert.That(store.LoadLedger().unlocked, Is.Empty);
                yield break;
            }
            Assert.That(store.Load(), Is.Null);
            var ledger = store.LoadLedger();
            Assert.That(ledger.clears.Single().totalScore, Is.EqualTo(world.Score));
            Assert.That(ledger.unlocked, Does.Contain(CampaignClearLedger.Campaign));
            Assert.That(ledger.unlocked, Does.Contain("extended-mix"));
            Assert.That(ledger.unlocked, Does.Not.Contain(CampaignClearLedger.OneCredit));
            Assert.That(new EasySavePracticeStore(profile).Load(), Does.Contain(id));
            Assert.That(Ending.transform.Find("First light/Heroine").GetComponent<Image>().sprite.name,
                Does.StartWith(heroine.ToString()));
        }

        /// <summary>Capture the same instant at the two target aspect ratios.</summary>
        private static void EndingFrames(string name)
        {
            SaveFrame(name + "-720", 720);
            SaveFrame(name + "-800");
        }

        /// <summary>Preview the real-time sleeve and check that Victory and its scorecard retain focus in order.</summary>
        [UnityTest, Timeout(75000)]
        public IEnumerator CampaignEndingPreview()
        {
            yield return ClearPrism(Heroine.DiscoQueen);
            var ending = Ending;
            var music = Game.GetComponents<AudioSource>().Single(source => source.loop);
            var track = music.clip;
            Assert.That(track.name, Is.EqualTo("Inside the Prism"));
            var durations = Resources.FindObjectsOfTypeAll<ShortGardenArt>().Single().endingSeconds;
            while (ending.Elapsed < durations.x * .33f) yield return null;
            EndingFrames("Dawn");
            while (ending.Elapsed < durations.x * .68f) yield return null;
            EndingFrames("Sunrise");
            while (ending.Elapsed < durations.x + durations.y * .22f) yield return null;
            EndingFrames("DJ");
            while (ending.Elapsed < durations.x + durations.y * .74f) yield return null;
            EndingFrames("Disco");
            while (ending.Elapsed < durations.x + durations.y + durations.z * .11f) yield return null;
            Assert.That(music.clip, Is.SameAs(track));
            Assert.That(music.isPlaying, Is.True);
            Assert.That(music.volume, Is.EqualTo(.24f * .93f).Within(.001f));
            EndingFrames("Credits");
            while (ending.Elapsed < durations.x + durations.y + durations.z * .9f) yield return null;
            EndingFrames("Credits-tail");
            while (ending) yield return null;
            yield return ViewEndStats("Victory");
            Assert.That(Label("kicker").text, Is.EqualTo("CAMPAIGN CLEAR"));
            Assert.That(Label("campaignStats").isActiveAndEnabled, Is.True);
        }

        /// <summary>Hold submit across the handoff, then require a new button edge to open stats.</summary>
        private IEnumerator HoldEndingSkip(bool pad)
        {
            if (pad) InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.South));
            else InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
            yield return new WaitForSecondsRealtime(.5f);
            Assert.That(Ending, Is.Null);
            Assert.That(Label("title").text, Is.EqualTo("Victory"));
            Assert.That(Label("levelStats").isActiveAndEnabled, Is.False);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return ViewEndStats("Victory", pad);
            Assert.That(Label("kicker").text, Is.EqualTo("CAMPAIGN CLEAR"));
        }

        /// <summary>Submit during the first shot using keyboard navigation.</summary>
        [UnityTest]
        public IEnumerator CampaignEndingKeyboardSkip()
        {
            yield return ClearPrism(Heroine.SpaceRacer);
            yield return HoldEndingSkip(false);
        }

        /// <summary>Clear all ten stages through Boot. Run with -sg-replay to check the QA bypass instead.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator CampaignEndingControllerExit()
        {
            bool qa = System.Environment.GetCommandLineArgs().Contains("-sg-replay");
            var store = new EasySaveRunStore(profile);
            campaignStore = store;
            new EasySaveDisplayStore(profile).Save(new DisplayPreferences(100, true, false));
            new EasySaveAudioStore(profile).Save(new AudioLevels(100, 0, 100));
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            var game = Game.GetComponent<GardenGame>();
            var routes = JsonUtility.FromJson<FlightReplay>(File.ReadAllText("Tools/Playtests/Campaign.json"));
            yield return PadChoose("Play");
            if (!qa) yield return Tap(false, Key.Enter, GamepadButton.South);
            foreach (var track in routes.stages)
            {
                if (!qa && track == routes.stages[^1])
                {
                    yield return SceneManager.UnloadSceneAsync(boot);
                    yield return LoadBoot();
                    game = Game.GetComponent<GardenGame>();
                    Assert.That(FirstChoice.GetComponentInChildren<Text>().text, Is.EqualTo("Continue"));
                }
                // Two routes begin firing at tick zero. Take over on the exact frame that opens flight.
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Assert.That(game.FlightTick, Is.EqualTo(0), track.stageId);
                if (!qa && track.stageId == "electric-city")
                {
                    // Include the tram rescue and the first Spectrum Break through real input bindings.
                    yield return FlyWithGamepad(game, track, false, stopAt: 1600);
                    InputSystem.QueueStateEvent(gamepad, new GamepadState());
                }
                FinishRoute(game, routes.Open(track.stageId), track.stageId);
                while (game.FlightTick.HasValue) yield return null;
                yield return null;
                Assert.That(Ending != null, Is.EqualTo(!qa && track == routes.stages[^1]), track.stageId);
                if (!qa) Assert.That(new EasySavePracticeStore(profile).Load(), Does.Contain(track.stageId));
            }
            Assert.That(store.Load(), Is.Null);
            var ledger = store.LoadLedger();
            if (qa)
            {
                Assert.That(ledger.clears, Is.Empty);
                yield return ViewEndStats("Victory");
                yield break;
            }
            Assert.That(ledger.clears.Select(c => c.stageId), Is.EqualTo(routes.stages.Select(s => s.stageId)));
            Assert.That(ledger.Leaders("Normal").Single().totalScore, Is.EqualTo(ledger.clears.Sum(c => c.score)));
            Assert.That(ledger.unlocked, Is.SupersetOf(CampaignClearLedger.Awards.Take(10).ToArray()));
            Assert.That(ledger.unlocked, Is.SupersetOf(new[] { CampaignClearLedger.OneCredit, "extended-mix", "glam-rock", "sold-out" }));
            var sleeve = Ending.transform.Find("Back sleeve");
            while (!sleeve.gameObject.activeSelf) yield return null;
            Assert.That(Game.GetComponents<AudioSource>().Single(source => source.loop).volume, Is.Zero);
            yield return HoldEndingSkip(true);
        }

        /// <summary>Clearing the same level in Practice must lead straight to its own results.</summary>
        [UnityTest]
        public IEnumerator CampaignEndingBypassedInPractice()
        {
            yield return ClearPrism(Heroine.GlamRock, true);
            yield return ViewEndStats("Victory");
            Assert.That(Label("kicker").text, Is.EqualTo("PRACTICE CLEAR · NORMAL"));
            Assert.That(Label("campaignStats").isActiveAndEnabled, Is.False);
        }
    }
}
#endif
