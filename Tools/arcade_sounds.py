"""Synthesize original mono arcade cues. Pass one stem to replace just that file."""
import math
import random
import struct
import sys
import wave
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT / 'Assets/_Game/Audio/Resources/Arcade'
RATE = 44100
# Trigger, note frequencies (Hz), seconds, end/start pitch ratio, noise share
CUES = {
    'Double': ('Groove ×2', [440, 660], .17, 1, .01),
    'Triple': ('Groove ×3', [554, 660, 880], .23, 1, .01),
    'MaxGroove': ('Groove ×5', [660, 880, 1109, 1320], .34, 1, .01),
    'GrooveBreak': ('Lost streak', [330, 220], .15, .6, .07),
    'Extend': ('Extra heart', [523, 659, 784, 1047, 1568], .5, 1, 0),
}


def render(stem):
    _, notes, duration, bend, noise = CUES[stem]
    rng = random.Random(stem)
    frames = bytearray()
    length = int(duration * RATE / len(notes))
    for note in notes:
        phase = 0
        for i in range(length):
            t = i / length
            phase += 2 * math.pi * note * bend**t / RATE
            tone = math.sin(phase) + .23 * math.sin(phase * 2) + .11 * math.sin(phase * 3)
            sound = tone * (1 - noise) + noise * rng.uniform(-1, 1)
            envelope = min(1, i / 95) * (1 - t)**1.45
            frames.extend(struct.pack('<h', round(18500 * envelope * sound)))
    with wave.open(str(DEST / (stem + '.wav')), 'wb') as out:
        out.setparams((1, 2, RATE, 0, 'NONE', 'NONE'))
        out.writeframes(frames)


if __name__ == '__main__':
    DEST.mkdir(parents=True, exist_ok=True)
    for name in sys.argv[1:] or CUES:
        render(name)
    intro = """# Arcade sounds

Click a file to hear or replace that cue. Keep its name and Unity .meta file when replacing it.
To synthesize just one sound, edit its notes, duration, pitch sweep or noise in
[the generator](../Tools/arcade_sounds.py) and run `python3 Tools/arcade_sounds.py Extend` with its filename stem.
With no argument the tool overwrites every listed WAV. Files are mono 44.1 kHz, 16-bit PCM.

| Trigger | WAV | Gain | Pitch |
| --- | --- | --- | --- |
"""
    rows = [f'| {cue[0]} | [{name}.wav](../{(DEST / (name + ".wav")).relative_to(ROOT)}) | 0.65 | 1.0 |'
            for name, cue in CUES.items()]
    (ROOT / 'Docs/SoundEffects.md').write_text(intro + '\n'.join(rows) + '\n')
