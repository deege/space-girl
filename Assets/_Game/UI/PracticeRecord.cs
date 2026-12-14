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

        /// <summary>Starts the disc just inside the sleeve's top edge.</summary>
        internal void Initialize(RectTransform disc, float reveal)
        {
            vinyl = disc;
            travel = reveal + 1;
            vinyl.anchoredPosition = Vector2.down * travel;
        }

        /// <inheritdoc/>
        public void OnPointerEnter(PointerEventData data) => data.selectedObject = gameObject;

        /// <inheritdoc/>
        public void OnSelect(BaseEventData data) => target = 1;

        /// <inheritdoc/>
        public void OnDeselect(BaseEventData data) => target = 0;

        /// <summary>Reverses along the same easing curve even when focus changes halfway through a slide.</summary>
        private void Update()
        {
            if (progress == target) return;
            progress = Mathf.MoveTowards(progress, target, Time.unscaledDeltaTime / SlideSeconds);
            vinyl.anchoredPosition = Vector2.down * Mathf.SmoothStep(travel, 0, progress);
        }
    }
}
