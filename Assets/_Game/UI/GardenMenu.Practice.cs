using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGirl
{
    internal sealed partial class GardenMenu
    {
        private GameObject albumRow;
        [SerializeField, Tooltip("Text-free Practice ribbons, stars and footer rule.")] private Sprite practiceArt;
        [SerializeField, Tooltip("Reflective LP revealed beside the selected Practice sleeve.")] private Texture2D practiceVinyl;
        [SerializeField, Tooltip("Selection strip behind the focused level name.")] private Sprite track;
        private RawImage moveGlyph, selectGlyph, backGlyph;
        private const int Columns = 5;

        /// <summary>Show up to two rows of reached albums in campaign order.</summary>
        private void ShowAlbums(IReadOnlyList<CampaignStage> stages, Action<CampaignStage> preview,
            int focus, Action<int> select, Action back)
        {
            albumRow = new GameObject("Stage albums", typeof(RectTransform));
            albumRow.transform.SetParent(card, false);
            BuildPractice();
            var albums = new GardenMenuButton[stages.Count];
            for (int i = 0; i < stages.Count; i++)
            {
                int index = i;
                var button = Instantiate(firstChoice, albumRow.transform);
                albums[i] = button;
                Action<bool> sample = active => preview(active ? stages[index] : null);
                DrawTrack(button, stages[i].practiceCover, i, stages.Count, sample);
                button.Bind(text.FromSource(stages[i].title), () => { if (Time.frameCount > menuFrame) select(index); },
                    () => { if (Time.frameCount > menuFrame) back(); });
            }
            for (int i = 0; i < albums.Length; i++)
                albums[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = i > 0 ? albums[i - 1] : null,
                    selectOnRight = i + 1 < albums.Length ? albums[i + 1] : null,
                    selectOnUp = i >= Columns ? albums[i - Columns] : null,
                    selectOnDown = i + Columns < albums.Length ? albums[i + Columns] : firstChoice
                };
            firstChoice.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = albums[^1] };
            // Parent the cancel glyph after cloning so only Back receives its pointer events.
            backGlyph.rectTransform.SetParent(firstChoice.transform, false);
            backGlyph.rectTransform.anchorMin = backGlyph.rectTransform.anchorMax = new Vector2(0, .5f);
            backGlyph.rectTransform.anchoredPosition = Vector2.left * 34;
            backGlyph.raycastTarget = true;
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            navigation.SetSelectedGameObject(albums[focus].gameObject);
        }

        /// <summary>Use a fixed poster layout with live localized headings and a clickable Back action.</summary>
        private void BuildPractice()
        {
            card.GetComponent<VerticalLayoutGroup>().enabled = false;
            card.GetComponent<ContentSizeFitter>().enabled = false;
            card.sizeDelta = new Vector2(1280, 800);
            if (border) border.gameObject.SetActive(false);
            albumRow.transform.SetAsFirstSibling();
            ((RectTransform)albumRow.transform).sizeDelta = card.sizeDelta;
            Print(albumRow.transform, practiceArt, 1280, 800, 0, 0);
            Place(kicker.rectTransform, 42, 24, 153, 42);
            kicker.fontStyle = FontStyle.Italic;
            FitLine(kicker, 32, 150);
            Place(title.rectTransform, 34, 87, 558, 110);
            FitLine(title, title.font == displayFont ? 96 : 78, 550);
            Place(hint.rectTransform, 44, 783, 1192, 30);
            Place((RectTransform)firstChoice.transform.parent, 862, 756, 210, 68);
            firstChoice.GetComponent<LayoutElement>().preferredWidth = 200;
            var back = firstChoice.GetComponentInChildren<Text>();
            back.resizeTextMaxSize = back.fontSize = 31;
            moveGlyph = FooterPrompt(268, text["practice.move"]);
            selectGlyph = FooterPrompt(548, text["practice.choose"]);
            backGlyph = FooterPrompt(828, null);
            prompts.Changed += PracticePrompts;
            PracticePrompts();
            FitPractice();
        }

        /// <summary>Keep the control legend aligned as keyboard and controller glyphs change.</summary>
        private RawImage FooterPrompt(int x, string caption)
        {
            var glyph = new GameObject("Menu glyph", typeof(RectTransform)).AddComponent<RawImage>();
            glyph.rectTransform.SetParent(albumRow.transform, false);
            glyph.raycastTarget = false;
            Place(glyph.rectTransform, x - 29, 750, 58, 58);
            if (caption != null)
            {
                var label = new GameObject("Menu action", typeof(RectTransform)).AddComponent<Text>();
                label.rectTransform.SetParent(albumRow.transform, false);
                label.font = hint.font;
                label.text = caption;
                label.alignment = TextAnchor.MiddleLeft;
                label.raycastTarget = false;
                Place(label.rectTransform, x + 40, 750, 195, 54);
                FitLine(label, 31, 190);
            }
            return glyph;
        }

        /// <summary>Resolve UI controls independently of remapped flight controls.</summary>
        private void PracticePrompts()
        {
            string submit = prompts.MenuIcon();
            moveGlyph.texture = ControlGlyphs.Load(submit.StartsWith("keyboard") ? "keyboard_arrows_all" :
                prompts.Touch ? "touch_swipe_move" : submit == "mouse_left" ? "mouse_horizontal" :
                ControlGlyphs.Pad(prompts.Family, "dpad"));
            selectGlyph.texture = ControlGlyphs.Load(submit);
            backGlyph.texture = ControlGlyphs.Load(prompts.MenuIcon(true));
        }

        /// <summary>Center both rows inside the 16:9 and 16:10 safe areas.</summary>
        private void FitPractice()
        {
            if (!moveGlyph) return;
            float scale = frame.sizeDelta.y / 800;
            card.localScale = Vector3.one * scale;
            card.anchoredPosition = Vector2.right * (640 * (1 - scale));
        }

        /// <summary>Restore the shared vertical menu before another screen reuses its controls.</summary>
        private void HidePractice()
        {
            if (!moveGlyph) return;
            prompts.Changed -= PracticePrompts;
            backGlyph.gameObject.SetActive(false);
            Destroy(backGlyph.gameObject);
            moveGlyph = selectGlyph = backGlyph = null;
            card.GetComponent<VerticalLayoutGroup>().enabled = true;
            card.GetComponent<ContentSizeFitter>().enabled = true;
            card.sizeDelta = new Vector2(910, 0);
            firstChoice.navigation = new Navigation { mode = Navigation.Mode.Vertical };
            var back = firstChoice.GetComponentInChildren<Text>(true);
            back.resizeTextMaxSize = back.fontSize = 23;
            kicker.fontStyle = hint.fontStyle;
            kicker.fontSize = 21;
        }

        /// <summary>Keep the sleeve uncovered and give its level number and translated name their own line.</summary>
        private void DrawTrack(GardenMenuButton button, Sprite cover, int index, int count, Action<bool> sample)
        {
            int size = count <= 3 ? 316 : count <= Columns ? 210 : 194;
            int step = count <= 3 ? 380 : 246;
            int columns = Mathf.Min(Columns, count);
            int x = 640 + (index % Columns * 2 - columns + 1) * step / 2;
            int y = count <= Columns ? 385 : 250 + index / Columns * 274;
            var rect = (RectTransform)button.transform;
            int width = Mathf.Max(size, 236);
            Place(rect, x - width / 2, y + 31, width, size + 62);
            button.image.color = Color.clear;
            var disc = new GameObject("Vinyl", typeof(RectTransform)).AddComponent<RawImage>();
            disc.rectTransform.SetParent(rect, false);
            disc.texture = practiceVinyl;
            disc.raycastTarget = false;
            disc.rectTransform.sizeDelta = Vector2.one * (size - 4);
            var sleeve = new GameObject("Sleeve", typeof(RectTransform)).AddComponent<Image>();
            sleeve.rectTransform.SetParent(rect, false);
            sleeve.rectTransform.sizeDelta = Vector2.one * size;
            sleeve.raycastTarget = false;
            if (cover) Print(sleeve.transform, cover, size - 7, size - 7, 0, 0);
            disc.rectTransform.anchorMin = disc.rectTransform.anchorMax =
                sleeve.rectTransform.anchorMin = sleeve.rectTransform.anchorMax = new Vector2(.5f, 1 - size * .5f / (size + 62));
            int reveal = (step - size) / 2 + 17;
            button.gameObject.AddComponent<PracticeRecord>().Initialize(disc.rectTransform, reveal, sample, sleeve.rectTransform);

            var strip = new GameObject("Track", typeof(RectTransform)).AddComponent<Image>();
            strip.rectTransform.SetParent(rect, false);
            Place(strip.rectTransform, 0, size + 36, width, 52);
            button.targetGraphic = strip;
            button.SetRecord(track);
            var label = button.GetComponentInChildren<Text>();
            label.transform.SetAsLastSibling();
            int inset = Mathf.RoundToInt(width * .22f);
            Place(label.rectTransform, inset, size + 36, width - inset - 31, 51);
            label.lineSpacing = .92f;
            label.resizeTextMaxSize = label.fontSize = 22;
            label.resizeTextMinSize = 18;
            var number = Instantiate(label, rect);
            number.name = "Level number";
            number.text = (index + 1).ToString("D2", text.Numbers);
            number.alignment = TextAnchor.MiddleCenter;
            number.color = RecordCarousel.Gold;
            Place(number.rectTransform, inset / 2 - 16, size + 36, 32, 44);
            if (text.HasTranslations)
            {
                // Leave room for compounds like Ballonwettbewerb while keeping two full lines at 18 px.
                label.rectTransform.pivot = new Vector2(0, .5f);
                label.rectTransform.localScale = new Vector3(.87f, 1, 1);
                Place(label.rectTransform, inset, size + 36, Mathf.FloorToInt((width - inset - 31) / .87f), 51);
            }
        }
    }
}
