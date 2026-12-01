using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace SpaceGirl
{
    internal sealed class GardenMenu
    {
        private readonly VisualElement frame, matte, overlay, choices, top, bottom;
        private readonly Label kicker, title, hint, power, prism, hearts, score, kittens, boss, notice;
        private int lastHealth = -1, lastPower = -1, lastScore = -1;
        private float noticeUntil;
        private int menuFrame;
        private Action back;

        internal GardenMenu(VisualElement root)
        {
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

        internal void Layout(int width, int height, PanelSettings panel)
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

        internal void Show(string eyebrow, string heading, string help, Action cancel,
            params (string text, Action action)[] options)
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

        internal void Flight()
        {
            overlay.style.display = DisplayStyle.None;
            top.style.display = bottom.style.display = DisplayStyle.Flex;
            notice.text = "";
            noticeUntil = 0;
        }

        internal void Read(IGardenReadout state)
        {
            if (lastHealth != state.Hearts) hearts.text = $"HEARTS   {state.Hearts} / 3";
            if (lastPower != state.Power) power.text = $"POWER   {state.Power} / 3";
            prism.text = state.ChargeKind.HasValue
                ? $"PRISM   {state.ChargeKind.Value} × {state.Charges}"
                : "PRISM   —";
            kittens.text = $"KITTENS   {state.Kittens}";
            boss.style.display = state.BossMaxHealth > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (state.BossMaxHealth > 0)
                boss.text = $"SOLAR BLOOM   {Mathf.CeilToInt(100f * state.BossHealth / state.BossMaxHealth)}%";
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

        internal void Notify(string message)
        {
            notice.text = message;
            noticeUntil = Time.unscaledTime + 2;
        }
    }
}
