"""Homework source text from the supplied narrative map; feedback approved in chat.
Generates an editable manifest. This does not modify the Classroom content assets.
"""
import json
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]

def line(id, role, text, pose=0, thought=False, pause=0, hold=0):
    return dict(id=id, role=role, text=text, pose=pose, thought=thought, pause=pause, hold=hold)

opening = [
    line('opening_teacher_1','Teacher',"Aaron, your mom reached out to me about the homework. You're the only one who didn't hand it in. Can you tell me what happened?"),
    line('opening_aaron','Aaron',"Sorry, Mr. Jason. I was working on it last night, I just... couldn't finish it.",1),
    line('opening_teacher_2','Teacher',"I want to understand what's getting in the way here.",5),
    line('opening_teacher_3','Teacher',"Aaron? Are you listening?",5),
]
introduction = [
    line('return_teacher','Teacher',"How can I and your parents best support you?"),
    line('return_aaron','Aaron',"I don't know... I just feel like I can't do it.",1),
]
branches = [
    dict(id='work_together',text="That sounds really frustrating. Want to look at the first question together and figure out where it stopped making sense?",pose=3,allowsProgress=True,
         consequence=[line('work_together_reply','Aaron',"... Yeah, okay. I think I got lost when she moved the 5 over.",3),line('work_together_thought','Aaron',"Hmm... maybe I can actually do this.",3,True)],
         explanation="Aaron did try. Breaking the task down and finding exactly where he got lost gives him a way back in. This is often the hardest part for students with ADHD."),
    dict(id='manage_time',text="You had a whole night. Next time, start earlier and manage your time better.",pose=2,allowsProgress=False,
         consequence=[line('manage_time_reply','Aaron',"Yeah... okay.",2),line('manage_time_thought','Aaron',"I did start early. Time wasn't the problem.",2,True)],
         explanation="Aaron sat down on time. What stopped him was getting pulled away and losing the steps, which more time alone doesn't fix."),
    dict(id='reassure',text="Don't worry, everyone finds algebra hard. You'll get it eventually.",pose=1,allowsProgress=False,
         consequence=[line('reassure_reply','Aaron',"Sure.",1),line('reassure_thought','Aaron',"I watched the whole video and still don't get it. It's not the same for me.",1,True)],
         explanation="Reassurance feels kind, but it skips over what he's struggling with, and he still doesn't know what to do next."),
    dict(id='consequence',text="If it's not in by tomorrow, you'll need to stay after school to finish it.",pose=2,allowsProgress=False,
         consequence=[line('consequence_reply','Aaron',"... Okay.",2),line('consequence_thought','Aaron',"So now I'm in trouble for trying.",2,True)],
         explanation="A consequence assumes the problem is effort. For Aaron, it adds pressure and shame without helping him get started."),
]

def question(id, prompt, texts, correct, feedback):
    return dict(id=id,prompt=prompt,answers=[dict(id=chr(97+i),text=t,correct=i==correct,feedback=feedback[i]) for i,t in enumerate(texts)])

questions = [
    question('passing_time',"Aaron sat down at 8:00 PM and still hadn't started the questions at 8:40. Which difficulty does this best show?",[
        "He didn't care about the homework","He lost track of how much time was passing","The homework was too long for one night","He was avoiding the work on purpose"],1,[
        "Aaron sat down, started the lesson and took notes. His surprise at 8:40 shows that he had not noticed how much time had passed.",
        "Aaron was surprised when the clock showed 8:40. He had started at 8:00 but lost track of time while distractions interrupted his work.",
        "The scene does not establish that the homework was too long. It shows Aaron losing track of time while trying to follow the lesson.",
        "Aaron started the lesson and tried to take notes. The scene shows interrupted progress and unnoticed time passing, rather than deliberate avoidance."]),
    question('missed_step',"Why did Aaron miss the step where the tutor moved the 5?",[
        "Algebra is too advanced for him","He wasn't watching the video","A distraction pulled him away, and when he came back the lesson had moved on","The video explained it too quickly for anyone"],2,[
        "The scene does not establish that algebra is beyond Aaron's ability. The phone drew his attention away while the tutor continued the subtraction step.",
        "Aaron had started watching the lesson. The phone interrupted his attention, and the video kept playing while he looked away.",
        "The phone notification pulled Aaron away while the tutor subtracted 5. When he looked back, the lesson had already moved to the next step.",
        "The scene does not show that the pace was too fast for everyone. It shows Aaron missing a step because the lesson continued during a distraction."]),
    question('choosing_task',"When Aaron saw his English binder, he couldn't decide whether to do math or English first. What does this show?",[
        "Too many choices made it hard to begin anything","He prefers English to math","He was making a good plan","He had too much homework that night"],0,[
        "Seeing another task left Aaron going back and forth between math and English. He struggled to decide on the next action and get started on it.",
        "Aaron wondered whether English might be faster, but the scene does not show a settled preference. He remained unsure which task to tackle next.",
        "Aaron's thoughts kept switching between the two tasks without settling on a next step. The scene shows difficulty choosing how to proceed.",
        "The scene does not establish that the workload was excessive. It shows Aaron struggling to choose between tasks and begin the next step."]),
    question('effort_progress',"When his mom asked, Aaron said \"Yeah, I'm working on it!\" and then thought \"Am I, though?\" What does this suggest?",[
        "He was lying to avoid getting in trouble","He was trying, but realized he wasn't making progress and didn't know how to say so","He didn't want his mom to bother him","He had already finished most of the homework"],1,[
        "Aaron had started the lesson and tried to take notes. His private question shows uncertainty about his progress; it does not establish deliberate lying.",
        "Aaron was making an effort, but his unfinished notes and missed steps left him unsure whether he was getting anywhere or how to explain that.",
        "His private thought focuses on whether he is making progress. The scene shows effort and uncertainty, rather than simply wanting his mom to leave him alone.",
        "Aaron had not started the practice questions, and his notes were incomplete. He was questioning his progress, not confirming that the work was nearly done."]),
]
choice_labels = [
    "Let's find the confusing step together.",
    "Start earlier and manage your time better.",
    "Don't worry. You'll get it eventually.",
    "Finish it after school if it's late.",
]
for branch, label in zip(branches, choice_labels):
    branch['choiceText'] = label
data=dict(opening=opening,introduction=introduction,branches=branches,questions=questions)
path=ROOT/'Tools/Homework/AssessmentSource.json'
path.write_text(json.dumps(data,indent=2),encoding='utf-8')
voices=opening+introduction+[line(b['id']+'_teacher','Teacher',b['text']) for b in branches]+[l for b in branches for l in b['consequence']]
(ROOT/'Tools/Homework/ConversationVoiceManifest.json').write_text(json.dumps(voices,indent=2),encoding='utf-8')
print('Wrote',len(voices),'spoken lines,',len(branches),'branches and',len(questions),'questions / 16 feedback entries.')
