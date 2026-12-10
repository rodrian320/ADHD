"""Install the December Classroom takes with recorded subtitle boundaries.
Uses local FFmpeg, numpy, PyYAML. Source M4As and previous playback WAVs stay intact.
Outputs use the established -20 LUFS dialogue / -3 dBTP peak standard.
"""
from pathlib import Path
import sys,json,re,uuid,hashlib,shutil,wave,subprocess
import numpy as np
import yaml,imageio_ffmpeg
ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT/'Tools'))
from BalanceAudio import measure,run,wav_info
A=ROOT/'Assets';OUT=A/'Audio/Classroom/Recorded';DATA=Path(__file__).parent
WORK=ROOT/'.utmp/ClassroomReplacement20261209';BACKUP=WORK/'original';FF=imageio_ffmpeg.get_ffmpeg_exe()

def guid(p):
 meta=Path(str(p)+'.meta')
 if meta.exists():return re.search(r'^guid: (\w+)',meta.read_text(),re.M)[1]
 return uuid.uuid5(uuid.NAMESPACE_URL,'opentabs/'+p.relative_to(A).as_posix()).hex

def meta(p,folder=False):
 target=Path(str(p)+'.meta')
 if target.exists():return
 if folder:target.write_text('fileFormatVersion: 2\nguid: '+guid(p)+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
 else:
  template=(A/'Audio/Homework/Recorded/begin.wav.meta').read_text()
  target.write_text(re.sub(r'guid: \w+','guid: '+guid(p),template,count=1))

def backup(p):
 target=BACKUP/p.relative_to(ROOT);target.parent.mkdir(parents=True,exist_ok=True)
 if not target.exists():shutil.copy2(p,target)

def asset(p):
 text=p.read_text(encoding='utf-8');text=re.sub(r'^%.*\n|^--- !u!.*\n','',text,flags=re.M)
 return yaml.safe_load(text)['MonoBehaviour']

def normalize(raw,out,target=-20):
 info=wav_info(raw);before=measure(FF,raw)
 f=(f'loudnorm=I={target}:TP=-3:LRA=11:linear=true:measured_I={before["input_i"]}:'
    f'measured_TP={before["input_tp"]}:measured_LRA={before["input_lra"]}:'
    f'measured_thresh={before["input_thresh"]}:offset={before["target_offset"]},'
    f'aresample=44100,apad,atrim=end_sample={info["frames"]}')
 run(FF,['-y','-i',str(raw),'-af',f,'-ar','44100','-ac','1','-c:a','pcm_s16le',str(out)])
 after=measure(FF,out)
 for _ in range(3):
  delta=target-float(after['input_i'])
  if abs(delta)<=.5:break
  temp=out.with_suffix('.pass.wav');shutil.copyfile(out,temp)
  f=f'aresample=176400,volume={delta}dB,alimiter=limit=0.668344:attack=5:release=80:level=false:latency=true,aresample=44100,apad,atrim=end_sample={info["frames"]}'
  run(FF,['-y','-i',str(temp),'-af',f,'-ar','44100','-ac','1','-c:a','pcm_s16le',str(out)])
  temp.unlink();after=measure(FF,out)
 assert abs(float(after['input_i'])-target)<=1,(out,after)
 assert float(after['input_tp'])<=-2.85,(out,after)
 assert wav_info(out)['frames']==info['frames']
 return dict(beforeLUFS=float(before['input_i']),integratedLUFS=float(after['input_i']),truePeakDBTP=float(after['input_tp']))

def main():
 WORK.mkdir(parents=True,exist_ok=True);OUT.mkdir(exist_ok=True);meta(OUT,True)
 opening=A/'Resources/ClassroomOpeningMeeting.asset';conversation=A/'Resources/ClassroomConversationTwo.asset';scene=A/'Scenes/SharedSystems.unity'
 content=asset(conversation);opening_content=asset(opening)
 for p in [opening,conversation,scene,A/'Scenes/Classroom.unity',A/'Sequences/OpeningMeeting/OpeningMeeting_TEMP.playable']:backup(p)
 guids={guid(Path(str(p)[:-5])):Path(str(p)[:-5]) for p in (A/'Audio').rglob('*.wav.meta')}
 records=[];replacements={};decoded={}
 def clip(id,source,start,end,old=None,target=-20):
  path=A/'Audio/Classroom'/(source+'.m4a')
  if source not in decoded:
   decoded[source]=np.frombuffer(subprocess.run([FF,'-v','error','-i',str(path),'-f','f32le','-ar','44100','-ac','1','pipe:1'],capture_output=True,check=True).stdout,dtype='<f4')
  samples=decoded[source][round(start*44100):round(end*44100)].copy()
  assert len(samples)>0
  fade=min(220,len(samples)//2);samples[:fade]*=np.linspace(0,1,fade);samples[-fade:]*=np.linspace(1,0,fade)
  raw=WORK/(id+'.wav');out=WORK/(id+'.balanced.wav')
  with wave.open(str(raw),'wb') as w:w.setparams((1,2,44100,0,'NONE','not compressed'));w.writeframes((np.clip(samples,-1,1)*32767).astype('<i2').tobytes())
  levels=normalize(raw,out,target);dest=OUT/(id+'.wav')
  item=dict(id=id,source=path.relative_to(ROOT).as_posix(),start=start,end=end,path=dest.relative_to(ROOT).as_posix(),frames=len(samples),seconds=len(samples)/44100,sampleRate=44100,channels=1,sourceSha256=hashlib.sha256(path.read_bytes()).hexdigest(),sha256=hashlib.sha256(out.read_bytes()).hexdigest(),**levels)
  if old:item['replaces']=str(guids[old].relative_to(ROOT)).replace('\\','/');replacements[old]=guid(dest)
  records.append(item);return item
 # Fit the original opening slot by removing only trailing silence, not speech.
 old=opening_content['introduction'][1]['voice']['guid'];oldinfo=wav_info(guids[old]);opening_seconds=oldinfo['frames']/oldinfo['rate']
 clip('Opening_Aaron','AaronScene1',0,opening_seconds,old)
 thought_guids=re.findall(r'^    innerVoice: \{fileID: 8300000, guid: (\w+)',scene.read_text(),re.M)
 thoughts=[
  (0,2.78,"I forgot that was happening.\nI should sign up for that!",[0,1.7]),
  (.27,4.14,"My pen is out of ink.\nMaybe I should look for a different one inside my bag.",[0,2.09]),
  (0,4.3,"Oh shoot, I should've responded to my mom.\nI forgot about it this morning.",[0,3.02]),
  (0,2.25,"Wait, what are we supposed to be doing?",[0]),
  (0,4.45,"How is everything clear to them?\nI don't understand what's going on.",[0,2.38]),
  (.18,3.5,"Ah, it must be the weather.\nI need to get my flu shot soon.",[0,1.78]),
  (0,3.72,"Oh no, everyone's writing something.\nWhat are they writing?",[0,2.78]),
  (0,5.8,"The clock is going so slow.\nI feel like this class is taking so long.",[0,3.42]),
  (0,4.18,"The music is so loud,\nbut I really like that song!",[0,2.1]),
 ]
 assert len(thought_guids)==9
 for i,(start,end,text,starts) in enumerate(thoughts):
  item=clip('Thought%02d'%(i+1),'AaronScene2IT'+str(i+1),start,end,thought_guids[i]);item.update(text=text,sentenceStarts=starts)
 old_hum=re.search(r'hummingClip: \{fileID: 8300000, guid: (\w+)',scene.read_text())[1]
 clip('AaronSinging','AaronScene2IT9',4.18,9.15,old_hum,-24)
 intro=[(1,.9,2.22),(3,3.35,7.08),(5,8.38,9.70),(6,9.76,13.42),(8,15.15,17.66),(9,17.70,19.9),(11,20.88,22.48),(12,22.55,28.5653)]
 for index,start,end in intro:clip('Intro_%02d_Aaron'%(index+1),'AaronScene3',start,end,content['introduction'][index]['voice']['guid'])
 branches=[[(0,0,1.35),(2,2.6,4.45)],[(0,0,2.2),(2,3.32,6.1),(4,6.98,10.85)],[(0,0,2.45),(2,4.02,5.95),(4,7.24,10.18),(5,10.30,13.60),(7,14.98,17.94)],[(0,0,2.15),(2,2.98,4.05),(3,4.96,8.0),(5,9.76,10.95)]]
 for branch,lines in enumerate(branches):
  for index,start,end in lines:clip('Reply%d_%02d_Aaron'%(branch+1,index+1),'AaronScene4Reply'+str(branch+1),start,end,content['responses'][branch]['consequence'][index]['voice']['guid'])
 first=clip('Student1','Student1',0,2.72);second=clip('Student2','Student2',0,3.48)
 # Existing stimulus uses a single continuous source for the two classmates.
 parts=[]
 for item in [first,second]:
  with wave.open(str(WORK/(item['id']+'.balanced.wav')),'rb') as w:parts.append(w.readframes(w.getnframes()))
 gap=round(.3*44100);dest=OUT/'GameConversation.wav';stage=WORK/'GameConversation.balanced.wav'
 with wave.open(str(stage),'wb') as w:w.setparams((1,2,44100,0,'NONE','not compressed'));w.writeframes(parts[0]+b'\0\0'*gap+parts[1])
 levels=measure(FF,stage);frames=wav_info(stage)['frames'];old=guid(A/'Audio/RecordedVoices/GameConversation.wav');replacements[old]=guid(dest)
 records.append(dict(id='GameConversation',sources=[first['source'],second['source']],path=dest.relative_to(ROOT).as_posix(),frames=frames,seconds=frames/44100,sampleRate=44100,channels=1,integratedLUFS=float(levels['input_i']),truePeakDBTP=float(levels['input_tp']),sha256=hashlib.sha256(stage.read_bytes()).hexdigest()))
 # All audio is prepared and measured before replacing any existing reference.
 for item in records:
  dest=ROOT/item['path'];shutil.copyfile(WORK/(item['id']+'.balanced.wav'),dest);meta(dest)
 texts={p:p.read_text(encoding='utf-8') for p in [opening,conversation,scene,A/'Scenes/Classroom.unity',A/'Sequences/OpeningMeeting/OpeningMeeting_TEMP.playable']}
 for p,text in texts.items():
  for old,new in replacements.items():text=text.replace(old,new)
  texts[p]=text
 # Keep subtitles faithful to the new takes; unrelated teacher lines remain intact.
 texts[opening]=texts[opening].replace("I'm sorry, Mr. Jason. I was going to do it.","I'm sorry, Mr. Jason. I was gonna do it.")
 # Match a line by its new audio GUID to handle Unity's escaped/multiline strings.
 def replace_line_text(s,new_guid,value):
  pattern=r'(^[ ]+text: )(.*?)(\n[ ]+voice: \{fileID: 8300000, guid: '+new_guid+r', type: 3\})'
  # A line cannot span another voice field; use a bounded YAML text field.
  pattern=r'(^[ ]+text: )((?:(?!\n[ ]+voice:)[\s\S])*?)(\n[ ]+voice: \{fileID: 8300000, guid: '+new_guid+r', type: 3\})'
  result,n=re.subn(pattern,lambda m:m[1]+json.dumps(value)+m[3],s,count=1,flags=re.M);assert n==1,value
  return result
 for id,text in [('Intro_04_Aaron',"I don't know what you want me to say, man. I just didn't do it."),('Reply1_03_Aaron','Yeah. Yeah, okay.'),('Reply3_08_Aaron','Oh. Okay. I could probably do that.')]:
  texts[conversation]=replace_line_text(texts[conversation],guid(OUT/(id+'.wav')),text)
 text=texts[scene]
 for i,(start,end,words,starts) in enumerate(thoughts):
  g=guid(OUT/('Thought%02d.wav'%(i+1)))
  pattern=r'    innerThought: .*?\n    innerVoice: \{fileID: 8300000, guid: '+g+r', type: 3\}\n    hummingClip: ([^\n]+)\n    innerThoughtSentenceStarts:.*?(?=    beforeDialogue:)'
  def replace(m):
   return '    innerThought: '+json.dumps(words)+'\n    innerVoice: {fileID: 8300000, guid: '+g+', type: 3}\n    hummingClip: '+m[1]+'\n    innerThoughtSentenceStarts:\n'+''.join('    - '+str(x)+'\n' for x in starts)
  # Restrict to one distraction, so a preceding thought cannot be swallowed.
  pattern=pattern.replace('innerThought: .*?','innerThought: (?:(?!\n    innerVoice:).)*')
  text,n=re.subn(pattern,replace,text,count=1,flags=re.S);assert n==1,i
 text=text.replace('text: Yo bro, are you still signing up for the game this Friday?','text: Yo bro, are you signing up for the game this Friday?')
 text=text.replace("text: Uh, yeah! And there's still spots. You should join us.",'text: Oh yeah, there are still spots. You should join us.')
 text=text.replace('endSeconds: 3.2426531','endSeconds: '+str(first['seconds']))
 text=text.replace('startSeconds: 3.542653','startSeconds: '+str(first['seconds']+.3))
 text=text.replace('endSeconds: 7.681338','endSeconds: '+str(frames/44100))
 texts[scene]=text
 for p,text in texts.items():p.write_text(text,encoding='utf-8')
 report=dict(sourceCount=17,spokenLines=34,clips=records,voiceTargetLUFS=-20,truePeakCeilingDBTP=-3,backup=BACKUP.relative_to(ROOT).as_posix(),notes=['Opening take retains the exact original audio slot; only trailing silence removed, animation and Timeline timing unchanged.','Thought phrases and classmate stimulus subtitle boundaries follow the new recordings.','Singing replaces the old humming clip at -24 LUFS.','Original recordings and old playback WAVs remain untouched.'])
 (DATA/'Installation.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
 print('Installed',len(records),'playback WAVs from 17 recordings; 34 spoken lines plus singing.')

if __name__=='__main__':main()
