"""Decode the supplied teacher recordings locally; leave original M4A files untouched."""
import json
import pathlib
import subprocess
import wave
import imageio_ffmpeg

ROOT = pathlib.Path(__file__).resolve().parents[2]
SOURCE = pathlib.Path(r'E:\a_CDM\520 Project1\homework\USER_TEST_2_-_Teacher_Audio_Recordings')
OUTPUT = ROOT / 'Assets/Audio/TeacherRecordings'
OUTPUT.mkdir(parents=True, exist_ok=True)
ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
report = []
for number in range(1, 11):
    filename = 'Emily Carr University of Art + Design' + (f' {number}' if number > 1 else '') + '.m4a'
    target = OUTPUT / f'Teacher{number:02d}.wav'
    subprocess.run([ffmpeg, '-nostdin', '-hide_banner', '-loglevel', 'error', '-y', '-i', str(SOURCE / filename),
                    '-vn', '-ac', '1', '-ar', '44100', '-c:a', 'pcm_s16le', str(target)], check=True)
    with wave.open(str(target), 'rb') as audio:
        report.append({'number': number, 'source': filename, 'asset': target.name,
                       'seconds': audio.getnframes() / audio.getframerate()})
with (ROOT / 'Tools/PrototypeAudio/teacher-recordings-report.json').open('w', encoding='utf-8') as f:
    json.dump(report, f, ensure_ascii=False, indent=2)
print(json.dumps(report, ensure_ascii=False))

# Recording 10 has a sentence break from 17.68 to 18.32 seconds (local ASR word timings).
# Preserve every sample once: its first 18 seconds finish the lecture, the rest is the closing dialogue.
order = [1, 2, 3, 4, 6, 7, 8, 9, 10]
timeline = []
frames = 0
with wave.open(str(OUTPUT / 'TeacherLecture.wav'), 'wb') as combined:
    combined.setparams((1, 2, 44100, 0, 'NONE', 'not compressed'))
    for number in order:
        with wave.open(str(OUTPUT / f'Teacher{number:02d}.wav'), 'rb') as part:
            count = 18 * 44100 if number == 10 else part.getnframes()
            timeline.append({'number': number, 'start': frames / 44100, 'duration': count / 44100})
            combined.writeframes(part.readframes(count))
            frames += count
            if number == 10:
                with wave.open(str(OUTPUT / 'TeacherEnding.wav'), 'wb') as ending:
                    ending.setparams((1, 2, 44100, 0, 'NONE', 'not compressed'))
                    ending.writeframes(part.readframes(part.getnframes() - count))
(ROOT / 'Tools/PrototypeAudio/teacher-lecture-timeline.json').write_text(
    json.dumps({'segments': timeline, 'length': frames / 44100, 'endingSplitSeconds': 18}, indent=2), encoding='utf-8')
print(json.dumps({'lectureSeconds': frames / 44100, 'order': order}))
