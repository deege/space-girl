using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceGirl
{
    /// <summary>A horizontal uGUI percentage slider with controller focus, percentage readout, and Back navigation.</summary>
    internal sealed class GardenPercentSlider : Slider, ICancelHandler
    {
        [SerializeField] private Text caption, readout;
        private Action back, changed;
        private GameText text;
        internal int Percent => Mathf.RoundToInt(value) * 5;

        /// <summary>Names the control and connects its native slider callback once.</summary>
        internal void Initialize(GameText catalog, string label, float width, int minPercent = 0, int maxPercent = 100)
        {
            text = catalog;
            caption.text = label;
            minValue = minPercent / 5f;
            maxValue = maxPercent / 5f;
            GetComponent<LayoutElement>().preferredWidth = width;
            onValueChanged.AddListener(OnPercentChanged);
        }

        /// <summary>Restores the current value and page callbacks without committing another change.</summary>
        internal void Open(int percent, Action cancel, Action change)
        {
            back = cancel;
            changed = change;
            SetValueWithoutNotify(percent / 5f);
            readout.text = text.Percent(Percent / 100d);
            gameObject.SetActive(true);
        }

        /// <summary>Updates the displayed percentage for both pointer drags and controller adjustments.</summary>
        private void OnPercentChanged(float step)
        {
            readout.text = text.Percent(Percent / 100d);
            changed();
        }

        /// <summary>Returns to Settings from any focused slider.</summary>
        public void OnCancel(BaseEventData eventData) => back();

        /// <summary>Keeps both labels legible against the selected and idle row colors.</summary>
        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            var color = state == SelectionState.Normal || state == SelectionState.Disabled
                ? RecordCarousel.White : RecordCarousel.Navy;
            if (caption) caption.color = color;
            if (readout) readout.color = color;
        }
    }
}
