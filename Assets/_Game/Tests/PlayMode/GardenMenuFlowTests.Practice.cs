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
        /// <summary>Navigates from the actual focus to a visible menu choice using only D-pad and south button reports.</summary>
        private IEnumerator PadChoose(string label)
        {
            var buttons = canvas.GetComponentsInChildren<Button>();
            var target = Array.FindIndex(buttons, b => b.GetComponentInChildren<Text>().text == label);
            Assert.That(target, Is.GreaterThanOrEqualTo(0), label);
            var from = Array.FindIndex(buttons, b => b.gameObject == EventSystem.current.currentSelectedGameObject);
            Assert.That(from, Is.GreaterThanOrEqualTo(0), "Expected visible controller focus.");
            var direction = target < from ? GamepadButton.DpadUp : GamepadButton.DpadDown;
            int distance = Math.Abs(target - from);
            if (buttons[from].GetComponent<PracticeRecord>() && buttons[target].GetComponent<PracticeRecord>())
                direction = target < from ? GamepadButton.DpadLeft : GamepadButton.DpadRight;
            else if (buttons[from].navigation.selectOnDown == buttons[target]) distance = 1;
            else if (buttons[from].transform.position.y == buttons[target].transform.position.y)
                direction = target < from ? GamepadButton.DpadLeft : GamepadButton.DpadRight;
            for (int taps = distance; taps > 0; taps--)
                yield return Tap(true, Key.None, direction);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(buttons[target].gameObject), label);
            yield return Tap(true, Key.None, GamepadButton.South);
        }

        /// <summary>Checks that test access to every stage leaves permanent unlocks tied to campaign entry.</summary>
        [UnityTest]
        public IEnumerator PracticeRespectsCampaignUnlocks()
        {
            var unlocks = new EasySavePracticeStore(profile);
            yield return PadChoose("Practice");
            if (Debug.isDebugBuild)
            {
                Assert.That(canvas.GetComponentsInChildren<Button>().Select(b => b.GetComponentInChildren<Text>().text),
                    Is.EqualTo(new[] { "Midnight Garden", "Chrome Canyon", "The Great Balloon Race", "The Sky Is an Ocean", "The Electric City", "Pinball Paradise", "The Haunted Drive-In", "Saturn’s Roller Disco", "The Sun Factory", "Inside the Prism", "Back" }));
                yield return PadChoose("Inside the Prism");
                yield return Tap(true, Key.Enter, GamepadButton.South);
                yield return PadChoose("Normal");
                Assert.That(Label("stage-name").text, Is.EqualTo("PRACTICE · NORMAL · INSIDE THE PRISM"));
                yield return Tap(true, Key.None, GamepadButton.Start);
                yield return PadChoose("Main Menu");
            }
            else
            {
                Assert.That(Label("hint").text, Does.Contain("Play a level in Campaign"));
                yield return PadChoose("Back");
            }
            Assert.That(unlocks.Load(), Is.Empty);
            Assert.That(slot.Current, Is.Null);
            yield return PadChoose("Play");
            yield return ConfirmCampaign(true);
            Assert.That(unlocks.Load(), Is.EqualTo(new[] { "midnight-garden" }));
            yield return Tap(true, Key.None, GamepadButton.Start);
            yield return PadChoose("Main Menu");
            yield return PadChoose("Practice");
            if (!Debug.isDebugBuild)
                Assert.That(canvas.GetComponentsInChildren<Button>().Select(b => b.GetComponentInChildren<Text>().text),
                    Is.EqualTo(new[] { "Midnight Garden", "Back" }));
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentsInChildren<Image>()
                .Any(image => image.sprite && image.sprite.name == "MidnightGardenPosterSleeve"), Is.True);
            yield return PadChoose("Midnight Garden");
            yield return Tap(true, Key.Enter, GamepadButton.South);
            yield return PadChoose("Easy");
            AssertFreshHud();
            Assert.That(Label("stage-name").text, Is.EqualTo("PRACTICE · EASY · MIDNIGHT GARDEN"));
            Assert.That(unlocks.Load(), Is.EqualTo(new[] { "midnight-garden" }));
            Assert.That(slot.Current, Is.Null);
        }

        /// <summary>Compare the first flight of ghosts against the collision clock in the actual Practice view.</summary>
        [UnityTest]
        public IEnumerator DriveInGhostsShowTheirCollisionWindow()
        {
            if (!Debug.isDebugBuild) Assert.Ignore("Full Practice list requires a development player.");
            yield return PadChoose("Practice");
            yield return PadChoose("The Haunted Drive-In");
            yield return Tap(true, Key.None, GamepadButton.South);
            yield return PadChoose("Normal");
            var game = Game.GetComponent<GardenGame>();
            Assert.That(Label("stage-name").text, Does.EndWith("THE HAUNTED DRIVE-IN"));
            foreach (int tick in new[] { 147, 171, 207 })
            {
                while (game.FlightTick < tick) yield return null;
                var ghost = game.FlightWorld.Flowers.First(f => f.Enemy == "BooCrew");
                var mark = Game.transform.Find("Midnight Garden/BooCrew").GetComponent<SpriteRenderer>();
                Assert.That(mark.sprite.name, Is.EqualTo("BooCrew"));
                Assert.That(mark.color.a == 1, Is.EqualTo(ghost.SolidIn == 0));
                Assert.That(ghost.SolidIn == 0, Is.EqualTo(tick == 207));
                var file = Path.Combine(Application.temporaryCachePath, $"DriveIn-{tick}.png");
                Assert.That(CaptureOffscreen(file), Is.EqualTo((1280, 800)));
                TestContext.WriteLine(file);
            }
        }

        /// <summary>Checks both rows, exclusive vinyl reveal and focus after canceling a heroine choice.</summary>
        [UnityTest]
        public IEnumerator PracticeAlbumsFollowFocus()
        {
            var unlocks = new EasySavePracticeStore(profile);
            foreach (string id in new[] { "midnight-garden", "chrome-canyon", "balloon-race", "sky-ocean", "electric-city", "pinball-paradise", "haunted-drive-in", "saturn-disco", "sun-factory", "inside-the-prism" })
                unlocks.Unlock(id);
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return PadChoose("Practice");
            yield return new WaitForSecondsRealtime(.25f);
            SaveFrame("Practice-grid");
            var albums = canvas.GetComponentsInChildren<PracticeRecord>();
            Assert.That(albums, Has.Length.EqualTo(10));
            for (int i = 0; i < albums.Length; i++)
            {
                var album = albums[i];
                Assert.That(album.transform.position.x, Is.EqualTo(albums[i % 5].transform.position.x));
                Assert.That(album.transform.position.y, Is.EqualTo(albums[i / 5 * 5].transform.position.y));
                Assert.That(((RectTransform)album.transform.Find("Sleeve")).rect.width, Is.GreaterThanOrEqualTo(190));
                AssertReadable(album.GetComponentInChildren<Text>());
            }
            Assert.That(albums[5].transform.position.y, Is.LessThan(albums[0].transform.position.y));
            var covers = canvas.GetComponentsInChildren<Image>()
                .Where(image => image.sprite && image.sprite.name.EndsWith("PosterSleeve")).Select(image => image.sprite);
            Assert.That(covers.Distinct().Count(), Is.EqualTo(10));
            yield return new WaitForSecondsRealtime(.25f);
            var gardenDisc = (RectTransform)albums[0].transform.Find("Vinyl");
            var gardenSleeve = (RectTransform)albums[0].transform.Find("Sleeve");
            Assert.That(gardenDisc.GetComponent<RawImage>().texture, Is.Not.Null);
            Assert.That(gardenDisc.anchoredPosition.x - gardenSleeve.anchoredPosition.x, Is.GreaterThanOrEqualTo(70));
            yield return Tap(false, Key.RightArrow, default);
            yield return new WaitForSecondsRealtime(.25f);
            var canyon = EventSystem.current.currentSelectedGameObject;
            Assert.That(canyon.GetComponentInChildren<Text>().text, Is.EqualTo("Chrome Canyon"));
            Assert.That(canyon.GetComponentsInChildren<Image>()
                .Any(image => image.sprite && image.sprite.name == "ChromeCanyonPosterSleeve"), Is.True);
            var canyonDisc = (RectTransform)canyon.transform.Find("Vinyl");
            Assert.That(canyonDisc.anchoredPosition.x, Is.Positive);
            Assert.That(gardenDisc.anchoredPosition.x, Is.Zero);
            SaveFrame("practice-albums");
            yield return Tap(false, Key.Enter, default);
            Assert.That(Label("Record mode").text, Is.EqualTo("PRACTICE"));
            yield return Tap(false, Key.Escape, default);
            albums = canvas.GetComponentsInChildren<PracticeRecord>();
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text, Is.EqualTo("Chrome Canyon"));
            yield return Tap(true, Key.None, GamepadButton.DpadLeft);
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text, Is.EqualTo("Midnight Garden"));
            yield return Tap(true, Key.None, GamepadButton.DpadDown);
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text, Is.EqualTo("Pinball Paradise"));
            yield return Tap(true, Key.None, GamepadButton.DpadRight);
            yield return new WaitForSecondsRealtime(.25f);
            SaveFrame("Practice-second");
            yield return Tap(true, Key.None, GamepadButton.DpadDown);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text, Is.EqualTo("Back"));
            foreach (var disc in canvas.GetComponentsInChildren<RawImage>().Where(image => image.name == "Vinyl"))
                Assert.That(disc.rectTransform.anchoredPosition.x, Is.Zero);
            yield return Tap(true, Key.None, GamepadButton.DpadUp);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(albums[9].gameObject));
            yield return new WaitForSecondsRealtime(.25f);
            SaveFrame("Practice-prism");
            yield return Tap(true, Key.None, GamepadButton.DpadUp);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(albums[4].gameObject));
        }

        /// <summary>Check incomplete unlocks and wide-screen translated labels without changing campaign data.</summary>
        [UnityTest]
        public IEnumerator PracticeAlbumsFitUnlocksAndTranslations()
        {
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var stages = Resources.FindObjectsOfTypeAll<CampaignStage>();
            string[] ids = { "midnight-garden", "chrome-canyon", "balloon-race", "sky-ocean", "electric-city",
                "pinball-paradise", "haunted-drive-in", "saturn-disco", "sun-factory", "inside-the-prism" };
            var english = Resources.Load<TextAsset>("Localization/en").text;
            const string german = "menu.practice\tÜBUNG\npractice.title\tLevel auswählen\npractice.move\tBewegen\n" +
                "practice.choose\tAuswählen\nmenu.back\tZurück\nsource.stage.balloon-race\tDer große Ballonwettbewerb\n" +
                "source.stage.midnight-garden\tMitternachtsgarten\nsource.stage.sky-ocean\tDer Himmel ist ein Ozean";
            menu.SetText(new GameText("de", tag => tag == "en" ? english : german));
            menu.Layout(1280, 720);
            foreach (int count in new[] { 0, 1, 3, 7, 10 })
            {
                var reached = ids.Take(count).Select(id => stages.First(stage => stage.stageId == id)).ToArray();
                menu.Practice(reached, _ => { }, null, null, () => { }, null);
                yield return new WaitForSecondsRealtime(.25f);
                SaveFrame("Practice-wide-" + count, 720);
                var albums = canvas.GetComponentsInChildren<PracticeRecord>();
                Assert.That(albums, Has.Length.EqualTo(count));
                if (count == 0) Assert.That(Label("hint").text, Does.Contain("Campaign"));
                if (count >= 3) Assert.That(albums[2].GetComponentInChildren<Text>().text, Is.EqualTo("Der große Ballonwettbewerb"));
                foreach (var album in albums) AssertReadable(album.GetComponentInChildren<Text>());
            }
        }

        /// <summary>Samples each focused stage once and restores the menu mix on timeout and confirmation.</summary>
        [UnityTest]
        public IEnumerator PracticeMusicFollowsTheSelectedAlbum()
        {
            var unlocks = new EasySavePracticeStore(profile);
            unlocks.Unlock("midnight-garden");
            unlocks.Unlock("chrome-canyon");
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            var stages = Resources.FindObjectsOfTypeAll<CampaignStage>();
            var stage = stages.First(s => s.stageId == "midnight-garden");
            var garden = stage.musicPlaylist.First(clip => clip);
            var canyon = stages.First(s => s.stageId == "chrome-canyon").musicPlaylist.First(clip => clip);
            var music = Game.GetComponents<AudioSource>().Single(source => source.loop);
            float volume = music.volume;
            yield return PadChoose("Practice");
            yield return new WaitForSecondsRealtime(.45f);
            var sample = Game.GetComponents<AudioSource>().Single(source => source.clip == garden && !source.loop);
            Assert.That(sample.isPlaying, Is.True);
            Assert.That(sample.volume, Is.EqualTo(.24f * stage.musicLevel * .01f).Within(.001f));
            Assert.That(music.volume, Is.Zero);
            yield return new WaitForSecondsRealtime(6f);
            Assert.That(sample.isPlaying, Is.False);
            Assert.That(music.volume, Is.EqualTo(volume).Within(.001f));
            yield return Tap(true, Key.None, GamepadButton.DpadRight);
            yield return WaitForTrack(sample, canyon);
            yield return Tap(false, Key.Enter, default);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(sample.isPlaying, Is.False);
            Assert.That(music.volume, Is.EqualTo(volume).Within(.001f));
        }

        /// <summary>Resumes a real checkpoint, reloads unlocks, retries and clears Canyon in Practice, then rechecks the saved file and HUD.</summary>
        [UnityTest, Timeout(360000)]
        public IEnumerator PracticeControllerPreservesCampaign()
        {
            if (!Application.isEditor) Screen.SetResolution(1280, 800, FullScreenMode.Windowed);
            campaignStore = new EasySaveRunStore(profile);
            campaignStore.Save(new RunCheckpoint
            {
                version = RunCheckpoint.CurrentVersion, heroine = "GlamRock", stageId = "chrome-canyon", score = 7450, hearts = 2,
                power = 3, chargeKind = "StarLance", charges = 2, kittens = 1, ticks = 16080,
                enemiesDefeated = 18, hitsTaken = 1, rescues = 1
            });
            var checkpoint = Path.Combine(profile, "Campaign.es3");
            var original = File.ReadAllBytes(checkpoint);
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            var unlocks = new EasySavePracticeStore(profile);
            Assert.That(unlocks.Load(), Is.EquivalentTo(new[] { "midnight-garden" }), "A destination checkpoint proves the preceding level was reached.");
            yield return PadChoose("Continue");
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            Assert.That(unlocks.Load(), Is.EquivalentTo(new[] { "midnight-garden", "chrome-canyon" }));
            yield return PadChoose("Practice");
            SaveFrame("practice-levels");
            yield return PadChoose("Chrome Canyon");
            yield return Tap(true, Key.Enter, GamepadButton.South);
            Assert.That(Label("hint").text, Does.Contain("Power 2").And.Contain("Groundwave"));
            SaveFrame("practice-difficulty");
            yield return PadChoose("Hard");
            Assert.That(Label("stage-name").text, Is.EqualTo("PRACTICE · HARD · CHROME CANYON"));
            yield return Tap(true, Key.None, GamepadButton.North);
            Assert.That(Label("prism").text, Does.Not.Contain("Groundwave"));
            yield return Tap(true, Key.None, GamepadButton.Start);
            yield return PadChoose("Retry");
            AssertFreshPracticeKit();
            yield return Tap(true, Key.None, GamepadButton.Start);
            yield return PadChoose("Main Menu");
            yield return PadChoose("Practice");
            yield return PadChoose("Chrome Canyon");
            yield return Tap(true, Key.Enter, GamepadButton.South);
            // Start the recorded input at tick zero, before the usual menu tap delay can fire a shot.
            Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text, Is.EqualTo("Normal"));
            InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            Assert.That(Game.GetComponent<GardenGame>().FlightTick, Is.Zero);
            AssertFreshPracticeKit();
            string path = Application.isEditor ? "Tools/Playtests/Campaign.json" :
                Path.Combine(Application.streamingAssetsPath, "Campaign.json");
            var track = JsonUtility.FromJson<FlightReplay>(File.ReadAllText(path)).stages.Single(s => s.stageId == "chrome-canyon");
            float previousInterval = Time.captureDeltaTime;
            try
            {
                Time.captureFramerate = GardenTuning.Hz;
                yield return FlyWithGamepad(Game.GetComponent<GardenGame>(), track, true);
            }
            finally { Time.captureDeltaTime = previousInterval; }
            yield return ViewEndStats("Victory");
            Assert.That(Label("kicker").text, Is.EqualTo("PRACTICE CLEAR · NORMAL"));
            Assert.That(Label("levelStats").text, Does.Contain("This level"));
            Assert.That(Label("levelStats").text.Split('\n')[6], Does.Contain("%"));
            Assert.That(Label("campaignStats").isActiveAndEnabled, Is.False);
            SaveFrame("practice-clear");
            yield return null;
            yield return PadChoose("Practice Levels");
            yield return PadChoose("Back");
            Assert.That(File.ReadAllBytes(checkpoint), Is.EqualTo(original), "Practice changed the campaign checkpoint or historical stats.");
            var ledger = ((ICampaignProgressStore)campaignStore).LoadLedger();
            Assert.That(ledger.clears, Is.Empty);
            Assert.That(ledger.unlocked, Is.Empty);
            yield return PadChoose("Continue");
            Assert.That(Label("score").text, Does.Contain("007450"));
            Assert.That(FilledSlots(Label("hearts")), Is.EqualTo(2));
            Assert.That(FilledSlots(Label("power")), Is.EqualTo(3));
            Assert.That(Label("prism").text, Does.Contain("StarLance Lv 2"));
            Assert.That(FilledSlots(Label("kittens")), Is.EqualTo(1));
        }

#if UNITY_EDITOR
        /// <summary>Launches a scrubbed Canyon frame, retries it, then flies the descent and Warden through the gamepad.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CanyonEditorHandoffClearsWithController()
        {
            const int start = 2680;
            campaignStore = new EasySaveRunStore(profile);
            campaignStore.Save(new RunCheckpoint { stageId = "chrome-canyon", score = 7450, ticks = 9180 });
            new EasySavePracticeStore(profile).Unlock("midnight-garden");
            var checkpoint = Path.Combine(profile, "Campaign.es3");
            var unlocks = Path.Combine(profile, "Practice.es3");
            byte[] original = File.ReadAllBytes(checkpoint), reached = File.ReadAllBytes(unlocks);
            yield return SceneManager.UnloadSceneAsync(boot);
            UnityEditor.SessionState.SetInt(CanyonRehearsal.LaunchKey, start);
            yield return LoadBoot();
            var game = Game.GetComponent<GardenGame>();
            Assert.That(game.FlightTick, Is.InRange(start, start + 40));
            Assert.That(Label("stage-name").text, Does.Contain("CHROME CANYON"));
            yield return Tap(true, Key.None, GamepadButton.Start);
            yield return PadChoose("Retry");
            Assert.That(game.FlightTick, Is.InRange(start, start + 40));
            var track = JsonUtility.FromJson<FlightReplay>(File.ReadAllText("Tools/Playtests/Campaign.json"))
                .stages.Single(item => item.stageId == CanyonRehearsal.StageId);
            yield return FlyWithGamepad(game, track, true);
            yield return ViewEndStats("Victory");
            Assert.That(Label("kicker").text, Is.EqualTo("LEVEL CLEAR"));
            Assert.That(File.ReadAllBytes(checkpoint), Is.EqualTo(original));
            Assert.That(File.ReadAllBytes(unlocks), Is.EqualTo(reached));
        }
#endif

        /// <summary>Verifies Canyon's Practice entrance after starting or retrying a difficulty.</summary>
        private void AssertFreshPracticeKit()
        {
            Assert.That(Label("score").text, Does.Contain("000000"));
            Assert.That(FilledSlots(Label("hearts")), Is.EqualTo(3));
            Assert.That(FilledSlots(Label("power")), Is.EqualTo(2));
            Assert.That(Label("prism").text, Does.Contain("Groundwave Lv 1"));
            Assert.That(FilledSlots(Label("kittens")), Is.EqualTo(0));
        }
    }
}
