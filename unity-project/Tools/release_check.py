"""3.1.1 offline resource checks. Python 3 standard library, no Unity installation."""
from pathlib import Path
import collections
import csv
import json
import re

project = Path(__file__).resolve().parents[1]
assets = project / 'Assets/_Project'
root = assets / 'Resources/Undertow'
steam = project.parent / 'docs/steam'

def check(condition, message):
    if not condition:
        raise ValueError(message)

def table(path):
    entries = {}
    for line in path.read_text(encoding='utf-8-sig').splitlines():
        if not line.strip() or line.lstrip().startswith('#') or '=' not in line:
            continue
        key, val = map(str.strip, line.split('=',1))
        check(key not in entries, f'Duplicate {path.name} {key}')
        entries[key] = val
    return entries

json.loads((project/'Packages/manifest.json').read_text(encoding='utf-8-sig'))
assemblies = list((project/'Assets').rglob('*.asmdef'))
for doc in assemblies:
    definition = json.loads(doc.read_text(encoding='utf-8-sig'))
    refs = list(definition.get('references', []))
    # Unity injects the test runner when the legacy TestAssemblies option is set.
    if 'TestAssemblies' in definition.get('optionalUnityReferences', []):
        refs.append('UnityEngine.TestRunner')
    duplicates = [name for name, count in collections.Counter(refs).items() if count > 1]
    check(not duplicates, f'{doc.name} duplicate references: {duplicates}')
print(len(assemblies), 'assembly reference lists checked')
scenes = (project/'ProjectSettings/EditorBuildSettings.asset').read_text()
pairs = re.findall(r'enabled: 1\s+path: (.*)\s+guid: (\w+)',scenes)
check(len(pairs)==6,'Expected six enabled scenes')
for path, guid in pairs:
    check((project/path).exists() and 'guid: '+guid in (project/(path+'.meta')).read_text(), path)
print(len(pairs),'scene paths and GUIDs verified')

files = [p for p in root.rglob('*') if p.is_file() and p.suffix != '.meta']
counts = collections.Counter(str(p.relative_to(root).with_suffix('')).lower() for p in files)
for name, count in counts.items():
    check(count==1, 'Ambiguous resource '+name)
for p in files:
    check(p.stat().st_size>0, 'Empty '+p.name)
    if p.suffix in ('.bytes','.png','.jpg','.ogg'):
        with p.open('rb') as stream:
            check(not stream.read(64).startswith(b'version https://git-lfs'), 'Missing large file '+str(p))
print(len(files),'unique resource paths')
names = {p.name.split('.')[0] for p in (root/'Models').glob('*.glb.bytes')}
check(len(names)>=112, 'Model count')
mats = (assets/'Scripts/Runtime/World/MatLib.cs').read_text()
keys = {a or b for a,b in re.findall(r'Tex = "([^"]+)"|D\("[^"]+", "([^"]+)"',mats)}
for key in keys:
    check(counts['textures/'+key+'_a']==1, 'Texture '+key)
print(len(names),'models and',len(keys),'material texture groups')
clips = [s.strip() for s in (root/'audio_index.txt').read_text().splitlines() if s.strip() and not s.startswith('#')]
for item in clips:
    check((root/'Audio'/(item+'.ogg')).exists(),'Audio '+item)
print(len(clips),'audio preloads')

langs = {p.stem:table(p) for p in (root/'Loc').glob('*.txt')}
check(len(langs)==10,'Expected ten languages')
for lang, entries in langs.items():
    missing = set(langs['en'])-set(entries)
    check(not missing, f'{lang} missing {sorted(missing)}')
print(len(langs),'locales,',len(langs['en']),'English keys')
with (steam/'achievement_localization.csv').open(encoding='utf-8-sig') as f:
    records=list(csv.DictReader(f))
check(len({row['api_name'] for row in records})==len(records)==37, 'Achievement count')
for row in records:
    for status in ('unlocked','locked'):
        p=steam/'achievements'/row[status]
        check(p.is_file() and p.read_bytes()==(root/'UI/Achievements'/p.name).read_bytes(),str(p))
    check(all(v.strip() for v in row.values()),row['api_name'])
print(len(records),'achievement rows, locked and unlocked icons matched')
setup = (assets/'Scripts/Editor/UndertowProjectSetup.cs').read_text()
check([p for p,_ in pairs] == re.findall(r'"(Assets/_Project/Scenes/[^"]+\.unity)"', setup),
      'Build scene order differs from setup')
hdrp = assets/'Settings/HDRP/UndertowHDRPAsset_PC_Ultra.asset'
guid = re.search(r'guid: (\w+)', Path(str(hdrp)+'.meta').read_text()).group(1)
check(hdrp.is_file() and guid in (project/'ProjectSettings/GraphicsSettings.asset').read_text(),
      'HDRP asset binding')
print('HDRP reference and startup scene order match')
