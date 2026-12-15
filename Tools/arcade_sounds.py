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
    'Lightning': ('Glam Rock shot', [1080], .105, .21, .1),
    'Fireball': ('Glam Rock bomb', [305], .25, .18, .31),
    'Sunburst': ('Glam Rock Sunburst', [330, 660, 1320], .42, .55, .18),
    'Groundwave': ('Glam Rock Groundwave', [155, 115], .36, .41, .33),
    'StarLance': ('Glam Rock Star Lance', [1400], .38, .125, .09),
    'SpectrumBreak': ('Glam Rock Spectrum Break', [262, 392, 523, 784, 1046], .61, 1.62, .1),
    'Fan': ('Disco Queen shot', [615, 925], .12, .53, .04),
    'Disc': ('Disco Queen bouncing disc', [196, 392], .23, 1.4, .08),
    'Mirrors': ('Disco Queen Mirrors', [988, 740, 988], .31, 1.08, .04),
    'BassDrop': ('Disco Queen Bass Drop', [310, 154], .4, .28, .15),
    'ChainFlash': ('Disco Queen Chain Flash', [698, 988, 1396], .28, .4, .28),
    'StarParty': ('Disco Queen Star Party', [494, 587, 740, 988, 740, 1175], .61, 1.1, .03),
    'BurstShot': ('Space Racer shot', [800, 600], .087, .24, .19),
    'VerticalDrop': ('Space Racer vertical drop', [640], .24, .085, .08),
    'Slipstream': ('Space Racer Slipstream', [175], .39, 6, .19),
    'PileDriver': ('Space Racer Pile Driver', [270, 135, 90], .34, .5, .38),
    'LaserLine': ('Space Racer Laser Line', [1670], .27, .28, .03),
    'TimeWarp': ('Space Racer Time Warp', [1318, 988, 740, 494, 247], .63, .55, .07),
    'Power': ('Green power upgrade', [392, 494, 587], .24, 1.12, .02),
    'PrismCycle': ('Prism color change', [780], .106, 1.29, .02),
    'Pickup': ('New Prism charge', [440, 880], .225, 1.17, .01),
    'LevelUp': ('Stacked Prism charge', [587, 880, 1175], .31, 1.16, .01),
    'Rescue': ('Kitten rescue', [660, 990], .29, .75, .025),
    'Graze': ('Safe graze', [1140], .095, 1.6, .22),
    'Record': ('Vinyl pickup', [523, 784], .2, 1, .03),
    'Album': ('Perfect Album', [523, 659, 784, 1047, 784, 1319], .65, 1.02, .02),
    'Impact': ('Enemy hit', [390], .07, .26, .52),
    'Burst': ('Enemy explosion', [190], .266, .17, .6),
    'Land': ('Bomb impact', [130, 89], .31, .36, .52),
    'Terrain': ('Terrain impact', [1050], .096, .64, .47),
    'Hurt': ('Pilot hit', [417, 278], .31, .62, .29),
    'Defeat': ('Pilot defeat', [330, 262, 165, 82], .8, .5, .37),
    'Warning': ('Boss attack warning', [880, 1175], .27, 1, .005),
    'BossPhase': ('Boss transformation', [196, 294, 392, 588], .42, 1.24, .25),
    'Finale': ('Boss explosion', [220, 130, 82], .92, .28, .66),
    'Double': ('Groove ×2', [440, 660], .17, 1, .01),
    'Triple': ('Groove ×3', [554, 660, 880], .23, 1, .01),
    'MaxGroove': ('Groove ×5', [660, 880, 1109, 1320], .34, 1, .01),
    'GrooveBreak': ('Lost streak', [330, 220], .15, .6, .07),
    'Extend': ('Extra heart', [523, 659, 784, 1047, 1568], .5, 1, 0),
}


def mix(name):
    if name in ('Lightning', 'Fan', 'BurstShot'):
        return '0.24 | 0.95–1.05'
    if name in ('Impact', 'Terrain', 'Burst', 'Land'):
        return ('0.25' if name in ('Impact', 'Terrain') else '0.43') + ' | 0.95–1.05'
    return ('0.85' if name == 'Warning' else '0.65') + ' | 1.0'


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
    rows = [f'| {cue[0]} | [{name}.wav](../{(DEST / (name + ".wav")).relative_to(ROOT)}) | {mix(name)} |'
            for name, cue in CUES.items()]
    (ROOT / 'Docs/SoundEffects.md').write_text(intro + '\n'.join(rows) + '\n')
