"""Local transcription for checking source content; does not send recordings to a service."""
import json
from pathlib import Path
from faster_whisper import WhisperModel

root = Path(__file__).resolve().parents[2]
model = WhisperModel('base.en', device='cpu', compute_type='int8', cpu_threads=4,
                     download_root=str(root / 'Tools/PrototypeAudio/.asr-models'))
report = []
for number in [10, 9, 1, 2, 3, 4, 5, 6, 7, 8]:
    source = root / f'Assets/Audio/TeacherRecordings/Teacher{number:02d}.wav'
    segments, info = model.transcribe(str(source), language='en', beam_size=5)
    entry = {'number': number, 'segments': [dict(start=s.start, end=s.end, text=s.text) for s in segments]}
    report.append(entry)
    (root / 'Tools/PrototypeAudio/teacher-transcription.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
    print(json.dumps(entry), flush=True)
