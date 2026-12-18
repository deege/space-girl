"""Export the twelve authored cels of each Garden enemy in gameplay row order."""
from pathlib import Path

from pose_sheet import export


if __name__ == "__main__":
    export(Path(__file__).parent, [
        "LanternMidge", "SunSkate", "BellBloom", "TapeWasp",
        "VinylFly", "PetalPunk", "VelvetSnaptrapRest", "VelvetSnaptrapOpen",
        "EchoBud", "ThornCrown",
    ])
