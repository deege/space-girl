"""Bake twelve frames per City patrol in the row order of ElectricCity.asset."""
from math import degrees, sin, tau
from pathlib import Path
import sys

SOURCE = Path(__file__).resolve().parent
sys.path.insert(0, str(SOURCE.parent / "MidnightGarden"))
from enemy_poses import bake, move


def turn(name, x, y, swing=None):
    """Rotate continuously or rock about a pivot by the given number of degrees."""
    def pose(layers, t):
        angle = swing * sin(t) if swing else -degrees(t)
        part = next(layer for layer in layers if layer.get("id") == name)
        move([part], x, y, f"rotate({angle})")
    return pose


def wheels(x1, x2, y, names=("front", "back")):
    """Roll both wheels or spools together."""
    def pose(layers, t):
        for name, x in zip(names, (x1, x2)):
            turn(name, x, y)(layers, t)
    return pose


def pulse(name, x, y, amplitude):
    """Expand a detail about its center."""
    def pose(layers, t):
        part = next(layer for layer in layers if layer.get("id") == name)
        move([part], x, y, f"scale({1 + amplitude * sin(t)})")
    return pose


def speakers(layers, t):
    """Pump the two speaker cones in unison."""
    for x in (21, 59):
        pulse(f"speaker{x}", x, 44, .14)(layers, t)


def chase(name, dx, dy):
    """Move a highlight through three consecutive lamps."""
    def pose(layers, t):
        step = int(3 * t / tau) - 1
        part = next(layer for layer in layers if layer.get("id") == name)
        part.set("transform", f"translate({step*dx} {step*dy})")
    return pose


def equalizer(pose):
    """Run the LED ramp across the individual meter columns as the machine moves."""
    def animate(layers, t):
        pose(layers, t)
        for led in layers.findall(".//{*}g[{*}path]"):
            if led[0].get("class") != "equalizer":
                continue
            x, y = map(float, led.get("transform")[10:-1].split())
            if -y > 8 + 6 * sin(2*t + x*.44):
                led.set("opacity", ".22")
    return animate


if __name__ == "__main__":
    rows = [("MetroCar", turn("collector", 41, 22, 12)), ("TaxiCab", wheels(19, 60, 52)),
          ("TicketMeter", turn("needle", 40, 27, 55)), ("SignalBot", chase("light", 0, 18)),
          ("RoadCone", turn("cone", 40, 56, 9)), ("PowerPlug", turn("cord", 50, 35, 13)),
          ("BoomBox", speakers), ("MixTape", wheels(25, 55, 33, ("left", "right"))),
          ("RollerSkate", wheels(22, 55, 57)), ("NeonArrow", chase("chase", -15, 0)),
          ("MirrorBall", pulse("glint", 60, 17, .24)), ("VinylWheel", turn("grooves", 40, 36)),
          ("BroadcastBot", turn("aerial", 39, 24, 8)), ("DiscoStar", turn("star", 40, 36, 10)),
          ("PinwheelFan", turn("rotor", 40, 36))]
    bake([(name, equalizer(pose)) for name, pose in rows],
         SOURCE, SOURCE.parents[1] / "Assets/_Game/Levels/ElectricCity/Art")
