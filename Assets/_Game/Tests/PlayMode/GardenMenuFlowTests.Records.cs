using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceGirl.Tests
{
    internal sealed partial class GardenMenuFlowTests
    {
        /// <summary>Checks all three record selections, animated flight, pause and cleanup through Boot.</summary>
        [UnityTest]
        public IEnumerator RecordFlightMagicFollowsThePilot()
        {
            var pilot = Game.transform.Find("Midnight Garden/Space Girl");
            var pose = pilot.Find("Drawn heroine").GetComponent<SpriteRenderer>();
            var arm = pilot.Find("Firing gesture").GetComponent<SpriteRenderer>();
            var cape = pilot.Find("Mirror cape").GetComponent<SpriteRenderer>();
            var trail = pilot.Find("Flight magic").GetComponent<MeshRenderer>();
            var mesh = trail.GetComponent<MeshFilter>().sharedMesh;
            foreach (var heroine in new[] { Heroine.GlamRock, Heroine.DiscoQueen, Heroine.SpaceRacer })
            {
                Assert.That(trail.enabled, Is.False);
                yield return PadChoose("Play");
                if (heroine != Heroine.GlamRock)
                    yield return Tap(true, Key.None, GamepadButton.DpadRight);
                yield return ConfirmCampaign(false);
                AssertFreshHud();
                Assert.That(pose.sprite.texture.name, Is.EqualTo(heroine.ToString()));
                Assert.That(pose.sprite.pivot, Is.EqualTo(new Vector2(236, 112)));
                Assert.That(arm.sortingOrder, Is.LessThan(pose.sortingOrder));
                Assert.That(cape.enabled, Is.EqualTo(heroine == Heroine.DiscoQueen));
                if (cape.enabled)
                {
                    Assert.That(cape.sortingOrder, Is.LessThan(arm.sortingOrder));
                    Assert.That(cape.sprite.pivot, Is.EqualTo(pose.sprite.pivot));
                }
                Assert.That(trail.enabled, Is.True);
                Assert.That(trail.sortingOrder, Is.LessThan(pose.sortingOrder));
                Assert.That(mesh.bounds.min.x, Is.LessThan(-1));
                var before = mesh.vertices;
                var cel = pose.sprite;
                yield return new WaitForSecondsRealtime(.23f);
                Assert.That(pose.sprite, Is.Not.EqualTo(cel));
                Assert.That(mesh.vertices, Is.Not.EqualTo(before));
                var directory = System.Environment.GetEnvironmentVariable("SPACE_GIRL_PLAYTEST_CAPTURES");
                if (!string.IsNullOrEmpty(directory))
                {
                    System.IO.Directory.CreateDirectory(directory);
                    CaptureOffscreen(System.IO.Path.Combine(directory, heroine + "-flight.png"));
                }
                var game = Game.GetComponent<GardenGame>();
                var origin = game.FlightWorld.Torso;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow, Key.Z));
                int deadline = game.FlightTick.Value + 60;
                while (game.FlightWorld.Torso.Y > origin.Y - 120 && game.FlightTick < deadline) yield return null;
                Assert.That(mesh.bounds.min.y, Is.LessThan(-.9f), "Wake extends below climbing boots");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.DownArrow, Key.Z));
                deadline = game.FlightTick.Value + 90;
                while (game.FlightWorld.Torso.Y < origin.Y && game.FlightTick < deadline) yield return null;
                Assert.That(mesh.bounds.max.y, Is.GreaterThan(.4f), "Wake curls above diving boots");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Tap(true, Key.None, GamepadButton.Start);
                var paused = mesh.vertices;
                yield return new WaitForSecondsRealtime(.12f);
                Assert.That(mesh.vertices, Is.EqualTo(paused));
                yield return PadChoose("Main Menu");
            }
        }

        /// <summary>Checks clear and defeat portraits, live stats and navigation on the reused results card.</summary>
        [UnityTest]
        public IEnumerator AlbumResultsFollowHeroine()
        {
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var accuracy = new WeaponAccuracy { fireHits = 466, fireFired = 1607, bombHits = 77, bombsFired = 478 };
            var stats = new FlightStats(241 * GardenTuning.Hz, 229, 0, 1, accuracy, 29, 1);
            foreach (var heroine in new[] { Heroine.GlamRock, Heroine.DiscoQueen, Heroine.SpaceRacer })
            {
                var stage = new GardenEncounter(new GardenStageData { kittenCap = 3 }, StageEntry.Starter, heroine: heroine);
                stage.SetPreviewLoadout(3, PrismKind.Sunburst, 2, 1);
                var result = new StageResult(stage, StageEntry.Starter, stats);
                menu.Results(result, true, true, "Chrome Canyon", "The Great Balloon Race",
                    () => { }, null, null, () => { }, "Checkpoint saved", null, PracticeDifficulty.Normal);
                yield return null;
                var portrait = canvas.transform.Find("Frame/Menu overlay/Album results/Result portrait");
                Assert.That(portrait.GetComponent<Image>().sprite.name, Is.EqualTo(heroine.ToString()));
                Assert.That(Label("levelStats").cachedTextGenerator.lineCount, Is.EqualTo(8));
                Assert.That(Label("campaignStats").text, Does.Contain("466/1,607"));
                Assert.That(Label("Loadout 4").text, Does.Contain("29"));
                SaveFrame("Results-" + heroine);
                yield return Tap(true, Key.None, GamepadButton.DpadRight);
                var focus = EventSystem.current.currentSelectedGameObject;
                Assert.That(focus.GetComponentInChildren<Text>().text, Is.EqualTo("Retry Level"));
                yield return Tap(true, Key.None, GamepadButton.DpadUp);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(FirstChoice.gameObject));

                menu.Results(result, false, true, "Chrome Canyon", null,
                    null, () => { }, () => { }, null, null, null, PracticeDifficulty.Normal);
                yield return null;
                string expected = heroine == Heroine.GlamRock ? "RunEnded" : "RunEnded" + heroine;
                Assert.That(portrait.GetComponent<Image>().sprite.name, Is.EqualTo(expected));
            }
        }

        /// <summary>Checks that a Practice clear reuses the card without leaving the campaign column visible.</summary>
        [UnityTest]
        public IEnumerator AlbumResultsPracticeClear()
        {
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var stage = new GardenEncounter(new GardenStageData());
            menu.Results(stage.Result, true, true, "Chrome Canyon", "The Great Balloon Race",
                () => { }, null, null, () => { }, null, null, PracticeDifficulty.Normal);
            yield return null;
            Assert.That(Label("campaignStats").isActiveAndEnabled, Is.True);
            menu.Results(stage.Result, true, false, "Chrome Canyon", null, null,
                () => { }, () => { }, null, null, () => { }, PracticeDifficulty.Normal);
            yield return ViewEndStats("Victory");
            Assert.That(Label("campaignStats").isActiveAndEnabled, Is.False);
            Assert.That(Label("kicker").text, Is.EqualTo("PRACTICE CLEAR · NORMAL"));
            SaveFrame("Practice-layout");
        }

        /// <summary>Checks longer catalog entries in place of the English labels without replacing the illustration.</summary>
        [UnityTest]
        public IEnumerator AlbumResultsFitTranslatedLabels()
        {
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var english = Resources.Load<TextAsset>("Localization/en").text;
            const string translated = "results.next\tNächstes Level\nresults.retry\tErneut versuchen\n" +
                "results.bombAccuracy\tTrefferquote der Bodenbomben\nresults.records\tPlatten {0}/{1}\n" +
                "results.clear\tLEVEL GESCHAFFT\nresults.stats\tStatistik\nresults.score\tPunkte\nresults.time\tFlugzeit\n" +
                "results.defeats\tBesiegte Gegner\nresults.hits\tErhaltene Treffer\nresults.rescues\tRettungen\n" +
                "results.fireAccuracy\tSchussgenauigkeit\nresults.level\tDieses Level\nresults.total\tKampagne gesamt\n" +
                "results.quit\tSpiel beenden\nmenu.main\tHauptmenü\nresults.destination\tWeiter zu {0}";
            menu.SetText(new GameText("de", locale => locale == "en" ? english : translated));
            var stage = new GardenEncounter(new GardenStageData());
            menu.Layout(1280, 720);
            menu.Results(stage.Result, true, true, "Der große Ballonwettbewerb", "Chrome Canyon",
                () => { }, null, null, () => { }, null, null, PracticeDifficulty.Normal);
            yield return null;
            SaveFrame("Long-labels", 720);
            Assert.That(Label("title").font, Is.EqualTo(Resources.Load<Font>("Type/OleoScript-Bold")));
            Assert.That(Label("Stat 1").font, Is.EqualTo(Resources.Load<Font>("Type/Barlow-ExtraBold")));
            Assert.That(Label("Stat 7").text, Is.EqualTo("Trefferquote der Bodenbomben"));
            Assert.That(Label("Stat 7").cachedTextGenerator.lineCount, Is.EqualTo(2));
            AssertReadable(Label("Stat 1"), 21);
            Assert.That(Label("Loadout 5").text, Is.EqualTo("Platten 0/5"));
            Assert.That(Label("title").cachedTextGenerator.lineCount, Is.EqualTo(1));
            foreach (var button in canvas.GetComponentsInChildren<Button>())
                AssertReadable(button.GetComponentInChildren<Text>());
            for (int i = 1; i <= 7; i++) AssertReadable(Label("Stat " + i));
        }

        /// <summary>Use each complete catalog on the four-action card. Keep Japanese Main Menu together.</summary>
        [UnityTest]
        public IEnumerator ResultActionsFitEveryLocale()
        {
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var stage = new GardenEncounter(new GardenStageData());
            foreach (string locale in GameText.Supported)
            {
                var catalog = new GameText(locale, tag => Resources.Load<TextAsset>("Localization/" + tag).text);
                menu.SetText(catalog);
                menu.Results(stage.Result, true, true, "The Great Balloon Race", "The Sky Is an Ocean",
                    () => { }, null, null, () => { }, null, null, PracticeDifficulty.Normal);
                yield return null;
                if (locale is "ja" or "de" or "zh-Hant" or "th") SaveFrame("Results-" + locale);
                foreach (var button in canvas.GetComponentsInChildren<Button>())
                {
                    var label = button.GetComponentInChildren<Text>();
                    var layout = label.cachedTextGenerator;
                    string context = locale + " " + label.text;
                    Assert.That(layout.characterCountVisible, Is.GreaterThanOrEqualTo(label.text.Length), context);
                    Assert.That(layout.lineCount, Is.InRange(1, 2), context);
                    if (locale == "ja" && label.text == catalog["menu.main"])
                        Assert.That(layout.lineCount, Is.EqualTo(1), context);
                }
            }
        }

        /// <summary>Check the rendered size and final character, including the second line of a long translation.</summary>
        private static void AssertReadable(Text label, int minimumSize = 18)
        {
            var rendered = label.cachedTextGenerator;
            // TextGenerator reports physical pixels. The layout thresholds are in 1280-wide reference units.
            int pixels = Mathf.RoundToInt(minimumSize * label.pixelsPerUnit);
            Assert.That(rendered.fontSizeUsedForBestFit, Is.GreaterThanOrEqualTo(pixels), label.text);
            Assert.That(rendered.lineCount, Is.InRange(1, 2), label.text);
            Assert.That(rendered.characterCountVisible, Is.GreaterThanOrEqualTo(label.text.Length), label.text);
        }

        /// <summary>Exercise regional faces and combining marks with partial test catalogs in the real scorecard.</summary>
        [UnityTest]
        public IEnumerator AlbumResultsUseLocaleFonts()
        {
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var english = Resources.Load<TextAsset>("Localization/en").text;
            var stage = new GardenEncounter(new GardenStageData());
            foreach (var (tag, heading, score, next) in new[]
            {
                ("ja", "真夜中の庭園", "スコア", "次のステージ"),
                ("ko", "한밤의 정원", "점수", "다음 레벨"),
                ("zh-Hans", "午夜花园", "得分", "下一关"),
                ("zh-Hant", "午夜花園", "分數", "下一關"),
                ("th", "สวนยามเที่ยงคืน", "คะแนน", "ด่านถัดไป"),
                ("el", "Κήπος τα μεσάνυχτα", "Βαθμολογία", "Επόμενο επίπεδο"),
                ("ru", "Полуночный сад", "Очки", "Далее"),
                ("uk", "Опівнічний сад", "Очки", "Наступний рівень"),
                ("bg", "Среднощна градина", "Точки", "Напред"),
                ("vi", "Khu vườn nửa đêm", "Điểm", "Cấp tiếp theo")
            })
            {
                string rows = $"results.score\t{score}\nresults.next\t{next}";
                menu.SetText(new GameText(tag, locale => locale == "en" ? english : rows));
                menu.Results(stage.Result, true, true, heading, "Chrome Canyon", () => { }, null, null,
                    () => { }, null, null, PracticeDifficulty.Normal);
                yield return null;
                SaveFrame("Type-" + tag);
                Assert.That(Label("Stat 1").text, Is.EqualTo(score));
                Assert.That(Label("title").font, Is.EqualTo(Label("Stat 1").font), tag);
                Assert.That(Label("title").font.name, Does.StartWith(tag switch
                {
                    "ja" => "NotoSansJP", "ko" => "NotoSansKR", "zh-Hans" => "NotoSansSC", "zh-Hant" => "NotoSansTC",
                    "th" => "Kanit", "vi" => "Barlow", _ => "NotoSans"
                }), tag);
                Assert.That(Label("title").cachedTextGenerator.lineCount, Is.EqualTo(1), tag);
                foreach (char ch in heading + score + next + "123%")
                    Assert.That(Label("Stat 1").font.HasCharacter(ch), Is.True, tag + " " + ch);
                AssertReadable(FirstChoice.GetComponentInChildren<Text>());
            }
        }

        /// <summary>Checks the longest results heading and checkpoint footer inside the shorter playfield frame.</summary>
        [UnityTest]
        public IEnumerator AlbumResultsFitWidescreen()
        {
            if (!Application.isEditor)
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(.4f);
            }
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var stage = new GardenEncounter(new GardenStageData(), StageEntry.Starter, heroine: Heroine.SpaceRacer);
            stage.SetPreviewLoadout(3, PrismKind.Groundwave, 2, 1);
            menu.Layout(1280, 720);
            menu.Results(stage.Result, true, true, "The Sky Is an Ocean", "The Electric City",
                () => { }, null, null, () => { }, "Checkpoint saved", null, PracticeDifficulty.Normal);
            yield return null;
            AssertMenuChoices("Quit Game", "Next Level", "Retry Level", "Main Menu");
            Canvas.ForceUpdateCanvases();
            var heading = Label("title");
            var hint = Label("hint");
            Assert.That(heading.cachedTextGenerator.lineCount, Is.EqualTo(1));
            Assert.That(Label("Loadout 3").text, Does.Contain("Pile Driver"));
            Assert.That(hint.text, Does.Contain("The Electric City").And.Contain("Checkpoint saved"));
            var frame = heading.rectTransform.parent.parent.parent as RectTransform;
            var corners = new Vector3[4];
            hint.rectTransform.GetWorldCorners(corners);
            Assert.That(frame.InverseTransformPoint(corners[0]).y, Is.GreaterThanOrEqualTo(frame.rect.yMin));
            SaveFrame("Album-results", 720);
            yield return null;
        }

        /// <summary>Checks campaign selection, independent Practice kits, and saved album recovery after a reload.</summary>
        [UnityTest]
        public IEnumerator AlbumSurvivesContinueAndPractice()
        {
            campaignStore = new EasySaveRunStore(profile);
            var save = StageEntry.Practice(2, PrismKind.Groundwave).Checkpoint("chrome-canyon");
            save.heroine = nameof(Heroine.SpaceRacer);
            campaignStore.Save(save);
            yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            if (!Application.isEditor)
            {
                Screen.SetResolution(1280, 800, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(.4f);
            }
            yield return PadChoose("Play");
            yield return Tap(true, Key.None, GamepadButton.East);
            yield return PadChoose("Continue");
            var pose = Game.transform.Find("Midnight Garden/Space Girl/Drawn heroine").GetComponent<SpriteRenderer>();
            Assert.That(pose.sprite.name, Does.StartWith("SpaceRacer-"));
            Assert.That(Label("prism").text, Does.Contain("Pile Driver Lv 1"));
            yield return Tap(true, Key.None, GamepadButton.Start);
            SaveFrame("Album-pause");
            yield return PadChoose("Settings");
            SaveFrame("Album-settings");
            yield return PadChoose("Audio");
            SaveFrame("Album-audio");
            yield return Tap(true, Key.None, GamepadButton.East);
            yield return Tap(true, Key.None, GamepadButton.East);
            yield return PadChoose("Main Menu");
            yield return PadChoose("Practice");
            yield return PadChoose("Chrome Canyon");
            yield return Tap(true, Key.None, GamepadButton.DpadRight);
            yield return Tap(true, Key.None, GamepadButton.South);
            Assert.That(Label("hint").text, Does.Contain("Bass Drop"));
            Assert.That(Label("hint").GetComponentInParent<UnityEngine.UI.Image>().color,
                Is.EqualTo((Color)RecordCarousel.Ocean), "The Practice menu must hide the old attract scene.");
            SaveFrame("Album-difficulty");
            yield return PadChoose("Easy");
            Assert.That(pose.sprite.name, Does.StartWith("DiscoQueen-"));
            Assert.That(Label("prism").text, Does.Contain("Bass Drop Lv 1"));
            var arm = pose.transform.parent.Find("Firing gesture").GetComponent<SpriteRenderer>();
            var game = Game.GetComponent<GardenGame>();
            var resting = arm.sprite;
            InputSystem.QueueStateEvent(gamepad, new GamepadState().WithButton(GamepadButton.North));
            int deadline = game.FlightTick.Value + 24;
            while (arm.sprite == resting && game.FlightTick < deadline) yield return null;
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            Assert.That(arm.sprite, Is.Not.EqualTo(resting), "Bass Drop should animate the firing hand.");
            Assert.That(Label("prism").text, Does.Not.Contain("Bass Drop"));
            yield return Tap(true, Key.None, GamepadButton.Start);
            yield return PadChoose("Retry");
            Assert.That(pose.sprite.name, Does.StartWith("DiscoQueen-"));
            yield return Tap(true, Key.None, GamepadButton.Start);
            yield return PadChoose("Main Menu");
            yield return PadChoose("Continue");
            Assert.That(pose.sprite.name, Does.StartWith("SpaceRacer-"));
            Assert.That(campaignStore.Load().heroine, Is.EqualTo(save.heroine));
        }

#if !UNITY_EDITOR
        /// <summary>Runs all three records through the desktop player and checks the untouched campaign entrance.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator RecordCollectionDesktop()
        {
            if (!Application.isBatchMode)
            {
                Screen.SetResolution(1280, 800, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(.5f);
                Assert.That((Screen.width, Screen.height), Is.EqualTo((1280, 800)));
            }
            slot.Current = StageEntry.Starter.Checkpoint("chrome-canyon");
            foreach (var heroine in new[] { Heroine.GlamRock, Heroine.DiscoQueen, Heroine.SpaceRacer })
            {
                bool pad = heroine == Heroine.DiscoQueen;
                Game.GetComponent<GardenGame>().StartShortGarden();
                yield return null;
                if (heroine != Heroine.GlamRock)
                    yield return Tap(pad, Key.RightArrow, GamepadButton.DpadRight);
                yield return new WaitForSecondsRealtime(.35f);
                Assert.That(SaveFrame(heroine + "-sleeve"), Is.EqualTo((1280, 800)));
                yield return null;
                yield return Tap(pad, Key.Enter, GamepadButton.South);
                AssertFreshHud();
                var pilot = Game.transform.Find("Midnight Garden/Space Girl");
                var pose = pilot.Find("Drawn heroine").GetComponent<SpriteRenderer>();
                Assert.That(pose.sprite.name, Does.StartWith(heroine + "-0-"));
                yield return FlyRecord(heroine, pilot, pad);
                yield return ViewEndStats("Victory", pad);
                Assert.That(Label("kicker").text, Is.EqualTo("LEVEL CLEAR"), heroine.ToString());
                yield return PadChoose("Retry Level");
                AssertFreshHud();
                Assert.That(pose.sprite.name, Does.StartWith(heroine + "-0-"));
                yield return Tap(pad, Key.Escape, GamepadButton.Start);
                yield return PadChoose("Main Menu");
            }
            yield return PadChoose("Continue");
            Assert.That(Label("stage-name").text, Is.EqualTo("LEVEL 2 · CHROME CANYON"));
        }

        /// <summary>Steers between the same lanes at each speed while holding both attacks.</summary>
        private IEnumerator FlyRecord(Heroine heroine, Transform pilot, bool pad)
        {
            var game = Game.GetComponent<GardenGame>();
            var power = Label("power");
            bool upgraded = false;
            int capture = 460;
            while (game.FlightTick is int tick)
            {
                Assert.That(tick, Is.LessThan(2400));
                upgraded |= FilledSlots(power) == 2;
                float lane = tick < 480 ? 360 : tick < 705 ? 220 : tick < 915 ? 450 : tick < 1090 ? 250 : 360;
                float error = 360 - pilot.localPosition.y * 100 - lane;
                float direction = Mathf.Abs(error) > 12 ? Mathf.Sign(error) : 0;
                if (pad)
                {
                    var state = new GamepadState().WithButton(GamepadButton.South).WithButton(GamepadButton.West);
                    state.leftStick = Vector2.up * direction;
                    InputSystem.QueueStateEvent(gamepad, state);
                }
                else
                {
                    InputSystem.QueueStateEvent(keyboard, direction == 0 ? new KeyboardState(Key.Z, Key.X) :
                        new KeyboardState(Key.Z, Key.X, direction > 0 ? Key.UpArrow : Key.DownArrow));
                }
                if (tick >= capture && capture <= 535)
                {
                    SaveFrame(heroine + "-" + capture);
                    capture += 5;
                }
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            yield return null;
            Assert.That(upgraded, Is.True, heroine + " missed the Prism");
        }
#endif

        /// <summary>Checks forward and reverse poses, then waits for the first aimed seed with reduced flashes.</summary>
        [UnityTest]
        public IEnumerator RecordCarouselKeepsPilotVisibleOnHit()
        {
            new EasySaveDisplayStore(profile).Save(new DisplayPreferences(100, true, false));
            yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(boot);
            yield return LoadBoot();
            yield return PadChoose("Play");
            yield return ConfirmCampaign(false);
            var pilot = Game.transform.Find("Midnight Garden/Space Girl");
            var body = pilot.Find("Drawn heroine").GetComponent<SpriteRenderer>();
            var arm = pilot.Find("Firing gesture").GetComponent<SpriteRenderer>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow));
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(body.sprite.name, Does.StartWith("GlamRock-3-"));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftArrow));
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(body.sprite.name, Does.StartWith("GlamRock-4-"));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            float deadline = Time.realtimeSinceStartup + 15;
            while (!body.sprite.name.StartsWith("GlamRock-5-") && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(body.sprite.name, Does.StartWith("GlamRock-5-"));
            var game = Game.GetComponent<GardenGame>();
            int end = game.FlightTick.Value + 20;
            while (game.FlightTick < end)
            {
                Assert.That(body.enabled && arm.enabled, Is.True);
                Assert.That(body.color, Is.EqualTo(Color.white));
                Assert.That(arm.color, Is.EqualTo(Color.white));
                yield return null;
            }
        }

        /// <summary>Keep translated album headings clear of the ribbons and the sleeve at 16:9.</summary>
        [UnityTest]
        public IEnumerator RecordCarouselFitsTranslatedHeading()
        {
            var menu = canvas.GetComponentInChildren<GardenMenu>();
            var english = Resources.Load<TextAsset>("Localization/en").text;
            const string german = "menu.campaign\tKAMPAGNE\nrecord.title\tWähle deine Heldin aus\n" +
                "record.difficulty\tSchwierigkeitsgrad   {0}\nrecord.play\tAls {0} spielen";
            menu.SetText(new GameText("de", tag => tag == "en" ? english : german));
            yield return PadChoose("Play");
            menu.Layout(1280, 720);
            yield return null;
            SaveFrame("Collection-wide", 720);
            var collection = (RectTransform)canvas.transform.Find("Frame/Record collection");
            Assert.That(collection.rect.width * collection.localScale.x, Is.EqualTo(1280).Within(.1f));
            var heading = Label("Record title");
            Assert.That(heading.text, Is.EqualTo("Wähle deine Heldin aus"));
            Assert.That(heading.fontSize, Is.GreaterThanOrEqualTo(40));
            Assert.That(heading.cachedTextGenerator.lineCount, Is.EqualTo(1));
            Assert.That(heading.preferredWidth, Is.LessThanOrEqualTo(heading.rectTransform.rect.width));
            AssertReadable(Label("Campaign difficulty"));
            AssertReadable(Label("Confirm heroine"));
        }

        /// <summary>Checks cancel, wraparound, input isolation, independent firing and retry through Boot.</summary>
        [UnityTest]
        public IEnumerator RecordCarouselSelectsAndRestores()
        {
            yield return PadChoose("Play");
            yield return Tap(false, Key.LeftArrow, GamepadButton.DpadLeft);
            Assert.That(Label("Confirm heroine").text, Does.EndWith("Space Racer"));
            Assert.That(Label("Record title").text, Is.EqualTo("Choose your heroine"));
            yield return new WaitForSecondsRealtime(.3f);
            var record = canvas.transform.Find("Frame/Record collection");
            var sleeve = record.Find("Space Racer/Sleeve").GetComponent<RawImage>();
            Assert.That(sleeve.uvRect.x, Is.EqualTo(2f / 3));
            Assert.That(sleeve.texture.width, Is.EqualTo(3 * sleeve.texture.height));
            Assert.That(record.Find("Space Racer").GetComponent<Image>().color, Is.EqualTo((Color)RecordCarousel.Gold));
            SaveFrame("SpaceRacer-collection");
            yield return Tap(false, Key.Escape, GamepadButton.East);
            Assert.That(FirstChoice.GetComponentInChildren<UnityEngine.UI.Text>().text, Is.EqualTo("Play"));
            yield return PadChoose("Play");
            yield return Tap(true, Key.None, GamepadButton.DpadLeft);
            Assert.That(Label("Confirm heroine").text, Does.EndWith("Disco Queen"));
            yield return ConfirmCampaign(true);
            AssertFreshHud();
            var pilot = Game.transform.Find("Midnight Garden/Space Girl");
            var pose = pilot.Find("Drawn heroine").GetComponent<SpriteRenderer>();
            var arm = pilot.Find("Firing gesture").GetComponent<SpriteRenderer>();
            Assert.That(pilot.Find("Flight art").gameObject.activeSelf, Is.False);
            Assert.That(pose.sprite.name, Does.StartWith("DiscoQueen-0-"));
            Assert.That(Game.transform.Find("Midnight Garden/Bolt"), Is.Null);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow, Key.Z));
            var game = Game.GetComponent<GardenGame>();
            int end = game.FlightTick.Value + 22;
            bool overlap = false;
            while (game.FlightTick < end)
            {
                yield return null;
                overlap |= pose.sprite.name.StartsWith("DiscoQueen-1-") && arm.sprite.name != "DiscoQueen-6-0";
            }
            Assert.That(overlap, Is.True);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.DownArrow, Key.Z));
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(pose.sprite.name, Does.StartWith("DiscoQueen-2-"));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return Tap(false, Key.Escape, GamepadButton.Start);
            yield return PadChoose("Retry");
            AssertFreshHud();
            Assert.That(pose.sprite.name, Does.StartWith("DiscoQueen-0-"));
            Assert.That(arm.sprite.name, Is.EqualTo("DiscoQueen-6-0"));
            yield return Tap(true, Key.None, GamepadButton.Start);
            yield return PadChoose("Main Menu");
            yield return PadChoose("Play");
            yield return ConfirmCampaign(true);
            Assert.That(pilot.Find("Flight art").gameObject.activeSelf, Is.False);
            Assert.That(pose.enabled && arm.enabled, Is.True);
            Assert.That(pose.sprite.name, Does.StartWith("DiscoQueen-"));
            Assert.That(slot.Current, Is.Null);
            var garden = Game.transform.Find("Midnight Garden");
            Assert.That(garden.Find("Garden").GetComponent<SpriteRenderer>().sprite.name, Is.EqualTo("GardenSky"));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Z));
            yield return new WaitForSecondsRealtime(.42f);
            SaveFrame("Album-Garden");
            var lanes = new System.Collections.Generic.HashSet<Rect>();
            foreach (var sprite in garden.GetComponentsInChildren<SpriteRenderer>())
                if (sprite.name == "Bolt") lanes.Add(sprite.sprite.rect);
            Assert.That(lanes.Count, Is.EqualTo(3), "Each fan lane should have its own color.");
        }
    }
}
