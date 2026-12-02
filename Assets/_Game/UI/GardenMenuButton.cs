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

        /// <summary>Assigns the label, submit action and cancel action for the current screen.</summary>
        internal void Bind(string label, Action submit, Action cancel)
        {
            caption.text = label;
            onClick.RemoveAllListeners();
            onClick.AddListener(() => submit());
            back = cancel;
        }

        /// <summary>Returns through the current screen's Back action on keyboard or gamepad Cancel.</summary>
        public void OnCancel(BaseEventData eventData) => back?.Invoke();

        /// <summary>Keeps the caption legible on the dark idle button and gold focus or pointer highlight.</summary>
        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            if (caption)
                caption.color = state == SelectionState.Normal || state == SelectionState.Disabled
                    ? new Color32(255, 240, 203, 255) : new Color32(34, 32, 48, 255);
        }
    }
}
