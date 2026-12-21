"""Create offline configuration worksheets from the shipped localization catalogs."""
import csv
import json
from pathlib import Path

root = Path(__file__).resolve().parents[2]
resources = root / 'Assets/_Game/UI/Resources'
out = root / 'Builds/Validation/Online'
out.mkdir(parents=True, exist_ok=True)
settings = json.loads((resources / 'OnlineServices.json').read_text())
bundle = settings['gameCenterBundle'] or 'com.deege.ultravioletchrome'
google = {item['key']: item['id'] for item in settings['googleIds']}


def strings(path):
    return dict(row.split('\t', 1) for row in path.read_text().splitlines() if row.strip())


def entries(text):
    for key, value in text.items():
        if key.startswith('award.'):
            name, requirement = value.split('  —  ')
            yield key, name, requirement
    modes = {'campaign': text['records.ranked'], 'boss-rush': text['challenge.rush']}
    for key, title in text.items():
        if key.startswith('source.stage.'):
            modes[key.split('.', 2)[2]] = text['challenge.attack'] + ' · ' + title
    for mode, name in modes.items():
        for level in ['Easy', 'Normal', 'Hard']:
            yield 'score.' + mode + '.' + level.lower(), name + ' · ' + text['practice.' + level], ''


rows = list(entries(strings(resources / 'Localization/en.txt')))
keys = [row[0] for row in rows]
if len(set(keys)) != 76 or len(rows) != 76 or sum(k.startswith('award.') for k in keys) != 40:
    raise ValueError('Expected 40 achievements and 36 leaderboards')
with (out / 'PlatformIDs.csv').open('w', newline='', encoding='utf-8-sig') as stream:
    writer = csv.writer(stream)
    writer.writerow(['Game key', 'Name', 'Requirement', 'Steam API name', 'Game Center ID', 'Google ID', 'Rule'])
    for key, name, goal in rows:
        api = 'UC_' + key.replace('.', '_').replace('-', '_').upper()
        writer.writerow([key, name, goal, api, bundle + '.' + key.replace('-', '_'), google.get(key, ''),
                         'Standard' if goal else 'Integer, descending, keep best'])
with (out / 'StoreTranslations.csv').open('w', newline='', encoding='utf-8-sig') as stream:
    writer = csv.writer(stream)
    writer.writerow(['Game locale', 'Game key', 'Name', 'Requirement'])
    for path in sorted((resources / 'Localization').glob('*.txt')):
        localized = list(entries(strings(path)))
        if sorted(row[0] for row in localized) != sorted(keys):
            raise ValueError(path)
        for row in localized:
            writer.writerow([path.stem, *row])
settings['googleIds'] = [{'key': key, 'id': google.get(key, '')} for key in keys]
(out / 'OnlineServices.template.json').write_text(json.dumps(settings, indent=2) + '\n')
print('Generated configuration reference files in', out)
