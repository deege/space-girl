using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGirl
{
    internal sealed partial class GardenMenu
    {
        [SerializeField, Tooltip("Text-free result ribbon, row symbols and loadout dividers.")]
        private Sprite scorecard;
        [SerializeField, Tooltip("Glam Rock's clear and defeat illustrations.")]
        private Sprite glamRock, runEnded;
        [SerializeField, Tooltip("Clear illustrations for the other two albums.")]
        private Sprite discoQueen, spaceRacer;
        [SerializeField, Tooltip("Run Ended illustrations for Disco Queen and Space Racer.")]
        private Sprite runEndedDiscoQueen, runEndedSpaceRacer;
        private RectTransform resultArt;
        private Image portrait;
        private RawImage chargeIcon;
        private readonly Text[] loadout = new Text[6];
        private Text[] statRows;

        /// <inheritdoc/>
        public IEnumerator SignalLost(ShortGardenArt art)
        {
            if (!art.signalLost || !art.opening || !art.ending) yield break;
            var choices = firstChoice.transform.parent.gameObject;
            navigation.SetSelectedGameObject(null);
            choices.SetActive(false);
            hint.gameObject.SetActive(false);
            var vignette = new GameObject("Signal lost", typeof(RectTransform)).AddComponent<CampaignFailure>();
            yield return vignette.Play(portrait, art, displaySettings.Current.reduceFlashes);
            menuFrame = Time.frameCount;
            choices.SetActive(true);
            hint.gameObject.SetActive(true);
            navigation.SetSelectedGameObject(firstChoice.gameObject);
        }

        /// <summary>Builds the reusable, non-interactive layers underneath the existing menu card.</summary>
        private void BuildScorecard()
        {
            resultArt = new GameObject("Album results", typeof(RectTransform)).GetComponent<RectTransform>();
            resultArt.SetParent(overlay.transform, false);
            resultArt.SetSiblingIndex(card.GetSiblingIndex());
            resultArt.sizeDelta = new Vector2(1280, 800);
            portrait = Print(resultArt, glamRock, 565, 800, 358, 0).GetComponent<Image>();
            portrait.name = "Result portrait";
            Print(resultArt, scorecard, 960, 800, -160, 0);
            int[] edges = { 22, 158, 303, 434, 606, 731, 871 };
            int[] columns = { 0, 0, 4, 5, 4, 3 };
            int[] rows = { 0, 1, 1, 1, 2, 2 };
            for (int i = 0; i < loadout.Length; i++)
            {
                int left = edges[i], width = edges[i + 1] - left;
                var icon = Tile(resultArt, "Loadout icon", columns[i], rows[i], 0, left + 22, 35);
                if (i == 3) chargeIcon = icon;
                icon.rectTransform.anchoredPosition += Vector2.down * 187;
                var label = new GameObject("Loadout " + i, typeof(RectTransform)).AddComponent<Text>();
                label.rectTransform.SetParent(resultArt, false);
                label.raycastTarget = false;
                label.font = hint.font;
                Caption(label, 0, left + 16 + width / 2, width - 44, RecordCarousel.White, 17);
                label.fontStyle = hint.fontStyle;
                if (text.HasTranslations)
                {
                    // Leave room for a second line so the count stays visible beside longer names.
                    label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 49);
                    label.lineSpacing = .9f;
                }
                label.rectTransform.anchoredPosition += Vector2.down * 187;
                loadout[i] = label;
            }
        }

        /// <summary>Prints the kit that actually left this stage, including the selected album's charge.</summary>
        private void ShowScorecard(StageResult result, bool cleared, int choices)
        {
            if (!resultArt) BuildScorecard();
            SetStatRows(text.ResultLabels);
            resultArt.gameObject.SetActive(true);
            if (border) border.gameObject.SetActive(false);
            var kit = result.Exit;
            portrait.sprite = kit.Heroine switch
            {
                Heroine.DiscoQueen => cleared ? discoQueen : runEndedDiscoQueen,
                Heroine.SpaceRacer => cleared ? spaceRacer : runEndedSpaceRacer,
                _ => cleared ? glamRock : runEnded
            };
            loadout[0].text = text.Format("results.power", kit.Power);
            loadout[1].text = text.Format("results.hearts", kit.Hearts);
            loadout[2].text = text.Format("results.kittens", kit.Kittens);
            string charge = kit.ChargeKind.HasValue
                ? text.FromSource(HeroineArsenal.Name(kit.Heroine, kit.ChargeKind.Value)) : text["hud.prism"];
            SetPrismIcon(chargeIcon, kit.ChargeKind ?? PrismKind.Sunburst);
            loadout[3].text = text.Format("results.charge", charge, kit.Charges);
            loadout[4].text = text.Format("results.grazes", text.Number(result.Level.Grazes));
            loadout[5].text = text.Format("results.records", result.Level.RecordsCollected, GardenTuning.AlbumSize);

            card.GetComponent<VerticalLayoutGroup>().enabled = false;
            card.GetComponent<ContentSizeFitter>().enabled = false;
            card.sizeDelta = new Vector2(910, 800);
            kicker.color = RecordCarousel.Navy;
            kicker.fontStyle = FontStyle.Italic;
            Place(hint.rectTransform, 30, 755, 828, 78);
            hint.verticalOverflow = VerticalWrapMode.Truncate;
            hint.resizeTextForBestFit = true;
            hint.resizeTextMinSize = 13;
            hint.resizeTextMaxSize = 21;
            ShowResultChoices(choices);
            FitScorecard();
        }

        /// <summary>Aligns the artwork and interactive controls at the same scale in shorter viewports.</summary>
        private void FitScorecard()
        {
            if (!resultArt || !resultArt.gameObject.activeInHierarchy) return;
            float scale = frame.sizeDelta.y / 800;
            card.localScale = resultArt.localScale = Vector3.one * scale;
            card.anchoredPosition = Vector2.right * (1280 * (1 - scale));
            resultArt.anchoredPosition = card.anchoredPosition * .5f;
            Place(kicker.rectTransform, 46, 38, 304, 44);
            FitLine(kicker, 31, 304);
            Place(title.rectTransform, 24, 111, 650, 104);
            FitLine(title, title.font == displayFont ? 88 : 76, 644);
            FitColumn(levelStats, campaignStats.gameObject.activeSelf ? 236 : 320, 190);
            if (campaignStats.gameObject.activeSelf) FitColumn(campaignStats, 434, 189);
        }

        /// <summary>Uses the top-left origin of the SVG master while retaining each prefab pivot.</summary>
        private static void Place(RectTransform rect, int left, int center, int width, int height)
        {
            rect.anchorMin = rect.anchorMax = Vector2.up;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(left + width * rect.pivot.x, -center + height * (rect.pivot.y - .5f));
        }

        /// <summary>Measures a single line with the active locale font before fitting its column.</summary>
        internal static void FitLine(Text label, int size, int width)
        {
            label.fontSize = size;
            if (label.preferredWidth > width)
                label.fontSize = Mathf.Max(1, Mathf.FloorToInt(size * width / label.preferredWidth));
            // Glyph advances round individually at the new size, especially at 90% canvas scale.
            while (label.fontSize > 1 && label.preferredWidth > width) label.fontSize--;
        }

        /// <summary>Wrap only the localized label that needs a second line inside its 44-pixel track.</summary>
        private void SetStatRows(string[] labels)
        {
            statRows ??= new Text[labels.Length];
            statRows[0] = statLabels;
            for (int i = 0; i < labels.Length; i++)
            {
                if (!statRows[i])
                {
                    var row = new GameObject("Stat " + i, typeof(RectTransform)).AddComponent<Text>();
                    row.rectTransform.SetParent(statLabels.transform, false);
                    row.raycastTarget = false;
                    statRows[i] = row;
                }
                var label = statRows[i];
                label.font = statLabels.font;
                label.fontStyle = hint.fontStyle;
                label.verticalOverflow = VerticalWrapMode.Truncate;
                label.alignment = TextAnchor.MiddleLeft;
                label.text = labels[i];
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 18;
                label.resizeTextMaxSize = label.fontSize = 22;
                label.lineSpacing = .92f;
                Place(label.rectTransform, i == 0 ? 80 : 0, i == 0 ? 185 : 22 + i * 44, 228, 44);
            }
        }

        /// <summary>Keep the numeric baselines on the printed tracks, relative to the header row.</summary>
        private static void FitColumn(Text label, int left, int width)
        {
            Place(label.rectTransform, left, 176, width, 352);
            label.fontStyle = FontStyle.Normal;
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            FitLine(label, 23, width - 3);
            label.lineSpacing = 1;
            // Measure the font's actual baseline interval, excluding the first line's ascent.
            var generator = label.cachedTextGeneratorForLayout;
            generator.Populate(label.text, label.GetGenerationSettings(label.rectTransform.rect.size));
            var lines = generator.lines;
            if (lines.Count > 1 && lines[0].topY > lines[1].topY)
                label.lineSpacing = 44 * label.pixelsPerUnit / (lines[0].topY - lines[1].topY);
        }

        /// <summary>Offer left/right along the row and retain up/down for returning players.</summary>
        private void ShowResultChoices(int count)
        {
            var row = (RectTransform)firstChoice.transform.parent;
            row.GetComponent<VerticalLayoutGroup>().enabled = false;
            Place(row, 18, 668, 860, 52);
            int step = Mathf.Min(275, 860 / count);
            for (int i = 0; i < count; i++)
            {
                var button = buttons[i];
                button.SetRecord(selection);
                Place((RectTransform)button.transform, step * i, 26, step - 4, 49);
                button.FitAction(step - 4);
                button.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = i > 0 ? buttons[i - 1] : null,
                    selectOnUp = i > 0 ? buttons[i - 1] : null,
                    selectOnRight = i + 1 < count ? buttons[i + 1] : null,
                    selectOnDown = i + 1 < count ? buttons[i + 1] : null
                };
            }
        }

        /// <summary>Returns the pooled card to normal vertical layout before any other page binds its choices.</summary>
        private void HideScorecard()
        {
            if (!resultArt || !resultArt.gameObject.activeSelf) return;
            resultArt.gameObject.SetActive(false);
            card.GetComponent<VerticalLayoutGroup>().enabled = true;
            card.GetComponent<ContentSizeFitter>().enabled = true;
            firstChoice.transform.parent.GetComponent<VerticalLayoutGroup>().enabled = true;
            kicker.color = RecordCarousel.Gold;
            kicker.fontStyle = hint.fontStyle;
            kicker.fontSize = 21;
            hint.verticalOverflow = VerticalWrapMode.Overflow;
            hint.resizeTextForBestFit = false;
            foreach (var button in buttons)
            {
                button.SetRecord(null);
                button.navigation = new Navigation { mode = Navigation.Mode.Vertical };
            }
        }
    }
}
