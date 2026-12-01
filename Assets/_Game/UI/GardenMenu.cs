using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceGirl
{
    /// <summary>Navigation and HUD operations requested by the scene host.</summary>
    internal interface IGardenMenu
    {
        /// <summary>Displays Play, the available development routes, and Quit in navigation order.</summary>
        void MainMenu(Action play, Action shortGarden, Action prismTest, Action quit);

        /// <summary>Offers resume, retry, and return to title while gameplay is paused.</summary>
        void Pause(Action resume, Action retry, Action mainMenu);

        /// <summary>Displays the terminal outcome, elapsed flight time, and final loadout.</summary>
        void Results(StageResult result, bool cleared, string destination, Action next, Action retry, Action mainMenu);

        /// <summary>Shows the flight HUD and clears any notice left by the preceding screen.</summary>
        void Flight();

        /// <summary>Identifies the active level and boss throughout the HUD, pause, and stats screens.</summary>
        void SetStage(string stageName, string bossName);

        /// <summary>Centers the HUD and matte around the active playfield at the current window size.</summary>
        void Layout(int width, int height);

        /// <summary>Updates the visible run counters, boss health, and expiring notice.</summary>
        void Read(IGardenReadout state);

        /// <summary>Displays a notice for a pickup, Prism action, rescue, or stage transition.</summary>
        void Feedback(GardenEvent evt, IGardenReadout state);

        /// <summary>Shows a temporary HUD message timed against the unscaled clock.</summary>
        void Notify(string message);
    }

    internal sealed class GardenMenu : IGardenMenu
    {
        private readonly PanelSettings panel;
        private readonly Label stageLabel;
        private string bossName;
        private readonly VisualElement frame, matte, overlay, choices, top, bottom;
        private readonly Label kicker, title, hint, power, prism, hearts, score, kittens, boss, notice;
        private int lastHealth = -1, lastPower = -1, lastScore = -1;
        private float noticeUntil;
        private int menuFrame;
        private Action back;

        /// <summary>Binds the Boot UI elements and installs controller and keyboard cancel handling.</summary>
        internal GardenMenu(UIDocument document)
        {
            panel = document.panelSettings;
            var root = document.rootVisualElement;
            stageLabel = root.Q<Label>("stage-name");
            frame = root.Q("frame");
            matte = root.Q("matte");
            overlay = root.Q("overlay");
            choices = root.Q("choices");
            top = root.Q("top");
            bottom = root.Q("bottom");
            kicker = root.Q<Label>("kicker");
            title = root.Q<Label>("title");
            hint = root.Q<Label>("hint");
            power = root.Q<Label>("power");
            prism = root.Q<Label>("prism");
            hearts = root.Q<Label>("hearts");
            score = root.Q<Label>("score");
            kittens = root.Q<Label>("kittens");
            boss = root.Q<Label>("boss");
            notice = root.Q<Label>("notice");
            overlay.RegisterCallback<NavigationCancelEvent>(e =>
            {
                e.StopPropagation();
                if (Time.frameCount > menuFrame) back?.Invoke();
            });
        }

        /// <inheritdoc/>
        public void Layout(int width, int height)
        {
            float scale = Mathf.Min(width / 1280f, height / 720f);
            panel.scale = scale;
            float frameHeight = Mathf.Min(800, height / scale);
            frame.style.width = 1280;
            frame.style.height = frameHeight;
            frame.style.left = (width / scale - 1280) / 2;
            frame.style.top = (height / scale - frameHeight) / 2;
            matte.style.width = width / scale;
            matte.style.height = height / scale;
            matte.style.borderLeftWidth = matte.style.borderRightWidth = Mathf.Max(0, (width / scale - 1280) / 2);
            matte.style.borderTopWidth = matte.style.borderBottomWidth = Mathf.Max(0, (height / scale - 720) / 2);
        }

        /// <inheritdoc/>
        public void MainMenu(Action play, Action shortGarden, Action prismTest, Action quit)
        {
            const string help = "Move   WASD / arrows / stick    •    Fire   Z / A    •    Bomb   X / pad west\nPrism   C / pad north    •    Select   Enter / pad south    •    Pause   Esc / Start";
            var options = new List<(string, Action)> { ("Play", play) };
            if (shortGarden != null) options.Add(("Short Garden", shortGarden));
            if (prismTest != null) options.Add(("Prism Test", prismTest));
            options.Add(("Quit", quit));
            Show("CAMPAIGN", "Space Girl", help, null, options);
        }

        /// <inheritdoc/>
        public void Pause(Action resume, Action retry, Action mainMenu)
        {
            Show(stageLabel.text, "Paused", "Move   WASD / arrows / stick   •   Fire   Z / A   •   Bomb   X / pad west   •   Prism   C / pad north",
                resume, new[] { ("Resume", resume), ("Retry", retry), ("Main Menu", mainMenu) });
        }

        /// <inheritdoc/>
        public void Results(StageResult result, bool cleared, string destination, Action next, Action retry, Action mainMenu)
        {
            int seconds = result.Ticks / GardenTuning.Hz;
            var options = new List<(string, Action)>();
            if (next != null) options.Add(("Next Level", next));
            if (cleared && next == null) options.Add(("Main Menu", mainMenu));
            options.Add(("Retry Level", retry));
            if (!cleared || next != null) options.Add(("Main Menu", mainMenu));
            var kit = result.Exit;
            string stats = $"Level score  {result.ScoreEarned:000000}    •    Total  {kit.Score:000000}    •    Time  {seconds / 60}:{seconds % 60:00}\n" +
                $"Enemies defeated  {result.EnemiesDefeated}    •    Hits taken  {result.HitsTaken}    •    Rescues  {result.Rescues}\n" +
                $"Power  {kit.Power} / 3    •    Hearts  {kit.Hearts} / 3    •    Kittens  {kit.Kittens}    •    Charges  {kit.Charges}";
            if (next != null) stats += $"\nNext   {destination}";
            Show(cleared ? $"{stageLabel.text}  ·  CLEAR" : stageLabel.text,
                cleared ? "Level stats" : "Flight ended", stats, mainMenu, options);
        }

        /// <summary>Displays a menu, wires its choices and cancel action, and focuses the first button.</summary>
        private void Show(string eyebrow, string heading, string help, Action cancel,
            IReadOnlyList<(string text, Action action)> options)
        {
            menuFrame = Time.frameCount;
            back = cancel;
            overlay.style.display = DisplayStyle.Flex;
            top.style.display = bottom.style.display = DisplayStyle.None;
            boss.style.display = DisplayStyle.None;
            kicker.text = eyebrow;
            title.text = heading;
            hint.text = help;
            choices.Clear();
            foreach (var option in options)
            {
                var button = new Button(() =>
                {
                    if (Time.frameCount > menuFrame) option.action();
                }) { text = option.text };
                button.AddToClassList("menu-button");
                choices.Add(button);
            }
            var first = choices[0];
            first.Focus();
            first.schedule.Execute(() => first.Focus());
        }

        /// <inheritdoc/>
        public void SetStage(string stageName, string bossTitle)
        {
            stageLabel.text = stageName.ToUpperInvariant();
            bossName = bossTitle.ToUpperInvariant();
        }

        /// <inheritdoc/>
        public void Flight()
        {
            overlay.style.display = DisplayStyle.None;
            top.style.display = bottom.style.display = DisplayStyle.Flex;
            notice.text = "";
            noticeUntil = 0;
        }

        /// <inheritdoc/>
        public void Read(IGardenReadout state)
        {
            if (lastHealth != state.Hearts) hearts.text = $"HEARTS   {state.Hearts} / 3";
            if (lastPower != state.Power) power.text = $"POWER   {state.Power} / 3";
            prism.text = state.ChargeKind.HasValue
                ? $"PRISM   {state.ChargeKind.Value} × {state.Charges}"
                : "PRISM   —";
            kittens.text = $"KITTENS   {state.Kittens}";
            boss.style.display = state.BossMaxHealth > 0 ? DisplayStyle.Flex : DisplayStyle.None;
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
            switch (evt.Cue)
            {
                case Cue.Power:
                    Notify(evt.Source == "green-power" ? $"POWER UP  •  TIER {state.Power}" :
                        $"{evt.Source.ToUpperInvariant()} CHARGE");
                    break;
                case Cue.PrismCycle: Notify($"PRISM  •  {evt.Source.ToUpperInvariant()}"); break;
                case Cue.PrismRelease: Notify($"{evt.Source.ToUpperInvariant()} RELEASED"); break;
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
