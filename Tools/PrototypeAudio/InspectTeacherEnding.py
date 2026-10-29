import json
from pathlib import Path
from faster_whisper import WhisperModel
root = Path(__file__).resolve().parents[2]
model = WhisperModel('base.en', device='cpu', compute_type='int8', cpu_threads=4,
                     download_root=str(root / 'Tools/PrototypeAudio/.asr-models'))
segments, _ = model.transcribe(str(root / 'Assets/Audio/TeacherRecordings/Teacher10.wav'),
                               language='en', beam_size=5, word_timestamps=True)
words = [dict(start=w.start, end=w.end, word=w.word) for s in segments for w in s.words]
(root / 'Tools/PrototypeAudio/teacher-ending-words.json').write_text(json.dumps(words, indent=2), encoding='utf-8')
print(json.dumps(words))
