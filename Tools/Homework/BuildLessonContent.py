"""Authored Appendix A/B content; produces temporary voice manifest and timed Unity source.
Run with 'voices' before SynthesizeHomework.ps1, then 'timeline' afterwards.
No network access or speech service is required. Final timing follows actual WAV lengths.
"""
from pathlib import Path
import json, math, random, struct, sys, wave

ROOT = Path(__file__).resolve().parents[2]
AUDIO = ROOT/'Assets/Audio/Prototype/Homework'
COURSE = [
 ('intro', 9, "Hi everyone! Today we're looking at two-step equations. A two-step equation is just an equation where you need two moves to get the variable by itself.", 'TWO-STEP EQUATIONS\n\nGet x alone', ''),
 ('goal', 9, "The goal is always the same. Get x alone on one side. To do that, we undo whatever's been done to x, in the reverse order.", 'TWO-STEP EQUATIONS\n\nUndo in reverse order', ''),
 ('example', 12, "Let's try one. Three x plus five equals twenty. So x has been multiplied by three, and then five was added. We undo those backwards, so first we deal with the plus five.", '3x + 5 = 20', 'MATH NOTES\n\n3x + 5 = 20\n\n____________'),
 ('subtract', 17, "We subtract five from both sides, because whatever you do to one side, you do to the other.", '3x + 5 = 20\n\n3x + 5 - 5 = 20 - 5', ''),
 ('result', 11, "That gives us three x equals fifteen.", '3x = 15', ''),
 ('divide', 18, "Now x is being multiplied by three, so we do the opposite and divide both sides by three. And that leaves us with x equals five.", '3x / 3 = 15 / 3\n\nx = 5', 'MATH NOTES\n\n3x + 5 = 20\n\n____________\n\nx = ...'),
 ('check', 16, "Let's check our work. If we put five back into the original equation, that gives us three times five, which is fifteen, plus five is twenty. So we know that x equals five!", 'CHECK\n\n3(5) + 5 = 20', ''),
 ('pizza', 17, "Okay, now a word problem. Your class is ordering pizza for a party. Each pizza costs twelve dollars, and there's a six dollar delivery fee. The total comes to fifty-four dollars. How many pizzas did you order?", 'PIZZA ORDER\n\n$12 per pizza + $6 delivery\nTotal: $54', ''),
 ('pizza_equation', 12, "Let's call the number of pizzas p. Twelve p plus six equals fifty-four. If you subtract the delivery fee from both sides, you get twelve p equals forty-eight.", '12p + 6 = 54\n\n12p = 48', 'MATH NOTES\n3x + 5 = 20\n____________\nx = ...\n\n12p + 6 = 54\n____________'),
 ('pizza_result', 10, "Then divide by twelve, and you get p equals four. So your class ordered four pizzas.", '12p / 12 = 48 / 12\n\np = 4 pizzas', ''),
 ('example_two', 18, "Let's do one more example, this time with subtraction. Two x minus seven equals nine. Here seven is being subtracted, so the opposite is to add seven to both sides.", '2x - 7 = 9\n\n2x - 7 + 7 = 9 + 7', ''),
 ('add_result', 8, "That leaves us with two x equals sixteen.", '2x = 16', ''),
 ('divide_two', 14, "Then divide both sides by two. That gives us x equals eight.", '2x / 2 = 16 / 2\n\nx = 8', ''),
 ('check_two', 19, "Always make sure to check! Two times eight is sixteen, minus seven is nine, which fits our original equation.", 'CHECK\n\n2(8) - 7 = 9', ''),
 ('recap', 25, "So, quick recap. Step one: undo the adding or subtracting. Step two: undo the multiplying or dividing. And step three: check your answer by plugging it back in.", '1  Undo + or -\n2  Undo multiplication or division\n3  Check your answer', ''),
 ('practice', 10, "Now try the practice questions on your worksheet. You've got this. See you next time!", 'PRACTICE\n\n2x + 3 = 11\n4x - 5 = 19\nx / 3 + 2 = 6', '')
]
STORY = [
 ('begin', 'Aaron', "Okay. Math. Let's just get this done.", 'AARON', False, 0, 0, None),
 ('phone', 'Aaron', "Wait, that might be the group chat... I'll just check it really quick.", "AARON'S THOUGHTS", True, 1, 1, 'PhoneVibration'),
 ('missed_step', 'Aaron', "Hold on, where did the five go? When did she do that?", "AARON'S THOUGHTS", True, 6, 2, None),
 ('outside', 'Aaron', "Is that the neighbour's dog again? It's literally always barking.", "AARON'S THOUGHTS", True, 2, 0, 'DogAndCar'),
 ('pizza_thought', 'Aaron', "Ugh, now I want pizza. I wonder what's for dinner...", "AARON'S THOUGHTS", True, 0, 0, None),
 ('television', 'Aaron', "Is that the show I was watching? I hope they didn't watch too much without me.", "AARON'S THOUGHTS", True, 3, 0, 'TVLaughter'),
 ('time_jump', 'Aaron', "Wait, it's eight forty already? I haven't even started the questions.", "AARON'S THOUGHTS", True, 4, 3, 'ClockTick'),
 ('english', 'Aaron', "I still have that English reading too... Should I do that first? No, math. Or maybe English is faster?", "AARON'S THOUGHTS", True, 5, 0, None),
 ('mom', 'Mom', "Are you getting your homework done?", 'MOM', False, 3, 0, 'Knock'),
 ('answer_mom', 'Aaron', "Yeah, I'm working on it!", 'AARON', False, 3, 0, None),
 ('doubt', 'Aaron', "Am I, though?", "AARON'S THOUGHTS", True, 6, 0, None),
 ('ending', 'Aaron', "I feel like I'm not getting any of this.", "AARON'S THOUGHTS", True, 6, 0, None)
]

def wav_seconds(name):
    with wave.open(str(AUDIO/(name+'.wav'))) as f: return f.getnframes()/f.getframerate()

def sound(name, duration, value):
    rate=22050
    with wave.open(str(AUDIO/(name+'.wav')), 'wb') as f:
        f.setnchannels(1);f.setsampwidth(2);f.setframerate(rate)
        f.writeframes(b''.join(struct.pack('<h',int(max(-.8,min(.8,value(i/rate)))*32767)) for i in range(int(duration*rate))))

def effects():
    rng=random.Random(520)
    def knock(t):
        return sum(math.exp(-(t-s)*40)*(math.sin(2*math.pi*140*(t-s))*.4+rng.uniform(-.15,.15)) for s in (0,.30,.65) if 0<=t-s<.15)
    sound('Knock',1,knock)
    # The installed DogAndCar.wav now includes a licensed recorded bark.
    # Do not replace it with the old procedural tone when regenerating voices.
    if not (AUDIO/'DogAndCar.wav').exists():
        raise FileNotFoundError('Restore DogAndCar.wav with its adjacent license; do not synthesize a tone as a bark.')
    def laughter(t):
        return sum(math.sin(2*math.pi*(f*(t-s)+24*(t-s)**2))*math.sin(math.pi*(t-s)/.16)*.12 for j,f in enumerate((210,290,360)) for s in [j*.08+k*.23 for k in range(7)] if 0<t-s<.16)
    sound('TVLaughter',2.2,laughter)

def voices():
    AUDIO.mkdir(parents=True,exist_ok=True)
    items=[dict(id=x[0],role='Tutor',text=x[2]) for x in COURSE]+[dict(id=x[0],role=x[1],text=x[2]) for x in STORY]
    (ROOT/'Tools/Homework/VoiceManifest.json').write_text(json.dumps(items,indent=2),encoding='utf-8')
    effects()

def timeline():
    begin_duration=wav_seconds('begin')+.15
    at=begin_duration; course=[]; anchors={}
    for ident,_legacy_minimum,text,board,notes in COURSE:
        duration=wav_seconds(ident)+.15
        anchors[ident]=at
        course.append(dict(id=ident,at=round(at,3),duration=round(duration,3),text=text,board=board,notes=notes))
        at+=duration
    starts={'begin':0,'phone':anchors['subtract']-.4,'missed_step':anchors['result']+.4,'outside':anchors['divide']+2,'pizza_thought':anchors['pizza']+6,'television':anchors['example_two']+1,'time_jump':anchors['divide_two']+1,'english':anchors['check_two']+1,'mom':anchors['recap']+1}
    events=[];end=0
    for ident,role,text,speaker,thought,target,action,effect in STORY:
        start=max(starts.get(ident,max(at,end) if ident=='ending' else end),end if events else 0)
        delay=1.3 if ident=='outside' else 0
        duration=wav_seconds(ident)+delay+.15
        events.append(dict(id=ident,at=round(start,3),duration=round(duration,3),voiceDelay=delay,text=text,speaker=speaker,thought=thought,target=target,action=action,effectName=effect))
        end=start+duration
    output=dict(duration=round(end+.2,3),course=course,events=events)
    (ROOT/'Tools/Homework/LessonSource.json').write_text(json.dumps(output,indent=2),encoding='utf-8')
    print('Lesson duration:',output['duration'],'seconds; course:',len(course),'events:',len(events))

if __name__=='__main__':
    (voices if sys.argv[1]=='voices' else timeline)()
