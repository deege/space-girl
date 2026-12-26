"""Bake the pilots' flight, hit and independent fire cels using the Garden SVG exporter."""

from copy import deepcopy
from math import cos, hypot, sin, tau
from pathlib import Path
import re
from subprocess import run
from tempfile import TemporaryDirectory
import xml.etree.ElementTree as ET

SOURCE = Path(__file__).resolve().parent
ART = SOURCE.parents[2] / "Assets/_Game/Levels/MidnightGarden/ShortGarden"
ET.register_namespace("", "http://www.w3.org/2000/svg")
ET.register_namespace("xlink", "http://www.w3.org/1999/xlink")


def curve(points, wind):
    """Split long Beziers so the hair highlights follow the same wave as the silhouette."""
    if sum(hypot(x - a, y - b) for (x, y), (a, b) in zip(points, points[1:])) <= 14:
        return "  LQC"[len(points)] + " ".join(wind(x, y) for x, y in points[1:])
    left, right = [points[0]], [points[-1]]
    while len(points) > 1:
        points = [((x + a) / 2, (y + b) / 2) for (x, y), (a, b) in zip(points, points[1:])]
        left.append(points[0])
        right.insert(0, points[-1])
    return curve(left, wind) + curve(right, wind)


def ripple(layer, wind):
    """Animate absolute move, line, quadratic and cubic segments in a named SVG group."""
    for path in layer:
        result = []
        for command, args in re.findall(r"([A-Za-z])([^A-Za-z]*)", path.attrib["d"]):
            coords = list(map(float, args.split()))
            if len(coords) != {"M": 2, "L": 2, "Q": 4, "C": 6, "Z": 0}.get(command):
                raise ValueError(f"Invalid flight path segment: {command}{args}")
            points = list(zip(coords[::2], coords[1::2]))
            if command == "M":
                start = previous = points[0]
                result.append("M" + wind(*start))
            elif command == "Z":
                result.extend((curve([previous, start], wind), "Z"))
                previous = start
            else:
                result.append(curve([previous] + points, wind))
                previous = points[-1]
        path.set("d", "".join(result))


def rotate(layer, degrees, x, y):
    layer.set("transform", f"rotate({degrees:.3f} {x} {y})")


def body(layers, pilot, frame):
    """A continuous kick cycle with delayed motion at the tips and a short wince on hit."""
    hit = frame >= 30
    t = tau * ((frame - 30) / 12 if hit else frame / 30)
    kick, sway = sin(t), cos(t)
    tilt = 1.7 * sway - (12 * kick if hit else 0)

    def glint(layer, x, y, radius):
        """Turn and pulse a small reflection in the local space of its moving accessory."""
        scale = radius * (.72 + .36 * cos(2 * t + x * .1))
        ET.SubElement(layers[layer], "path", fill="#fffef1",
                      transform=f"translate({x} {y}) rotate({18 * sway:.2f}) scale({scale:.2f})",
                      d="M0 -1L.2 -.2L1 0L.2 .2L0 1L-.2 .2L-1 0L-.2 -.2Z")

    def wind(x, y):
        if pilot == "GlamRock":
            q, k = max(0, (460 - x) / 275), (460 - x) * .020
            x += q * (7 * cos(t - k) + 6 * sin(t - k * .6))
            y += q * (43 * sin(t - k) + 11 * sin(2 * t - 1.36 * k) + (y - 135) * .12 * sin(t - k + .9))
        elif pilot == "DiscoQueen":
            q = min(1, max(0, (469 - x) / 115) + max(0, (76 - y) / 72) * .68)
            k = (469 - x) * .017 + (90 - y) * .011
            x += q * (7 * cos(t - k) + 4 * cos(t - k * .7))
            y += q * (8 * sin(t - k) + 4 * sin(2 * t + x * .06))
        else:
            q, k = max(0, (472 - x) / 105), (472 - x) * .035
            x += q * 6 * sin(t - k + .85)
            y += q * (20 * sin(t - k) + 6 * cos(t - k * .4) + 4 * sin(2 * t - k * 1.4) - 5)
        return f"{x:.2f} {y:.2f}"

    def pleat(x, y):
        r = min(1, hypot((x - 451) / 230, (y - 150) / 136))
        return f"{x} {y + r * r * 13 * sin(t + x * .029):.2f}"

    if pilot == "GlamRock":
        ripple(layers["electric-mane"], wind)
        glint("sunburst-suit", 466, 221, 13)
        glint("electric-mane", 497, 142, 13)
        glint("electric-mane", 418, 76, 14)
        glint("near-leg", 359, 336, 10)
        rotate(layers["electric-mane"], tilt, 486, 146)
        rotate(layers["portrait"], tilt, 486, 146)
        rotate(layers["back-arm"], -10 + 5 * sway, 434, 192)
        rotate(layers["near-leg"], 5 * kick, 379, 263)
        rotate(layers["far-leg"], -5 * sin(t - .64), 389, 268)
    elif pilot == "DiscoQueen":
        ripple(layers["afro"], wind)
        ripple(layers["mirror-cape"], pleat)
        rotate(layers["afro"], tilt, 473, 143)
        rotate(layers["portrait"], tilt, 473, 143)
        rotate(layers["hoop"], 9 * sin(t - .6) + tilt, 473, 116)
        rotate(layers["sweeping-arm"], -14 + 6 * kick, 441, 189)
        rotate(layers["near-leg"], -5 * sway, 419, 262)
        rotate(layers["far-leg"], 5 * sin(t - .9), 415, 266)
        glint("afro", 400, 77, 16)
        glint("hoop", 447, 134, 10)
        glint("near-leg", 426, 233, 11)
        tiles = (p for p in layers["mirror-cape"] if p.get("fill") in ("#fffee1", "url(#aqua)") and not p.get("stroke"))
        for index, tile in enumerate(tiles):
            if cos(index * .65 - t) > .63:
                tile.set("fill", "#fffbc1")
    else:
        ripple(layers["windblown-locks"], wind)
        for name in ("windblown-locks", "portrait", "helmet"):
            rotate(layers[name], tilt * 1.3, 485, 153)
        rotate(layers["dial"], t * 90 / tau, 483, 130)
        glint("helmet", 532 + 16 * sway, 96 - 7 * sway, 13)
        glint("helmet", 470, 117, 10)
        glint("near-leg", 259, 375, 10)
        glint("far-leg", 195, 326, 10)
        rotate(layers["streamlined-arm"], -5 + 4 * kick, 455, 188)
        rotate(layers["near-leg"], -4 * sin(t - .4), 426, 245)
        rotate(layers["far-leg"], 4 * sin(t + .6), 428, 239)

    if hit or frame == 20:
        layers["eye"][:] = layers["closed-eye"][:]


def fire(cell, layers, pilot, frame):
    """Place the firing hand near the existing muzzle, 50 px forward and 10 px up."""
    arm = layers["fire-arm"]
    if pilot == "SpaceRacer":
        # Keep the fist out between bursts. Kick back from the muzzle, then settle.
        recoil = (0, 0, 13, 8, 3, 0)[frame]
        angle = (4, 0, -1, 1, 3, 4)[frame]
        arm.set("transform", f"translate({-recoil} 0) rotate({angle} 465 197)")
    else:
        rotate(arm, (0, 20, 17, 14, 9, 4)[frame], 500, 194)
    cell.append(arm)
    if frame:
        color = {"GlamRock": "#ff2381", "DiscoQueen": "#14ffdf", "SpaceRacer": "#4284ff"}[pilot]
        group = ET.SubElement(cell, "g", transform=f"translate(672 184) scale({1.2 - frame * .21})")
        for scale, ink in ((1, color), (.55, "white")):
            ET.SubElement(group, "path", fill=ink, transform=f"scale({scale})",
                          d="M-46 0L-9 -8L0 -34L9 -7L46 0L8 9L0 34L-7 8Z")


def sheet(pilot, destination):
    """Keep the shared chest pivot and six-column layout."""
    source = ET.parse(SOURCE / (pilot + ".svg")).getroot()
    # Disco's pleats sit behind the far shoulder. Sample six cape poses independently of recoil.
    cape = pilot == "DiscoQueen"
    rows = 8 if cape else 7
    atlas = ET.Element("svg", width="2304", height=str(rows * 224), viewBox=f"0 0 4608 {rows * 448}",
                       attrib={"stroke-linecap": "round", "stroke-linejoin": "round"})
    atlas.append(source.find("{*}defs"))
    for index in range(rows * 6):
        pose = deepcopy(source)
        layers = {part.get("id"): part for part in pose.iter() if part.get("id")}
        cell = ET.SubElement(atlas, "g", transform=f"translate({index % 6 * 768} {index // 6 * 448})")
        if index >= 42:
            body(layers, pilot, (index - 42) * 5)
            cell.append(layers["mirror-cape"])
        elif index < 36:
            body(layers, pilot, index)
            cell.extend(part for part in pose.findall("{*}g") if part.get("id") not in ("fire-arm", "mirror-cape"))
        else:
            fire(cell, layers, pilot, index - 36)
        for part in cell.iter():
            part.attrib.pop("id", None)
    ET.ElementTree(atlas).write(destination, encoding="utf-8")


if __name__ == "__main__":
    with TemporaryDirectory() as directory:
        paths = []
        for name in ("GlamRock", "DiscoQueen", "SpaceRacer"):
            svg = Path(directory) / (name + ".svg")
            sheet(name, svg)
            paths.extend((svg, ART / (name + ".png")))
        run(["swift", SOURCE.parent / "export_svg.swift", *paths], check=True)
