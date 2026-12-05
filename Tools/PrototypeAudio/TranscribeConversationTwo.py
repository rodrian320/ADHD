"""Inspect the supplied dialogue locally, including word timestamps."""
import json
from pathlib import Path
from faster_whisper import WhisperModel

root = Path(__file__).resolve().parents[2]
out = root / 'Tools/PrototypeAudio/ConversationTwo'
out.mkdir(exist_ok=True)
model = WhisperModel('small.en', device='cpu', compute_type='int8', cpu_threads=8,
    download_root=str(root / 'Tools/PrototypeAudio/.asr-models'), local_files_only=True)
for source in sorted((root / 'Assets/Audio/Conversation2').glob('*.mp3')):
    segments, info = model.transcribe(str(source), language='en', beam_size=5, word_timestamps=True)
    data = dict(source=source.name, duration=info.duration, segments=[dict(start=s.start, end=s.end,
        text=s.text, words=[dict(start=w.start, end=w.end, word=w.word) for w in s.words]) for s in segments])
    (out / (source.stem + '.json')).write_text(json.dumps(data, indent=2), encoding='utf-8')
    print(json.dumps(data), flush=True)
