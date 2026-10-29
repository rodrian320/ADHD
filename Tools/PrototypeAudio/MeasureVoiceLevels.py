import json
import re
import subprocess
from pathlib import Path
import imageio_ffmpeg

root = Path(__file__).resolve().parents[2]
folder = root / 'Tools/PrototypeAudio/RecordedVoices'
files = list((folder / 'raw').glob('*.wav')) + [root / ('Assets/Audio/TeacherRecordings/' + n + '.wav')
    for n in ['TeacherLecture', 'Teacher05', 'TeacherEnding']]
report = []
for path in files:
    result = subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), '-nostdin', '-hide_banner', '-i', str(path),
        '-af', 'loudnorm=I=-18:TP=-3:LRA=11:print_format=json', '-f', 'null', '-'], capture_output=True, text=True, check=True)
    data = json.loads(re.search(r'\{\s*"input_i".*?\}', result.stderr, re.S).group())
    report.append(dict(name=path.stem, path=str(path), **data))
    print(json.dumps(dict(name=path.stem, LUFS=data['input_i'], peak=data['input_tp'])), flush=True)
(folder / 'levels-before.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
