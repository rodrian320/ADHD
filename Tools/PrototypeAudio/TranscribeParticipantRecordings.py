import json
import sys
from pathlib import Path
from faster_whisper import WhisperModel
root = Path(__file__).resolve().parents[2]
folder = root / 'Tools/PrototypeAudio/RecordedVoices'
model_name = sys.argv[1] if len(sys.argv) > 1 else 'base.en'
model = WhisperModel(model_name, device='cpu', compute_type='int8', cpu_threads=4,
                     download_root=str(root / 'Tools/PrototypeAudio/.asr-models'))
report = []
for source in json.loads((folder / 'sources.json').read_text(encoding='utf-8')):
    segments, _ = model.transcribe(str(folder / 'raw' / (source['name'] + '.wav')), language='en', beam_size=5, word_timestamps=True)
    entry = dict(source, segments=[dict(start=s.start, end=s.end, text=s.text,
        words=[dict(start=w.start, end=w.end, word=w.word) for w in s.words]) for s in segments])
    report.append(entry)
    (folder / ('transcription-' + model_name + '.json')).write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding='utf-8')
    print(json.dumps(dict(name=entry['name'], seconds=entry['seconds'], text=' '.join(s['text'].strip() for s in entry['segments']))), flush=True)
