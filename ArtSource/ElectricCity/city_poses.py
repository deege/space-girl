"""Export the twelve authored cels of each enemy in gameplay row order."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "MidnightGarden"))
from pose_sheet import export


if __name__ == "__main__":
    export(Path(__file__).parent, [
        "MetroCar", "TaxiCab", "TicketMeter", "SignalBot",
        "RoadCone", "PowerPlug", "BoomBox", "MixTape",
        "RollerSkate", "NeonArrow", "MirrorBall", "VinylWheel",
        "BroadcastBot", "DiscoStar", "PinwheelFan", "ArcCicada",
        "SwitchDrone", "CoilTurret", "NeonBat",
    ])
