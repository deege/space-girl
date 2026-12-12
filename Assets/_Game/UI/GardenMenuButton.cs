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
        private RawImage glyph;
        private ControlBinding binding;
        private string actionLabel;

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
            }
            image.sprite = record;
            rect.anchoredPosition = record ? new Vector2(13, 0) : ordinaryOffset;
            rect.sizeDelta = record ? new Vector2(-78, 0) : ordinarySize;
            caption.fontSize = record ? 25 : ordinaryFontSize;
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
            caption.color = idle ? RecordCarousel.Cream : RecordCarousel.Navy;
            if (glyph) glyph.color = caption.color;
        }
    }
}
