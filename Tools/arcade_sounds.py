"""Synthesize original mono arcade cues. Pass a stem to render one WAV or --list-only to refresh the catalog."""
import html
import math
import random
import re
import struct
import subprocess
import sys
import wave
from itertools import chain
from pathlib import Path
from urllib.parse import quote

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
    if name == 'Graze':
        return '0.65 | 1.0–1.3'
    if name == 'Flyby':
        return '1.0 | 1.0'
    if name == 'Lightning':
        return '0.52 | 0.798–0.882 (random ±5%, no repeats in a row)'
    if name in ('Fan', 'BurstShot'):
        return '0.52 | 0.95–1.05'
    if name in ('Impact', 'Terrain', 'Burst', 'Land'):
        return ('0.25' if name in ('Impact', 'Terrain') else '0.43') + ' | 0.95–1.05'
    return ('0.85' if name == 'Warning' else '0.65') + ' | 1.0'


def claw_click(t, rng):
    """Two steel contacts, with a short mechanical knock beneath the ringing teeth."""
    sample = 0
    for delay, strength in [(0, .58), (.034, 1)]:
        age = t - delay
        if age < 0:
            continue
        snap = rng.uniform(-1, 1) * math.exp(-age * 260)
        ring = sum(gain * math.sin(math.tau * hz * age) * math.exp(-age * decay)
                   for hz, gain, decay in [(315, .56, 91), (1562, .38, 57),
                                           (3320, .32, 36), (5177, .19, 64)])
        sample += strength * min(1, age * 4000) * (snap + ring)
    return sample


def power_down(t, rng):
    """A slowing motor with a falling electrical whine and a soft air release."""
    spin = math.tau * (43 * t + 130 * (1 - math.exp(-2.6 * t)))
    motor = math.sin(spin) + .36 * math.sin(2 * spin) + .22 * math.sin(4.03 * spin)
    whine = math.sin(3.01 * spin + .5 * math.sin(19 * t))
    air = rng.uniform(-1, 1) * .17 * math.exp(-3 * t)
    return min(1, t * 26) * (1 - t / 1.28)**.65 * (.55 * motor + .33 * whine + air)


OPENING = {'ClawClick': (.21, claw_click), 'PowerDown': (1.28, power_down)}


def render(stem):
    if stem in OPENING:
        duration, sample = OPENING[stem]
        rng = random.Random(stem)
        samples = [sample(i / RATE, rng) for i in range(round(RATE * duration))]
        gain = 28000 / max(map(abs, samples))
        write_clip(stem, struct.pack(f'<{len(samples)}h', *(round(gain * s) for s in samples)))
        return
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
    write_clip(stem, frames)


def write_clip(stem, frames):
    with wave.open(str(DEST / (stem + '.wav')), 'wb') as out:
        out.setparams((1, 2, RATE, 0, 'NONE', 'NONE'))
        out.writeframes(frames)


def references(text, field):
    """Read one Unity reference or an ordered list, skipping empty slots."""
    value = re.search(rf'^ +{field}:([^\n]*(?:\n  - [^\n]*)*)', text, re.M)
    return re.findall(r'guid: (\w+)', value[1]) if value else []


def duration_seconds(path):
    """Measure the assigned clip at its original pitch, before gameplay variation."""
    if path.suffix.lower() == '.wav':
        try:
            with wave.open(str(path), 'rb') as clip:
                return f'{clip.getnframes() / clip.getframerate():.3f}'
        except wave.Error:
            pass  # Non-PCM WAVs need a decoder too.
    try:
        info = subprocess.check_output(['afinfo', path], text=True)
    except (FileNotFoundError, subprocess.CalledProcessError):
        return '—'
    duration = re.search(r'duration: *([\d.]+) sec', info)
    return f'{float(duration[1]):.3f}' if duration else '—'


def update_list():
    game = ROOT / 'Assets/_Game'
    assets = {}
    for meta in chain(game.rglob('*.meta'), (ROOT / 'Assets/Plugins/Audio').rglob('*.meta')):
        path = meta.with_suffix('')
        if path.suffix.lower() in ('.asset', '.wav', '.mp3', '.ogg', '.aiff', '.aif', '.flac', '.m4a'):
            guid = re.search(r'^guid: (\w+)', meta.read_text(), re.M)[1]
            assets[guid] = path

    def link(path, label, preview=True):
        url = '../' + quote(path.relative_to(ROOT).as_posix())
        if not path.is_file():
            raise FileNotFoundError(path)
        result = f'[{path.name if preview else label}]({url})'
        if preview:
            result += f' | <audio controls preload="none" src="{url}" aria-label="{html.escape(label)}"></audio>'
        return result

    music = ['| Where it plays | Level | Track | Preview |', '| --- | --- | --- | --- |']
    effects = ['| Trigger | Duration (s) | Level | Gain | Pitch | Clip | Preview |',
               '| --- | ---: | --- | --- | --- | --- | --- |']
    library = (game / 'Audio/SoundLibrary.asset').read_text()
    for i, entry in enumerate(re.split(r'^  (?:- |  )label: ', library, flags=re.M)[1:]):
        label = entry.splitlines()[0]
        original = assets[references(entry, 'original')[0]]
        override = references(entry, 'clip')
        if override and override[0] not in assets:
            print(f'{label} override missing, using {original.name}', file=sys.stderr)
        clip = assets.get(override[0], original) if override else original
        level = re.search(r'^    level: (\d+)', entry, re.M)[1]
        if i == 0:
            music.append(f'| {label} | {level}% | {link(clip, label)} |')
            continue
        duration = duration_seconds(clip)
        effects.append(f'| {label} | {duration} | {level}% | {mix(original.stem)} | {link(clip, label)} |')
        if original.stem == 'Burst':
            effects.append(f'| Mid-boss explosion | {duration} | {level}% | 0.65 | 1.0 | {link(clip, "Mid-boss explosion")} |')

    for guid in references((game / 'Boot/Boot.unity').read_text(), 'campaign'):
        stage = assets[guid].read_text()
        title = re.search(r'^  title: (.+)', stage, re.M)[1]
        for field, volume, suffix in [('musicPlaylist', 'musicLevel', ''), ('bossMusic', 'bossLevel', ' boss')]:
            tracks = references(stage, field)
            label = title + suffix
            level = re.search(rf'^  {volume}: (\d+)', stage, re.M)
            for track in tracks:
                music.append(f'| {link(assets[guid], label, False)} | {level[1] if level else 100}% | '
                             f'{link(assets[track], label)} |')
            if not tracks and not suffix:
                music.append(f'| {link(assets[guid], label, False)} | — | Silent | — |')

    if len(effects) <= 2 or len(music) <= 3:
        raise ValueError('Expected Sound Library effects and Boot campaign stages.')
    doc = ROOT / 'Docs/SoundEffects.md'
    music_marker = '<!-- Generated music -->\n'
    effects_marker = '<!-- Generated by Tools/arcade_sounds.py -->\n'
    intro, rest = doc.read_text().split(music_marker)
    _, notes = rest.split('## Sound effects\n')
    notes, _ = notes.split(effects_marker)
    doc.write_text(intro + music_marker + '\n'.join(music) +
                   '\n\n## Sound effects\n' + notes + effects_marker +
                   '\n'.join(effects) + '\n')


if __name__ == '__main__':
    if sys.argv[1:] != ['--list-only']:
        DEST.mkdir(parents=True, exist_ok=True)
        for name in sys.argv[1:] or chain(CUES, OPENING):
            render(name)
    update_list()
