using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceGirl
{
    /// <summary>Modal list above the language row, with native fonts and scroll-to-focus navigation.</summary>
    internal sealed class LanguageDropdown : MonoBehaviour, IPointerClickHandler
    {
        private const int Row = 46, Visible = 8;
        private readonly List<GardenMenuButton> choices = new();
        private ScrollRect scroll;
        private RectTransform thumb;
        private Action cancel;
        private GameObject focused;

        /// <summary>Open a scrollable list and keep pointer clicks outside it away from the settings behind it.</summary>
        internal static LanguageDropdown Open(RectTransform parent, RectTransform anchor, Action close)
        {
            var blocker = Panel(parent, "Language dropdown", new Color(0, 0, 0, .48f), 0, 0);
            blocker.anchorMin = Vector2.zero;
            blocker.anchorMax = Vector2.one;
            var list = blocker.gameObject.AddComponent<LanguageDropdown>();
            list.cancel = close;
            float width = anchor.rect.width;
            var border = Panel(blocker, "Language list", RecordCarousel.Gold, width, Visible * Row + 6);
            border.pivot = new Vector2(.5f, 0);
            border.position = anchor.TransformPoint(new Vector3(anchor.rect.center.x, anchor.rect.yMax + 4));
            var viewport = Panel(border, "Viewport", RecordCarousel.Navy, width - 6, Visible * Row);
            viewport.gameObject.AddComponent<RectMask2D>();
            list.scroll = viewport.gameObject.AddComponent<ScrollRect>();
            list.scroll.viewport = viewport;
            list.scroll.horizontal = false;
            list.scroll.movementType = ScrollRect.MovementType.Clamped;
            list.scroll.scrollSensitivity = Row;
            var content = new GameObject("Languages", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f, 1);
            content.sizeDelta = new Vector2(width - 16, 0);
            list.scroll.content = content;
            list.thumb = Panel(border, "Scroll position", RecordCarousel.Gold, 6, 0);
            list.thumb.pivot = new Vector2(.5f, 1);
            list.thumb.anchorMin = list.thumb.anchorMax = Vector2.one;
            list.thumb.GetComponent<Image>().raycastTarget = false;
            return list;
        }

        /// <summary>Add one native-language label using the menu's established highlight and pointer behavior.</summary>
        internal void Add(GardenMenuButton template, string label, Font font, Action select)
        {
            var content = scroll.content;
            var item = Instantiate(template, content);
            item.name = label;
            var rect = (RectTransform)item.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1);
            rect.sizeDelta = new Vector2(content.sizeDelta.x, Row);
            rect.anchoredPosition = new Vector2(-5, -Row * choices.Count);
            var caption = item.GetComponentInChildren<Text>();
            caption.font = font;
            caption.fontSize = caption.resizeTextMaxSize = 24;
            item.Bind(label, select, cancel);
            choices.Add(item);
        }

        /// <summary>Keep directional navigation within the popup and reveal the active choice on opening.</summary>
        internal void Focus(int index)
        {
            var content = scroll.content;
            content.sizeDelta = new Vector2(content.sizeDelta.x, Row * choices.Count);
            thumb.sizeDelta = new Vector2(6, Row * Visible * Visible / (float)choices.Count);
            for (int i = 0; i < choices.Count; i++)
            {
                choices[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = choices[(i + choices.Count - 1) % choices.Count],
                    selectOnDown = choices[(i + 1) % choices.Count]
                };
            }
            focused = choices[index].gameObject;
            EventSystem.current.SetSelectedGameObject(focused);
            content.anchoredPosition = Vector2.up * (Row * Mathf.Clamp(index - Visible / 2, 0, choices.Count - Visible));
            UpdateThumb();
        }

        /// <summary>Follow keyboard and controller selection without fighting manual scroll or touch drags.</summary>
        private void LateUpdate()
        {
            var events = EventSystem.current;
            if (!events.currentSelectedGameObject) events.SetSelectedGameObject(focused);
            if (events.currentSelectedGameObject != focused)
            {
                focused = events.currentSelectedGameObject;
                int i = choices.FindIndex(item => item.gameObject == focused);
                if (i < 0) return;
                scroll.StopMovement();
                scroll.content.anchoredPosition = Vector2.up * Mathf.Clamp(scroll.content.anchoredPosition.y,
                    Row * (i + 1 - Visible), Row * i);
            }
            UpdateThumb();
        }

        /// <summary>Indicate how much of the list is in view.</summary>
        private void UpdateThumb() => thumb.anchoredPosition = new Vector2(-6, -3 - scroll.content.anchoredPosition.y * Visible / choices.Count);

        /// <inheritdoc/>
        public void OnPointerClick(PointerEventData eventData) => cancel();

        /// <summary>Create a colored rectangle without introducing another selectable.</summary>
        private static RectTransform Panel(Transform parent, string label, Color color, float width, float height)
        {
            var panel = new GameObject(label, typeof(RectTransform)).AddComponent<Image>();
            panel.rectTransform.SetParent(parent, false);
            panel.rectTransform.sizeDelta = new Vector2(width, height);
            panel.color = color;
            return panel.rectTransform;
        }
    }
}
