using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceGirl.Tests
{
    /// <summary>Exercises additive Boot with temporary profiles and simulated keyboard and gamepad input.</summary>
    internal sealed partial class GardenMenuFlowTests
    {
        private sealed class MemorySaveStore : IRunSaveStore
        {
            internal RunCheckpoint Current;
            /// <inheritdoc/>
            public RunCheckpoint Load() => Current;
            /// <inheritdoc/>
            public void Save(RunCheckpoint checkpoint) => Current = checkpoint;
            /// <inheritdoc/>
            public void Clear() => Current = null;
        }

        private MemorySaveStore slot;
        private IRunSaveStore campaignStore;
        private string profile;
        private Scene boot;
        private Keyboard keyboard;
        private Gamepad gamepad;
        private Canvas canvas;
        private GameObject Game => boot.GetRootGameObjects().Single(go => go.GetComponent<GardenGame>());
        private Button FirstChoice => canvas.GetComponentInChildren<Button>();

        /// <summary>Checks the visible choices in order, including the exit action only on supported builds.</summary>
        private void AssertMenuChoices(string quitLabel, params string[] choices)
        {
#if UNITY_EDITOR || (!UNITY_IOS && !UNITY_ANDROID)
            choices = choices.Append(quitLabel).ToArray();
#endif
            AssertChoices(choices);
        }

        /// <summary>Require the full set of visible captions before checking their fit or navigation.</summary>
        private void AssertChoices(params string[] choices)
        {
            Assert.That(canvas.GetComponentsInChildren<Button>().Where(b => b.isActiveAndEnabled)
                .Select(b => b.GetComponentInChildren<Text>().text), Is.EqualTo(choices));
        }

        /// <summary>Finds an authored HUD or menu label even when its screen is hidden.</summary>
        private Text Label(string name) =>
            canvas.GetComponentsInChildren<Text>(true).Single(label => label.name == name);
        private CultureInfo previousCulture, previousUiCulture;
        private bool previousRunInBackground;
        private float previousListenerVolume;
        private InputSettings.BackgroundBehavior previousBackgroundBehavior;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorBehavior;

        /// <summary>Allows the Input System to deliver synthetic devices to a batch editor without a focused Game view.</summary>
        private void EnableBatchInput()
        {
            if (!Application.isBatchMode) return;
            previousEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }
#endif

        /// <summary>Loads the Boot scene additively and attaches the keyboard and gamepad used by the tests.</summary>
        [UnitySetUp]
        public IEnumerator OpenBoot()
        {
            previousCulture = CultureInfo.CurrentCulture;
            previousUiCulture = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            // Keep playback and mixer assertions active without sending batch test audio to speakers.
            previousListenerVolume = AudioListener.volume;
            if (Application.isBatchMode) AudioListener.volume = 0f;
            previousRunInBackground = Application.runInBackground;
            previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            EnableBatchInput();
#endif
            keyboard = InputSystem.AddDevice<Keyboard>();
            gamepad = InputSystem.AddDevice<Gamepad>();
            profile = Path.Combine(Application.temporaryCachePath, "TestControls-" + System.Guid.NewGuid().ToString("N"));
            campaignStore = null;
            slot = new MemorySaveStore();
            yield return LoadBoot();
        }

        /// <summary>Starts a new scene host against the current test profile.</summary>
        private IEnumerator LoadBoot()
        {
            SceneManager.sceneLoaded += UseTestSlot;
            try { yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Additive); }
            finally { SceneManager.sceneLoaded -= UseTestSlot; }
            boot = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            canvas = boot.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Canvas>()).Single();
            yield return null;
            yield return null;
        }

        /// <summary>Wires the test profile before Boot reads its main-menu checkpoint.</summary>
        private void UseTestSlot(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Boot") return;
            var host = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<GardenGame>()).Single();
            host.SaveStore = campaignStore ?? slot;
            host.PracticeStore = new EasySavePracticeStore(profile);
            host.Scores = new ArcadeScores(profile);
            host.DisplayStore = new EasySaveDisplayStore(profile);
            host.AudioStore = new EasySaveAudioStore(profile);
            host.BindingStore = new EasySaveBindingStore(profile);
        }

        /// <summary>Unloads the test scene and removes both synthetic input devices.</summary>
        [UnityTearDown]
        public IEnumerator CloseBoot()
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
            if (boot.IsValid() && boot.isLoaded) yield return SceneManager.UnloadSceneAsync(boot);
            if (Application.isBatchMode) AudioListener.volume = previousListenerVolume;
            if (Directory.Exists(profile)) Directory.Delete(profile, true);
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (gamepad != null) InputSystem.RemoveDevice(gamepad);
            InputSystem.settings.backgroundBehavior = previousBackgroundBehavior;
            Application.runInBackground = previousRunInBackground;
#if UNITY_EDITOR
            if (Application.isBatchMode)
            {
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorBehavior;
            }
#endif
        }

        /// <summary>Read offline results through Boot after reloading a disposable disk profile.</summary>
        [UnityTest]
        public IEnumerator LocalRecordsAfterRelaunch()
        {
            var store = new EasySaveRunStore(profile);
            store.RecordClear(new CampaignStageClear
            {
                runId = System.Guid.NewGuid().ToString("N"), stageId = "inside-the-prism", difficulty = "Normal",
                heroine = "DiscoQueen", score = 65000, totalScore = 1023000, ranked = true, ticks = 15000, recordsCollected = 5
            }, null);
            campaignStore = new EasySaveRunStore(profile);
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return PadChoose("Arcade");
            yield return PadChoose("Records");
            SaveFrame("Records");
            yield return PadChoose("1CC High Scores");
            Assert.That(Cells(), Does.Contain("Disco Queen").And.Contain("1023000"));
            SaveFrame("Leaders");
            yield return PadChoose("Next Difficulty");
            Assert.That(Cells(), Is.Empty);
            yield return PadChoose("Back");
            yield return PadChoose("Stage Bests");
            Assert.That(Cells(), Does.Contain("065000"));
            SaveFrame("Bests");
            yield return PadChoose("Back");
            yield return PadChoose("Achievements");
            Assert.That(Cells().Take(2), Is.EqualTo(new[] { "01", "First Light" }));
            yield return PadChoose("Previous Page");
            Assert.That(Cells().TakeLast(4), Is.EqualTo(new[] { "40", "Platinum Record", "Earn all 39 other achievements", "Locked" }));
            yield return PadChoose("Next Page");
            for (int page = 1; page <= 5; page++) yield return PadChoose("Next Page");
            Assert.That(Cells().Skip(12).Take(4), Is.EqualTo(new[] { "29", "Perfect Album", "Clear a stage with all five records", "Earned" }));
            SaveFrame("Achievements");

            /// <summary>Read only visible table cells in display order.</summary>
            string[] Cells() => canvas.GetComponentsInChildren<Text>().Where(t => t.name == "Cell").Select(t => t.text).ToArray();
        }

        /// <summary>Read the complete catalog, including the English fallback for each supported language.</summary>
        private static GameText LoadCatalog(string locale) =>
            new GameText(locale, tag => Resources.Load<TextAsset>("Localization/" + tag).text);

        /// <summary>Exercise the menu and pause buttons at desktop, Deck, phone and tablet frame proportions.</summary>
        [UnityTest]
        public IEnumerator MenuAndPauseCaptionsFitEveryLocale()
        {
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            foreach (string locale in GameText.Supported)
            {
                var catalog = LoadCatalog(locale);
                menu.SetText(catalog);
                foreach (var (width, height) in new[] { (1280, 720), (1280, 800), (2556, 1179), (2732, 2048) })
                {
                    menu.Layout(width, height);
                    menu.MainMenu(null, () => { }, null, () => { }, () => { }, null, () => { });
                    yield return null;
                    AssertMenuChoices(catalog["menu.quit"], catalog["menu.continue"], catalog["menu.play"],
                        catalog["menu.practice"], catalog["menu.settings"], catalog["menu.arcade"]);
                    CheckCaptions();
                    menu.Pause(null, null, null, false);
                    yield return null;
                    AssertChoices(catalog["menu.resume"], catalog["menu.retry"], catalog["menu.main"], catalog["menu.settings"]);
                    CheckCaptions();
                }

                /// <summary>Check the generated text, including the last glyph on long translations.</summary>
                void CheckCaptions()
                {
                    foreach (var button in canvas.GetComponentsInChildren<Button>())
                    {
                        var label = button.GetComponentInChildren<Text>();
                        var rendered = label.cachedTextGenerator;
                        Assert.That(rendered.characterCountVisible, Is.GreaterThanOrEqualTo(label.text.Length), locale + " " + label.text);
                        Assert.That(rendered.lineCount, Is.EqualTo(1), locale + " " + label.text);
                    }
                }
            }
        }

        /// <summary>Keep long localized Practice titles inside the forty-pixel band without unreadable type.</summary>
        [UnityTest]
        public IEnumerator LocalizedStageNamesFitHud()
        {
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var ids = CampaignClearLedger.StageIds;
            var stages = Resources.FindObjectsOfTypeAll<CampaignStage>().Where(s => ids.Contains(s.stageId)).ToArray();
            Assert.That(stages.Select(stage => stage.stageId), Is.EquivalentTo(ids));
            var label = Label("stage-name");
            var run = new GardenEncounter(new GardenStageData { kittenCap = 3 });
            foreach (string locale in GameText.Supported)
            {
                var catalog = LoadCatalog(locale);
                menu.SetText(catalog);
                menu.Flight();
                menu.Read(run);
                foreach (var stage in stages)
                {
                    string title = catalog.FromSource(stage.title);
                    foreach (var level in OnlineRecords.Difficulties)
                    {
                        menu.SetStage(catalog.Format("hud.practice", catalog["practice." + level], title), stage.bossTitle);
                        yield return null;
                        var layout = label.cachedTextGenerator;
                        string context = locale + " " + label.text;
                        Assert.That(label.fontSize, Is.GreaterThanOrEqualTo(15), context);
                        Assert.That(layout.lineCount, Is.InRange(1, 2), context);
                        Assert.That(layout.characterCountVisible, Is.GreaterThanOrEqualTo(label.text.Length), context);
                        AssertHudBounds(label, context);
                        if (level == "Normal" && stage.stageId == "balloon-race" && locale is "ru" or "ja" or "uk")
                            SaveFrame("Hud-" + locale);
                    }
                }
            }
        }

        /// <summary>Check every localized goal in its rendered row and exercise all eight pages.</summary>
        [UnityTest]
        public IEnumerator AchievementPagesFitEveryLocale()
        {
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var ledger = new CampaignClearLedger();
            foreach (string locale in GameText.Supported)
            {
                var catalog = LoadCatalog(locale);
                menu.SetText(catalog);
                menu.Arcade(null, null, ledger, null, null, null, null);
                yield return null;
                Click(catalog["menu.records"]);
                yield return null;
                Click(catalog["records.awards"]);
                for (int page = 0; page < 8; page++)
                {
                    yield return null;
                    var cells = canvas.GetComponentsInChildren<Text>().Where(label => label.name == "Cell").ToArray();
                    Assert.That(cells.Length, Is.EqualTo(20), locale);
                    var ordinals = cells.Where((cell, index) => index % 4 == 0).Select(cell => cell.text);
                    Assert.That(ordinals, Is.EqualTo(Enumerable.Range(page * 5 + 1, 5).Select(n => n.ToString("D2", catalog.Numbers))), locale);
                    foreach (var cell in cells)
                    {
                        Assert.That(cell.cachedTextGenerator.lineCount, Is.EqualTo(1), locale + " " + cell.text);
                        Assert.That(cell.cachedTextGenerator.characterCountVisible, Is.GreaterThanOrEqualTo(cell.text.Length), locale + " " + cell.text);
                    }
                    if (page == 3 && locale is "ja" or "th" or "de") SaveFrame("Awards-" + locale, 720);
                    if (page < 7) Click(catalog["records.more"]);
                }
            }

            /// <summary>Use the bound menu action without simulating hundreds of controller presses.</summary>
            void Click(string caption) => canvas.GetComponentsInChildren<Button>()
                .Single(button => button.GetComponentInChildren<Text>().text == caption).onClick.Invoke();
        }

        /// <summary>Vertical navigation selects a difficulty without changing albums or adding a confirmation screen.</summary>
        [UnityTest]
        public IEnumerator CampaignDifficultySurvivesRetry()
        {
            yield return Choose("Play");
            Assert.That(Label("Campaign difficulty").text, Does.EndWith("Normal"));
            yield return Tap(false, Key.UpArrow, GamepadButton.DpadUp);
            Assert.That(Label("Campaign difficulty").text, Does.EndWith("Easy"));
            SaveFrame("Easy");
            yield return Tap(true, Key.UpArrow, GamepadButton.DpadUp);
            Assert.That(Label("Campaign difficulty").text, Does.EndWith("Hard"));
            SaveFrame("Hard");
            yield return ConfirmCampaign(true);
            var game = Game.GetComponent<GardenGame>();
            Assert.That(((GardenEncounter)game.FlightWorld).Difficulty, Is.EqualTo(PracticeDifficulty.Hard));
            yield return Tap(true, Key.Escape, GamepadButton.Start);
            yield return PadChoose("Retry");
            Assert.That(((GardenEncounter)game.FlightWorld).Difficulty, Is.EqualTo(PracticeDifficulty.Hard));
            Assert.That(game.Ranked, Is.False);
        }

        /// <summary>Skip on pad, replay on keyboard and finish each exercise without consuming a save.</summary>
        [UnityTest]
        public IEnumerator FlightSchoolIsRepeatable()
        {
            slot.Current = StageEntry.Starter.Checkpoint("chrome-canyon");
            string checkpoint = JsonUtility.ToJson(slot.Current);
            yield return PadChoose("Arcade");
            SaveFrame("Arcade-menu");
            yield return PadChoose("Flight School");
            var game = Game.GetComponent<GardenGame>();
            Assert.That(game.Ranked, Is.False);
            Assert.That(game.FlightTick, Is.Positive);
            Assert.That(((GardenEncounter)game.FlightWorld).LessonStep, Is.EqualTo(1));
            SaveFrame("Lesson-controller");
            yield return Tap(true, Key.Escape, GamepadButton.Start);
            Assert.That(game.FlightWorld, Is.Null);
            Assert.That(Label("title").isActiveAndEnabled, Is.True);
            Assert.That(Label("title").text, Is.EqualTo("Arcade"));
            yield return Choose("Flight School");
            var lesson = (GardenEncounter)game.FlightWorld;
            yield return Exercise(1, Key.RightArrow);
            yield return Exercise(2, Key.Z);
            yield return Exercise(3, Key.X);
            yield return Exercise(4, Key.Z);
            SaveFrame("Lesson-prism");
            yield return Exercise(5);
            yield return Exercise(6, Key.C);
            SaveFrame("Lesson-graze");
            yield return Exercise(7);
            yield return Exercise(8);
            yield return Exercise(9);
            Assert.That(game.FlightTick, Is.Null);
            Assert.That(Label("title").text, Is.EqualTo("Arcade"));
            Assert.That(JsonUtility.ToJson(slot.Current), Is.EqualTo(checkpoint));

            /// <summary>Keep the input active until the simulation confirms the requested action.</summary>
            IEnumerator Exercise(int step, params Key[] keys)
            {
                Assert.That(lesson.LessonStep, Is.EqualTo(step));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                int deadline = lesson.Tick + 260;
                while (game.FlightTick < deadline && lesson.LessonStep == step) yield return null;
                Assert.That(lesson.LessonStep, Is.EqualTo(step + 1));
            }
        }

        /// <summary>Display marked rays in the opening Ocean formation and finish them with a violet charge.</summary>
        [UnityTest]
        public IEnumerator VioletMatchesMarkedRays()
        {
            slot.Current = StageEntry.Practice(1, PrismKind.StarLance).Checkpoint("sky-ocean");
            slot.Current.heroine = nameof(Heroine.DiscoQueen);
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return Choose("Continue");
            var game = Game.GetComponent<GardenGame>();
            while (game.FlightTick < 685) yield return null;
            Assert.That(Game.GetComponentsInChildren<SpriteRenderer>().Count(s => s.name == "Prism target"), Is.EqualTo(3));
            SaveFrame("Marked-rays");
            yield return Tap(false, Key.C, GamepadButton.North);
            while (game.FlightTick < 760) yield return null;
            Assert.That(game.FlightWorld.Flowers.Any(f => f.PrismTarget == nameof(PrismKind.StarLance)), Is.False);
        }

        /// <summary>Restarts Boot with a checkpoint and submits the focused Continue button with a virtual gamepad.</summary>
        [UnityTest]
        public IEnumerator ContinueRestoresTheSavedCanyonLoadout()
        {
            slot.Current = new RunCheckpoint
            {
                version = RunCheckpoint.CurrentVersion, heroine = "GlamRock", stageId = "chrome-canyon", score = 7450,
                hearts = 2, power = 3, charges = 2, chargeKind = "Groundwave", kittens = 1
            };
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            AssertMenuChoices("Quit", "Continue", "Play", "Practice", "Settings", "Arcade");
            yield return Tap(false, Key.F, GamepadButton.West);
            SaveFrame("KeyboardContinue");
            yield return null;
            var button = FirstChoice;
            Assert.That(button.GetComponentInChildren<Text>().text, Is.EqualTo("Continue"));
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(button.gameObject));
            yield return Tap(true, Key.Enter, GamepadButton.South);
            Assert.That(Label("stage-name").text, Is.EqualTo("LEVEL 2 · CHROME CANYON"));
            Assert.That(Label("score").text, Does.Contain("007450"));
            Assert.That(FilledSlots(Label("hearts")), Is.EqualTo(2));
            Assert.That(FilledSlots(Label("power")), Is.EqualTo(3));
            Assert.That(Label("prism").text, Does.Contain("Groundwave Lv 2"));
            Assert.That(FilledSlots(Label("kittens")), Is.EqualTo(1));
            Assert.That(slot.Current, Is.Not.Null);
            SaveFrame("Sunset-Continue");
            yield return null;
        }

        /// <summary>An unknown destination leaves a fresh campaign available.</summary>
        [UnityTest]
        public IEnumerator UnknownSavedStageOffersPlay()
        {
            slot.Current = StageEntry.Starter.Checkpoint("removed-stage");
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            Assert.That(FirstChoice.GetComponentInChildren<Text>().text, Is.EqualTo("Play"));
            Assert.That(Label("hint").text, Does.Contain("incompatible"));
        }

        /// <summary>Builds an eligible Canyon entrance before the test adds its streak and inventory.</summary>
        private static RunCheckpoint RankedCanyonEntrance()
        {
            var saved = StageEntry.Starter.Checkpoint("chrome-canyon");
            saved.runId = System.Guid.NewGuid().ToString("N");
            saved.ranked = saved.recordsEligible = true;
            return saved;
        }

        /// <summary>A second launch may consume the checkpoint while this title screen still offers Continue.</summary>
        [UnityTest]
        public IEnumerator AlreadyConsumedContinueCannotRank()
        {
            var saved = RankedCanyonEntrance();
            saved.consecutive = 1;
            var store = new EasySaveRunStore(profile);
            store.Save(saved);
            campaignStore = store;
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            saved.ranked = false;
            saved.consecutive = 0;
            store.Save(saved);
            yield return Choose("Continue");
            var game = Game.GetComponent<GardenGame>();
            Assert.That(game.FlightWorld, Is.Not.Null);
            Assert.That(game.Ranked, Is.False);
        }

#if UNITY_EDITOR
        /// <summary>Exercise the one-stage scene contract with an existing Full checkpoint on disk.</summary>
        [UnityTest, Timeout(30000)]
        public IEnumerator DemoVictoryRetryAndExitStayInDemo()
        {
            var store = new EasySaveRunStore(profile);
            store.Save(StageEntry.Starter.Checkpoint("chrome-canyon"));
            campaignStore = store;
            yield return SceneManager.UnloadSceneAsync(boot);
            SceneManager.sceneLoaded += ConfigureDemo;
            try { yield return LoadBoot(); }
            finally { SceneManager.sceneLoaded -= ConfigureDemo; }
            AssertMenuChoices("Quit", "Play", "Settings");
            var game = Game.GetComponent<GardenGame>();
            var routes = JsonUtility.FromJson<FlightReplay>(File.ReadAllText("Tools/Playtests/Campaign.json"));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Assert.That(game.FlightTick, Is.Zero);
            Assert.That(game.Ranked, Is.False);
            FinishRoute(game, routes.Open("midnight-garden"), "midnight-garden");
            while (game.FlightTick.HasValue) yield return null;
            yield return ViewEndStats("Victory");
            Assert.That(canvas.GetComponentsInChildren<Button>().Select(b => b.GetComponentInChildren<Text>().text),
                Is.EqualTo(new[] { "Main Menu", "Retry Level" }));
            yield return PadChoose("Retry Level");
            Assert.That(Label("stage-name").text, Is.EqualTo("MIDNIGHT GARDEN"));
            Assert.That(((GardenEncounter)game.FlightWorld).Heroine, Is.EqualTo(Heroine.GlamRock));
            yield return Tap(true, Key.None, GamepadButton.Start);
            yield return PadChoose("Main Menu");
            AssertMenuChoices("Quit", "Play", "Settings");
            Assert.That(store.Load().stageId, Is.EqualTo("chrome-canyon"));
            Assert.That(store.LoadLedger().unlocked, Is.Empty);
            Assert.That(new EasySavePracticeStore(profile).Load(), Is.Empty);
        }

        /// <summary>Match the demo build's Boot overrides before the scene starts, without saving the scene.</summary>
        private static void ConfigureDemo(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Boot") return;
            var game = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<GardenGame>()).Single();
            using var host = new UnityEditor.SerializedObject(game);
            host.FindProperty("campaign").arraySize = 1;
            host.FindProperty("singleStageDemo").boolValue = true;
            foreach (string field in new[] { "shortArt", "shortStage", "prismTest" })
                host.FindProperty(field).objectReferenceValue = null;
            host.ApplyModifiedPropertiesWithoutUndo();
        }
#endif

        /// <summary>Only the first visit to a clean boundary retains its rank. Retry preserves the original kit.</summary>
        [UnityTest]
        public IEnumerator RankedCheckpointIsConsumedOnce()
        {
            var saved = RankedCanyonEntrance();
            saved.consecutive = 1;
            saved.prismMask = 3;
            saved.groove = 64;
            saved.reserve = 1;
            campaignStore = new EasySaveRunStore(profile);
            campaignStore.Save(saved);
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return Choose("Continue");
            var consumed = campaignStore.Load();
            Assert.That(consumed.ranked, Is.False);
            Assert.That(consumed.consecutive, Is.Zero);
            Assert.That(((GardenEncounter)Game.GetComponent<GardenGame>().FlightWorld).Feats.prismMask, Is.EqualTo(3));
            Assert.That(Game.GetComponent<GardenGame>().Ranked, Is.True);
            Assert.That(Label("score").text, Does.Contain("GROOVE ×5"));
            SaveFrame("Groove");
            yield return Tap(false, Key.Escape, GamepadButton.Start);
            yield return Choose("Retry");
            Assert.That(Game.GetComponent<GardenGame>().Ranked, Is.False);
            Assert.That(Label("hearts").text, Does.Contain("+1"));
            yield return SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return Choose("Continue");
            Assert.That(Game.GetComponent<GardenGame>().Ranked, Is.False);
        }

        /// <summary>Brings the real boss forward to check a single transition, pause, retry and empty-slot fallback.</summary>
        [UnityTest]
        public IEnumerator BossMusicFollowsTheEncounter()
        {
            var stage = Resources.FindObjectsOfTypeAll<CampaignStage>().First(s => s.stageId == "midnight-garden");
            var timeline = stage.timeline;
            var authored = stage.bossMusic;
            int playlistLevel = stage.musicLevel, bossLevel = stage.bossLevel;
            var data = stage.Load();
            var boss = data.waves.Single(w => w.boss);
            boss.tick = 60;
            boss.health = 240;
            var early = new TextAsset(JsonUtility.ToJson(new GardenStageData { waves = new[] { boss }, sections = data.sections }));
            var music = Game.GetComponents<AudioSource>().Single(source => source.loop);
            var game = Game.GetComponent<GardenGame>();
            try
            {
                stage.timeline = early;
                stage.bossMusic = music.clip;
                stage.musicLevel = 50;
                stage.bossLevel = 75;
                yield return Choose("Play");
                yield return ConfirmCampaign(false);
                var opening = stage.musicPlaylist[0];
                Assert.That(music.volume, Is.EqualTo(.43f * .5f).Within(.001f));
                Assert.That(music.clip, Is.SameAs(opening));
                while (game.FlightTick < 80) yield return null;
                Assert.That(music.clip, Is.SameAs(stage.bossMusic));
                Assert.That(music.volume, Is.EqualTo(.43f * .75f).Within(.001f));
                Assert.That(music.loop && music.isPlaying, Is.True);
                Assert.That(music.time, Is.GreaterThan(.1f));
                SaveFrame("Boss-arrival");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Z));
                // The authored damage cap prevents reaching half health before half the minimum fight time.
                int deadline = boss.tick + boss.minFightTicks / 2 + 180;
                while (game.FlightTick < deadline && !game.FlightWorld.Flowers.Any(f => f.InSecondPhase)) yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Assert.That(game.FlightWorld.Flowers.Any(f => f.InSecondPhase), Is.True);
                SaveFrame("Eclipse");
                yield return Tap(false, Key.Escape, GamepadButton.Start);
                Assert.That(music.clip, Is.SameAs(stage.bossMusic));
                stage.bossMusic = null;
                yield return Choose("Retry");
                Assert.That(music.clip, Is.SameAs(opening));
                while (game.FlightTick < 80) yield return null;
                Assert.That(music.clip, Is.SameAs(opening));
                Assert.That(music.time, Is.GreaterThan(.8f));
            }
            finally
            {
                stage.timeline = timeline;
                stage.bossMusic = authored;
                stage.musicLevel = playlistLevel;
                stage.bossLevel = bossLevel;
                Object.Destroy(early);
            }
        }

        /// <summary>Plays an ordered level playlist through Boot, including pause, wraparound and retry.</summary>
        [UnityTest]
        public IEnumerator LevelMusicLoopsInInspectorOrder()
        {
            var stage = Resources.FindObjectsOfTypeAll<CampaignStage>().First(s => s.stageId == "midnight-garden");
            var authored = stage.musicPlaylist;
            var music = Game.GetComponents<AudioSource>().Single(source => source.loop);
            var menuClip = music.clip;
            var first = AudioClip.Create("First", 22050, 1, 22050, false);
            var second = AudioClip.Create("Second", 22050, 1, 22050, false);
            var third = AudioClip.Create("Third", 22050, 1, 22050, false);
            try
            {
                stage.musicPlaylist = new[] { first, null, second, third };
                yield return Choose("Play");
                yield return ConfirmCampaign(false);
                Assert.That(music.clip, Is.SameAs(first));
                Assert.That(music.loop, Is.False);
                yield return WaitForTrack(music, first, second);
                yield return Tap(false, Key.Escape, GamepadButton.Start);
                yield return WaitForTrack(music, second, third);
                yield return WaitForTrack(music, third, first);
                yield return WaitForTrack(music, first, second);
                yield return Choose("Retry");
                Assert.That(music.clip, Is.SameAs(first));

                stage.musicPlaylist = new[] { null, third };
                yield return Tap(false, Key.Escape, GamepadButton.Start);
                yield return Choose("Retry");
                Assert.That(music.clip, Is.SameAs(third));
                Assert.That(music.loop && music.isPlaying, Is.True);

                stage.musicPlaylist = System.Array.Empty<AudioClip>();
                yield return Tap(false, Key.Escape, GamepadButton.Start);
                yield return Choose("Retry");
                Assert.That(music.clip, Is.Null);
                Assert.That(music.isPlaying, Is.False);
                yield return Tap(false, Key.Escape, GamepadButton.Start);
                yield return Choose("Main Menu");
                Assert.That(music.clip, Is.SameAs(menuClip));
                Assert.That(music.loop, Is.True);
            }
            finally
            {
                stage.musicPlaylist = authored;
                Object.Destroy(first);
                Object.Destroy(second);
                Object.Destroy(third);
            }
        }

        /// <summary>Checks the first clip change, including while flight is paused.</summary>
        private static IEnumerator WaitForTrack(AudioSource music, AudioClip previous, AudioClip expected)
        {
            float deadline = Time.realtimeSinceStartup + 3;
            while (music.clip == previous && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(music.clip, Is.SameAs(expected));
            Assert.That(music.isPlaying, Is.True);
        }

        /// <summary>Checks a keyboard round trip through flight, pause, the menu, and a fresh run.</summary>
        [UnityTest]
        public IEnumerator KeyboardStartsASecondRun() => TwoRuns(false);

        /// <summary>Checks a controller round trip through flight, pause, the menu, and a fresh run.</summary>
        [UnityTest]
        public IEnumerator GamepadStartsASecondRun() => TwoRuns(true);

#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
        /// <summary>Bluetooth Series report with centered sticks. The hat and A button occupy bytes 13 and 14.</summary>
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit, Size = 17)]
        private struct XboxReport : IInputStateTypeInfo
        {
            [System.Runtime.InteropServices.FieldOffset(0)] private byte id;
            [System.Runtime.InteropServices.FieldOffset(1)] private ulong sticks;
            [System.Runtime.InteropServices.FieldOffset(13)] internal byte hat;
            [System.Runtime.InteropServices.FieldOffset(14)] internal byte buttons;
            public UnityEngine.InputSystem.Utilities.FourCC format => new('H', 'I', 'D');
            internal static XboxReport Neutral => new() { id = 1, sticks = 0x7fff7fff7fff7fff };
        }

        /// <summary>Presses and releases a control through the full device report and the Boot UI action map.</summary>
        private static IEnumerator TapXbox(InputDevice pad, byte hat = 0, byte buttons = 0)
        {
            var report = XboxReport.Neutral;
            report.hat = hat;
            report.buttons = buttons;
            InputSystem.QueueStateEvent(pad, report);
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(pad, XboxReport.Neutral);
            yield return new WaitForSecondsRealtime(.15f);
        }

        /// <summary>Verifies that a personalized product name does not break movement, A or B on macOS.</summary>
        [UnityTest]
        public IEnumerator XboxMenuSubmit()
        {
            AssertMenuChoices("Quit", "Play", "Practice", "Settings", "Arcade");
            var pad = InputSystem.AddDevice(new UnityEngine.InputSystem.Layouts.InputDeviceDescription
            {
                interfaceName = "HID", manufacturer = "Microsoft", product = "Custom Xbox Controller",
                capabilities = "{\"vendorId\":1118,\"productId\":2835,\"usagePage\":1,\"usage\":5,\"inputReportSize\":17}"
            });
            try
            {
                Assert.That(pad, Is.InstanceOf<Gamepad>());
                if (!Application.isEditor)
                {
                    Screen.SetResolution(1280, 800, FullScreenMode.Windowed);
                    yield return new WaitForSecondsRealtime(.4f);
                    SaveFrame("MainMenu");
                }
                yield return null;
                yield return TapXbox(pad, hat: 5);
                var focus = EventSystem.current.currentSelectedGameObject;
                Assert.That(Glyphs(), Does.Contain("xbox_button_a"));
                Assert.That(focus.GetComponentInChildren<Text>().text, Is.EqualTo("Practice"));
                yield return TapXbox(pad, buttons: 1);
                Assert.That(Label("title").text, Is.EqualTo("Select a Level"));
                yield return TapXbox(pad, buttons: 2);
                Assert.That(Label("title").text, Is.EqualTo("Space Girl"));
                yield return TapXbox(pad, hat: 5);
                yield return TapXbox(pad, hat: 5);
                Assert.That(EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text, Is.EqualTo("Settings"));
                SaveFrame("MainMenuSettings");
                yield return null;
                yield return TapXbox(pad, hat: 1);
                yield return TapXbox(pad, hat: 1);
                yield return TapXbox(pad, buttons: 1);
                Assert.That(Label("Confirm heroine").text, Does.EndWith("Glam Rock"));
                yield return TapXbox(pad, buttons: 2);
                Assert.That(Label("title").text, Is.EqualTo("Space Girl"));
                yield return TapXbox(pad, buttons: 1);
                Assert.That(Label("Confirm heroine").isActiveAndEnabled, Is.True);
                SaveFrame("XboxRecord");
                yield return TapXbox(pad, buttons: 1);
                yield return TapXbox(pad, buttons: 1);
                AssertFreshHud();
                if (!Application.isEditor)
                {
                    slot.Current = StageEntry.Starter.Checkpoint("chrome-canyon");
                    Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
                    yield return SceneManager.UnloadSceneAsync(boot);
                    yield return LoadBoot();
                    yield return new WaitForSecondsRealtime(.4f);
                    SaveFrame("MainMenuContinue");
                    yield return null;
                    yield return TapXbox(pad, buttons: 1);
                    Assert.That(Label("stage-name").text, Is.EqualTo("LEVEL 2 · CHROME CANYON"));
                }
            }
            finally { InputSystem.RemoveDevice(pad); }
        }
#endif

        /// <summary>Clicks Play through the Canvas raycaster, then returns from Pause using gamepad Cancel.</summary>
        [UnityTest]
        public IEnumerator PointerStartsFlightAndGamepadCancelResumes()
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                Canvas.ForceUpdateCanvases();
                var play = (RectTransform)FirstChoice.transform;
                Assert.That(play.rect.size, Is.EqualTo(new Vector2(272, 49)));
                var center = RectTransformUtility.WorldToScreenPoint(null, play.TransformPoint(play.rect.center));
                var pointer = new MouseState { position = center };
                InputSystem.QueueStateEvent(mouse, pointer);
                yield return null;
                InputSystem.QueueStateEvent(mouse, pointer.WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, pointer.WithButton(MouseButton.Left, false));
                yield return null;
                yield return null;
                Assert.That(Label("Confirm heroine").text, Does.EndWith("Glam Rock"));
                var difficulty = canvas.GetComponentsInChildren<RawImage>().Single(image => image.name == "Difficulty control");
                Assert.That(difficulty.texture.name, Is.EqualTo("mouse_left"));
                yield return ConfirmCampaign(true);
                AssertFreshHud();

                yield return Tap(true, Key.Escape, GamepadButton.Start);
                Assert.That(Label("title").text, Is.EqualTo("Paused"));
                yield return Tap(true, Key.Escape, GamepadButton.East);
                AssertFreshHud();
            }
            finally { InputSystem.RemoveDevice(mouse); }
        }

        /// <summary>Checks the imported flight art and that the cape follows steering and freezes on pause.</summary>
        [UnityTest]
        public IEnumerator CapeFollowsTheCollarAndFreezesOnPause()
        {
            var game = Game;
            var pilot = game.transform.Find("Midnight Garden/Space Girl");
            var pose = pilot.Find("Flight art/Flight pose").GetComponent<SpriteRenderer>();
            var trail = game.GetComponentInChildren<TrailRenderer>();
            Assert.That(trail.transform.parent, Is.EqualTo(pose.transform.parent));
            Assert.That(pose.sprite.name, Is.EqualTo("HeroineFlight_00"));
            Assert.That(pose.sprite.rect.size, Is.EqualTo(new Vector2(228, 112)));
            Assert.That(Vector2.Distance(pose.sprite.pivot, new Vector2(144, 56)), Is.LessThan(.01f));
            Assert.That(trail.sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null);
            Assert.That(trail.sortingOrder, Is.LessThan(pose.sortingOrder));
            game.GetComponent<GardenGame>().StartPrismTest();
            AssertFreshHud();
            var hitbox = pilot.Find("Torso hitbox").GetComponent<SpriteRenderer>();
            Assert.That(hitbox.enabled, Is.True);
            Assert.That(hitbox.transform.position, Is.EqualTo(pilot.position));
            Assert.That(pose.transform.position, Is.EqualTo(hitbox.transform.position));
            float low = float.MaxValue, high = float.MinValue, deepestFold = float.MaxValue;
            float until = Time.realtimeSinceStartup + 1.6f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                AssertCapeAlongBack(trail);
                float hem = Vector3.Dot(trail.GetPosition(0) - trail.transform.position, trail.transform.up);
                low = Mathf.Min(low, hem);
                high = Mathf.Max(high, hem);
                var middle = trail.GetPosition(trail.positionCount / 2);
                deepestFold = Mathf.Min(deepestFold, Vector3.Dot(middle - trail.transform.position, trail.transform.up));
            }
            Assert.That(high - low, Is.GreaterThan(.12f), "The hem should flutter even in level flight.");
            Assert.That(deepestFold, Is.LessThan(0), "A fold can brush the body below the collar.");
            var start = pilot.position;
            var startFrame = pose.sprite;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow));
            yield return CheckCapeDuringSteering(trail);
            Assert.That(pilot.position.y, Is.GreaterThan(start.y));
            Assert.That(pose.sprite, Is.Not.EqualTo(startFrame));
            float climbHeight = pilot.position.y;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.DownArrow));
            yield return CheckCapeDuringSteering(trail);
            Assert.That(pilot.position.y, Is.LessThan(climbHeight));
            yield return Tap(false, Key.Escape, GamepadButton.Start);
            var tip = trail.GetPosition(0);
            var pausedFrame = pose.sprite;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(trail.GetPosition(0), Is.EqualTo(tip));
            Assert.That(pose.sprite, Is.EqualTo(pausedFrame));
        }

        /// <summary>Checks that steering banks the articulated rig around the hurtbox and pause freezes its pose.</summary>
        [UnityTest]
        public IEnumerator LiveRigBanksAroundTheExistingHurtbox()
        {
            var game = Game;
            var pilot = game.transform.Find("Midnight Garden/Space Girl");
            var figure = pilot.Find("Flight art");
            var rig = figure.Find("Garden 3D flight rig");
            Assert.That(rig, Is.Not.Null);
            Assert.That(figure.Find("Flight pose").GetComponent<SpriteRenderer>().enabled, Is.False);
            Assert.That(rig.GetComponentsInChildren<MeshRenderer>().Length, Is.GreaterThan(10));
            game.GetComponent<GardenGame>().StartPrismTest();
            AssertFreshHud();
            var hitbox = pilot.Find("Torso hitbox").GetComponent<SpriteRenderer>();
            Assert.That(hitbox.enabled, Is.True);
            Assert.That(rig.position, Is.EqualTo(hitbox.transform.position));
            var start = pilot.position;
            var shoulder = rig.Find("Reach shoulder");
            var rest = shoulder.localRotation;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow));
            yield return new WaitForSecondsRealtime(.24f);
            Assert.That(pilot.position.y, Is.GreaterThan(start.y));
            Assert.That(Quaternion.Angle(shoulder.localRotation, rest), Is.GreaterThan(.25f));
            Assert.That(Quaternion.Angle(pilot.localRotation, Quaternion.identity), Is.GreaterThan(1f));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Tap(false, Key.Escape, GamepadButton.Start);
            var paused = shoulder.localRotation;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(shoulder.localRotation, Is.EqualTo(paused));
        }

        /// <summary>Checks the hit pose, synchronized red flash and recovery before the protection blink.</summary>
        [UnityTest]
        public IEnumerator FirstHitBlinksTheFlightRig()
        {
            if (!Application.isEditor) Screen.SetResolution(1280, 800, FullScreenMode.Windowed);
            var game = Game;
            var pilot = game.transform.Find("Midnight Garden/Space Girl");
            var arm = pilot.Find("Firing gesture").GetComponent<SpriteRenderer>();
            var sprite = pilot.Find("Drawn heroine").GetComponent<SpriteRenderer>();
            var hitbox = pilot.Find("Torso hitbox").GetComponent<SpriteRenderer>();
            var hearts = Label("hearts");
            yield return Choose("Play");
            yield return ConfirmCampaign(false);
            AssertFreshHud();
            SaveFrame("Sunset-Garden");

            bool sawBlink = false, sawRed = false;
            float deadline = Time.realtimeSinceStartup + 15;
            while (Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                if (FilledSlots(hearts) != 2) continue;
                bool dim = sprite.color.a < 1;
                Assert.That(arm.color, Is.EqualTo(sprite.color));
                Assert.That(hitbox.enabled && hitbox.gameObject.activeInHierarchy, Is.True);
                if (!sawRed && sprite.color.g < .4f)
                {
                    sawRed = true;
                    Assert.That(sprite.color.r, Is.EqualTo(1));
                    Assert.That(dim, Is.False);
                    Assert.That(Quaternion.Angle(pilot.localRotation, Quaternion.identity), Is.GreaterThan(1f));
                    var sparks = game.GetComponentsInChildren<SpriteRenderer>().Where(s =>
                        s.enabled && s.name == "Combat FX" && s.sprite.name == "Twinkle" && s.sortingOrder > sprite.sortingOrder);
                    Assert.That(sparks.Count(), Is.EqualTo(2));
                    if (!Application.isBatchMode) SaveFrame("Pilot-hit");
                }
                if (sawBlink && !dim)
                {
                    Assert.That(sawRed, Is.True);
                    Assert.That(sprite.color, Is.EqualTo(Color.white));
                    Assert.That(pilot.localRotation, Is.EqualTo(Quaternion.identity));
                    yield break;
                }
                sawBlink |= dim;
            }
            Assert.Fail("Expected the heroine to blink and reappear after the first hit.");
        }

        /// <summary>Samples the cape over several rendered frames while a steering input is held.</summary>
        private static IEnumerator CheckCapeDuringSteering(TrailRenderer trail)
        {
            float until = Time.realtimeSinceStartup + .25f;
            do
            {
                yield return null;
                AssertCapeAlongBack(trail);
            } while (Time.realtimeSinceStartup < until);
        }

        /// <summary>Checks cloth length, collar anchoring, and the clearance along the pilot’s back.</summary>
        private static void AssertCapeAlongBack(TrailRenderer trail)
        {
            Assert.That(trail.positionCount, Is.GreaterThan(1));
            var collar = trail.transform.position;
            var previous = trail.GetPosition(0);
            Assert.That(Vector3.Dot(previous - collar, trail.transform.up), Is.GreaterThan(-.045f));
            Assert.That(Vector3.Distance(trail.GetPosition(trail.positionCount - 1), collar), Is.LessThan(.01f));
            float length = 0;
            for (int i = 1; i < trail.positionCount; i++)
            {
                var section = trail.GetPosition(i);
                var offset = section - collar;
                float aft = Vector3.Dot(offset, -trail.transform.right);
                float lowest = aft > .72f ? -.055f : -.15f;
                Assert.That(Vector3.Dot(offset, trail.transform.up), Is.GreaterThan(lowest));
                Assert.That(Vector3.Dot(section - previous, trail.transform.right), Is.GreaterThan(0));
                length += Vector3.Distance(previous, section);
                previous = section;
            }
            Assert.That(length, Is.EqualTo(.968f).Within(.01f));
        }

        /// <summary>Starts flight, returns via the pause menu, and starts a second run with the same device.</summary>
        private IEnumerator TwoRuns(bool pad)
        {
            Assert.That(Label("title").text, Is.EqualTo("Space Girl"));
            yield return Tap(pad, Key.Enter, GamepadButton.South);
            Assert.That(Label("Confirm heroine").text, Does.EndWith("Glam Rock"));
            yield return ConfirmCampaign(pad);
            AssertFreshHud();
            yield return Tap(pad, Key.Escape, GamepadButton.Start);
            Assert.That(Label("title").text, Is.EqualTo("Paused"));
            yield return Tap(pad, Key.DownArrow, GamepadButton.DpadDown);
            yield return Tap(pad, Key.DownArrow, GamepadButton.DpadDown);
            yield return Tap(pad, Key.Enter, GamepadButton.South);
            Assert.That(Label("title").text, Is.EqualTo("Space Girl"));
            yield return Tap(pad, Key.Enter, GamepadButton.South);
            Assert.That(Label("Confirm heroine").text, Does.EndWith("Glam Rock"));
            yield return ConfirmCampaign(pad);
            AssertFreshHud();
        }

        /// <summary>Counts filled marks, including those on the hidden HUD when reading end-of-run totals.</summary>
        private static int FilledSlots(Text label, bool includeInactive = true) => label.GetComponentsInChildren<RawImage>(includeInactive)
            .Count(image => image.name == "Filled" && image.enabled && image.texture);

        /// <summary>Convert generated glyph pixels to the caption's width and the enclosing band’s vertical coordinates.</summary>
        private static void AssertHudBounds(Text label, string context)
        {
            Assert.That(label.isActiveAndEnabled, Is.True, context);
            var rect = label.rectTransform;
            var band = (RectTransform)rect.parent;
            Assert.That(band.rect.height, Is.EqualTo(40).Within(.01f), context);
            var vertices = label.cachedTextGenerator.verts;
            Assert.That(vertices.Count, Is.GreaterThanOrEqualTo(4), context);
            float pixel = 1f / label.pixelsPerUnit;
            var bounds = new Bounds(vertices[0].position * pixel, Vector3.zero);
            foreach (var vertex in vertices) bounds.Encapsulate(vertex.position * pixel);
            // The stage slot spans 316 units including the italic overhang beyond its wrap width.
            float halfWidth = label.name == "stage-name" ? 158f : rect.rect.width / 2;
            Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(-halfWidth - pixel), context);
            Assert.That(bounds.max.x, Is.LessThanOrEqualTo(halfWidth + pixel), context);
            Assert.That(rect.localPosition.y + bounds.min.y, Is.GreaterThanOrEqualTo(band.rect.yMin - pixel), context);
            Assert.That(rect.localPosition.y + bounds.max.y, Is.LessThanOrEqualTo(band.rect.yMax + pixel), context);
        }

        /// <summary>Checks the longest labels and a full team at the largest scale in the shorter frame.</summary>
        [UnityTest]
        public IEnumerator SunsetVinylFitsPracticeAndNotices()
        {
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var run = new GardenEncounter(new GardenStageData { kittenCap = 3 }, StageEntry.Starter);
            run.SetPreviewLoadout(2, PrismKind.SpectrumBreak, 3, 3);
            menu.Layout(1280, 720);
            menu.ScaleHud(115);
            menu.SetStage("Practice · Normal · The Sky Is an Ocean", "Tidekeeper Ray");
            menu.Flight();
            menu.Read(run);
            yield return null;
            var ribbons = canvas.GetComponentsInChildren<RawImage>().Where(image => image.name == "Ribbon").ToArray();
            Assert.That(ribbons.Count(image => image.enabled), Is.EqualTo(4));
            SaveFrame("HUD-115", 720);
            menu.Notify("SPECTRUM BREAK  +10000");
            yield return null;
            Assert.That(ribbons.Count(image => image.enabled), Is.EqualTo(2));
            Assert.That(ribbons.Where(image => image.enabled).All(image => image.transform.parent == Label("score").transform.parent), Is.True);
            SaveFrame("Sunset-Notice");
            yield return null;
            Assert.That(FilledSlots(Label("kittens")), Is.EqualTo(3));
            foreach (var (name, expected) in new[]
            {
                ("stage-name", "PRACTICE · NORMAL · THE SKY IS AN OCEAN"),
                ("score", "SCORE  000000"), ("notice", "SPECTRUM BREAK  +10000"), ("prism", "SpectrumBreak Lv 3")
            })
            {
                var label = Label(name);
                string plain = name == "score" ? System.Text.RegularExpressions.Regex.Replace(label.text, "<[^>]+>", "") : label.text;
                Assert.That(plain, Is.EqualTo(expected), name);
                var layout = label.cachedTextGenerator;
                Assert.That(layout.lineCount, Is.EqualTo(1), name);
                Assert.That(layout.characterCountVisible, Is.GreaterThanOrEqualTo(expected.Length), name);
                AssertHudBounds(label, name);
            }
            menu.Feedback(new GardenEvent(Cue.Rescue, run.Torso, "cream"), run);
            var rewards = canvas.GetComponentsInChildren<Text>().Where(t => t.name == "Reward").ToArray();
            Assert.That(rewards.Single(t => t.enabled).text, Is.EqualTo("♥ KITTEN RESCUED"));
            menu.Feedback(new GardenEvent(Cue.Rescue, run.Torso, "mint", 100), run);
            yield return null;
            var bonus = rewards.Single(t => t.enabled && t.text == "♥ KITTEN RESCUED +100");
            Assert.That(bonus.cachedTextGenerator.lineCount, Is.EqualTo(1));
            Assert.That(Label("notice").text, Is.EqualTo("SPECTRUM BREAK  +10000"));
            SaveFrame("Rescue-Bonus");
            yield return null;
            menu.ScaleHud(100);
            menu.Layout(1280, 800);
            menu.Flight();
            menu.Read(run);
            Assert.That(Label("notice").text, Is.Empty);
            Assert.That(ribbons.All(image => image.enabled), Is.True);
            SaveFrame("Sunset-Ribbons");
            yield return null;
        }

        /// <summary>Keep the three heart icons visible when the last extra heart is spent.</summary>
        [UnityTest]
        public IEnumerator HeartCaptionOnlyShowsReserves()
        {
            yield return Choose("Play");
            yield return ConfirmCampaign(true);
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var hearts = Label("hearts");
            Assert.That(hearts.text, Is.Empty);
            var checkpoint = StageEntry.Starter.Checkpoint("midnight-garden");
            checkpoint.reserve = 1;
            Assert.That(StageEntry.TryRestore(checkpoint, out var entry), Is.True);
            menu.Read(new GardenEncounter(new GardenStageData(), entry));
            Assert.That(hearts.text, Is.EqualTo("+1 ♥"));
            menu.Read(new GardenEncounter(new GardenStageData()));
            Assert.That(hearts.text, Is.Empty);
            Assert.That(FilledSlots(hearts), Is.EqualTo(3));
        }

        /// <summary>Checks the starting hearts, Power, score, and overlay visibility.</summary>
        private void AssertFreshHud()
        {
            Assert.That(Label("title").gameObject.activeInHierarchy, Is.False);
            Assert.That(FilledSlots(Label("hearts"), includeInactive: false), Is.EqualTo(3));
            Assert.That(FilledSlots(Label("power"), includeInactive: false), Is.EqualTo(1));
            Assert.That(Label("score").isActiveAndEnabled, Is.True);
            Assert.That(Label("score").text, Does.Contain("000000"));
        }

        /// <summary>Presses and releases one device button across rendered frames so UI navigation receives it.</summary>
        private IEnumerator Tap(bool pad, Key key, GamepadButton button)
        {
            if (pad) InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(button));
            else InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            if (pad) InputSystem.QueueStateEvent(gamepad, new GamepadState());
            else InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSecondsRealtime(.15f);
            yield return null;
        }
    }
}
