using System;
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

        /// <summary>Displays Play, the available development routes, and Quit in navigation order.</summary>
        void MainMenu(Action play, Action resume, string slotMessage, Action practice, Action shortGarden, Action prismTest, Action quit, string demoStage);

        /// <summary>Lists reached stages and lets the pilot choose a Practice difficulty before starting.</summary>
        void Practice(IReadOnlyList<CampaignStage> stages, Action<CampaignStage, PracticeDifficulty> start,
            Action<Action<Heroine>, Action> choose, Action back, string message);

        /// <summary>Previews the albums and returns only the confirmed selection.</summary>
        void ChooseRecord(ShortGardenArt art, FlightCels[] albums, Action<FlightCels> start, Action back);

        /// <summary>Offers resume, retry, and return to title while gameplay is paused.</summary>
        void Pause(Action resume, Action retry, Action mainMenu);

        /// <summary>Displays the terminal outcome, elapsed flight time, and final loadout.</summary>
        void Results(StageResult result, bool cleared, bool campaign, string stageTitle, string destination, Action next, Action retry, Action mainMenu, Action quit, string saveMessage, Action practice, PracticeDifficulty difficulty);

        /// <summary>Shows the flight HUD and clears any notice left by the preceding screen.</summary>
        void Flight();

        /// <summary>Identifies the active level and boss throughout the HUD, pause, and stats screens.</summary>
        void SetStage(string stageName, string bossName);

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
        private string bossName;
        private int lastHealth = -1, lastPower = -1, lastScore = -1, lastKittens = -1, lastCharges = -1;
        private PrismKind? lastKind;
        private float noticeUntil;
        private RecordCarousel records;
        private int menuFrame;
        private int hudPercent = 100;

        /// <summary>Styles the shared HUD and gives menus an opaque backdrop over the attract scene.</summary>
        private void Awake()
        {
            overlay.color = RecordCarousel.Navy;
            kicker.color = statLabels.color = RecordCarousel.Sand;
            title.color = RecordCarousel.Gold;
            hint.color = levelStats.color = campaignStats.color = RecordCarousel.Cream;
            foreach (var band in hud.GetComponentsInChildren<Image>(true)) band.color = RecordCarousel.Navy;
            foreach (var label in hud.GetComponentsInChildren<Text>(true))
                label.color = label == score || label == power ? RecordCarousel.Gold : RecordCarousel.Cream;
            titleSize = title.fontSize;
            buttonWidth = firstChoice.GetComponent<LayoutElement>().preferredWidth;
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
        }

        /// <inheritdoc/>
        public void ScaleHud(int percent)
        {
            hudPercent = percent;
            float factor = percent / 100f;
            var rect = (RectTransform)hud.transform;
            rect.localScale = Vector3.one * factor;
            rect.sizeDelta = frame.rect.size * (1f / factor - 1f);
        }

        /// <inheritdoc/>
        public void MainMenu(Action play, Action resume, string slotMessage, Action practice, Action shortGarden, Action prismTest, Action quit, string demoStage)
        {
            string help = demoStage == null ? "Press A or Enter to select" : $"Demo   •   {demoStage}";
            var options = new List<(string, Action)>();
            if (resume != null) options.Add(("Continue", resume));
            options.Add(("Play", play));
            if (practice != null) options.Add(("Practice", practice));
            if (shortGarden != null) options.Add(("Short Garden", shortGarden));
            if (prismTest != null) options.Add(("Prism Test", prismTest));
            options.Add(("Settings", () => Settings(() => MainMenu(play, resume, slotMessage, practice, shortGarden, prismTest, quit, demoStage))));
            options.Add(("Quit", quit));
            Show("CAMPAIGN", "Space Girl", slotMessage == null ? help : slotMessage + "\n" + help,
                null, options, main: true);
        }

        /// <inheritdoc/>
        public void Practice(IReadOnlyList<CampaignStage> stages, Action<CampaignStage, PracticeDifficulty> start,
            Action<Action<Heroine>, Action> choose, Action back, string message)
        {
            var options = new List<(string, Action)>();
            Action levels = () => Practice(stages, start, choose, back, message);
            foreach (var stage in stages)
            {
                Action recordsForStage = null;
                recordsForStage = () => choose(heroine => ChooseDifficulty(stage, heroine, start, recordsForStage), levels);
                options.Add((stage.title, recordsForStage));
            }
            options.Add(("Back", back));
            string help = stages.Count == 0 ? "Play a level in Campaign to unlock it here." : "Choose a level to replay.";
            Show("STAGE SELECT", "Practice", message == null ? help : help + "\n" + message, back, options, settings: true);
        }

        /// <summary>Previews the stage preset and focuses Normal on the difficulty menu.</summary>
        private void ChooseDifficulty(CampaignStage stage, Heroine heroine, Action<CampaignStage, PracticeDifficulty> start, Action back)
        {
            var kit = stage.PracticeEntry;
            string charge = kit.Charges == 0 ? "No Prism charge" : $"{HeroineArsenal.Name(heroine, kit.ChargeKind.Value)} × {kit.Charges}";
            string help = $"Starting kit   •   {kit.Hearts} hearts   •   Power {kit.Power}   •   {charge}   •   No kittens\nDifficulty changes how often enemies fire.";
            Show("PRACTICE  /  DIFFICULTY", stage.title, help, back, new (string, Action)[]
            {
                ("Easy", () => start(stage, PracticeDifficulty.Easy)),
                ("Normal", () => start(stage, PracticeDifficulty.Normal)),
                ("Hard", () => start(stage, PracticeDifficulty.Hard)),
                ("Back", back)
            }, settings: true, focus: 1);
        }

        /// <inheritdoc/>
        public void Pause(Action resume, Action retry, Action mainMenu)
        {
            Show(stageLabel.text, "Paused", ControlHelp(), resume,
                new (string, Action)[] { ("Resume", resume), ("Retry", retry), ("Main Menu", mainMenu),
                    ("Settings", () => Settings(() => Pause(resume, retry, mainMenu))) });
        }

        /// <inheritdoc/>
        public void Results(StageResult result, bool cleared, bool campaign, string stageTitle, string destination, Action next, Action retry, Action mainMenu, Action quit, string saveMessage, Action practice, PracticeDifficulty difficulty)
        {
            var options = new List<(string, Action)>();
            if (next != null) options.Add(("Next Level", next));
            if (practice != null) options.Add(("Practice Levels", practice));
            if (cleared && next == null) options.Add(("Main Menu", mainMenu));
            options.Add(("Retry Level", retry));
            if (!cleared || next != null) options.Add(("Main Menu", mainMenu));
            if (quit != null) options.Add(("Quit Game", quit));
            var kit = result.Exit;
            levelStats.text = FormatStats("This level", result.ScoreEarned, result.Level);
            campaignStats.gameObject.SetActive(campaign);
            if (campaign) campaignStats.text = FormatStats("Campaign total", kit.Score, kit.History);
            string details = $"Power  {kit.Power} / 3    •    Hearts  {kit.Hearts} / 3    •    Kittens  {kit.Kittens}    •    Charges  {kit.Charges}";
            if (kit.ChargeKind.HasValue) details += $"  ·  {HeroineArsenal.Name(kit.Heroine, kit.ChargeKind.Value)}";
            if (campaign && !kit.History.HasValue) details += "\nEarlier levels in this save recorded score only.";
            else if (campaign && kit.History?.Accuracy == null) details += "\nEarlier levels in this save did not record weapon accuracy.";
            if (next != null) details += $"\nNext   {destination}";
            if (saveMessage != null) details += "\n" + saveMessage;
            string outcome = cleared ? (campaign && next == null ? "CAMPAIGN CLEAR" : "LEVEL CLEAR") : "FLIGHT ENDED";
            if (practice != null) outcome = $"PRACTICE {(cleared ? "CLEAR" : "ENDED")} · {difficulty.ToString().ToUpperInvariant()}";
            Show(outcome, stageTitle, details, mainMenu, options, showStats: true);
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
            if (hudSlider) hudSlider.gameObject.SetActive(false);
            foreach (var slider in volumeSliders)
                slider.gameObject.SetActive(false);
            menuFrame = Time.frameCount;
            statLabels.gameObject.SetActive(showStats);
            overlay.gameObject.SetActive(true);
            hud.SetActive(false);
            kicker.text = eyebrow;
            title.fontSize = settings ? settingsTitleSize : titleSize;
            title.text = heading;
            // Leave space for the record border and keep lengthy stage names to one line at 16:9.
            const float headingWidth = 790;
            if (showStats && title.preferredWidth > headingWidth)
                title.fontSize = Mathf.FloorToInt(titleSize * headingWidth / title.preferredWidth);
            hint.text = help;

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
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            navigation.SetSelectedGameObject(buttons[focus].gameObject);
        }

        /// <inheritdoc/>
        public void SetStage(string stageName, string bossTitle)
        {
            stageLabel.text = stageName.ToUpperInvariant();
            bossName = bossTitle.ToUpperInvariant();
        }

        /// <inheritdoc/>
        public void ChooseRecord(ShortGardenArt art, FlightCels[] albums, Action<FlightCels> start, Action back)
        {
            overlay.gameObject.SetActive(false);
            if (!records) records = RecordCarousel.Create(frame, art, title.font);
            records.Fit(frame.sizeDelta.y);
            records.Open(albums, start, back);
            navigation.SetSelectedGameObject(records.gameObject);
        }

        /// <inheritdoc/>
        public void Flight()
        {
            lastCharges = -1;
            navigation.SetSelectedGameObject(null);
            overlay.gameObject.SetActive(false);
            hud.SetActive(true);
            notice.text = "";
            noticeUntil = 0;
        }

        /// <inheritdoc/>
        public void Read(IGardenRun state)
        {
            if (lastHealth != state.Hearts) hearts.text = $"HEARTS   {state.Hearts} / 3";
            if (lastPower != state.Power) power.text = $"POWER   {state.Power} / 3";
            if (lastCharges != state.Charges || lastKind != state.ChargeKind)
            {
                prism.text = state.ChargeKind.HasValue ? $"PRISM   {HeroineArsenal.Name(state.Heroine, state.ChargeKind.Value)} × {state.Charges}" : "PRISM   —";
                lastCharges = state.Charges;
                lastKind = state.ChargeKind;
            }
            if (lastKittens != state.Kittens) kittens.text = $"KITTENS   {state.Kittens}";
            lastKittens = state.Kittens;
            boss.transform.parent.gameObject.SetActive(state.BossMaxHealth > 0);
            if (state.BossMaxHealth > 0)
                boss.text = $"{bossName}   {Mathf.CeilToInt(100f * state.BossHealth / state.BossMaxHealth)}%";
            if (lastScore != state.Score) score.text = $"SCORE   {state.Score:000000}";
            lastHealth = state.Hearts;
            lastPower = state.Power;
            lastScore = state.Score;
            if (noticeUntil > 0 && Time.unscaledTime >= noticeUntil)
            {
                notice.text = "";
                noticeUntil = 0;
            }
        }

        /// <inheritdoc/>
        public void Feedback(GardenEvent evt, IGardenReadout state)
        {
            string effect = evt.Source;
            if ((evt.Cue == Cue.Power || evt.Cue == Cue.PrismCycle || evt.Cue == Cue.PrismRelease) &&
                Enum.TryParse(evt.Source, out PrismKind kind))
                effect = HeroineArsenal.Name(state.Heroine, kind).ToUpperInvariant();
            switch (evt.Cue)
            {
                case Cue.PrismRelease when evt.Source == nameof(PrismKind.SpectrumBreak) && state.Heroine == Heroine.GlamRock:
                    Notify($"SPECTRUM BREAK  +{evt.ScoreAwarded}");
                    break;
                case Cue.Power:
                    Notify(evt.Source == "green-power" ? $"POWER UP  •  TIER {state.Power}" :
                        $"{effect} CHARGE");
                    break;
                case Cue.PrismCycle: Notify($"PRISM  •  {effect}"); break;
                case Cue.PrismRelease: Notify($"{effect} RELEASED"); break;
                case Cue.Rescue: Notify("KITTEN RESCUED"); break;
                case Cue.Section: case Cue.BossPhase: Notify(evt.Source.ToUpperInvariant()); break;
            }
        }

        /// <inheritdoc/>
        public void Notify(string message)
        {
            notice.text = message;
            noticeUntil = Time.unscaledTime + 2;
        }
    }
}
