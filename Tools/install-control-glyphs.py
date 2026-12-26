"""Stage Kenney Input Prompts 1.5A without importing the sample project or its GUIDs."""
from pathlib import Path
import shutil
import sys

root = Path(__file__).resolve().parents[1]
source = (Path(sys.argv[1]) if len(sys.argv) > 1 else
          root.parent / "synty-assets-library/Assets/kenney_input-prompts")
plugin = root / "Assets/Plugins/KenneyInputPrompts"
target = plugin / "Resources/ControlGlyphs"
groups = {
    "Keyboard & Mouse": "keyboard_* mouse_left mouse_horizontal",
    "Touch": "touch_tap touch_tap_hold touch_swipe_move touch_swipe_horizontal",
    "Generic": "generic_button_circle generic_button_circle_outline",
    "Xbox Series": "xbox_button_* xbox_lb xbox_rb xbox_lt xbox_rt",
    "PlayStation Series": "playstation*_button_* playstation_trigger_??",
    "Nintendo Switch": "switch_button_* switch_buttons_???? switch_buttons_up switch_buttons_right",
    "Steam Deck": "steamdeck_button_*",
}
icons = set()
for group, stems in groups.items():
    if group not in ("Keyboard & Mouse", "Touch", "Generic"):
        stems += " *_stick_? *_stick_?_press *_dpad *_dpad_horizontal *_dpad_vertical"
    folder = source / group / "Double"
    matches = {icon for stem in stems.split() for icon in folder.glob(stem + ".png")
               if icon.is_file() and ("outline" not in icon.stem or group == "Generic")}
    if not matches:
        raise SystemExit(f"No matching prompts in {folder}. Check the Kenney Input Prompts pack.")
    icons.update(matches)

target.mkdir(parents=True, exist_ok=True)
shutil.copyfile(source / "License.txt", plugin / "License.txt")
for icon in sorted(icons):
    shutil.copyfile(icon, target / icon.name)
print(f"Installed {len(icons)} prompts in {target}")
