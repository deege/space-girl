"""Bake the Ocean's swim cycles in the row order of SkyOcean.asset."""
from math import cos, pi, sin
from pathlib import Path
import sys

SOURCE = Path(__file__).resolve().parent
sys.path.insert(0, str(SOURCE.parent / "MidnightGarden"))
from enemy_poses import bake, move


def joint(layers, name, x, y, transform):
    """Pose a named fin or limb about its attachment to the body."""
    part = next(layer for layer in layers if layer.get("id") == name)
    move([part], x, y, transform)


def swim(x, y, fin=None, stroke=12):
    """Sweep the tail, narrowing it as it turns away from the camera."""
    def pose(layers, t):
        joint(layers, "tail", x, y, f"rotate({stroke*sin(t)}) scale({.91+.09*cos(2*t)} 1)")
        if fin:
            joint(layers, "fin", *fin, f"rotate({13*cos(t)})")
    return pose


def crab(layers, t):
    joint(layers, "legs", 52, 48, f"rotate({5*sin(2*t)})")
    fold = 1 - .21*(1+cos(t))
    joint(layers, "leftClaw", 29, 41, f"scale(1 {fold}) rotate({9*sin(t)})")
    joint(layers, "rightClaw", 75, 41, f"scale(1 {fold}) rotate({9*sin(t)})")
    pinch = 10*(.5+.5*cos(2*t))**3
    layers[1][1].set("d", f"M18 34Q-3 26 11 7L21 20L{30-pinch} 6Q43 31 18 34Z")
    layers[2][1].set("d", f"M86 34Q107 26 93 7L83 20L{74+pinch} 6Q61 31 86 34Z")


def lobster(layers, t):
    joint(layers, "tail", 70, 44, f"rotate({9*sin(t)})")
    joint(layers, "legs", 76, 55, f"skewX({18*cos(2*t)})")
    joint(layers, "highClaw", 41, 20, f"rotate({9*cos(t)})")
    joint(layers, "lowClaw", 65, 51, f"rotate({-6*cos(t)})")


def puffer(layers, t):
    swim(66, 42, (38, 44))(layers, 2*t)
    joint(layers, "ball", 41, 42, f"scale({.94+.06*cos(t)})")


def hammerhead(layers, t):
    swim(87, 44, stroke=14)(layers, t)
    joint(layers, "fins", 47, 44, f"scale(1 {.9+.1*cos(2*t)})")


def eel(layers, t):
    """Send a bend down the spine while keeping the head and the fin steady."""
    tail = layers[0]
    neck, hip, bend, tip = 10*sin(t), 15*sin(t-1.5), 14*sin(t-3), 18*sin(t-4.5)
    tail[0].set("d", f"M36 32C69 {-13+neck} 106 {78+hip} 145 {34+bend}"
                     f"S211 {66+tip} 249 {30+tip}C219 {85+tip} 184 {16+bend} 148 {55+bend}"
                     f"S71 {15+neck} 42 53Z")
    tail[1].set("d", f"M41 32C69 {-4+neck} 106 {84+hip} 145 {40+bend}S211 {71+tip} 245 {35+tip}")
    tail[2].set("d", f"M41 37L65 {24+neck} 62 {36+neck} 92 {42+hip} 87 {50+hip} "
                     f"121 {53+bend*.5} 77 {57+hip*.5} 81 {47+hip*.5} 50 44 54 35Z")
    tail[3].set("d", f"M128 {49+bend}L166 {29+bend} 161 {40+bend} 199 {39+tip*.5} 194 {46+tip*.5} "
                     f"234 {45+tip} 188 {54+tip*.5} 192 {46+tip*.5} 150 {49+bend} 154 {40+bend}Z")
    # Keep both arcs attached as the tail turns. Stagger the kinks along the current.
    a, b, c = 6*sin(3*t), 7*cos(3*t), 5*sin(3*t-2)
    arc = (f"M53 10L{75+a} {3+b} {71+a} {16+b} {99+b} {8+c} {92+b} {23+c} "
           f"{121+c} {17+bend*.6} 132 {39+bend}L155 {12+c} 160 {22+b} 183 {7+c} 177 {20+b} "
           f"210 {13+a} 206 {28+b} 240 {19+tip} 246 {33+tip}M125 {55+bend}L145 {73+a} "
           f"151 {58+b} 175 {68+c} 170 {55+c} 202 {71+a} 198 {59+a} 222 {60+tip}M32 58L{48+c} {73+a} "
           f"{54+c} {60+a} {74+a} {72+c} 82 {55+hip*.5}")
    for stroke in layers.find(".//*[@id='arcs']"):
        stroke.set("d", arc)


def cuttlefish(layers, t):
    """Ripple the fin skirt and pass a band of color down the mantle."""
    a, b, c = 6*sin(t), 6*sin(t-2), 6*sin(t-4)
    skirt = layers.find(".//*[@id='skirt']")
    skirt.set("d", f"M47 30Q47 {7+a} 65 {16+a}Q77 {4+b} 91 {17+b}Q114 {14+c} 114 42"
                   f"Q114 {70+c} 91 {67+b}Q77 {80+b} 65 {68+a}Q47 {77+a} 47 54Z")
    for pair in layers.find(".//*[@id='arms']"):
        move(pair[:1], 39, 36, f"rotate({11*sin(t)})")
        move(pair[1:2], 38, 43, f"rotate({12*sin(t-1)})")
        move(pair[2:], 41, 49, f"rotate({9*sin(t-2)})")
    for index, stripe in enumerate(layers.find(".//*[@id='stripes']")):
        stripe.set("opacity", str(.62+.38*cos(t-2*index)))


def garden_eel(layers, t):
    """Lower the head into the burrow without moving the sand or shrinking the eyes."""
    drop = 44*abs(1-t/pi)
    joint(layers, "neck", 44, 96, f"scale(1 {1-drop/63})")
    joint(layers, "head", 42, 33, f"translate(0 {drop})")


def clam(layers, t):
    """Hinge the upper valve and reveal the pearl during the firing window."""
    opening = 1-abs(1-t/pi)
    joint(layers, "lid", 99, 65, f"rotate({34*opening})")
    joint(layers, "mouth", 99, 68, f"scale(1 {opening})")
    joint(layers, "pearl", 48, 67, f"scale({opening})")


def cucumber(layers, t):
    """Compress the body against the floor and sweep the oral tentacles."""
    joint(layers, "body", 21, 51, f"scale({.96+.04*sin(t)} {.92+.08*cos(t)})")
    joint(layers, "feet", 55, 50, f"translate({4*sin(t)} 0)")
    joint(layers, "feelers", 20, 39, f"rotate({12*sin(2*t)})")


if __name__ == "__main__":
    bake([("SnapCrab", crab), ("RockLobster", lobster), ("Clownfish", swim(67, 34, (39, 34))),
          ("SunAngelfish", swim(58, 47, (31, 46))), ("StarPuffer", puffer), ("NeonTetra", swim(75, 30, (31, 31))),
          ("Sailfish", swim(96, 45, (55, 45))), ("ReefShark", swim(96, 43, (54, 46))),
          ("Hammerhead", hammerhead), ("ElectricEel", eel), ("Cuttlefish", cuttlefish),
          ("GardenEel", garden_eel), ("GiantClam", clam), ("SeaCucumber", cucumber)],
         SOURCE, SOURCE.parents[1] / "Assets/_Game/Levels/SkyOcean/Art")
