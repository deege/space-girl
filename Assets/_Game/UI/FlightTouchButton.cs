using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceGirl
{
    /// <summary>Captures one finger per control, including drags beyond the stick's visible rim.</summary>
    internal sealed class FlightTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        private int? finger;
        private RawImage disc;
        private RectTransform thumb;
        private Action<bool> press;
        private Action<Vector2> move;
        private Color idle = new Color32(9, 29, 58, 172);
        private Color pressed = RecordCarousel.Navy;

        /// <summary>Builds a circular target with a colored rim and optional analog thumb.</summary>
        internal static void Create(RectTransform parent, string name, Vector2 anchor, Vector2 offset,
            int diameter, Color rim, Font font, string caption, Action<bool> press, Action<Vector2> move = null)
        {
            var disc = Circle(parent, name, diameter, RecordCarousel.Navy);
            disc.raycastTarget = true;
            var rect = disc.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = offset;
            var button = disc.gameObject.AddComponent<FlightTouchButton>();
            button.disc = disc;
            disc.color = button.idle;
            button.press = press;
            button.move = move;
            Circle(rect, "Rim", diameter, rim, true);
            if (move != null)
            {
                button.thumb = Circle(rect, "Thumb", diameter * .38f, RecordCarousel.Gold).rectTransform;
                return;
            }
            if (caption == null)
            {
                foreach (int x in new[] { -7, 7 })
                {
                    var bar = new GameObject("Pause bar", typeof(RectTransform)).AddComponent<Image>();
                    bar.rectTransform.SetParent(rect, false);
                    bar.rectTransform.sizeDelta = new Vector2(8, 28);
                    bar.rectTransform.anchoredPosition = new Vector2(x, 0);
                    bar.color = RecordCarousel.White;
                    bar.raycastTarget = false;
                }
                return;
            }
            var label = new GameObject("Legend", typeof(RectTransform)).AddComponent<Text>();
            label.rectTransform.SetParent(rect, false);
            label.rectTransform.sizeDelta = new Vector2(diameter * .86f, diameter * .6f);
            label.font = font;
            label.fontStyle = FontStyle.Italic;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = RecordCarousel.White;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = label.fontSize = 26;
            label.raycastTarget = false;
            label.text = caption;
        }

        /// <summary>Keep incoming shots visible under held buttons while preserving contrast on the legends.</summary>
        internal void UsePhoneOpacity()
        {
            idle.a = .35f;
            pressed.a = .5f;
            disc.color = finger.HasValue ? pressed : idle;
            foreach (var graphic in GetComponentsInChildren<Graphic>(true))
            {
                if (graphic == disc) continue;
                var ink = graphic.color;
                ink.a = graphic is RawImage ? .58f : .85f;
                graphic.color = ink;
            }
        }

        /// <summary>Removes the transparent sixteen-pixel margin from the 128-pixel button artwork.</summary>
        private static RawImage Circle(Transform parent, string name, float size, Color tint, bool rim = false)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<RawImage>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.sizeDelta = Vector2.one * size;
            image.texture = ControlGlyphs.Load(rim ? "generic_button_circle_outline" : "generic_button_circle");
            image.uvRect = new Rect(.125f, .125f, .75f, .75f);
            image.raycastTarget = false;
            image.color = tint;
            image.enabled = !rim || image.texture;
            return image;
        }

        /// <inheritdoc/>
        public void OnPointerDown(PointerEventData data)
        {
            if (finger.HasValue) return;
            finger = data.pointerId;
            disc.color = pressed;
            press?.Invoke(true);
            OnDrag(data);
        }

        /// <inheritdoc/>
        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId != finger || move == null) return;
            var rect = disc.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out var point)) return;
            float radius = (rect.rect.width - thumb.rect.width) * .5f;
            var axis = Vector2.ClampMagnitude(point / radius, 1);
            thumb.anchoredPosition = axis * radius;
            move(axis);
        }

        /// <inheritdoc/>
        public void OnPointerUp(PointerEventData data)
        {
            if (data.pointerId == finger) Release();
        }

        /// <summary>Releases interrupted touches even if the OS never reports a pointer-up event.</summary>
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Release();
        }

        /// <summary>Stops held fire and recenters the stick when the flight overlay closes.</summary>
        private void OnDisable() => Release();

        /// <summary>Rearms the button for the next finger.</summary>
        private void Release()
        {
            if (!finger.HasValue) return;
            finger = null;
            disc.color = idle;
            press?.Invoke(false);
            if (thumb) thumb.anchoredPosition = Vector2.zero;
            move?.Invoke(Vector2.zero);
        }
    }
}
