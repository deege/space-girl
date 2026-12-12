using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceGirl
{
    /// <summary>Translates portable gameplay paths into the legends printed on the active device.</summary>
    internal static class ControlGlyphs
    {
        /// <summary>Loads only displayed prompts. Unrepresented controls retain their binding captions.</summary>
        internal static Texture2D Load(string name) =>
            name == null ? null : Resources.Load<Texture2D>("ControlGlyphs/" + name);

        /// <summary>Uses the reported device, including the layout exposed by Steam Input.</summary>
        internal static string Family(Gamepad pad)
        {
            if (pad == null) return "xbox";
            string id = (pad.layout + " " + pad.description.product + " " + pad.description.manufacturer).ToLowerInvariant();
            if (id.Contains("dualsense")) return "playstation5";
            if (id.Contains("dualshock") || id.Contains("playstation") || id.Contains("sony")) return "playstation4";
            if (id.Contains("switch") || id.Contains("nintendo")) return "switch";
            if (id.Contains("steam deck") || id.Contains("steamdeck")) return "steamdeck";
            return id.Contains("xinput") || id.Contains("xbox") || id.Contains("microsoft") ? "xbox" : "generic";
        }

        /// <summary>Uses the same Submit and Cancel usages as the UI map, including Switch's reversed pair.</summary>
        internal static string MenuButton(Gamepad pad, bool cancel)
        {
            foreach (var control in pad.allControls)
                foreach (var usage in control.usages)
                    if (usage == (cancel ? CommonUsages.Cancel : CommonUsages.Submit)) return control.name;
            return cancel ? "buttonEast" : "buttonSouth";
        }

        /// <summary>Matches the printed character on a localized keyboard when it differs from the physical key.</summary>
        internal static string Key(string key)
        {
            string name = key.ToLowerInvariant();
            if (name.Length == 1 && Keyboard.current != null)
            {
                string legend = Keyboard.current.TryGetChildControl(key)?.displayName;
                if (legend?.Length == 1) name = legend.ToLowerInvariant();
            }
            return "keyboard_" + (name switch
            {
                "uparrow" => "arrow_up", "downarrow" => "arrow_down",
                "leftarrow" => "arrow_left", "rightarrow" => "arrow_right",
                "leftshift" or "rightshift" => "shift", "leftctrl" or "rightctrl" => "ctrl",
                "leftalt" or "rightalt" => Application.platform is RuntimePlatform.OSXPlayer or RuntimePlatform.OSXEditor ? "option" : "alt",
                "leftmeta" or "rightmeta" => Application.platform is RuntimePlatform.OSXPlayer or RuntimePlatform.OSXEditor ? "command" : "win",
                "leftbracket" => "bracket_open", "rightbracket" => "bracket_close",
                "slash" => "slash_forward", "backslash" => "slash_back", "backquote" => "tilde",
                "pageup" => "page_up", "pagedown" => "page_down", "numpadenter" => "numpad_enter",
                "numpadplus" => "numpad_plus", "enter" => "return", _ => name
            });
        }

        /// <summary>Maps button positions, shoulders and menu controls to Kenney's individual controller sets.</summary>
        internal static string Pad(string family, string control)
        {
            bool ps = family.StartsWith("playstation", StringComparison.Ordinal);
            string prefix = ps ? "playstation" : family;
            int face = control switch
            {
                "buttonSouth" => 0, "buttonEast" => 1, "buttonWest" => 2, "buttonNorth" => 3, _ => -1
            };
            if (face >= 0)
            {
                if (family == "generic") return "switch_buttons_" + new[] { "down", "right", "left", "up" }[face];
                if (ps) return "playstation_button_" + new[] { "cross", "circle", "square", "triangle" }[face];
                return prefix + "_button_" + (family == "switch" ? "bayx" : "abxy")[face];
            }
            if (family == "generic") prefix = "xbox";
            string side = control.StartsWith("left", StringComparison.Ordinal) ? "l" : "r";
            switch (control)
            {
                case "leftStick": case "rightStick": return prefix + "_stick_" + side;
                case "leftStickPress": case "rightStickPress":
                    return ps ? "playstation_button_" + side + "3" : prefix + "_stick_" + side + "_press";
                case "dpad": case "dpad_horizontal": case "dpad_vertical": return prefix + "_" + control;
                case "start": case "select":
                    bool start = control == "start";
                    if (ps) return family + "_button_" + (start ? "options" : family == "playstation5" ? "create" : "share");
                    if (family == "switch") return start ? "switch_button_plus" : "switch_button_minus";
                    return prefix + "_button_" + (!start ? "view" : family == "steamdeck" ? "options" : "menu");
                case "leftShoulder": case "rightShoulder": case "leftTrigger": case "rightTrigger":
                    bool trigger = control.EndsWith("Trigger", StringComparison.Ordinal);
                    if (ps) return "playstation_trigger_" + side + (trigger ? "2" : "1");
                    if (family == "steamdeck") return "steamdeck_button_" + side + (trigger ? "2" : "1");
                    if (family == "switch") return "switch_button_" + (trigger ? "z" : "") + side;
                    return "xbox_" + side + (trigger ? "t" : "b");
                default: return null;
            }
        }

        /// <summary>Resolves a saved path even while editing the other device's profile.</summary>
        internal static Texture2D Binding(string path, string family)
        {
            string control = path.Substring(path.IndexOf('/') + 1);
            return Load(path.StartsWith("<Gamepad>", StringComparison.OrdinalIgnoreCase) ? Pad(family, control) : Key(control));
        }
    }
}
