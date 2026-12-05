"""Cut supplied recordings at speaker/line boundaries and author the approved script.

Run with the project Python that has imageio_ffmpeg. Original MP3s are preserved.
Boundaries were checked against the local word-timestamp transcripts alongside this file.
"""
import json
import re
import subprocess
from pathlib import Path
import imageio_ffmpeg

root = Path(__file__).resolve().parents[2]
folder = root / 'Tools/PrototypeAudio/ConversationTwo'
output = root / 'Assets/Audio/Conversation2/Lines'
output.mkdir(exist_ok=True)
ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()

# Times are boundaries between lines, retaining the recorded pauses within clips.
scripts = {
 'Intro': ([0,2.4,3.9,7.44,10.6,14.86,16.3,20.81,23.5,27.36,30.12,31.46,32.91,None], [
 ('Teacher', 'Do you want to talk about how you’re feeling?', 1),
 ('Aaron', 'Not really.', 1),
 ('Teacher', 'That’s okay. Can we talk about the missing assignment instead?', 1),
 ('Aaron', 'I don’t know what you want me to say, man. I didn’t do it.', 1),
 ('Teacher', 'You’re not in trouble. I just want to understand what happened when you tried to start it.', 1),
 ('Aaron', 'I don’t know.', 2),
 ('Aaron', 'I looked at it a couple times. I just didn’t do anything.', 2),
 ('Teacher', 'Was there a particular part that was difficult to begin?', 2),
 ('Aaron', 'I guess. There was just… a lot.', 1),
 ('Aaron', 'I didn’t know which part I was supposed to do first.', 1),
 ('Teacher', 'What happened after that?', 1),
 ('Aaron', 'I did something else.', 2),
 ('Aaron', 'The day passed and I figured it was too late at some point, so… I don’t know. I just stopped looking at it.', 2)]),
 'Conversation1': ([0,4.77,5.67,9.62,None], [
 ('Teacher', 'Aaron, you need to manage your time better. You had plenty of time to complete this.', 1),
 ('Aaron', 'Okay.', 1),
 ('Teacher', "Make sure to start your next assignment earlier, and this won't happen again.", 2),
 ('Aaron', 'Yeah. Got it.', 2)]),
 'Conversation2': ([0,5.25,7.78,11.65,13.95,16.13,19.82,None], [
 ('Teacher', 'It sounds like figuring out where to begin was the hardest part. We can choose the first step together.', 1),
 ('Aaron', 'Do we have to do the whole thing right now?', 1),
 ('Teacher', 'Let’s just figure out one small step first. What feels manageable?', 1),
 ('Aaron', 'I guess I could read the first question.', 0),
 ('Teacher', 'Okay. What could you do after that?', 0),
 ('Aaron', 'Maybe write down a couple of my ideas? I don’t know.', 1),
 ('Teacher', "Great, that’s enough for a first step. Let's start there.", 3)]),
 'Conversation3': ([0,2.38,5.04,10.85,12.95,14.74,17.33,21.25,26.14,None], [
 ('Teacher', 'Would it help if I repeated the instructions?', 1),
 ('Aaron', 'No. I heard it.', 1),
 ('Teacher', 'That’s okay. Sometimes people hear the instructions but didn\'t catch an important part. What do you remember?', 1),
 ('Aaron', 'I have to write an essay.', 1),
 ('Teacher', 'Which part is still unclear?', 1),
 ('Aaron', 'I don’t know what we’re supposed to be doing right now.', 1),
 ('Aaron', 'Like… what’s the first thing we’re actually supposed to hand in?', 0),
 ('Teacher', 'The first step is only to write down three possible ideas. The essay comes later.', 0),
 ('Aaron', 'Oh. Okay. I can probably do that.', 3)]),
 'Conversation4': ([0,4.72,6.64,9.72,10.59,14.67,18.22,None], [
 ('Teacher', "Don't worry. Everyone finds instructions hard sometimes. You'll be able to figure it out.", 1),
 ('Aaron', 'Yeah. I guess.', 1),
 ('Teacher', "You're a smart kid. Just give it another try tonight.", 1),
 ('Aaron', 'Okay.', 1),
 ('Aaron', "But I already tried. I still don't know where to start.", 1),
 ('Teacher', "You'll get there. Just take it one step at a time.", 2),
 ('Aaron', '…Right.', 2)])
}
groups = {}
for name, (bounds, lines) in scripts.items():
    duration = json.loads((folder / (name+'.json')).read_text())['duration']
    bounds[-1] = duration
    assert len(bounds) == len(lines) + 1
    # ASR word endpoints can run into a final consonant. Prefer the nearby waveform
    # silence midpoint for each authored boundary, without changing line order.
    probe = subprocess.run([ffmpeg, '-nostdin', '-hide_banner', '-i',
        str(root / 'Assets/Audio/Conversation2' / (name+'.mp3')),
        '-af', 'silencedetect=noise=-35dB:d=0.08', '-f', 'null', '-'],
        capture_output=True, text=True, check=True)
    gaps = [(float(a), float(b)) for a, b in re.findall(
        r'silence_start: ([\d.]+).*?silence_end: ([\d.]+)', probe.stderr, re.S)]
    for i in range(1, len(bounds)-1):
        nearby = [(a+b)/2 for a, b in gaps if abs((a+b)/2-bounds[i]) < .45]
        if nearby:
            bounds[i] = min(nearby, key=lambda midpoint: abs(midpoint-bounds[i]))
    group = []
    for i, (speaker, text, pose) in enumerate(lines):
        start, end = bounds[i:i+2]
        path = output / f'{name}_{i+1:02d}_{speaker}.wav'
        subprocess.run([ffmpeg, '-nostdin', '-v', 'error', '-y', '-i',
            str(root / 'Assets/Audio/Conversation2' / (name+'.mp3')),
            '-ss', str(start), '-t', str(end-start), '-ac', '1', '-ar', '44100',
            '-c:a', 'pcm_s16le', str(path)], check=True)
        group.append(dict(speaker=speaker, role=1 if speaker=='Teacher' else 0, text=text,
            pose=pose, voicePath=path.relative_to(root).as_posix(), start=start, end=end))
    groups[name] = group

metadata = [
 ('manage_time_better', 'Remind him to plan his time better', False, 2, 0, 1.3,
  'Still without a starting point',
  'Aaron needs help finding where to begin. Telling him to manage time better does not identify a first step or address why starting felt overwhelming. His brief agreement and withdrawal leave the difficulty unresolved.', 'Task paralysis / Time blindness'),
 ('choose_first_step_together', 'Work out the first step together', True, 3, 1, 1.4,
  'One manageable first step',
  'The teacher acknowledges the difficulty and reduces the task to something manageable. Aaron helps choose the first action instead of being expected to solve the whole assignment immediately. Reading the first question and noting a few ideas gives him a concrete place to begin.', 'Task paralysis / Executive dysfunction'),
 ('repeat_instructions', 'Go over the instructions with him', True, 3, 1, 1.4,
  'Clarify what is needed right now',
  'Repeating instructions becomes helpful when the teacher checks what Aaron understood and identifies the missing detail. Separating three possible ideas from the later essay makes the immediate expectation clear and gives Aaron a step he feels able to take.', 'Working memory / Executive dysfunction'),
 ('reassurance', "Reassure him he'll figure it out on his own", False, 2, 3, 1.6,
  'Encouragement without a concrete step',
  'The teacher offers reassurance, but Aaron has already tried and still cannot identify where to start. Praise and general encouragement do not resolve that uncertainty. His nod does not mean the task is clearer; he stops asking for help.', 'Task paralysis / Executive dysfunction')]
responses = []
for i, (id, choice, progress, pose, action, reaction, title, explanation, difficulty) in enumerate(metadata, 1):
    lines = groups[f'Conversation{i}']
    responses.append(dict(id=id, choiceText=choice, text=lines[0]['text'], teacherVoicePath=lines[0]['voicePath'],
        consequence=lines[1:], allowsProgress=progress, finalPose=pose, endAction=action,
        reactionSeconds=reaction, explanationTitle=title, explanation=explanation,
        difficultyLabel=difficulty, primaryDifficultyLabel='Executive dysfunction' if i==3 else 'Task paralysis'))
(folder / 'content.json').write_text(json.dumps(dict(introduction=groups['Intro'], responses=responses),
    indent=2, ensure_ascii=False), encoding='utf-8')
print(f'Prepared {sum(len(v) for v in groups.values())} lines and four responses.')
