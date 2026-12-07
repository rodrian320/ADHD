"""Install the supplied Homework takes, keeping the original MP3s and TTS assets.

Requires Python 3.10+, numpy, imageio-ffmpeg. Cuts were checked against word
timestamps and quiet boundaries. Run from any directory; no speech service used.
"""
from pathlib import Path
import hashlib, json, math, re, subprocess, uuid, wave
import numpy as np
import imageio_ffmpeg

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / 'Assets'
OUT = ASSETS / 'Audio/Homework/Recorded'
DATA = ROOT / 'Tools/Homework/RecordedVoices'
FFMPEG = imageio_ffmpeg.get_ffmpeg_exe()

# Boundary times are in the supplied MP3s, in seconds. No time stretching.
TAKES = [
 ('HomeworkScene1', ['opening_teacher_1','opening_aaron','opening_teacher_2','opening_teacher_3'], [0,6.0,12.55,15.65,18.129]),
 ('HomeworkScene2Aaron', ['begin','phone','missed_step','outside','pizza_thought','television','time_jump','english','answer_mom','doubt','ending'], [0,4.05,8.9,13.4,18.7,23.1,27.65,32.35,39.75,42.0,44.15,46.83756]),
 ('HomeworkScene2Lecture', ['intro','goal','example','subtract','result','divide','check','pizza','pizza_equation','pizza_result','example_two','add_result','divide_two','check_two','recap','practice'], [0,9.3,18.75,31.48,37.15,40.55,49.65,62.3,76.05,87.1,93.4,105.15,108.1,112.8,120.75,132.5,137.40406]),
 ('HomeworkScene2Mother', ['mom'], [0,3.866125]),
 ('HomeworkScene3', ['return_teacher','return_aaron'], [0,2.8,6.609]),
 ('HomeworkScene4R1', ['work_together_teacher','work_together_reply','work_together_thought'], [0,5.98,10.65,13.47919]),
 ('HomeworkScene4R2', ['manage_time_teacher','manage_time_reply','manage_time_thought'], [0,4.6,7.1,11.07594]),
 ('HomeworkScene4R3', ['reassure_teacher','reassure_reply','reassure_thought'], [0,4.1,5.75,10.84081]),
 ('HomeworkScene4R4', ['consequence_teacher','consequence_reply','consequence_thought'], [0,3.65,5.7,8.43756]),
]

def guid(path):
    meta = Path(str(path)+'.meta')
    if meta.exists():
        return re.search(r'^guid: (\w+)',meta.read_text(),re.M)[1]
    return uuid.uuid5(uuid.NAMESPACE_URL,'opentabs/'+path.relative_to(ASSETS).as_posix()).hex

def folder(path):
    path.mkdir(exist_ok=True)
    meta=Path(str(path)+'.meta')
    if not meta.exists():
        meta.write_text(f'fileFormatVersion: 2\nguid: {guid(path)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')

def write_wav(path, samples):
    with wave.open(str(path),'wb') as f:
        f.setparams((1,2,44100,0,'NONE','not compressed'))
        f.writeframes((np.clip(samples,-1,1)*32767).astype('<i2').tobytes())
    meta=Path(str(path)+'.meta')
    if not meta.exists():
        template=(ASSETS/'Audio/Prototype/Homework/intro.wav.meta').read_text()
        meta.write_text(re.sub(r'guid: \w+', 'guid: '+guid(path),template,count=1))

def ref(path):
    return '{fileID: 8300000, guid: '+guid(path)+', type: 3}'

def main():
    folder(ASSETS/'Audio/Homework'); folder(OUT)
    records={}
    for name,ids,cuts in TAKES:
        source=ASSETS/'Audio/Homework'/(name+'.mp3')
        assert source.exists(), source
        # Give source MP3s stable metadata too, without changing source bytes.
        meta=Path(str(source)+'.meta')
        if not meta.exists():
            template=(ASSETS/'Audio/Prototype/Homework/intro.wav.meta').read_text()
            meta.write_text(re.sub(r'guid: \w+', 'guid: '+guid(source),template,count=1))
        raw=subprocess.run([FFMPEG,'-v','error','-i',str(source),'-f','f32le','-ac','1','-ar','44100','pipe:1'],capture_output=True,check=True).stdout
        audio=np.frombuffer(raw,dtype='<f4')
        for i,id in enumerate(ids):
            clip=audio[round(cuts[i]*44100):round(cuts[i+1]*44100)].copy()
            assert len(clip)>0
            rms=float(np.sqrt(np.mean(clip**2))); peak=float(np.max(np.abs(clip)))
            gain=min(10**(-23/20)/max(rms,1e-6),.89/max(peak,1e-6),3)
            clip*=gain
            fade=min(220,len(clip)//2)
            clip[:fade]*=np.linspace(0,1,fade); clip[-fade:]*=np.linspace(1,0,fade)
            path=OUT/(id+'.wav'); write_wav(path,clip)
            records[id]=dict(source=source.relative_to(ROOT).as_posix(),start=cuts[i],end=cuts[i+1],path=path.relative_to(ROOT).as_posix(),seconds=len(clip)/44100,gainDb=round(20*math.log10(gain),2),sha256=hashlib.sha256(path.read_bytes()).hexdigest())

    # Reuse the real teacher's last question for the existing fading memory echo.
    raw=subprocess.run([FFMPEG,'-v','error','-i',str(ASSETS/'Audio/Homework/HomeworkScene1.mp3'),'-ss','17.16','-f','f32le','-ac','1','-ar','44100','pipe:1'],capture_output=True,check=True).stdout
    dry=np.frombuffer(raw,dtype='<f4'); echo=np.zeros(len(dry)+round(.6*44100),dtype=np.float32)
    for delay,gain in [(0,.42),(.22,.24),(.44,.12)]:
        start=round(delay*44100); echo[start:start+len(dry)]+=dry*gain
    echo*=np.minimum(1,np.arange(len(echo))/(44100*.05))*np.linspace(1,0,len(echo))**.65
    echo_path=OUT/'MemoryEcho.wav'; write_wav(echo_path,echo)
    records['memory_echo']=dict(source='Assets/Audio/Homework/HomeworkScene1.mp3',start=17.16,end=18.129,path=echo_path.relative_to(ROOT).as_posix(),seconds=len(echo)/44100,sha256=hashlib.sha256(echo_path.read_bytes()).hexdigest())

    # Replace only exact audio references; preserve all other serialized fields.
    replacements={}
    conv_ids={x['id'] for x in json.loads((ROOT/'Tools/Homework/ConversationVoiceManifest.json').read_text())}
    for id,r in records.items():
        old=ASSETS/'Audio/Prototype/Homework'
        old=old/'Conversation'/(id+'.wav') if id in conv_ids else old/(id+'.wav')
        if id=='memory_echo': old=ASSETS/'Audio/Prototype/Homework/Conversation/MemoryEcho_TEMP.wav'
        replacements[guid(old)]=guid(ROOT/r['path'])
    for name in ['Resources/Homework/HomeworkOpening.asset','Resources/Homework/HomeworkDecision.asset','Resources/Homework/HomeworkLesson.asset','Scenes/SharedSystems.unity']:
        path=ASSETS/name; text=path.read_text(encoding='utf-8')
        for old,new in replacements.items(): text=text.replace(old,new)
        path.write_text(text,encoding='utf-8')

    lesson_path=ROOT/'Tools/Homework/LessonSource.json'
    lesson=json.loads(lesson_path.read_text())
    def seconds(id): return math.ceil(records[id]['seconds']*1000)/1000+.02
    at=seconds('begin')+.15
    for cue in lesson['course']:
        cue['at']=round(at,3); cue['duration']=round(seconds(cue['id']),3)
        at+=cue['duration']
    course={x['id']:x for x in lesson['course']}
    desired={'begin':0,'phone':course['subtract']['at']-.4,'missed_step':course['result']['at']+.4,'outside':course['divide']['at']+2,
             'pizza_thought':course['pizza']['at']+6,'television':course['example_two']['at']+1,'time_jump':course['divide_two']['at']+1,
             'ending':at}
    previous=-.15
    for cue in lesson['events']:
        id=cue['id']; cue['at']=round(max(desired.get(id,previous+.15),previous+.15),3)
        # The door knock precedes Mom's words, as in the previous placeholder.
        if id=='mom': cue['voiceDelay']=.65; cue['text']="Aaron, honey, are you getting your homework done?"
        cue['duration']=round(seconds(id)+cue.get('voiceDelay',0),3)
        previous=cue['at']+cue['duration']
    lesson['duration']=round(max(at,previous)+.2,3)
    path=ASSETS/'Resources/Homework/HomeworkLesson.asset'; text=path.read_text()
    text=re.sub(r'^  duration: .*$',f"  duration: {lesson['duration']}",text,count=1,flags=re.M)
    for cue in lesson['course']+lesson['events']:
        pattern=r'(^  - id: '+re.escape(cue['id'])+r'\n)(.*?)(?=^  - id: |^  events:|\Z)'
        def update(m):
            body=m[2]
            for field in ['at','duration','voiceDelay']:
                if field in cue: body=re.sub(r'^    '+field+r': .*$',f'    {field}: {cue[field]}',body,flags=re.M)
            if cue['id']=='mom': body=body.replace('text: Are you getting your homework done?', 'text: '+cue['text'])
            return m[1]+body
        text,n=re.subn(pattern,update,text,flags=re.M|re.S); assert n==1,cue['id']
    path.write_text(text,encoding='utf-8')
    lesson_path.write_text(json.dumps(lesson,indent=2),encoding='utf-8')
    voices=ROOT/'Tools/Homework/VoiceManifest.json'; data=json.loads(voices.read_text())
    for line in data:
        if line['id']=='mom': line['text']="Aaron, honey, are you getting your homework done?"
    voices.write_text(json.dumps(data,indent=2),encoding='utf-8')
    # Keep recording provenance separate from the original placeholder manifests.
    DATA.mkdir(exist_ok=True)
    (DATA/'mapping.json').write_text(json.dumps({'clips':records,'missingVoiceIds':[], 'note':'46 spoken cues plus a derived teacher memory echo. Source MP3s and unused TTS retained.'},indent=2),encoding='utf-8')
    manifest_path=ROOT/'Tools/Homework/AssetManifest.json'; manifest=json.loads(manifest_path.read_text())
    for item in manifest['assets']:
        id=item['id'].removeprefix('homework.voice.')
        if item['id']=='homework.memory_echo': id='memory_echo'
        if id not in records: continue
        r=records[id]; item.update(path=r['path'],status='USER_SUPPLIED',source=r['source'],sha256=r['sha256'],seconds=round(r['seconds'],3),sampleRate=44100,channels=1)
        item['replacement']='Installed supplied recording; cuts and gain documented in RecordedVoices/mapping.json.'
        if id=='mom': item['text']="Aaron, honey, are you getting your homework done?"
    manifest['notes']=[n.replace('Formal animation, voice recordings and headset acceptance remain pending.','Formal animation and headset acceptance remain pending. All 46 Homework voice cues now use supplied recordings; memory echo derives from the teacher take.') for n in manifest['notes']]
    manifest_path.write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf-8')
    print(f'Installed {len(records)} clips. Lesson duration: {lesson["duration"]} seconds.')

if __name__=='__main__': main()
