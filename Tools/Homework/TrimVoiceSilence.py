"""Remove TTS file padding, retaining 60 ms margins and Mom's knock lead-in."""
from pathlib import Path
from array import array
import json, wave
ROOT=Path(__file__).resolve().parents[2]
for manifest, folder in [('VoiceManifest.json',''),('ConversationVoiceManifest.json','Conversation')]:
    for line in json.loads((ROOT/'Tools/Homework'/manifest).read_text()):
        path=ROOT/'Assets/Audio/Prototype/Homework'/folder/(line['id']+'.wav')
        with wave.open(str(path),'rb') as f:
            params=f.getparams(); samples=array('h',f.readframes(f.getnframes()))
        assert params.nchannels==1 and params.sampwidth==2
        active=[i for i,v in enumerate(samples) if abs(v)>100]
        if not active: continue
        margin=int(params.framerate*.06)
        lead=int(params.framerate*1) if line['id']=='mom' else margin
        samples=samples[max(0,active[0]-lead):min(len(samples),active[-1]+margin+1)]
        with wave.open(str(path),'wb') as f:
            f.setparams(params);f.writeframes(samples.tobytes())
print('Trimmed leading/trailing TTS padding; retained Mom knock lead-in.')
