"""Render the original two-bar Garden groove and encounter cues with standard Python."""
import argparse
import math
from pathlib import Path
import random
import struct
import wave

RATE = 22050
OUT = Path(__file__).resolve().parents[2] / "Assets/_Game/Audio"
rng = random.Random(1971)


def export(name, samples):
    pcm = bytearray()
    for value in samples:
        pcm.extend(struct.pack("<h", round(32767 * math.tanh(value))))
    with wave.open(str(OUT / (name + ".wav")), "wb") as target:
        target.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        target.writeframes(pcm)


def pluck(t, hz, decay):
    phase = math.tau * hz * t
    return min(1, t * 350) * math.exp(-decay * t) * (math.sin(phase) + .28 * math.sin(2 * phase))


def groove():
    beat = 60 / 112
    bass = [40, 0, 40, 47, 0, 43, 0, 38, 36, 0, 43, 0, 45, 43, 38, 0]
    samples = []
    for i in range(round(8 * beat * RATE)):
        t = i / RATE
        eighth = int(t / (beat / 2))
        local = t % (beat / 2)
        drum = t % beat
        note = bass[eighth % len(bass)]
        value = .36 * pluck(local, 440 * 2 ** ((note - 69) / 12), 13) if note else 0
        value += .44 * math.sin(math.tau * (51 * drum + 2.8 * (1-math.exp(-42*drum)))) * math.exp(-17*drum)
        noise = rng.uniform(-1, 1)
        value += (.10 if eighth % 2 else .045) * noise * math.exp(-92 * local)
        if int(t / beat) % 2:
            value += .19 * noise * math.exp(-26 * drum)
        if eighth in (3, 7, 11, 14):
            chord = (55, 59, 62) if eighth < 8 else (55, 60, 64)
            value += sum(.065 * pluck(local, 440 * 2**((key-69)/12), 20) for key in chord)
        samples.append(value)
    export("GardenGroove", samples)


def cue(name, length, start, sweep, decay, noise=0):
    samples = []
    for i in range(round(RATE * length)):
        t = i / RATE
        phase = math.tau * (start * t + .5 * sweep * t*t)
        env = min(1, t * 700, (length-t)*250) * math.exp(-decay*t)
        samples.append(env * (.54*math.sin(phase) + noise*rng.uniform(-1, 1)))
    export(name, samples)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--legacy-cues", action="store_true", help="Also render the retired encounter cues")
    args = parser.parse_args()
    groove()
    if args.legacy_cues:
        cue("Fire", .09, 740, -4600, 26)
        cue("Bomb", .16, 260, -800, 14)
        cue("Impact", .11, 240, -1600, 31, .26)
        cue("Burst", .25, 180, -545, 12, .23)
        cue("Hurt", .29, 230, -610, 9, .18)
        cue("Power", .32, 480, 2400, 7)
