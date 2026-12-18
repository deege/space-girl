using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SpaceGirl
{
    /// <summary>Slides a Practice record in or out as its sleeve gains or loses menu focus.</summary>
    internal sealed class PracticeRecord : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        private const float SlideSeconds = .22f;
        private RectTransform vinyl, jacket;
        private float travel, progress, target;
        private Action<bool> preview;

        /// <summary>Practice reveals the disc sideways. The Score Attack strip slides it up.</summary>
        internal void Initialize(RectTransform disc, float reveal, Action<bool> preview, RectTransform jacket = null)
        {
            this.preview = preview;
            vinyl = disc;
            this.jacket = jacket;
            travel = reveal + 1;
            Pose(0);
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
            Pose(Mathf.SmoothStep(0, 1, progress));
            if (progress == 1) preview(true);
        }

        /// <summary>Move the sleeve and record within the stationary pointer and navigation target.</summary>
        private void Pose(float amount)
        {
            if (!jacket)
            {
                vinyl.anchoredPosition = Vector2.down * (travel * (1 - amount));
                return;
            }
            vinyl.anchoredPosition = Vector2.right * (travel * amount);
            jacket.anchoredPosition = Vector2.left * (30 * amount);
            jacket.localRotation = Quaternion.Euler(0, 0, -5 * amount);
        }
    }
}
