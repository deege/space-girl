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
        void AttackStages(CampaignStage[] stages, Texture2D vinyl, Action<CampaignStage> preview, Action<CampaignStage> pick, Action back);

        /// <summary>Show the selected challenge table and offer a new single attempt.</summary>
        void Board(string mode, string stage, PracticeDifficulty difficulty, ArcadeScore[] scores, ArcadeScore result, Action start, Action back);

        /// <summary>Offer training, local records and unlocked challenge modes.</summary>
        void Arcade(Action tutorial, Action back, CampaignClearLedger ledger, CampaignStage[] stages, Action attack, Action rush, Action pairs);

        /// <summary>Offers Continue first when a campaign checkpoint is available.</summary>
        void MainMenu(Action play, Action resume, string slotMessage, Action practice, Action quit, string demoStage, Action arcade);

        /// <summary>Offers an album for each reached stage before heroine and difficulty selection.</summary>
        void Practice(IReadOnlyList<CampaignStage> stages, Texture2D vinyl, Action<CampaignStage> preview,
            Action<CampaignStage, PracticeDifficulty> start,
            Action<Action<Heroine>, Action> choose, Action back, string message);

        /// <summary>Previews the albums and returns only the confirmed selection.</summary>
        void ChooseRecord(ShortGardenArt art, FlightCels[] albums, Action<FlightCels> start, Action back, Action<PracticeDifficulty> level = null);

        /// <summary>Offers resume, retry, and return to title while gameplay is paused.</summary>
        void Pause(Action resume, Action retry, Action mainMenu, bool challenge);

        /// <summary>Shows the timed defeat message without accepting menu input.</summary>
        IEnumerator Defeated();

        /// <summary>Shows stats directly after defeat or a stage clear, with a victory prompt after the finale.</summary>
        void Results(StageResult result, bool cleared, bool campaign, string stageTitle, string destination, Action next, Action retry, Action mainMenu, Action quit, string saveMessage, Action practice, PracticeDifficulty difficulty);

        /// <summary>Shows the flight HUD and clears any notice left by the preceding screen.</summary>
        void Flight();

        /// <summary>Identifies the active level and boss throughout the HUD, pause, and stats screens.</summary>
        void SetStage(string stageName, string bossName, string midBossName = null);

        /// <summary>Select a side, stage and opponent for an isolated fight.</summary>
        void BossPairs(CampaignStage[] stages, Action back, Action<CampaignStage, bool> choose);

        /// <summary>Scales HUD content while keeping the edges anchored to the playfield.</summary>
        void ScaleHud(int percent);

        /// <summary>Centers the HUD and matte around the active playfield at the current window size.</summary>
        void Layout(int width, int height);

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
        private string bossName, midBossName, finaleName;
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
            overlay.color = RecordCarousel.Navy;
            kicker.color = statLabels.color = RecordCarousel.Sand;
            title.color = RecordCarousel.Gold;
            hint.color = levelStats.color = campaignStats.color = RecordCarousel.Cream;
            foreach (var band in hud.GetComponentsInChildren<Image>(true)) band.color = RecordCarousel.Navy;
            boss.color = RecordCarousel.Cream;
            BuildHud();
            titleSize = title.fontSize;
            buttonWidth = firstChoice.GetComponent<LayoutElement>().preferredWidth;
        }

        /// <summary>Applies the launch catalog to static labels and the reusable menu controls before first layout.</summary>
        internal void SetText(GameText catalog)
        {
            text = catalog;
            hearts.text = text["hud.hearts"];
            power.text = text["hud.power"];
            kittens.text = text["hud.kittens"];
            statLabels.text = text["results.stats"];
            if (!text.HasTranslations) return;
            var font = Resources.Load<Font>("Localization/Fonts/" + text.Locale);
            if (font)
                foreach (var label in GetComponentsInChildren<Text>(true)) label.font = font;
            // The other menu choices are cloned from this one after the catalog is applied.
            FitCaption(firstChoice.GetComponentInChildren<Text>(true));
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
        public void Layout(int width, int height)
        {
            // The CanvasScaler fits the 1280 × 720 playfield. At 16:10 the HUD occupies the extra 40px bands.
            float scale = Mathf.Min(width / 1280f, height / 720f);
            frame.sizeDelta = new Vector2(1280, Mathf.Min(800, height / scale));
            ScaleHud(hudPercent);
            if (records) records.Fit(frame.sizeDelta.y);
            FitPoster();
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
            choices.Add(("Boss Revue", pairs));
            choices.Add((text["menu.back"], back));
            Show(text["menu.campaign"], text["menu.arcade"], text[ledger == null ? "records.failed" : rush == null ? "challenge.locked" : "menu.select"], back, choices);
        }

        /// <inheritdoc/>
        public void BossPairs(CampaignStage[] stages, Action back, Action<CampaignStage, bool> choose)
        {
            Show("Boss Revue", "Select a side", text["menu.select"], back, new (string, Action)[]
            {
                ("Side A  /  01–05", () => Side(0)), ("Side B  /  06–10", () => Side(5)), (text["menu.back"], back)
            });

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
                Show("Boss Revue", start == 0 ? "Side A" : "Side B", text["menu.select"], Return, choices, settings: true);

                /// <summary>Choose a supporting act or headliner by name.</summary>
                void Pair(CampaignStage stage) => Show(text.FromSource(stage.title), "Boss Revue", text["menu.select"],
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
        public void MainMenu(Action play, Action resume, string slotMessage, Action practice, Action quit, string demoStage, Action arcade)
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
            Show(text["menu.campaign"], text["menu.title"], slotMessage == null ? help : slotMessage + "\n\n" + help,
                null, options, main: true);
            settingsButton = buttons[settingsIndex].gameObject;
        }

        /// <inheritdoc/>
        public void Practice(IReadOnlyList<CampaignStage> stages, Texture2D vinyl, Action<CampaignStage> preview,
            Action<CampaignStage, PracticeDifficulty> start,
            Action<Action<Heroine>, Action> choose, Action back, string message)
        {
            string help = stages.Count == 0 ? text["practice.locked"] : text["practice.choose"];
            Levels(0);

            /// <summary>Restores focus to the chosen sleeve when leaving the heroine collection.</summary>
            void Levels(int focus)
            {
                Show(text["practice.select"], text["menu.practice"], message == null ? help : message + "\n" + help,
                    back, new[] { (text["menu.back"], back) }, settings: true);
                if (stages.Count > 0) ShowAlbums(stages, vinyl, preview, focus, Records, back);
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
            string details = text.Format("results.kit", kit.Power, kit.Hearts, kit.Kittens, kit.Charges);
            if (kit.ChargeKind.HasValue) details += "  ·  " + text.FromSource(HeroineArsenal.Name(kit.Heroine, kit.ChargeKind.Value));
            details += "\n" + text.Format("results.vinyl", result.Level.Grazes, result.Level.RecordsCollected);
            if (result.Level.RecordsCollected == GardenTuning.AlbumSize) details += "   " + text["notice.album"];
            if (campaign && !kit.History.HasValue) details += "\n" + text["results.legacy"];
            else if (campaign && kit.History?.Accuracy == null) details += "\n" + text["results.noAccuracy"];
            if (next != null) details += "\n" + text.Format("results.destination", text.FromSource(destination));
            if (saveMessage != null) details += "\n" + saveMessage;
            string outcome = cleared ? (campaign && next == null ? text["results.complete"] : text["results.clear"]) : text["results.ended"];
            if (practice != null)
                outcome = text.Format(cleared ? "practice.clear" : "practice.ended", text.Upper(text["practice." + difficulty]));
            Action viewStats = () => Show(outcome, text.FromSource(stageTitle), details, mainMenu, options, showStats: true);
            if (!cleared || next != null) viewStats();
            else Show(stageLabel.text, text["results.victory"], text["menu.select"],
                viewStats, new[] { (text["results.viewStats"], viewStats) });
        }

        /// <summary>Formats one comparison column. Older checkpoints have only a cumulative score.</summary>
        private static string FormatStats(string heading, int points, FlightStats? counts)
        {
            string firstRows = $"<b>{heading}</b>\n{points:N0}";
            if (counts is not FlightStats stats) return firstRows + "\n—\n—\n—\n—\n—\n—";
            long seconds = stats.Ticks / GardenTuning.Hz;
            string shots = stats.Accuracy is WeaponAccuracy accuracy
                ? $"{FormatAccuracy(accuracy.fireHits, accuracy.fireFired)}\n{FormatAccuracy(accuracy.bombHits, accuracy.bombsFired)}"
                : "—\n—";
            return $"{firstRows}\n{seconds / 60}:{seconds % 60:00}\n{stats.EnemiesDefeated}\n{stats.HitsTaken}\n{stats.Rescues}\n{shots}";
        }

        /// <summary>Shows successful discharges over all discharges and leaves unused weapons blank.</summary>
        private static string FormatAccuracy(long hits, long fired) => fired == 0 ? "—" : $"{hits}/{fired} ({hits / (double)fired:P0})";

        /// <summary>Displays a menu, wires its choices and cancel action, and focuses the first button.</summary>
        private void Show(string eyebrow, string heading, string help, Action cancel,
            IReadOnlyList<(string text, Action action)> options, bool showStats = false, bool settings = false, int focus = 0, bool main = false)
        {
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
            ShowTouch(false);
            kicker.text = eyebrow;
            title.fontSize = settings ? settingsTitleSize : titleSize;
            title.text = heading;
            // Leave space for the record border and keep lengthy stage names to one line at 16:9.
            const float headingWidth = 790;
            if ((showStats || text.HasTranslations) && title.preferredWidth > headingWidth)
                title.fontSize = Mathf.FloorToInt(title.fontSize * headingWidth / title.preferredWidth);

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
                button.Bind(option.text, () => { if (Time.frameCount > menuFrame) option.action(); },
                    () => { if (Time.frameCount > menuFrame) cancel?.Invoke(); });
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
            bossName = finaleName = text.Upper(text.FromSource(bossTitle));
            midBossName = text.Upper(text.FromSource(midBossTitle ?? bossTitle));
        }

        /// <inheritdoc/>
        public void ChooseRecord(ShortGardenArt art, FlightCels[] albums, Action<FlightCels> start, Action back, Action<PracticeDifficulty> level = null)
        {
            overlay.gameObject.SetActive(false);
            if (!records) records = RecordCarousel.Create(frame, art, title.font, text);
            records.SetPrompts(prompts);
            records.Fit(frame.sizeDelta.y);
            records.Open(albums, start, back, level);
            navigation.SetSelectedGameObject(records.gameObject);
        }

        /// <inheritdoc/>
        public void Flight()
        {
            if (lessonBand) lessonBand.SetActive(false);
            shownLesson = 0;
            lastCharges = -1;
            grazeUntil = 0;
            grazeAward.text = "";
            navigation.SetSelectedGameObject(null);
            overlay.gameObject.SetActive(false);
            hud.SetActive(true);
            ShowTouch(prompts.Touch);
            ShowNotice("");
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
                background.color = new Color32(9, 27, 55, 235);
                background.raycastTarget = false;
                var rect = background.rectTransform;
                rect.SetParent(hud.transform, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1);
                rect.anchoredPosition = new Vector2(0, -62);
                rect.sizeDelta = new Vector2(820, 64);
                var label = new GameObject("Instruction", typeof(Text)).GetComponent<Text>();
                label.rectTransform.SetParent(rect, false);
                label.rectTransform.sizeDelta = new Vector2(772, 60);
                label.font = title.font;
                label.fontSize = 21;
                label.alignment = TextAnchor.MiddleLeft;
                label.color = RecordCarousel.Cream;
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
            }
            if (lastReserve != state.Reserve)
            {
                lastReserve = state.Reserve;
                hearts.text = lastReserve == 0 ? text["hud.hearts"] : $"+{lastReserve} ♥";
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
                boss.text = $"{bossName}   {Mathf.CeilToInt(100f * state.BossHealth / state.BossMaxHealth)}%";
            if (lastScore != state.Score || lastGroove != state.Groove)
            {
                lastGroove = state.Groove;
                string caption = lastGroove == 0 ? text["hud.score"] : text.Format("hud.groove", state.Multiplier);
                score.text = $"<size=15><color=#F4D35E>{caption}</color></size>  {state.Score:000000}";
                grooveFill.rectTransform.sizeDelta = new Vector2(198f * lastGroove / GrooveScoring.Maximum, 3);
            }
            lastHealth = state.Hearts;
            lastPower = state.Power;
            lastScore = state.Score;
            if (noticeUntil > 0 && Time.unscaledTime >= noticeUntil)
                ShowNotice("");
        }

        /// <inheritdoc/>
        public void Feedback(GardenEvent evt, IGardenReadout state)
        {
            string effect = evt.Source;
            if ((evt.Cue == Cue.Power || evt.Cue == Cue.PrismCycle || evt.Cue == Cue.PrismRelease) &&
                Enum.TryParse(evt.Source, out PrismKind kind))
                effect = text.Upper(text.FromSource(HeroineArsenal.Name(state.Heroine, kind)));
            switch (evt.Cue)
            {
                case Cue.Burst when evt.ScoreAwarded > 0:
                    Notify(text.Format("notice.match", evt.ScoreAwarded));
                    break;
                case Cue.PrismRelease when evt.Source == nameof(PrismKind.SpectrumBreak) && state.Heroine == Heroine.GlamRock:
                    Notify(text.Format("notice.spectrum", evt.ScoreAwarded));
                    break;
                case Cue.Extend: Notify(text["notice.extend"]); break;
                case Cue.Power:
                    Notify(evt.Source == "green-power" ? text.Format("notice.power", state.Power) :
                        text.Format("notice.charge", effect, state.Charges));
                    break;
                case Cue.PrismCycle: Notify(text.Format("notice.cycle", effect)); break;
                case Cue.PrismRelease: Notify(text.Format("notice.release", effect)); break;
                case Cue.Graze when state is IGardenRun flight:
                    grazeUntil = flight.World.Tick + 54;
                    grazeAward.text = text.Format("hud.graze", evt.ScoreAwarded);
                    break;
                case Cue.Record when state is IGardenRun run:
                    Notify(run.World.RecordsCollected == GardenTuning.AlbumSize
                        ? text["notice.album"] : text.Format("notice.record", run.World.RecordsCollected, evt.ScoreAwarded));
                    break;
                case Cue.Rescue:
                    Notify(evt.ScoreAwarded > 0 ? text.Format("notice.rescueBonus", evt.ScoreAwarded) : text["notice.rescue"]);
                    break;
                case Cue.MidBossEnter: bossName = midBossName; break;
                case Cue.BossEnter: bossName = finaleName; break;
                case Cue.Section: case Cue.BossPhase: Notify(text.Upper(text.FromSource(evt.Source))); break;
            }
        }

        /// <inheritdoc/>
        public void Notify(string message) => ShowNotice(message);
    }
}
