using UnityEngine;
using UnityEngine.UI;

namespace SpaceGirl
{
    internal sealed partial class GardenMenu
    {
        [SerializeField, Tooltip("Ultraviolet Chrome ribbons, counter icons and Prism symbols from the 12 × 3 tile sheet.")]
        private Texture2D sunsetVinyl;
        private Image grooveFill;
        private RawImage grooveDisc;
        private bool showingPrismCycle;
        private Text grazeAward, vinylCount;
        private int grazeUntil, lastRecords = -1;
        private RawImage[] heartSlots, powerSlots, kittenSlots;
        private RawImage prismSymbol, leftRibbon, rightRibbon, topLeft, topRight;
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
                    RecordCarousel.White, hint.font, null, null, axis => Touch.Move = axis);
                FlightTouchButton.Create(touchLayer, "Fire", Vector2.right, new Vector2(-110, 154), 144,
                    RecordCarousel.Gold, hint.font, text.Upper(text["touch.fire"]),
                    down => { Touch.Firing = down; Touch.FireTap |= down; });
                FlightTouchButton.Create(touchLayer, "Ground Bomb", Vector2.right, new Vector2(-260, 130), 112,
                    RecordCarousel.Pink, hint.font, text.Upper(text["touch.bomb"]),
                    down => { Touch.Bombing = down; Touch.BombTap |= down; });
                FlightTouchButton.Create(touchLayer, "Prism Release", Vector2.right, new Vector2(-196, 288), 112,
                    RecordCarousel.Orange, hint.font, text.Upper(text["touch.prism"]),
                    down => Touch.ReleaseTap |= down);
                FlightTouchButton.Create(touchLayer, "Pause", Vector2.one, new Vector2(-76, -104), 76,
                    RecordCarousel.White, hint.font, null, down => Touch.PauseTap |= down);
                if (SystemInfo.deviceModel.StartsWith("iPhone", System.StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var button in touchLayer.GetComponentsInChildren<FlightTouchButton>())
                        button.UsePhoneOpacity();
                }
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
            Tile(top, "Vinyl", 3, 2, 0, 31);
            Caption(stageLabel, 0, 210, 316, RecordCarousel.White, 24);
            stageLabel.resizeTextForBestFit = false;
            stageLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            // CJK and Thai ascenders can exceed the nominal line box even when the visible text fits.
            stageLabel.verticalOverflow = VerticalWrapMode.Overflow;
            Ink(stageLabel, RecordCarousel.Pink, 2);
            Caption(score, .5f, 0, 268, RecordCarousel.White, 31);
            score.supportRichText = true;
            grooveFill = new GameObject("Groove", typeof(RectTransform)).AddComponent<Image>();
            grooveFill.transform.SetParent(score.transform, false);
            grooveFill.raycastTarget = false;
            grooveFill.color = RecordCarousel.Gold;
            grooveFill.rectTransform.sizeDelta = new Vector2(0, 3);
            grooveFill.rectTransform.anchoredPosition = new Vector2(0, -17);
            Ink(score, RecordCarousel.Orange, 2);
            topLeft = Tile(top, "Ribbon", 9, 1, .5f, -200, 120, 3);
            topRight = Tile(top, "Ribbon", 9, 1, .5f, 200, 120, 3);
            topRight.transform.localScale = new Vector3(-1, 1, 1);
            grooveDisc = Tile(topRight.transform, "Groove record", 3, 2, .5f, 0);
            grooveDisc.rectTransform.sizeDelta = new Vector2(28, 28);
            grooveDisc.enabled = false;
            grazeAward = BonusLabel(top, "Graze", -343, 111, 17);
            Tile(top, "Records", 3, 2, 1, -271, 38);
            vinylCount = BonusLabel(top, "Album progress", -232, 44, 22);
            Caption(hearts, 1, -168, 86, RecordCarousel.White);
            heartSlots = Slots(hearts, 0, 35);

            Tile(bottom, "Bolt", 0, 0, 0, 25);
            Caption(power, 0, 93, 94, RecordCarousel.White, 23);
            Ink(power, RecordCarousel.Pink, 2);
            powerSlots = Slots(power, 1, 36);
            Caption(prism, .5f, 0, 266, RecordCarousel.White, 23);
            Ink(prism, RecordCarousel.Pink, 2);
            prismSymbol = Tile(prism.transform, "Charge", 5, 1, 0, 0);
            leftRibbon = Tile(bottom, "Ribbon", 9, 1, .5f, -231, 120, 3);
            rightRibbon = Tile(bottom, "Ribbon", 9, 1, .5f, 231, 120, 3);
            rightRibbon.transform.localScale = new Vector3(-1, 1, 1);
            // Unity stamps the lower-right corner of development players.
            int margin = Debug.isDebugBuild && !Application.isEditor ? 120 : 0;
            Caption(kittens, 1, -184 - margin, 106, RecordCarousel.White, 22);
            Ink(kittens, RecordCarousel.Pink, 2);
            kittenSlots = Slots(kittens, 2, 38);
            Caption(notice, 0, 0, 0, RecordCarousel.Gold);
            notice.rectTransform.anchorMax = new Vector2(1, .5f);
            notice.rectTransform.offsetMin = new Vector2(551, -13);
            notice.rectTransform.offsetMax = new Vector2(-250 - margin, 13);
            boss.fontStyle = FontStyle.BoldAndItalic;
        }

        /// <summary>Fits record progress and temporary graze points between the score and health at maximum scale.</summary>
        private Text BonusLabel(Transform parent, string label, int x, int width, int size)
        {
            var counter = new GameObject(label, typeof(RectTransform)).AddComponent<Text>();
            counter.rectTransform.SetParent(parent, false);
            counter.font = score.font;
            counter.raycastTarget = false;
            Caption(counter, 1, x, width, RecordCarousel.Gold, size);
            return counter;
        }

        /// <summary>Offsets a second ink color under the live lettering without duplicating text objects.</summary>
        internal static Shadow Ink(Text label, Color color, int depth)
        {
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = new Vector2(0, -depth);
            return shadow;
        }

        /// <summary>Keep each ribbon in the remaining space between counters at every HUD scale.</summary>
        private void FitRibbons(float bandWidth)
        {
            float half = bandWidth / 2;
            StretchRibbon(topLeft, half - 372, -136);
            StretchRibbon(topRight, half - 298, 136);
            StretchRibbon(leftRibbon, half - 267, -170);
            StretchRibbon(rightRibbon, half + kittens.rectTransform.anchoredPosition.x - 60, 170);
        }

        /// <summary>Retains the score-side end of the stripe when a counter needs more space.</summary>
        private static void StretchRibbon(RawImage ribbon, float available, int innerEdge)
        {
            float width = Mathf.Clamp(available - Mathf.Abs(innerEdge), 0, 220);
            ribbon.rectTransform.sizeDelta = new Vector2(width, Mathf.Min(40, width * .55f));
            ribbon.rectTransform.anchoredPosition = new Vector2(innerEdge + Mathf.Sign(innerEdge) * width / 2, 0);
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
            if (!kind.HasValue)
            {
                prism.text = text["hud.prism"] + "   —";
                return;
            }
            prism.text = text.Format("hud.charges",
                text.FromSource(HeroineArsenal.Name(state.Heroine, kind.Value)), state.Charges);
            SetPrismIcon(prismSymbol, kind.Value);
            prismSymbol.rectTransform.anchoredPosition = new Vector2(Mathf.Max(-20, (266 - prism.preferredWidth) / 2 - 24), 0);
        }

        /// <summary>Use the same atlas cell for a charge during flight and on the results screen.</summary>
        private static void SetPrismIcon(RawImage icon, PrismKind kind)
        {
            var uv = icon.uvRect;
            uv.x = (5 + (int)kind - (int)PrismKind.Sunburst) / 12f;
            icon.uvRect = uv;
        }

        /// <summary>Trades the decorative stripes for a notice without covering the playfield or counters.</summary>
        private void ShowNotice(string message)
        {
            bool active = !string.IsNullOrEmpty(message);
            showingPrismCycle = false;
            notice.text = message;
            noticeUntil = active ? Time.unscaledTime + 2 : 0;
            leftRibbon.enabled = rightRibbon.enabled = !active;
            var rect = prism.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(active ? 0 : .5f, .5f);
            rect.anchoredPosition = new Vector2(active ? 415 : 0, 0);
        }
    }
}
