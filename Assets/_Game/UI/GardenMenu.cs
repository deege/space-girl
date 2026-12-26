using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceGirl
{
    /// <summary>Navigation and HUD operations requested by the scene host.</summary>
    internal interface IGardenMenu
    {
        /// <summary>Connects the settings presenter to the gameplay bindings, audio mix, and display preferences.</summary>
        void SetSettings(IControlBindings bindings, IAudioSettings audio, IDisplaySettings display);

        /// <summary>Present the stage albums unlocked for Score Attack.</summary>
        void AttackStages(CampaignStage[] stages, CampaignStage focus, Action<CampaignStage> preview, Action<CampaignStage> pick, Action back);

        /// <summary>Show the selected challenge table and offer a new single attempt.</summary>
        void Board(string challenge, string mode, string stage, PracticeDifficulty difficulty, ArcadeScore[] scores, ArcadeScore result, Action start, Action back);

        /// <summary>Offer training, local records and unlocked challenge modes.</summary>
        void Arcade(Action tutorial, Action back, CampaignClearLedger ledger, CampaignStage[] stages, Action attack, Action rush, Action pairs);

        /// <summary>Offers Continue first when a campaign checkpoint is available.</summary>
        void MainMenu(Action play, Action resume, Func<string> slotMessage, Action practice, Action quit, string demoStage, Action arcade);

        /// <summary>Offers an album for each reached stage before heroine and difficulty selection.</summary>
        void Practice(IReadOnlyList<CampaignStage> stages, Action<CampaignStage> preview,
            Action<CampaignStage, PracticeDifficulty> start,
            Action<Action<Heroine>, Action> choose, Action back, string message);

        /// <summary>Previews the albums and returns only the confirmed selection.</summary>
        void ChooseRecord(ShortGardenArt art, FlightCels[] albums, string mode, Action<FlightCels> start, Action back, Action<PracticeDifficulty> level = null);

        /// <summary>Offers resume, retry, and return to title while gameplay is paused.</summary>
        void Pause(Action resume, Action retry, Action mainMenu, bool challenge);

        /// <summary>Shows the timed defeat message without accepting menu input.</summary>
        IEnumerator Defeated();

        /// <summary>Reveal the campaign results actions after the signal cuts out.</summary>
        IEnumerator SignalLost(ShortGardenArt art);

        /// <summary>Wait for the final campaign sleeve or a fresh menu press before showing Victory.</summary>
        IEnumerator Ending(ShortGardenArt art, FlightCels album, CampaignStage[] stages);

        /// <summary>Shows a Victory prompt before stats only on a clear with no next stage.</summary>
        void Results(StageResult result, bool cleared, bool campaign, string stageTitle, string destination, Action next, Action retry, Action mainMenu, Action quit, string saveMessage, Action practice, PracticeDifficulty difficulty);

        /// <summary>Shows the flight HUD and clears any notice left by the preceding screen.</summary>
        void Flight();

        /// <summary>Plays the fresh campaign sleeve over the still Garden entrance.</summary>
        void Opening(ShortGardenArt art, FlightCels album, System.Numerics.Vector2 entrance, IOpeningAudio sound, Action finished);

        /// <summary>Identifies the active level and boss throughout the HUD, pause, and stats screens.</summary>
        void SetStage(string stageName, string bossName, string midBossName = null);

        /// <summary>Select a side, stage and opponent for an isolated fight.</summary>
        void BossPairs(CampaignStage[] stages, Action back, Action<CampaignStage, bool> choose);

        /// <summary>Scales HUD content while keeping the edges anchored to the playfield.</summary>
        void ScaleHud(int percent);

        /// <summary>Centers the HUD and matte around the active playfield at the current window size.</summary>
        void Layout(int width, int height, Rect? safeArea = null);

        /// <summary>Updates the visible run counters, boss health, and expiring notice.</summary>
        void Read(IGardenRun state);

        /// <summary>Displays a notice for a pickup, Prism action, rescue, or stage transition.</summary>
        void Feedback(GardenEvent evt, IGardenReadout state);

        /// <summary>Shows a temporary HUD message timed against the unscaled clock.</summary>
        void Notify(string message);
    }

    /// <summary>Presents the campaign screens and flight readout on Boot’s screen-space Canvas.</summary>
    internal sealed partial class GardenMenu : MonoBehaviour, IGardenMenu
    {
        [SerializeField] private RectTransform frame, card;
        [SerializeField] private GameObject hud;
        [SerializeField] private Image overlay;
        [SerializeField] private EventSystem navigation;
        [SerializeField] private GardenMenuButton firstChoice;
        [SerializeField] private Text kicker, title, hint, stageLabel, boss, notice;
        [SerializeField] private Text power, prism, hearts, score, kittens;
        [SerializeField] private Text statLabels, levelStats, campaignStats;
        private readonly List<GardenMenuButton> buttons = new();
        private GameText text;
        private Font displayFont;
        private Shadow pinkInk, orangeInk;
        private string midBossName, finaleName;
        private bool showingMidBoss;
        private int lastReserve = -1, lastGroove = -1;
        private int lastHealth = -1, lastPower = -1, lastScore = -1, lastKittens = -1, lastCharges = -1;
        private PrismKind? lastKind;
        private float noticeUntil;
        private RecordCarousel records;
        private int menuFrame;
        private int hudPercent = 100;

        /// <summary>iOS and Android players leave the game through the operating system.</summary>
        private static bool ShowQuit => Application.platform is not (RuntimePlatform.IPhonePlayer or RuntimePlatform.Android);

        /// <summary>Styles the shared HUD and gives menus an opaque backdrop over the attract scene.</summary>
        private void Awake()
        {
            overlay.color = RecordCarousel.Ocean;
            kicker.color = RecordCarousel.Gold;
            title.color = statLabels.color = RecordCarousel.White;
            pinkInk = Ink(title, RecordCarousel.Pink, 9);
            orangeInk = Ink(title, RecordCarousel.Orange, 5);
            hint.color = levelStats.color = campaignStats.color = RecordCarousel.White;
            foreach (var band in hud.GetComponentsInChildren<Image>(true)) band.color = RecordCarousel.Navy;
            boss.color = RecordCarousel.White;
            BuildHud();
            BuildRewards();
            titleSize = title.fontSize;
            buttonWidth = firstChoice.GetComponent<LayoutElement>().preferredWidth;
        }

        /// <summary>Use each language's own typeface in the selector, independent of the active menu font.</summary>
        private static Font LanguageFont(string locale, out Font custom, out string face)
        {
            custom = Resources.Load<Font>("Localization/Fonts/" + locale);
            face = locale switch
            {
                "ja" => "NotoSansJP-Bold",
                "ko" => "NotoSansKR-Bold",
                "zh-Hans" => "NotoSansSC-Bold",
                "zh-Hant" => "NotoSansTC-Bold",
                "el" or "bg" or "ru" or "uk" => "NotoSans-Bold",
                "th" => "Kanit-Bold",
                _ => "Barlow-ExtraBold"
            };
            return custom ? custom : Resources.Load<Font>("Type/" + face);
        }

        /// <summary>Refresh menu fonts and invalidate controls built with the previous catalog.</summary>
        internal void SetText(GameText catalog, bool automatic = false)
        {
            if (records) Destroy(records.gameObject);
            records = null;
            if (touchLayer) Destroy(touchLayer.gameObject);
            touchLayer = null;
            if (hudSlider) Destroy(hudSlider.gameObject);
            hudSlider = null;
            foreach (var slider in volumeSliders) Destroy(slider.gameObject);
            volumeSliders.Clear();
            followsSystem = automatic;
            lastReserve = lastScore = -1;
            text = catalog;
            if (logo) logo.GetComponent<Image>().sprite = TitleArtwork();
            hearts.text = string.Empty;
            power.text = text["hud.power"];
            kittens.text = text["hud.kittens"];
            string locale = text.HasTranslations ? text.Locale : "en";
            var font = LanguageFont(locale, out var custom, out var face);
            displayFont = !custom && face == "Barlow-ExtraBold" ? Resources.Load<Font>("Type/OleoScript-Bold") : null;
            if (font)
                foreach (var label in GetComponentsInChildren<Text>(true))
                {
                    label.font = font;
                    // The bundled faces already carry their weight.
                    if (!custom) label.fontStyle &= ~FontStyle.Bold;
                }
            if (!text.HasTranslations) return;
            if (buttons.Count == 0) FitCaption(firstChoice.GetComponentInChildren<Text>(true));
            foreach (var button in buttons) FitCaption(button.GetComponentInChildren<Text>(true));
        }

        /// <summary>Lets a longer translation shrink within a fixed-height button or slider row.</summary>
        private static void FitCaption(Text label)
        {
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = label.fontSize;
        }

        /// <inheritdoc/>
        public void Layout(int width, int height, Rect? safeArea = null)
        {
            // The CanvasScaler fits the 1280 × 720 playfield. At 16:10 the HUD occupies the extra 40px bands.
            float scale = Mathf.Min(width / 1280f, height / 720f);
            frame.sizeDelta = new Vector2(1280, Mathf.Min(800, height / scale));
            var center = new Vector2(width, height) * .5f;
            Rect bounds = safeArea ?? new Rect(0, 0, width, height);
            touchMin = Vector2.Max(Vector2.zero, (bounds.min - center) / scale - frame.rect.min);
            touchMax = Vector2.Min(Vector2.zero, (bounds.max - center) / scale - frame.rect.max);
            ScaleHud(hudPercent);
            if (records) records.Fit(frame.sizeDelta.y);
            FitPoster();
            FitScorecard();
            FitPractice();
            FitTouch();
        }

        /// <inheritdoc/>
        public void ScaleHud(int percent)
        {
            hudPercent = percent;
            float factor = percent / 100f;
            var rect = (RectTransform)hud.transform;
            rect.localScale = Vector3.one * factor;
            rect.sizeDelta = frame.rect.size * (1f / factor - 1f);
            FitRibbons(rect.rect.width);
        }

        /// <inheritdoc/>
        public void Arcade(Action tutorial, Action back, CampaignClearLedger ledger, CampaignStage[] stages, Action attack, Action rush, Action pairs)
        {
            var choices = new List<(string, Action)> { (text["menu.tutorial"], tutorial) };
            choices.Add((text["challenge.attack"], attack));
            if (rush != null) choices.Add((text["challenge.rush"], rush));
            if (ledger != null) choices.Add((text["menu.records"], () => Records(ledger, stages,
                () => Arcade(tutorial, back, ledger, stages, attack, rush, pairs))));
            choices.Add((text["challenge.revue"], pairs));
            choices.Add((text["menu.back"], back));
            Show(text["menu.brand"], text["menu.arcade"], text[ledger == null ? "records.failed" : rush == null ? "challenge.locked" : "menu.select"], back, choices, settings: true);
        }

        /// <inheritdoc/>
        public void BossPairs(CampaignStage[] stages, Action back, Action<CampaignStage, bool> choose)
        {
            Show(text.Upper(text["challenge.revue"]), text["revue.select"], text["menu.select"], back, new (string, Action)[]
            {
                (text.Format("revue.range", text["revue.a"], "01–05"), () => Side(0)),
                (text.Format("revue.range", text["revue.b"], "06–10"), () => Side(5)),
                (text["menu.back"], back)
            }, settings: true);

            /// <summary>Keep the six standard button slots available for gamepad navigation.</summary>
            void Side(int start)
            {
                var choices = new List<(string, Action)>();
                for (int i = start; i < start + 5; i++)
                {
                    var stage = stages[i];
                    choices.Add((text.FromSource(stage.title), () => Pair(stage)));
                }
                choices.Add((text["menu.back"], Return));
                Show(text.Upper(text["challenge.revue"]), start == 0 ? text["revue.a"] : text["revue.b"], text["menu.select"], Return, choices, settings: true);

                /// <summary>Choose a supporting act or headliner by name.</summary>
                void Pair(CampaignStage stage) => Show(text.FromSource(stage.title), text["challenge.revue"], text["menu.select"],
                    () => Side(start), new (string, Action)[]
                    {
                        (text.FromSource(stage.midBossTitle), () => choose(stage, true)),
                        (text.FromSource(stage.bossTitle), () => choose(stage, false)),
                        (text["menu.back"], () => Side(start))
                    }, settings: true);
            }

            /// <summary>Return to the side selection.</summary>
            void Return() => BossPairs(stages, back, choose);
        }

        /// <inheritdoc/>
        public void MainMenu(Action play, Action resume, Func<string> slotMessage, Action practice, Action quit, string demoStage, Action arcade)
        {
            string help = demoStage == null ? text["menu.select"] : text.Format("menu.demo", text.FromSource(demoStage));
            var options = new List<(string, Action)>();
            if (resume != null) options.Add((text["menu.continue"], resume));
            options.Add((text["menu.play"], play));
            if (practice != null) options.Add((text["menu.practice"], practice));
            int settingsIndex = options.Count;
            options.Add((text["menu.settings"], () => Settings(() =>
                MainMenu(play, resume, slotMessage, practice, quit, demoStage, arcade))));
            if (arcade != null) options.Add((text["menu.arcade"], arcade));
            if (ShowQuit && quit != null) options.Add((text["menu.quit"], quit));
            Show(text["menu.campaign"], text["menu.title"], slotMessage == null ? help : slotMessage() + "\n\n" + help,
                null, options, main: true);
            settingsButton = buttons[settingsIndex].gameObject;
        }

        /// <inheritdoc/>
        public void Practice(IReadOnlyList<CampaignStage> stages, Action<CampaignStage> preview,
            Action<CampaignStage, PracticeDifficulty> start,
            Action<Action<Heroine>, Action> choose, Action back, string message)
        {
            Levels(0);

            /// <summary>Restores focus to the chosen sleeve when leaving the heroine collection.</summary>
            void Levels(int focus)
            {
                string help = stages.Count == 0 ? text["practice.locked"] : "";
                Show(text.Upper(text["menu.practice"]), text["practice.title"], message == null ? help : message + "\n" + help,
                    back, new[] { (text["menu.back"], back) }, settings: true);
                if (stages.Count > 0) ShowAlbums(stages, preview, focus, Records, back);
            }

            /// <summary>Keeps the stage fixed while changing heroine or difficulty.</summary>
            void Records(int index) => choose(
                heroine => ChooseDifficulty(stages[index], heroine, start, () => Records(index)), () => Levels(index));
        }

        /// <summary>Previews the stage preset and focuses Normal on the difficulty menu.</summary>
        private void ChooseDifficulty(CampaignStage stage, Heroine heroine, Action<CampaignStage, PracticeDifficulty> start, Action back)
        {
            var kit = stage.PracticeEntry;
            string charge = kit.Charges == 0 ? text["practice.empty"] :
                text.Format("hud.charges", text.FromSource(HeroineArsenal.Name(heroine, kit.ChargeKind.Value)), kit.Charges);
            string help = text.Format("practice.kit", kit.Hearts, kit.Power, charge);
            Show(text["practice.difficulty"], text.FromSource(stage.title), help, back, new (string, Action)[]
            {
                (text["practice.Easy"], () => start(stage, PracticeDifficulty.Easy)),
                (text["practice.Normal"], () => start(stage, PracticeDifficulty.Normal)),
                (text["practice.Hard"], () => start(stage, PracticeDifficulty.Hard)),
                (text["menu.back"], back)
            }, settings: true, focus: 1);
        }

        /// <inheritdoc/>
        public void Pause(Action resume, Action retry, Action mainMenu, bool challenge)
        {
            Show(stageLabel.text, text["menu.paused"], text["menu.controls"], resume,
                new (string, Action)[] { (text["menu.resume"], resume), (text[challenge ? "challenge.restart" : "menu.retry"], retry), (text["menu.main"], mainMenu),
                    (text["menu.settings"], () => Settings(() => Pause(resume, retry, mainMenu, challenge))) });
            ShowIntermission();
            settingsButton = buttons[3].gameObject;
        }

        /// <inheritdoc/>
        public IEnumerator Defeated()
        {
            Show(stageLabel.text, text.Upper(text["results.defeat"]), "", null, Array.Empty<(string, Action)>());
            var position = card.anchoredPosition;
            card.anchoredPosition = Vector2.right * ((frame.rect.width - card.rect.width) * .5f);
            title.alignment = kicker.alignment = TextAnchor.MiddleCenter;
            for (float elapsed = 0; elapsed < 1.5f; elapsed += Time.unscaledDeltaTime)
            {
                float ease = Mathf.SmoothStep(0, 1, elapsed / .28f);
                overlay.canvasRenderer.SetAlpha(.72f + .28f * ease);
                title.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.22f, 1, ease);
                yield return null;
            }
            overlay.canvasRenderer.SetAlpha(1);
            title.rectTransform.localScale = Vector3.one;
            title.alignment = kicker.alignment = TextAnchor.MiddleLeft;
            card.anchoredPosition = position;
        }

        /// <inheritdoc/>
        public void Results(StageResult result, bool cleared, bool campaign, string stageTitle, string destination, Action next, Action retry, Action mainMenu, Action quit, string saveMessage, Action practice, PracticeDifficulty difficulty)
        {
            var options = new List<(string, Action)>();
            if (next != null) options.Add((text["results.next"], next));
            else options.Add((text["menu.main"], mainMenu));
            if (practice != null) options.Add((text["results.practice"], practice));
            options.Add((text["results.retry"], retry));
            if (next != null) options.Add((text["menu.main"], mainMenu));
            if (ShowQuit && quit != null) options.Add((text["results.quit"], quit));
            var kit = result.Exit;
            levelStats.text = FormatStats(text["results.level"], result.ScoreEarned, result.Level);
            campaignStats.gameObject.SetActive(campaign);
            if (campaign) campaignStats.text = FormatStats(text["results.total"], kit.Score, kit.History);
            var notes = new List<string>();
            if (next != null) notes.Add(text.Format("results.destination", text.FromSource(destination)));
            if (saveMessage != null) notes.Add(saveMessage);
            if (result.Level.RecordsCollected == GardenTuning.AlbumSize) notes.Add(text.AlbumNotice);
            if (campaign && !kit.History.HasValue) notes.Add(text["results.legacy"]);
            else if (campaign && kit.History?.Accuracy == null) notes.Add(text["results.noAccuracy"]);
            string details = notes.Count == 0 ? text["menu.select"] : string.Join("    •    ", notes);
            string outcome = cleared ? (campaign && next == null ? text["results.complete"] : text["results.clear"]) : text["results.ended"];
            if (practice != null)
                outcome = text.Format(cleared ? "practice.clear" : "practice.ended", text.Upper(text["practice." + difficulty]));

            /// <summary>Present the frozen totals immediately or after the Victory prompt.</summary>
            void ViewStats()
            {
                Show(outcome, text.FromSource(stageTitle), details, mainMenu, options, showStats: true);
                ShowScorecard(result, cleared, options.Count);
            }

            if (!cleared || next != null) ViewStats();
            else Show(stageLabel.text, text["results.victory"], text["menu.select"],
                ViewStats, new (string, Action)[] { (text["results.viewStats"], ViewStats) });
        }

        /// <summary>Formats one comparison column. Older checkpoints have only a cumulative score.</summary>
        private string FormatStats(string heading, int points, FlightStats? counts)
        {
            string firstRows = $"{heading}\n<color=#FFD333>{text.Number(points)}</color>";
            if (counts is not FlightStats stats) return firstRows + "\n—\n—\n—\n—\n—\n—";
            long seconds = stats.Ticks / GardenTuning.Hz;
            string shots = stats.Accuracy is WeaponAccuracy accuracy
                ? $"{FormatAccuracy(accuracy.fireHits, accuracy.fireFired)}\n{FormatAccuracy(accuracy.bombHits, accuracy.bombsFired)}"
                : "—\n—";
            return $"{firstRows}\n{seconds / 60}:{seconds % 60:00}\n{text.Number(stats.EnemiesDefeated)}\n{text.Number(stats.HitsTaken)}\n{text.Number(stats.Rescues)}\n{shots}";
        }

        /// <summary>Shows successful discharges over all discharges and leaves unused weapons blank.</summary>
        private string FormatAccuracy(long hits, long fired) => fired == 0 ? "—" : $"{text.Number(hits)}/{text.Number(fired)} ({text.Percent(hits / (double)fired)})";

        /// <summary>Ignores submit and cancel input on the frame that opened this menu.</summary>
        private void BindChoice(GardenMenuButton button, string label, Action submit, Action cancel)
        {
            button.Bind(label, () => { if (Time.frameCount > menuFrame) submit(); },
                () => { if (Time.frameCount > menuFrame) cancel?.Invoke(); });
        }

        /// <summary>Displays the menu and focuses the requested button index (default 0), clearing focus for an empty menu.</summary>
        private void Show(string eyebrow, string heading, string help, Action cancel,
            IReadOnlyList<(string text, Action action)> options, bool showStats = false, bool settings = false, int focus = 0, bool main = false)
        {
            if (languageArrow) languageArrow.SetActive(false);
            HideScorecard();
            HideScoreRows();
            HidePractice();
            if (albumRow)
            {
                albumRow.SetActive(false);
                Destroy(albumRow);
            }
            if (hudSlider) hudSlider.gameObject.SetActive(false);
            foreach (var slider in volumeSliders)
                slider.gameObject.SetActive(false);
            menuFrame = Time.frameCount;
            statLabels.gameObject.SetActive(showStats);
            overlay.gameObject.SetActive(true);
            hud.SetActive(false);
            rewardWorld = null;
            ShowTouch(false);
            kicker.text = eyebrow;
            title.font = HeadingFont(heading);
            // Shorter shadows leave the inner strokes of dense glyphs open.
            pinkInk.effectDistance = Vector2.down * (title.font == displayFont ? 9 : 4);
            orangeInk.effectDistance = Vector2.down * (title.font == displayFont ? 5 : 2);
            title.fontStyle = FontStyle.Normal;
            title.text = heading;
            // Leave space for the record border and keep lengthy stage names to one line at 16:9.
            if (!showStats) FitLine(title, settings ? settingsTitleSize : titleSize, 790);

            if (buttons.Count == 0) buttons.Add(firstChoice);
            if (!main) ShowPoster(false);
            while (buttons.Count < options.Count)
                buttons.Add(Instantiate(firstChoice, firstChoice.transform.parent));

            for (int index = 0; index < buttons.Count; index++)
            {
                var button = buttons[index];
                button.GetComponent<LayoutElement>().preferredWidth = main ? 272 :
                    settings ? settingsButtonWidth : buttonWidth;
                button.gameObject.SetActive(index < options.Count);
                if (index >= options.Count) continue;
                var option = options[index];
                BindChoice(button, option.text, option.action, cancel);
            }
            if (main) ShowPoster(true);
            prompts.Show(help);
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            navigation.SetSelectedGameObject(options.Count == 0 ? null : buttons[focus].gameObject);
        }

        /// <inheritdoc/>
        public void SetStage(string stageName, string bossTitle, string midBossTitle = null)
        {
            stageLabel.text = text.Upper(stageName);
            stageLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            stageLabel.lineSpacing = 1f;
            FitLine(stageLabel, 24, 308);
            // The longest translations fit the band in two lines at a readable size.
            if (stageLabel.fontSize < 15)
            {
                stageLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
                stageLabel.fontSize = 15;
                stageLabel.lineSpacing = .9f;
            }
            finaleName = text.Upper(text.FromSource(bossTitle));
            midBossName = text.Upper(text.FromSource(midBossTitle ?? bossTitle));
        }

        /// <inheritdoc/>
        public void ChooseRecord(ShortGardenArt art, FlightCels[] albums, string mode, Action<FlightCels> start, Action back, Action<PracticeDifficulty> level = null)
        {
            overlay.gameObject.SetActive(false);
            if (!records) records = RecordCarousel.Create(frame, art, hint.font, HeadingFont, text);
            records.SetPrompts(prompts);
            records.Fit(frame.sizeDelta.y);
            records.Open(albums, mode, start, back, level);
            navigation.SetSelectedGameObject(records.gameObject);
        }

        /// <summary>Shows the menu submit binding for skipping either cinematic.</summary>
        private void ShowSkipPrompt(Text skip)
        {
            var glyphs = skip.gameObject.AddComponent<ControlPrompts>();
            glyphs.Initialize(skip, controls, prompts);
            glyphs.Show(text["lesson.skip"].Replace("[Pause]", "[submit]"));
        }

        /// <inheritdoc/>
        public void Opening(ShortGardenArt art, FlightCels album, System.Numerics.Vector2 entrance, IOpeningAudio sound, Action finished)
        {
            var opening = new GameObject("Stolen Sun", typeof(RectTransform)).AddComponent<CampaignOpening>();
            opening.transform.SetParent(frame, false);
            var skip = opening.Play(art, album, new Vector2(entrance.X, entrance.Y),
                displaySettings.Current.reduceFlashes, sound, finished);
            skip.font = hint.font;
            ShowSkipPrompt(skip);
            navigation.SetSelectedGameObject(opening.gameObject);
        }

        /// <inheritdoc/>
        public IEnumerator Ending(ShortGardenArt art, FlightCels album, CampaignStage[] stages)
        {
            if (!art.ending || !art.opening) yield break;
            hud.SetActive(false);
            ShowTouch(false);
            var ending = new GameObject("Last Dance", typeof(RectTransform)).AddComponent<CampaignEnding>();
            ending.transform.SetParent(frame, false);
            var rows = art.credits;
            if (rows == null || rows.Length == 0)
            {
                int track = 0;
                rows = Array.ConvertAll(stages, stage => new SleeveCredit
                {
                    role = $"TRACK {++track:00}", name = text.FromSource(stage.title)
                });
            }
            var skip = ending.Play(art, album, rows, hint.font, TitleArtwork(), displaySettings.Current.reduceFlashes);
            ShowSkipPrompt(skip);
            navigation.SetSelectedGameObject(ending.gameObject);
            while (ending.Advance()) yield return null;
            ending.gameObject.SetActive(false);
            Destroy(ending.gameObject);
        }

        /// <inheritdoc/>
        public void Flight()
        {
            if (lessonBand) lessonBand.SetActive(false);
            shownLesson = 0;
            lastCharges = -1;
            grazeUntil = 0;
            grazeAward.text = "";
            topRight.enabled = true;
            navigation.SetSelectedGameObject(null);
            overlay.gameObject.SetActive(false);
            ClearRewards();
            hud.SetActive(true);
            ShowTouch(prompts.Touch);
            Notify("");
        }

        private int shownLesson;
        private GameObject lessonBand;
        private ControlPrompts lessonPrompts;

        /// <summary>Show the current binding glyphs in a persistent strip above the flight lane.</summary>
        private void ShowLesson(int step)
        {
            if (shownLesson == step) return;
            shownLesson = step;
            if (!lessonBand)
            {
                lessonBand = new GameObject("Flight lesson", typeof(Image));
                var background = lessonBand.GetComponent<Image>();
                background.color = RecordCarousel.Navy;
                background.raycastTarget = false;
                var rect = background.rectTransform;
                rect.SetParent(hud.transform, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1);
                rect.anchoredPosition = new Vector2(0, -62);
                rect.sizeDelta = new Vector2(820, 64);
                var accent = new GameObject("Lesson stripe", typeof(Image)).GetComponent<Image>();
                accent.rectTransform.SetParent(rect, false);
                accent.rectTransform.sizeDelta = new Vector2(6, 64);
                accent.rectTransform.anchoredPosition = Vector2.left * 407;
                accent.color = RecordCarousel.Gold;
                accent.raycastTarget = false;
                var label = new GameObject("Instruction", typeof(Text)).GetComponent<Text>();
                label.rectTransform.SetParent(rect, false);
                label.rectTransform.sizeDelta = new Vector2(772, 60);
                label.font = hint.font;
                label.fontSize = 21;
                label.alignment = TextAnchor.MiddleLeft;
                label.color = RecordCarousel.White;
                label.raycastTarget = false;
                lessonPrompts = label.gameObject.AddComponent<ControlPrompts>();
                lessonPrompts.Initialize(label, controls, prompts);
            }
            lessonBand.SetActive(true);
            lessonPrompts.Show(text["lesson." + step] + "     " + text["lesson.skip"]);
        }

        /// <inheritdoc/>
        public void Read(IGardenRun state)
        {
            rewardWorld = state.World;
            if (state is GardenEncounter { LessonStep: > 0 } lesson) ShowLesson(lesson.LessonStep);
            if (lastRecords != state.World.RecordsCollected)
            {
                lastRecords = state.World.RecordsCollected;
                vinylCount.text = $"{lastRecords}/{GardenTuning.AlbumSize}";
            }
            if (grazeUntil > 0 && state.World.Tick >= grazeUntil)
            {
                grazeUntil = 0;
                grazeAward.text = "";
                topRight.enabled = true;
            }
            if (lastReserve != state.Reserve)
            {
                lastReserve = state.Reserve;
                hearts.text = lastReserve == 0 ? string.Empty : $"+{lastReserve} ♥";
            }
            if (lastHealth != state.Hearts) Fill(heartSlots, state.Hearts);
            if (lastPower != state.Power) Fill(powerSlots, state.Power);
            if (lastCharges != state.Charges || lastKind != state.ChargeKind)
            {
                ShowPrism(state);
                lastCharges = state.Charges;
                lastKind = state.ChargeKind;
            }
            if (lastKittens != state.Kittens) Fill(kittenSlots, state.Kittens);
            lastKittens = state.Kittens;
            boss.transform.parent.gameObject.SetActive(state.BossMaxHealth > 0);
            if (state.BossMaxHealth > 0)
                boss.text = $"{(showingMidBoss ? midBossName : finaleName)}   {text.Percent(Mathf.CeilToInt(100f * state.BossHealth / state.BossMaxHealth) / 100d)}";
            grooveDisc.enabled = state.Multiplier >= 2;
            if (grooveDisc.enabled)
            {
                float angle = displaySettings.Current.reduceFlashes ? 0 : state.World.Tick * -4f;
                grooveDisc.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
            }
            if (lastScore != state.Score || lastGroove != state.Groove)
            {
                lastGroove = state.Groove;
                grooveFill.color = GrooveColor(state.Multiplier);
                string caption = lastGroove == 0 ? text["hud.score"] : text.Format("hud.groove", state.Multiplier);
                score.text = $"<size=17><color=#FFD333>{caption}</color></size>  {state.Score.ToString("D6", text.Numbers)}";
                grooveFill.rectTransform.sizeDelta = new Vector2(198f * lastGroove / GrooveScoring.Maximum, 3);
            }
            lastHealth = state.Hearts;
            lastPower = state.Power;
            lastScore = state.Score;
            if (noticeUntil > 0 && Time.unscaledTime >= noticeUntil)
                Notify("");
        }

        /// <inheritdoc/>
        public void Feedback(GardenEvent evt, IGardenReadout state)
        {
            if (ShowReward(evt, state)) return;
            string effect = evt.Source;
            if ((evt.Cue == Cue.PrismCycle || evt.Cue == Cue.PrismRelease) &&
                Enum.TryParse(evt.Source, out PrismKind kind))
                effect = text.Upper(text.FromSource(HeroineArsenal.Name(state.Heroine, kind)));
            switch (evt.Cue)
            {
                case Cue.PrismRelease when evt.Source == nameof(PrismKind.SpectrumBreak) && state.Heroine == Heroine.GlamRock:
                    Notify(text.Format("notice.spectrum", text.Number(evt.ScoreAwarded)));
                    break;
                case Cue.PrismCycle:
                    Notify(text.Format("notice.cycle", effect));
                    showingPrismCycle = true;
                    break;
                case Cue.PrismRelease: Notify(text.Format("notice.release", effect)); break;
                case Cue.Graze when state is IGardenRun flight:
                    topRight.enabled = false;
                    grazeUntil = flight.World.Tick + 54;
                    grazeAward.text = text.Format("hud.graze", text.Number(evt.ScoreAwarded));
                    break;
                case Cue.MidBossEnter: showingMidBoss = true; break;
                case Cue.BossEnter: showingMidBoss = false; break;
                case Cue.Section: case Cue.BossPhase: Notify(text.Upper(text.FromSource(evt.Source))); break;
            }
        }
    }
}
