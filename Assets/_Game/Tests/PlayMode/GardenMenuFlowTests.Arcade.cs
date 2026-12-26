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
        /// <summary>Verify the second row, mode heading, and restored selection after backing out of Score Attack.</summary>
        [UnityTest]
        public IEnumerator AttackAlbumsReturnToSelectedStage()
        {
            var unlocks = new EasySavePracticeStore(profile);
            foreach (var stage in Resources.FindObjectsOfTypeAll<CampaignStage>())
                unlocks.Unlock(stage.stageId);
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return PadChoose("Arcade");
            yield return PadChoose("Score Attack");
            var albums = canvas.GetComponentsInChildren<PracticeRecord>();
            Assert.That(albums.Length, Is.EqualTo(10));
            yield return Tap(true, Key.None, GamepadButton.DpadDown);
            yield return new WaitForSecondsRealtime(.25f);
            SaveFrame("Attack-albums");
            Assert.That(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject, Is.EqualTo(albums[5].gameObject));
            yield return Tap(true, Key.None, GamepadButton.South);
            Assert.That(Label("Record mode").text, Is.EqualTo("SCORE ATTACK"));
            SaveFrame("Attack-heroine");
            yield return Tap(true, Key.None, GamepadButton.East);
            Assert.That(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject,
                Is.EqualTo(canvas.GetComponentsInChildren<PracticeRecord>()[5].gameObject));
        }

        /// <summary>Open Solar Bloom through the first side of Boss Revue.</summary>
        private IEnumerator ChooseSolarBloom(bool capture = false)
        {
            yield return PadChoose("Arcade");
            yield return PadChoose("Boss Revue");
            if (capture) SaveFrame("Revue");
            yield return PadChoose("Side A  /  01–05");
            yield return PadChoose("Midnight Garden");
            yield return PadChoose("Solar Bloom");
        }

        /// <summary>Check that a rehearsal keeps its mode separate from the campaign.</summary>
        [UnityTest]
        public IEnumerator BossRevueShowsModeOnAlbum()
        {
            yield return ChooseSolarBloom(capture: true);
            Assert.That(Label("Record mode").text, Is.EqualTo("BOSS REVUE"));
            SaveFrame("Revue-heroine");
        }

        /// <summary>Exercise both locks before an arrival, then verify a defeat and a fresh single-stage restart.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator ScoreAttackUsesReachedStages()
        {
            yield return Choose("Arcade");
            Assert.That(Label("hint").text, Does.Contain("unlock Boss Rush"));
            Assert.That(canvas.GetComponentsInChildren<Button>().Any(b => b.GetComponentInChildren<Text>().text == "Boss Rush"), Is.False);
            yield return Choose("Score Attack");
            Assert.That(canvas.GetComponentsInChildren<Button>().Length, Is.EqualTo(1));
            yield return Choose("Back");
            yield return Choose("Back");
            yield return Choose("Play");
            yield return ConfirmCampaign(false);
            yield return Tap(false, Key.Escape, GamepadButton.Start);
            yield return Choose("Main Menu");
            yield return Choose("Arcade");
            yield return Choose("Score Attack");
            yield return Choose("Midnight Garden");
            Assert.That(Label("Record mode").text, Is.EqualTo("SCORE ATTACK"));
            yield return Tap(false, Key.Enter, GamepadButton.South);
            yield return Choose("Start Attempt");
            var game = Game.GetComponent<GardenGame>();
            Assert.That(game.Ranked, Is.False);
            AssertFreshHud();
            SaveFrame("Attack");
            while (game.FlightTick < 3600) yield return null;
            Assert.That(game.FlightTick, Is.Null);
            float timeout = Time.realtimeSinceStartup + 12;
            while ((!Label("title").isActiveAndEnabled || Label("title").text != "Score Attack") &&
                Time.realtimeSinceStartup < timeout) yield return null;
            var scores = new ArcadeScores(profile);
            Assert.That(scores.Read("midnight-garden", "Normal").Single().cleared, Is.False);
            SaveFrame("Attack-defeat");
            yield return Choose("Restart Attempt");
            AssertFreshHud();
            var previous = game.FlightWorld;
            yield return Tap(false, Key.Escape, GamepadButton.Start);
            yield return Choose("Restart Attempt");
            Assert.That(game.FlightTick, Is.Positive);
            Assert.That(game.FlightWorld, Is.Not.SameAs(previous));
            AssertFreshHud();
            Assert.That(Label("stage-name").text, Is.EqualTo("SCORE ATTACK · NORMAL · 1"));
            Assert.That(scores.Read("midnight-garden", "Normal").Length, Is.EqualTo(1));
            Assert.That(slot.Current, Is.Null);
        }

        private string CampaignPath => Path.Combine(profile, "Campaign.es3");

        /// <summary>Keep a byte-for-byte copy of the eligible entrance before Arcade opens.</summary>
        private byte[] SaveRankedCanyon(EasySaveRunStore store)
        {
            store.Save(RankedCanyonEntrance());
            return File.ReadAllBytes(CampaignPath);
        }

        /// <summary>Reopen Boot against the prepared campaign file.</summary>
        private IEnumerator ReloadCampaign(IRunSaveStore store)
        {
            campaignStore = store;
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
        }

        /// <summary>Fly a full stage on the standard kit without spending an eligible campaign entrance.</summary>
        [UnityTest, Timeout(360000)]
        public IEnumerator ScoreAttackCompletesWithoutConsumingContinue()
        {
            var store = new EasySaveRunStore(profile);
            var original = SaveRankedCanyon(store);
            yield return ReloadCampaign(store);
            yield return PadChoose("Arcade");
            yield return PadChoose("Score Attack");
            yield return PadChoose("Midnight Garden");
            yield return Tap(true, Key.None, GamepadButton.South);
            yield return PadChoose("Start Attempt");
            var track = CampaignReplay().stages.First();
            yield return FlyWithGamepad(Game.GetComponent<GardenGame>(), track, false);
            Assert.That(Label("title").text, Is.EqualTo("Score Attack"));
            var scores = new ArcadeScores(profile);
            var score = scores.Read("midnight-garden", "Normal").Single();
            Assert.That(score.cleared && score.points > 0, Is.True);
            Assert.That(scores.Read("chrome-canyon", "Normal"), Is.Empty);
            Assert.That(store.LoadLedger().clears, Is.Empty);
            Assert.That(File.ReadAllBytes(CampaignPath), Is.EqualTo(original));
            SaveFrame("Attack-complete");
        }

        /// <summary>Shorten boss health in memory while exercising every transition and the real campaign disk slot.</summary>
        [UnityTest, Timeout(90000)]
        public IEnumerator BossRushPreservesCampaign()
        {
            var store = new EasySaveRunStore(profile);
            store.RecordClear(new CampaignStageClear
            {
                runId = System.Guid.NewGuid().ToString("N"), stageId = "inside-the-prism", difficulty = "Hard", ticks = 15000
            }, null);
            var original = SaveRankedCanyon(store);
            yield return ReloadCampaign(store);
            yield return PadChoose("Arcade");
            SaveFrame("Arcade-unlocked");
            yield return PadChoose("Boss Rush");
            Assert.That(Label("Record mode").text, Is.EqualTo("BOSS RUSH"));
            SaveFrame("Rush-heroine");
            yield return Tap(true, Key.None, GamepadButton.DpadDown);
            yield return Tap(true, Key.None, GamepadButton.South);
            yield return PadChoose("Start Attempt");
            var game = Game.GetComponent<GardenGame>();
            Assert.That(game.Ranked, Is.False);
            string[] bosses = { "SolarEmpress", "IronMaestro", "BaronBellows", "MadameInkwell", "Thunderhead", "LuckySevens", "ReelMonster", "SaturnAscendant", "LadySol", "PrismPyramid" };
            int hearts = 3;
            foreach (string name in bosses)
            {
                var current = (GardenEncounter)game.FlightWorld;
                Assert.That(current.Difficulty, Is.EqualTo(PracticeDifficulty.Hard));
                Assert.That(current.Hearts, Is.EqualTo(hearts));
                Assert.That(current.Power, Is.EqualTo(1));
                Assert.That(current.Charges, Is.Zero);
                while (game.FlightTick < 12) yield return null;
                var boss = (Flower)current.Flowers.Single();
                Assert.That(boss.Enemy, Is.EqualTo(name));
                if (name == bosses[0])
                {
                    while (current.Hearts == 3 && game.FlightTick < 700) yield return null;
                    Assert.That(current.Hearts, Is.EqualTo(2));
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Z));
                }
                boss.Health = 1;
                SaveFrame("Rush-" + name);
                bool sawShockwave = false;
                while (game.FlightWorld == current && current.Tick < 1100)
                {
                    if (!sawShockwave && current.Flowers.Count == 0)
                        sawShockwave = game.GetComponentsInChildren<SpriteRenderer>().Any(mark =>
                            mark.enabled && mark.sprite && mark.sprite.name == "Spectrum" && mark.bounds.size.x > 9);
                    yield return null;
                }
                Assert.That(sawShockwave, Is.True, name);
                Assert.That(current.Cleared, Is.True, name);
                hearts = current.Hearts;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            var scores = new ArcadeScores(profile);
            Assert.That(scores.Read("boss-rush", "Hard").Single().cleared, Is.True);
            Assert.That(scores.Read("boss-rush", "Normal"), Is.Empty);
            Assert.That(scores.Read("chrome-canyon", "Hard"), Is.Empty);
            Assert.That(File.ReadAllBytes(CampaignPath), Is.EqualTo(original));
            SaveFrame("Rush-complete");
            yield return PadChoose("Restart Attempt");
            yield return null;
            Assert.That(game.FlightWorld.Flowers.Single().Enemy, Is.EqualTo(bosses[0]));
            Assert.That(((GardenEncounter)game.FlightWorld).Hearts, Is.EqualTo(3));
            Assert.That(File.ReadAllBytes(CampaignPath), Is.EqualTo(original));
        }
    }
}
