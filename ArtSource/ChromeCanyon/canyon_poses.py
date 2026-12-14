"""Bake the mechanical enemy loops from the editable Canyon drawings."""
from math import cos, sin, tau
from pathlib import Path
import sys

SOURCE = Path(__file__).resolve().parent
sys.path.insert(0, str(SOURCE.parent / "MidnightGarden"))
from enemy_poses import bake, move


def part(svg, name):
    """Select a named SVG joint independently of titles and draw order."""
    return [next(child for child in svg if child.get("id") == name)]


def runner(layers, t):
    move(part(layers, "jets"), 55, 58, f"scale(1 {.88+.12*sin(3*t)})")
    for spool, x in zip(("leftSpool", "rightSpool"), (32, 68)):
        move(part(layers, spool), x, 42, f"rotate({90*t/tau})")
    move(part(layers, "meter"), 19, 21, f"scale({.71+.29*cos(2*t)} 1)")


def claw(layers, t):
    move(part(layers, "ram"), 68, 50, f"scale({.86+.14*cos(t)} 1)")
    for jaw, y, direction in zip(("upperJaw", "lowerJaw"), (36, 64), (-1, 1)):
        move(part(layers, jaw), 67, y, f"rotate({direction*(6+11*cos(t))})")


def boots(layers, t):
    """Stagger highlights across the glitter as the platform heels trade places."""
    for phase, (leg, glint, x, y) in enumerate((
        ("near", "toeFlash", 21, 71), ("far", "heelFlash", 81, 62), ("near", "ankleFlash", 41, 67)
    )):
        scale = .14 + .86 * (.5 + .5 * cos(t - phase*tau/3))**3
        move(part(part(layers, leg)[0], glint), x, y, f"scale({scale}) rotate({12*sin(t)})")
    move(part(layers, "far"), 63, 40, f"translate(0 {8*sin(t)})")
    move(part(layers, "near"), 36, 40, f"translate(0 {-8*sin(t)})")
    move(part(layers, "visor"), 50, 40, f"rotate({6*sin(t)}) translate(0 {3*cos(2*t)})")


def bass(layers, t):
    move(part(layers, "handle"), 60, 30, f"rotate({5*sin(t)})")
    for speaker, x in zip(("leftBass", "rightBass"), (29, 91)):
        move(part(layers, speaker), x, 60, f"scale({.87+.11*cos(t)})")
    move(part(layers, "levels"), 60, 45, f"translate(0 {6*sin(2*t)})")


def train(layers, t):
    move(part(layers, "exhaust"), 106, 50, f"scale({.88+.12*sin(3*t)} 1)")
    move(part(layers, "stack"), 39, 20, f"translate({8-8*cos(t)} {3*sin(t)}) scale({.8+.2*sin(t)})")
    move(part(layers, "boiler"), 64, 60, f"translate(0 {2*cos(2*t)})")
    move(part(layers, "rod"), 42, 68, f"translate({6*cos(t)} {6*sin(t)})")


def battery(layers, t):
    move(part(layers, "tread"), 0, 0, f"translate({-14*t/tau} 0)")
    move(part(layers, "barrel"), 52, 44, f"rotate({8*sin(t)})")


def coil(layers, t):
    move(part(layers, "spark"), 50, 17, f"scale(1 {cos(2*t)})")
    move(part(layers, "charge"), 50, 52, f"scale({.81+.19*cos(t)})")


def press(layers, t):
    move(part(layers, "punches"), 50, 60, f"translate(0 {7-7*cos(t)})")


if __name__ == "__main__":
    bake([("ReelRunner", runner), ("ScrapClaw", claw), ("JackBoot", boots),
          ("BassCab", bass), ("BoilerTrain", train), ("RailBattery", battery),
          ("ArcCoil", coil), ("SpikePress", press)], SOURCE,
         SOURCE.parents[1] / "Assets/_Game/Levels/ChromeCanyon/Art")
