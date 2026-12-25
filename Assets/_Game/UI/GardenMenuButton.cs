using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceGirl
{
    /// <summary>A campaign menu choice with a readable selected caption and a screen-specific Back action.</summary>
    internal sealed class GardenMenuButton : Button, ICancelHandler
    {
        [SerializeField] private Text caption;
        private Action back;
        private ColorBlock ordinaryColors;
        private Vector2 ordinaryOffset, ordinarySize;
        private int ordinaryFontSize;
        private bool ordinaryBestFit;
        private RawImage glyph;
        private ControlBinding binding;
        private string actionLabel;

        /// <summary>Use a second line for longer translations before the lettering becomes too small.</summary>
        internal void FitAction(int width)
        {
            caption.fontSize = 24;
            // Keep 52 pixels clear for the record and use the remaining space up to the slanted edge.
            int singleLine = Mathf.FloorToInt(24 * (width - 80) / caption.preferredWidth);
            caption.resizeTextMaxSize = singleLine < 18 ? 21 : Mathf.Min(24, singleLine);
            caption.resizeTextMinSize = 18;
            caption.rectTransform.anchoredPosition = new Vector2(14, 0);
            caption.rectTransform.sizeDelta = new Vector2(-76, 0);
            caption.lineSpacing = .9f;
        }

        /// <summary>Switches the pooled button between the concert poster and ordinary submenu styling.</summary>
        internal void SetRecord(Sprite record)
        {
            if (image.sprite == record) return;
            var rect = caption.rectTransform;
            if (record)
            {
                ordinaryColors = colors;
                ordinaryOffset = rect.anchoredPosition;
                ordinarySize = rect.sizeDelta;
                ordinaryFontSize = caption.fontSize;
                ordinaryBestFit = caption.resizeTextForBestFit;
            }
            image.sprite = record;
            caption.lineSpacing = 1;
            caption.horizontalOverflow = HorizontalWrapMode.Wrap;
            image.type = record ? Image.Type.Sliced : Image.Type.Simple;
            rect.anchoredPosition = record ? new Vector2(5, 0) : ordinaryOffset;
            rect.sizeDelta = record ? new Vector2(-94, -17) : ordinarySize;
            caption.fontSize = record ? 25 : ordinaryFontSize;
            caption.verticalOverflow = record || ordinaryBestFit ? VerticalWrapMode.Truncate : VerticalWrapMode.Overflow;
            caption.resizeTextForBestFit = record || ordinaryBestFit;
            caption.resizeTextMaxSize = caption.fontSize;
            caption.resizeTextMinSize = 14;
            var palette = ordinaryColors;
            if (record)
            {
                palette.normalColor = Color.clear;
                palette.highlightedColor = new Color(1, 1, 1, .8f);
                palette.selectedColor = palette.pressedColor = Color.white;
            }
            colors = palette;
            DoStateTransition(currentSelectionState, true);
        }

        /// <summary>Assigns the label, submit action and cancel action for the current screen.</summary>
        internal void Bind(string label, Action submit, Action cancel)
        {
            binding = null;
            if (!glyph && transform.Find("Binding") is Transform slot) glyph = slot.GetComponent<RawImage>();
            if (glyph) glyph.enabled = false;
            caption.text = label;
            onClick.RemoveAllListeners();
            onClick.AddListener(() => submit());
            back = cancel;
        }

        /// <summary>Shows the effective control in a separate column without changing the selectable caption.</summary>
        internal void SetBinding(ControlBinding row, string family)
        {
            binding = row;
            actionLabel = caption.text;
            if (!glyph)
            {
                glyph = new GameObject("Binding", typeof(RectTransform)).AddComponent<RawImage>();
                glyph.raycastTarget = false;
                var rect = glyph.rectTransform;
                rect.SetParent(transform, false);
                rect.anchorMin = rect.anchorMax = new Vector2(1, .5f);
                rect.sizeDelta = Vector2.one * 42;
                rect.anchoredPosition = new Vector2(-38, 0);
            }
            RefreshBinding(family);
        }

        /// <summary>Falls back to the readable binding for keys outside the glyph set.</summary>
        internal void RefreshBinding(string family)
        {
            if (binding == null) return;
            glyph.texture = ControlGlyphs.Binding(binding.Path, family);
            glyph.enabled = glyph.texture;
            glyph.color = caption.color;
            caption.text = glyph.enabled ? actionLabel : actionLabel + "   ·    " + binding.Display;
        }

        /// <summary>Returns through the current screen's Back action on keyboard or gamepad Cancel.</summary>
        public void OnCancel(BaseEventData eventData) => back?.Invoke();

        /// <summary>Keeps the caption legible on the dark idle button and gold focus or pointer highlight.</summary>
        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            if (!caption) return;
            bool idle = state == SelectionState.Normal || state == SelectionState.Disabled;
            caption.color = idle ? RecordCarousel.White : RecordCarousel.Navy;
            if (glyph) glyph.color = caption.color;
        }
    }
}
