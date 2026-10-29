"""Import the supplied humming, passing-car music and sneeze, keeping originals intact."""
import json
import re
import subprocess
import wave
import sys
from pathlib import Path
import imageio_ffmpeg

root = Path(__file__).resolve().parents[2]
source = Path(r'E:\a_CDM\520 Project1\homework\Audio')
work = root/'Tools/PrototypeAudio/SuppliedEffects'
output = root/'Assets/Audio/SuppliedEffects'
work.mkdir(parents=True, exist_ok=True)
output.mkdir(parents=True, exist_ok=True)
ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
selected = sys.argv[1] if len(sys.argv) > 1 else None
report_path = work/'report.json'
report = json.loads(report_path.read_text(encoding='utf-8')) if selected and report_path.exists() else []
for filename, name, loudness in [('Emily Carr University of Art + Design 11.m4a','InnerHumming',-18),
    ('cardriveby.mp3','CarMusic',-18),('SNEEZE - Sound Effect.mp3','Sneeze',-20)]:
    if selected and name != selected:
        continue
    raw = work/(name+'-raw.wav')
    subprocess.run([ffmpeg,'-nostdin','-hide_banner','-loglevel','error','-y','-i',str(source/filename),
        '-ac','1','-ar','44100','-c:a','pcm_s16le',str(raw)], check=True)
    with wave.open(str(raw),'rb') as wav: frames=wav.getnframes()
    settings=f'I={loudness}:TP=-6:LRA=11'
    probe=subprocess.run([ffmpeg,'-nostdin','-hide_banner','-i',str(raw),'-af','loudnorm='+settings+':print_format=json',
        '-f','null','-'],capture_output=True,text=True,check=True)
    levels=json.loads(re.search(r'\{\s*"input_i".*?\}',probe.stderr,re.S).group())
    measured=':'.join(k+'='+levels[v] for k,v in [('measured_I','input_i'),('measured_TP','input_tp'),
        ('measured_LRA','input_lra'),('measured_thresh','input_thresh'),('offset','target_offset')])
    filters=f'loudnorm={settings}:{measured}:linear=true:print_format=json,aresample=44100,apad=whole_len={frames},atrim=end_sample={frames}'
    result=subprocess.run([ffmpeg,'-nostdin','-hide_banner','-y','-i',str(raw),'-af',filters,'-ac','1','-ar','44100',
        '-c:a','pcm_s16le',str(output/(name+'.wav'))],capture_output=True,text=True,check=True)
    after=json.loads(re.search(r'\{\s*"input_i".*?\}',result.stderr,re.S).group())
    with wave.open(str(output/(name+'.wav')),'rb') as wav: assert wav.getnframes()==frames
    entry=dict(source=str(source/filename),asset=name,seconds=frames/44100,beforeLUFS=levels['input_i'],
        afterLUFS=after['output_i'],peakDB=after['output_tp'])
    report = [item for item in report if item['asset'] != name]
    report.append(entry); print(json.dumps(entry),flush=True)
(work/'report.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
