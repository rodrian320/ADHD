"""Inventory replaceable Homework assets without modifying Unity content."""
import hashlib
import json
from pathlib import Path
import wave

ROOT = Path(__file__).resolve().parents[2]
entries = []

def add(id, relative, source, replacement, **extra):
    path = ROOT / relative
    assert path.is_file(), f'Missing asset: {relative}'
    item = dict(id=id, path=relative, status='TEMP', source=source,
                replacement=replacement, sha256=hashlib.sha256(path.read_bytes()).hexdigest(), **extra)
    if path.suffix == '.wav':
        with wave.open(str(path),'rb') as clip:
            item.update(seconds=round(clip.getnframes()/clip.getframerate(),3),sampleRate=clip.getframerate(),channels=clip.getnchannels())
    entries.append(item)

for file, folder, script in [
    ('VoiceManifest.json','Assets/Audio/Prototype/Homework','SynthesizeHomework.ps1'),
    ('ConversationVoiceManifest.json','Assets/Audio/Prototype/Homework/Conversation','SynthesizeConversation.ps1')]:
    for line in json.loads((ROOT/'Tools/Homework'/file).read_text(encoding='utf-8')):
        add('homework.voice.'+line['id'],folder+'/'+line['id']+'.wav',
            'Local Windows System.Speech synthesis; '+script,
            'Replace clip reference by stable line ID; retime the cue after recording length changes.',
            role=line['role'],text=line['text'])
for name in ['DogAndCar','TVLaughter','Knock']:
    add('homework.effect.'+name,'Assets/Audio/Prototype/Homework/'+name+'.wav',
        ('Recorded bark by Amada44, CC BY-SA 3.0; mono, trimmed/normalized, procedural car-door impact appended. See DogAndCar_LICENSE.txt. https://commons.wikimedia.org/wiki/File:Barking_of_a_dog.ogg'
         if name=='DogAndCar' else 'Procedural waveform from BuildLessonContent.py; not a field recording.'),
        'Replace the corresponding HomeworkLesson event effect; retain the spatial target.')
add('homework.memory_echo','Assets/Audio/Prototype/Homework/Conversation/MemoryEcho_TEMP.wav',
    'Local Windows speech, then fading delay layers from SynthesizeMemoryEcho.ps1 / BuildMemoryEcho.py.',
    'Replace Homework Memory Echo AudioSource clip; verify pause, chapter restart and bedroom handoff.')
add('homework.bedroom','Assets/Art/Placeholder/Homework/HomeworkBedroom.prefab',
    'Procedural 3D blockout based on supplied bedroom references; exterior is a simple placeholder.',
    'Replace visual meshes/materials while retaining named anchors, seat, screens and scene overrides.')
add('homework.cover','Assets/Art/ScenarioSelection/HomeworkCover.png',
    'User-supplied bedroom reference image 1.',
    'Replace the scene-selection card sprite if a new cover is supplied.')
entries[-1]['status']='USER_SUPPLIED'
output=dict(scope='Homework playable prototype',replacementOwner='Unassigned',assets=entries,
            notes=['Formal animation, voice recordings and headset acceptance remain pending.',
                   'Narrative text, equations, notes and quiz content remain editable Unity assets; do not bake them into images.',
                   'This manifest records local assets and hashes; it does not export participant records.'])
(ROOT/'Tools/Homework/AssetManifest.json').write_text(json.dumps(output,ensure_ascii=False,indent=2),encoding='utf-8')
print('Inventoried',len(entries),'assets.')
