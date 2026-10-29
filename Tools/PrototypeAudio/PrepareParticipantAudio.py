"""Normalize working copies only. Keep timing and originals intact for subtitles and lecture cues."""
import json
import re
import subprocess
import wave
from pathlib import Path
import imageio_ffmpeg

root = Path(__file__).resolve().parents[2]
folder = root / 'Tools/PrototypeAudio/RecordedVoices'
output = root / 'Assets/Audio/RecordedVoices'
output.mkdir(parents=True, exist_ok=True)
mapping = json.loads((folder / 'mapping.json').read_text(encoding='utf-8'))
files = [(folder/'raw'/(item['source']+'.wav'), item['asset']) for item in mapping['thoughts']]
files += [(folder/'raw'/(item['source']+'.wav'), item['source']) for item in mapping['students']]
files += [(root/'Assets/Audio/TeacherRecordings'/(source+'.wav'), name) for source, name in
          [('TeacherLecture','TeacherLecture'),('Teacher05','TeacherQuestion'),('TeacherEnding','TeacherEnding')]]
files += [(root/'Assets/Audio/Sequence8/InnerHumming.wav', 'InnerHumming')]
ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
settings = 'I={}:TP={}:LRA=11'.format(mapping['loudnessLUFS'], mapping['truePeakDB'])
report = []
for source, name in files:
    probe = subprocess.run([ffmpeg,'-nostdin','-hide_banner','-i',str(source),'-af',
        'loudnorm='+settings+':print_format=json','-f','null','-'], capture_output=True,text=True,check=True)
    data = json.loads(re.search(r'\{\s*"input_i".*?\}',probe.stderr,re.S).group())
    measured = ':'.join(k+'='+data[v] for k,v in [('measured_I','input_i'),('measured_TP','input_tp'),
        ('measured_LRA','input_lra'),('measured_thresh','input_thresh'),('offset','target_offset')])
    with wave.open(str(source),'rb') as wav:
        frames, rate = wav.getnframes(), wav.getframerate()
    target = output/(name+'.wav')
    filters = 'loudnorm='+settings+':'+measured+':linear=true:print_format=json,aresample=44100,apad=whole_len='+str(frames)+',atrim=end_sample='+str(frames)
    result = subprocess.run([ffmpeg,'-nostdin','-hide_banner','-y','-i',str(source),'-af',filters,
        '-ac','1','-ar','44100','-c:a','pcm_s16le',str(target)], capture_output=True,text=True,check=True)
    actual = json.loads(re.search(r'\{\s*"input_i".*?\}',result.stderr,re.S).group())
    with wave.open(str(target),'rb') as wav:
        assert wav.getnframes() == frames and wav.getframerate() == rate, name+' changed duration'
    report.append(dict(asset=name, source=str(source), seconds=frames/rate, beforeLUFS=data['input_i'],
        afterLUFS=actual['output_i'], afterPeakDB=actual['output_tp']))
    print(json.dumps(report[-1]),flush=True)
with wave.open(str(output/'GameConversation.wav'),'wb') as conversation:
    conversation.setparams((1,2,44100,0,'NONE','not compressed'))
    for number in [1,2]:
        with wave.open(str(output/f'Student{number}.wav'),'rb') as part:
            conversation.writeframes(part.readframes(part.getnframes()))
        if number==1: conversation.writeframes(b'\0\0'*round(mapping['conversationGap']*44100))
(folder/'levels-after.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
