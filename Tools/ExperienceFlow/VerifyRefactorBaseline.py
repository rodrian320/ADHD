"""Development verification against the pre-refactor archive; does not modify project assets."""
from pathlib import Path
import re
import zipfile

project = Path(__file__).resolve().parents[2]
output = project / 'Builds/Verification/CodeMaintenance'
archive = zipfile.ZipFile(str(output / 'BeforeRefactor.zip'))
old = archive.read('ClassroomPrototype.unity').decode('utf-8-sig')
new = (project / 'Assets/Scenes/ClassroomPrototype.unity').read_text(encoding='utf-8-sig')

def blocks(text):
    parts = re.split(r'(?m)(?=^--- !u!)', text)
    return {(m.group(1), m.group(2)): part for part in parts
            for m in [re.match(r'--- !u!(\d+) &(-?\d+)', part)] if m}

before, after = blocks(old), blocks(new)
checks = []
for kind, label in [('1', 'GameObjects'), ('4', 'Transforms'), ('20', 'Cameras'), ('82', 'AudioSources')]:
    keys = [key for key in before if key[0] == kind]
    assert all(key in after and before[key] == after[key] for key in keys), label + ' changed'
    checks.append('{} unchanged: {}'.format(label, len(keys)))
pattern = r'(?ms)^  distractions:.*?(?=^  recoverySeconds:)'
assert re.search(pattern, old).group(0) == re.search(pattern, new).group(0), 'Distraction content/timing/audio bindings changed'
checks.append('All distraction data, cue gates, text and sound bindings unchanged')
for name in archive.namelist():
    normalized = name.replace('\\', '/')
    if normalized.startswith('Scripts/') and normalized.endswith('.meta'):
        target = project / 'Assets' / normalized
        assert target.exists() and target.read_bytes() == archive.read(name), 'Existing script GUID changed: ' + normalized
checks.append('All existing script GUIDs retained')
report = 'PASS\n' + '\n'.join(checks)
(output / 'Baseline.txt').write_text(report, encoding='utf-8')
print(report)
