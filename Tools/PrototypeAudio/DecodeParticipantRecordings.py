import json
import pathlib
import subprocess
import wave
import imageio_ffmpeg

root = pathlib.Path(__file__).resolve().parents[2]
source = pathlib.Path(r'E:\a_CDM\520 Project1\homework\Audio')
out = root / 'Tools/PrototypeAudio/RecordedVoices/raw'
out.mkdir(parents=True, exist_ok=True)
files = [(f'Student{i}', next(source.glob(f'Student {i}_*.m4a'))) for i in range(1, 4)]
folder = source / 'Emily_Carr_University_of_Art_+_Design_2'
files += [(f'ThoughtSource{i:02d}', folder / f'Emily Carr University of Art + Design {i}.m4a') for i in range(2, 11)]
report = []
for name, path in files:
    target = out / (name + '.wav')
    subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), '-nostdin', '-hide_banner', '-loglevel', 'error', '-y',
                    '-i', str(path), '-vn', '-ac', '1', '-ar', '44100', '-c:a', 'pcm_s16le', str(target)], check=True)
    with wave.open(str(target), 'rb') as audio:
        report.append(dict(name=name, source=str(path), seconds=audio.getnframes()/audio.getframerate()))
(out.parent / 'sources.json').write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding='utf-8')
print(json.dumps(report, ensure_ascii=False))
