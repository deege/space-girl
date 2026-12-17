using UnityEngine;
using UnityEngine.UI;

namespace SpaceGirl
{
    internal sealed partial class GardenMenu
    {
        [SerializeField, Tooltip("Sunset Vinyl tabs, counter icons and Prism symbols from the 12 × 3 tile sheet.")]
        private Texture2D sunsetVinyl;
        private Image grooveFill;
        private Text grazeAward, vinylCount;
        private int grazeUntil, lastRecords = -1;
        private RawImage[] heartSlots, powerSlots, kittenSlots;
        private RawImage prismSymbol, leftRibbon, rightRibbon, kittenTab;
        internal TouchFlight Touch { get; } = new();
        private RectTransform touchLayer;

        /// <summary>Keeps thumb targets independent of the player's HUD scale preference.</summary>
        private void ShowTouch(bool visible)
        {
            if (!visible)
            {
                if (touchLayer) touchLayer.gameObject.SetActive(false);
                Touch.Reset();
                return;
            }
            if (!touchLayer)
            {
                touchLayer = new GameObject("Touch flight", typeof(RectTransform)).GetComponent<RectTransform>();
                touchLayer.SetParent(frame, false);
                touchLayer.anchorMin = Vector2.zero;
                touchLayer.anchorMax = Vector2.one;
                FlightTouchButton.Create(touchLayer, "Move", Vector2.zero, new Vector2(148, 186), 188,
                    RecordCarousel.Cream, hint.font, null, null, axis => Touch.Move = axis);
                FlightTouchButton.Create(touchLayer, "Fire", Vector2.right, new Vector2(-110, 154), 144,
                    RecordCarousel.Gold, hint.font, text.Upper(text["touch.fire"]),
                    down => { Touch.Firing = down; Touch.FireTap |= down; });
                FlightTouchButton.Create(touchLayer, "Ground Bomb", Vector2.right, new Vector2(-260, 130), 112,
                    RecordCarousel.Sand, hint.font, text.Upper(text["touch.bomb"]),
                    down => { Touch.Bombing = down; Touch.BombTap |= down; });
                FlightTouchButton.Create(touchLayer, "Prism Release", Vector2.right, new Vector2(-196, 288), 112,
                    new Color32(109, 228, 223, 255), hint.font, text.Upper(text["touch.prism"]),
                    down => Touch.ReleaseTap |= down);
                FlightTouchButton.Create(touchLayer, "Pause", Vector2.one, new Vector2(-76, -104), 76,
                    RecordCarousel.Cream, hint.font, null, down => Touch.PauseTap |= down);
            }
            FitTouch();
            touchLayer.gameObject.SetActive(true);
        }

        /// <summary>Insets the controls where a cutout or system gesture area overlaps the playfield.</summary>
        private void FitTouch()
        {
            if (!touchLayer) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, Screen.safeArea.min, null, out var min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(frame, Screen.safeArea.max, null, out var max);
            touchLayer.offsetMin = Vector2.Max(Vector2.zero, min - frame.rect.min);
            touchLayer.offsetMax = Vector2.Min(Vector2.zero, max - frame.rect.max);
        }

        /// <summary>Prints the record tabs and counters once, inside the existing scalable flight bands.</summary>
        private void BuildHud()
        {
            var top = (RectTransform)stageLabel.transform.parent;
            var bottom = (RectTransform)power.transform.parent;
            top.sizeDelta = bottom.sizeDelta = Vector2.zero;
            Tile(top, "Stage tab", 0, 0, 0, 205, 410, 12).transform.SetAsFirstSibling();
            Tile(top, "Vinyl", 3, 2, 0, 32);
            Caption(stageLabel, 0, 211, 316, RecordCarousel.Navy, 20);
            stageLabel.resizeTextMinSize = 12;
            Caption(score, .5f, 0, 214, RecordCarousel.Cream, 27);
            score.supportRichText = true;
            grooveFill = new GameObject("Groove", typeof(RectTransform)).AddComponent<Image>();
            grooveFill.transform.SetParent(score.transform, false);
            grooveFill.raycastTarget = false;
            grooveFill.color = RecordCarousel.Gold;
            grooveFill.rectTransform.sizeDelta = new Vector2(0, 3);
            grooveFill.rectTransform.anchoredPosition = new Vector2(0, -17);
            var shadow = score.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(249, 87, 56, 255);
            shadow.effectDistance = new Vector2(0, -2);
            Tile(top, "Glint", 4, 2, .5f, -120);
            Tile(top, "Glint", 4, 2, .5f, 120);
            grazeAward = BonusLabel(top, "Graze", -343, 111);
            Tile(top, "Records", 3, 2, 1, -271, 32);
            vinylCount = BonusLabel(top, "Album progress", -232, 44);
            Caption(hearts, 1, -161, 86, RecordCarousel.Cream);
            heartSlots = Slots(hearts, 0, 31);

            Caption(power, 0, 65, 82, RecordCarousel.Gold);
            powerSlots = Slots(power, 1, 36);
            Caption(prism, .5f, 0, 320, RecordCarousel.Cream, 20);
            prism.supportRichText = true;
            prismSymbol = Tile(prism.transform, "Charge", 5, 1, 0, 0);
            leftRibbon = Tile(bottom, "Ribbon", 9, 1, .5f, -231, 120, 3);
            rightRibbon = Tile(bottom, "Ribbon", 9, 1, .5f, 231, 120, 3);
            rightRibbon.transform.localScale = new Vector3(-1, 1, 1);
            // Unity stamps the lower-right corner of development players.
            int margin = Debug.isDebugBuild && !Application.isEditor ? 120 : 0;
            int width = 244 + margin;
            kittenTab = Tile(bottom, "Kitten tab", 0, 0, 1, -width / 2, width, 12);
            kittenTab.uvRect = new Rect(1 - width / 410f, 2f / 3, width / 410f, 1f / 3);
            kittenTab.transform.localScale = new Vector3(-1, -1, 1);
            kittens.transform.SetAsLastSibling();
            Caption(kittens, 1, -165 - margin, 90, RecordCarousel.Navy);
            kittenSlots = Slots(kittens, 2, 31);
            Caption(notice, 0, 0, 0, RecordCarousel.Gold);
            notice.rectTransform.anchorMax = new Vector2(1, .5f);
            notice.rectTransform.offsetMin = new Vector2(545, -13);
            notice.rectTransform.offsetMax = new Vector2(-250 - margin, 13);
            boss.fontStyle = FontStyle.BoldAndItalic;
        }

        /// <summary>Fits record progress and temporary graze points between the score and health at maximum scale.</summary>
        private Text BonusLabel(Transform parent, string label, int x, int width)
        {
            var counter = new GameObject(label, typeof(RectTransform)).AddComponent<Text>();
            counter.rectTransform.SetParent(parent, false);
            counter.font = score.font;
            counter.raycastTarget = false;
            Caption(counter, 1, x, width, RecordCarousel.Gold, 17);
            return counter;
        }

        /// <summary>Shortens the ribbons symmetrically before they reach the kitten tab.</summary>
        private void FitRibbons(float bandWidth)
        {
            float width = Mathf.Clamp(bandWidth / 2 - kittenTab.rectTransform.rect.width - 180, 0, 120);
            leftRibbon.rectTransform.sizeDelta = rightRibbon.rectTransform.sizeDelta = new Vector2(width, 40);
            rightRibbon.rectTransform.anchoredPosition = new Vector2(170 + width / 2, 0);
            leftRibbon.rectTransform.anchoredPosition = -rightRibbon.rectTransform.anchoredPosition;
        }

        /// <summary>Uses fixed offsets from the nearest band anchor so HUD scaling preserves the end caps.</summary>
        private static void Caption(Text label, float anchor, int x, int width, Color color, int size = 18)
        {
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(anchor, .5f);
            // Limit best fit to one line, including on long Practice stage names.
            rect.sizeDelta = new Vector2(width, size + 6);
            rect.anchoredPosition = new Vector2(x, 0);
            label.alignment = TextAnchor.MiddleCenter;
            label.fontStyle = FontStyle.BoldAndItalic;
            label.color = color;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 13;
            label.resizeTextMaxSize = label.fontSize = size;
        }

        /// <summary>Places artwork using the top-left grid coordinates of the SVG master.</summary>
        private RawImage Tile(Transform parent, string name, int column, int row, float anchor, int x,
            int width = 40, int columns = 1)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<RawImage>();
            image.texture = sunsetVinyl;
            image.raycastTarget = false;
            image.uvRect = new Rect(column / 12f, (2 - row) / 3f, columns / 12f, 1f / 3f);
            var rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(anchor, .5f);
            rect.sizeDelta = new Vector2(width, 40);
            rect.anchoredPosition = new Vector2(x, 0);
            return image;
        }

        /// <summary>Keeps an outline underneath each full slot so loss is readable without color.</summary>
        private RawImage[] Slots(Text label, int column, int spacing)
        {
            var fills = new RawImage[3];
            for (int i = 0; i < fills.Length; i++)
            {
                int x = 22 + spacing * i;
                Tile(label.transform, "Empty", column, 2, 1, x);
                fills[i] = Tile(label.transform, "Filled", label == kittens ? column + i : column, 1, 1, x);
            }
            return fills;
        }

        /// <summary>Shows the current count from left to right without rebuilding any icons.</summary>
        private static void Fill(RawImage[] slots, int count)
        {
            for (int i = 0; i < slots.Length; i++) slots[i].enabled = i < count;
        }

        /// <summary>Pairs each album's charge name with the symbol of the collected Prism.</summary>
        private void ShowPrism(IGardenRun state)
        {
            var kind = state.ChargeKind;
            prismSymbol.enabled = kind.HasValue;
            string label = $"<color=#F4D35E>{text["hud.prism"]}</color>";
            if (!kind.HasValue)
            {
                prism.text = label + "   —";
                return;
            }
            prism.text = label + "        " + text.Format("hud.charges",
                text.FromSource(HeroineArsenal.Name(state.Heroine, kind.Value)), state.Charges);
            var uv = prismSymbol.uvRect;
            uv.x = (5 + (int)kind.Value - (int)PrismKind.Sunburst) / 12f;
            prismSymbol.uvRect = uv;
            prismSymbol.rectTransform.anchoredPosition = new Vector2((320 - prism.preferredWidth) / 2 + 86, 0);
        }

        /// <summary>Trades the decorative stripes for a notice without covering the playfield or counters.</summary>
        private void ShowNotice(string message)
        {
            bool active = !string.IsNullOrEmpty(message);
            notice.text = message;
            noticeUntil = active ? Time.unscaledTime + 2 : 0;
            leftRibbon.enabled = rightRibbon.enabled = !active;
            var rect = prism.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(active ? 0 : .5f, .5f);
            rect.anchoredPosition = new Vector2(active ? 385 : 0, 0);
        }
    }
}
