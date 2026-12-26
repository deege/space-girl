using System;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;

namespace SpaceGirl
{
    /// <summary>Follows intentional input and lays out a localized row of inline controls below any save warning.</summary>
    internal sealed class ControlPrompts : MonoBehaviour
    {
        private Text label;
        private IControlBindings bindings;
        private InputDevice device, previous;
        private Gamepad pad;
        private IDisposable presses;
        private string template;
        private RectTransform line;
        internal Action Changed;
        internal string Family { get; private set; }
        internal bool Touch => device is Touchscreen || (device == null && Application.isMobilePlatform);

        /// <summary>Uses touch on phones and a connected pad on controller-only systems before the first input.</summary>
        internal void Initialize(Text target, IControlBindings controls, ControlPrompts source = null)
        {
            label = target;
            bindings = controls;
            pad = Gamepad.current;
            Family = ControlGlyphs.Family(pad);
            device = previous = source ? source.device : Application.isMobilePlatform ? Touchscreen.current : (InputDevice)Keyboard.current ?? pad;
        }

        /// <summary>Ignores pointer motion and analog noise when choosing a prompt set.</summary>
        private void OnEnable() => presses = InputSystem.onAnyButtonPress.Call(control =>
        {
            if (control.device is Keyboard or Gamepad or Touchscreen or Mouse) device = control.device;
        });

        /// <summary>Releases the global observer with the owning canvas.</summary>
        private void OnDisable() => presses?.Dispose();

        /// <summary>Updates open screens in place without rebuilding navigation or stealing focus.</summary>
        private void Update()
        {
            if (!label) return;
            if (Touchscreen.current?.primaryTouch.press.wasPressedThisFrame == true) device = Touchscreen.current;
            var current = Gamepad.current;
            if (current != null && current.wasUpdatedThisFrame &&
                (current.leftStick.IsActuated(.55f) || current.rightStick.IsActuated(.55f) || current.dpad.IsActuated(.5f)))
                device = current;
            if (device != null && (!device.added || !device.enabled))
                device = Application.isMobilePlatform ? Touchscreen.current : (InputDevice)Keyboard.current ?? current;
            var activePad = device as Gamepad ?? current;
            if (device == previous && activePad == pad) return;
            previous = device;
            pad = activePad;
            Family = ControlGlyphs.Family(pad);
            Render();
            Changed?.Invoke();
        }

        /// <summary>Retains the source so a device change also updates the current prompt.</summary>
        internal void Show(string help)
        {
            if (template == help) return;
            template = help;
            Render();
        }

        /// <summary>Pointer users tap the actual button, while navigation devices have dedicated actions.</summary>
        internal string MenuIcon(bool cancel = false)
        {
            if (Touch) return "touch_tap";
            if (device is Mouse) return "mouse_left";
            if (device is Gamepad controller) return ControlGlyphs.Pad(Family, ControlGlyphs.MenuButton(controller, cancel));
            return cancel ? "keyboard_escape" : "keyboard_return";
        }

        /// <summary>Vertical choices use a click or tap on pointer devices, while horizontal choices support swiping.</summary>
        internal string DirectionIcon(string axis) =>
            axis == "vertical" && (Touch || device is Mouse) ? MenuIcon() :
            Touch ? "touch_swipe_horizontal" : device is Mouse ? "mouse_horizontal" :
            device is Gamepad ? ControlGlyphs.Pad(Family, "dpad_" + axis) : "keyboard_arrows_" + axis;

        /// <summary>Preserves plain status text in the original Text and reserves the last line for icons.</summary>
        private void Render()
        {
            if (line)
            {
                line.gameObject.SetActive(false);
                Destroy(line.gameObject);
            }
            if (string.IsNullOrEmpty(template) || !template.Contains("["))
            {
                label.text = template;
                return;
            }

            int start = template.LastIndexOf('\n') + 1;
            label.text = template.Substring(0, start) + "\u00a0";
            line = new GameObject("Control prompts", typeof(RectTransform)).GetComponent<RectTransform>();
            line.SetParent(label.transform, false);
            line.anchorMin = line.anchorMax = new Vector2(0, start == 0 ? .5f : 0);
            line.pivot = new Vector2(0, .5f);
            line.anchoredPosition = new Vector2(0, start == 0 ? 0 : label.fontSize * .6f);
            float width = 0;
            foreach (string part in Regex.Split(template.Substring(start), @"(\[[^\]]+\])"))
            {
                if (part.Length == 0) continue;
                if (part[0] == '[') Token(part.Substring(1, part.Length - 2), ref width);
                else Print(null, part, ref width);
            }
            float available = label.TryGetComponent<LayoutElement>(out var layout) ? layout.preferredWidth : label.rectTransform.rect.width;
            if (available > 0 && width > available) line.localScale = Vector3.one * (available / width);
        }

        /// <summary>Resolves fixed UI controls separately from saved flight actions and explicit conflict paths.</summary>
        private void Token(string token, ref float width)
        {
            bool controller = device is Gamepad;
            string icon;
            switch (token)
            {
                case "submit": icon = MenuIcon(); break;
                case "horizontal": case "vertical": icon = DirectionIcon(token); break;
                case "padCancel": icon = ControlGlyphs.Pad(Family, "select"); break;
                case "keyCancel": icon = "keyboard_escape"; break;
                case "stick": icon = ControlGlyphs.Pad(Family, "leftStick"); break;
                case "dpad": icon = ControlGlyphs.Pad(Family, "dpad"); break;
                default:
                    if (token.StartsWith("<", StringComparison.Ordinal))
                    {
                        Print(ControlGlyphs.Binding(token, Family), InputControlPath.ToHumanReadableString(token,
                            InputControlPath.HumanReadableStringOptions.OmitDevice), ref width);
                        return;
                    }
                    if (Touch)
                    {
                        icon = token == "Move" ? "touch_swipe_move" :
                            token is "Fire" or "Ground Bomb" ? "touch_tap_hold" : "touch_tap";
                        break;
                    }
                    // A keyboard move composite has four independently remappable parts.
                    var rows = bindings.Rows.Where(r => r.ActionName == token && r.Gamepad == controller);
                    rows = token == "Move" && !controller
                        ? rows.Take(4).OrderBy(r => r.Action.bindings[r.Index].name switch
                            { "up" => 0, "left" => 1, "down" => 2, _ => 3 })
                        : rows.Take(1);
                    foreach (var row in rows)
                        Print(ControlGlyphs.Binding(row.Path, Family), row.Display, ref width);
                    return;
            }
            Print(ControlGlyphs.Load(icon), icon?.Replace('_', ' ') ?? token, ref width);
        }

        /// <summary>Places a non-interactive glyph or caption at the next position in the row.</summary>
        private void Print(Texture2D icon, string caption, ref float x)
        {
            var rect = new GameObject(icon ? icon.name : "Caption", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(line, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, .5f);
            rect.anchoredPosition = new Vector2(x, 0);
            float size = label.fontSize * 1.85f;
            float width = size;
            if (icon)
            {
                var image = rect.gameObject.AddComponent<RawImage>();
                image.texture = icon;
                image.raycastTarget = false;
                if (!icon.name.Contains("arrows_") && !icon.name.Contains("buttons_") && !icon.name.Contains("dpad_"))
                    image.color = label.color;
            }
            else
            {
                var fragment = rect.gameObject.AddComponent<Text>();
                fragment.font = label.font;
                fragment.fontSize = label.fontSize;
                fragment.color = label.color;
                fragment.alignment = TextAnchor.MiddleLeft;
                fragment.horizontalOverflow = HorizontalWrapMode.Overflow;
                fragment.verticalOverflow = VerticalWrapMode.Overflow;
                fragment.raycastTarget = false;
                fragment.text = caption;
                width = fragment.preferredWidth;
            }
            rect.sizeDelta = new Vector2(width, size);
            x += width;
        }
    }
}
