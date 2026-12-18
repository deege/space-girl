"""Bake twelve poses per enemy from the Garden SVG layers using the existing Mac exporter."""

from math import cos, sin, tau
from pathlib import Path
from subprocess import run
from tempfile import TemporaryDirectory
import xml.etree.ElementTree as ET

SOURCE = Path(__file__).resolve().parent
ART = SOURCE.parents[1] / "Assets/_Game/Levels/MidnightGarden/Art"
FRAMES, CELL, BORDER = 12, 168, 4


def move(parts, x, y, transform):
    """Apply a pose about a joint in the original SVG coordinates."""
    for part in parts:
        part.set("transform", f"translate({x} {y}) {transform} translate({-x} {-y}) " +
                 part.get("transform", ""))


def midge(layers, t):
    wing = layers[1][0]
    # Fold the front wings first, then pull the swallowtails in behind them.
    move(wing[:2], 60, 48, f"scale({.79 + .21*cos(t-.8)} 1)")
    move(wing[2:6], 56, 45, f"scale({.68 + .32*cos(t)} 1) rotate({-15*(1-cos(t))})")
    move(wing[6:], 62, 35, f"rotate({9*sin(t)})")
    move(layers.findall("{*}g[@id='LanternMidge-inlay']"), 66, 48, f"scale({.68 + .32*cos(t)} 1)")
    move(layers[4:7], 66, 47, f"scale(1 {.92 + .08*sin(t)})")


def skate(layers, t):
    # Separate the leading feather from the back so it can cross the tail on the downstroke.
    body = layers[5]
    body.set("d", "M25 41 Q37 17 66 30 Q77 28 84 42 L99 43 Q81 65 51 62 L30 53 L5 54Z")
    wing = ET.Element("path", d="M57 36 Q82 13 120 3 L100 19 L111 19 L76 50 L57 53",
                      fill=body.get("fill"), **{"stroke-width": "4"})
    layers.insert(6, wing)
    move(layers[1:3], 80, 44, f"rotate({11*sin(t-.6)})")
    move(layers[3:5], 52, 52, f"scale(1 {.65+.35*cos(t-.6)})")
    move(layers[6:9], 60, 42, f"rotate({26*(1-cos(t))}) scale({.88+.12*cos(t)} 1)")


def bell(layers, t):
    move(layers[1:4], 54, 72, f"skewX({12*sin(t-.9)}) scale(1 {.89+.11*cos(t-.9)})")
    move(layers[4:6], 54, 35, f"rotate({9*sin(t)}) scale(1 {.91+.09*cos(t)})")
    move(layers[6:10], 54, 34, f"scale({.90+.10*cos(t)} {.93-.07*cos(t)})")
    move(layers[10:12], 54, 54, f"translate(0 {-3*cos(t)})")


def wasp(layers, t):
    move(layers[:2], 0, 0, f"scale({.96+.04*cos(t)} {1.12*cos(t)})")
    move(layers[2:3], 0, 10, f"scale(1 {.84+.16*sin(t)})")
    move(layers[14:15], 0, -27, f"rotate({22*sin(t)})")
    # Five teeth per reel. Advance one tooth during each wing cycle.
    for reel in layers.find("{*}g[@id='TapeWasp-detail']").findall("{*}g"):
        move(reel[:], 0, 0, f"rotate({72*t/tau})")


def vinyl(layers, t):
    move(layers[:1], 0, 0, f"translate(0 {-15*sin(2*t)}) scale({.94+.06*cos(2*t)} 1)")
    move(layers[4:5], 0, 0, f"rotate({360*t/tau})")
    move(layers[10:11], 24, -33, f"scale({.72+.28*cos(2*t)})")


def punk(layers, t):
    # Nine identical petals advance exactly one step per loop.
    move(layers[:9], 0, 0, f"rotate({40*t/tau}) scale({.93+.07*cos(t)})")
    move(layers[13:14], 0, 9, f"scale(1 {1+.36*sin(t)})")
    move(layers[14:15], -22, -10, f"rotate({90*t/tau}) scale({.83+.3*cos(t)})")


def trap(layers, t):
    # Keep both leaves fixed. The open jaw still follows the simulation's fire cue.
    move(layers[2:], 0, 22, f"rotate({6*sin(t)}) scale(1 {.94+.06*cos(t)})")
    if layers.find("{*}g[@id='VelvetSnaptrapOpen-detail']") is not None:
        move(layers[5:7], 0, -2, f"scale(1 {.84+.16*sin(t)})")


ROWS = [("LanternMidge", midge), ("SunSkate", skate), ("BellBloom", bell),
        ("TapeWasp", wasp), ("VinylFly", vinyl), ("PetalPunk", punk),
        ("VelvetSnaptrapRest", trap), ("VelvetSnaptrapOpen", trap)]


def bake(rows=ROWS, source=SOURCE, art=ART):
    """Pack the original view boxes into square cells. GardenField restores each aspect ratio."""
    sheet = ET.Element("svg", xmlns="http://www.w3.org/2000/svg",
                       width=str(CELL * FRAMES), height=str(CELL * len(rows)))
    for row, (name, pose) in enumerate(rows):
        for frame in range(FRAMES):
            layers = ET.parse(source / f"{name}.svg").getroot()
            # Share the paint gradients across all twelve frames, outside the articulated layers.
            palette = layers.find(f"{{*}}defs[@id='{name}-inks']")
            if palette is not None:
                layers.remove(palette)
                if frame == 0:
                    for node in palette.iter():
                        node.tag = node.tag.split("}")[-1]
                    sheet.append(palette)
            t = tau * frame / FRAMES
            pose(layers, t)
            # Pulse the inlay around its own centered view box after articulating the body.
            inlay = layers.find(f"{{*}}g[@id='{name}-inlay']")
            if inlay is not None:
                inlay.set("transform", inlay.get("transform") + f" scale({.965 + .035*cos(2*t)}) rotate({3*sin(t)})")
            x, y, w, h = map(float, layers.get("viewBox").split())
            layers.tag = "g"
            for key in ("width", "height", "viewBox"):
                del layers.attrib[key]
            size = CELL - 2 * BORDER
            layers.set("transform", f"translate({frame*CELL+BORDER} {row*CELL+BORDER}) "
                                    f"scale({size/w} {size/h}) translate({-x} {-y})")
            for part in layers.iter():
                part.tag = part.tag.split("}")[-1]
                if part.get("id"):
                    part.set("id", part.get("id") + str(frame))
                if part.tag == "use":
                    part.set("{http://www.w3.org/1999/xlink}href", f"#wing{frame}")
            sheet.append(layers)
    ET.register_namespace("xlink", "http://www.w3.org/1999/xlink")
    with TemporaryDirectory() as folder:
        svg = Path(folder) / "EnemyPoses.svg"
        ET.ElementTree(sheet).write(svg, encoding="utf-8")
        run(["swift", SOURCE / "export_svg.swift", svg, art / "EnemyPoses.png"], check=True)


from pose_sheet import export


from pose_sheet import export


from pose_sheet import export


if __name__ == "__main__":
    export(Path(__file__).parent, [
        "LanternMidge", "SunSkate", "BellBloom", "TapeWasp",
        "VinylFly", "PetalPunk", "VelvetSnaptrapRest", "VelvetSnaptrapOpen",
        "EchoBud", "ThornCrown",
    ])
