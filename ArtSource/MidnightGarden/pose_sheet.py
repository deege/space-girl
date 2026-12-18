"""Assemble named SVG poses into the padded texture read by GardenField."""

from pathlib import Path
from subprocess import run
from tempfile import TemporaryDirectory
import xml.etree.ElementTree as ET

FRAMES, CELL, BORDER = 12, 168, 4


def export(source, rows):
    """Place each 100-unit pose at the cell center, retaining its shared parts and gradients."""
    source = source.resolve()
    tools = Path(__file__).resolve().parent
    art = source.parents[1] / "Assets/_Game/Levels" / source.name / "Art"
    sheet = ET.Element("svg", xmlns="http://www.w3.org/2000/svg",
                       width=str(CELL * FRAMES), height=str(CELL * len(rows)),
                       **{"stroke-linejoin": "round", "stroke-linecap": "round"})
    scale = (CELL - 2 * BORDER) / 100
    for row, name in enumerate(rows):
        drawing = ET.parse(source / f"{name}.svg").getroot()
        for library in drawing.findall("{*}defs"):
            if library.get("id") == "poses":
                continue
            for element in library.iter():
                element.tag = element.tag.split("}")[-1]
            sheet.append(library)
        for frame in range(FRAMES):
            pose = f"{name}-f{frame}"
            cel = drawing.find(f".//*[@id='{pose}']")
            if cel is None:
                raise ValueError(f"Missing pose {pose}")
            x, y = frame * CELL + CELL // 2, row * CELL + CELL // 2
            for element in cel.iter():
                element.tag = element.tag.split("}")[-1]
            slot = ET.SubElement(sheet, "g", transform=f"translate({x} {y}) scale({scale})")
            slot.append(cel)
    ET.register_namespace("xlink", "http://www.w3.org/1999/xlink")
    with TemporaryDirectory() as folder:
        svg = Path(folder) / "EnemyPoses.svg"
        ET.ElementTree(sheet).write(svg, encoding="utf-8")
        run(["swift", tools / "export_svg.swift", svg, art / "EnemyPoses.png"], check=True)
