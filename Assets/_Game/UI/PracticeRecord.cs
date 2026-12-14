using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SpaceGirl
{
    /// <summary>Slides a Practice record in or out as its sleeve gains or loses menu focus.</summary>
    internal sealed class PracticeRecord : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        private const float SlideSeconds = .22f;
        private RectTransform vinyl;
        private float travel, progress, target;
        private Action<bool> preview;

        /// <summary>Starts the disc just inside the sleeve's top edge.</summary>
        internal void Initialize(RectTransform disc, float reveal, Action<bool> preview)
        {
            this.preview = preview;
            vinyl = disc;
            travel = reveal + 1;
            vinyl.anchoredPosition = Vector2.down * travel;
        }

        /// <inheritdoc/>
        public void OnPointerEnter(PointerEventData data) => data.selectedObject = gameObject;

        /// <inheritdoc/>
        public void OnSelect(BaseEventData data)
        {
            target = 1;
            if (progress == 1) preview(true);
        }

        /// <inheritdoc/>
        public void OnDeselect(BaseEventData data) => Retract();

        /// <summary>Leaving the album row can hide the selected button before the EventSystem deselects it.</summary>
        private void OnDisable() => Retract();

        /// <summary>Only the focused sleeve can end a sample, even if another sleeve is still moving.</summary>
        private void Retract()
        {
            if (target == 1 && progress == 1) preview(false);
            target = 0;
        }

        /// <summary>Reverses along the same easing curve even when focus changes halfway through a slide.</summary>
        private void Update()
        {
            if (progress == target) return;
            progress = Mathf.MoveTowards(progress, target, Time.unscaledDeltaTime / SlideSeconds);
            vinyl.anchoredPosition = Vector2.down * Mathf.SmoothStep(travel, 0, progress);
            if (progress == 1) preview(true);
        }
    }
}
