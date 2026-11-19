using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEditor;
using UnityEngine;

public static class VerifyParticipantRecordings
{
    static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.NonPublic|BindingFlags.Instance).GetValue(obj);
    static void Check(bool ok, string message) { if(!ok) throw new Exception(message); }
    static readonly List<string> lines = new List<string>();
    static void Log(string message) { lines.Add(message); File.WriteAllLines("Builds/Android/ParticipantRecordings-Verification.txt", lines); }
    public static async Task<object> Run()
    {
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var presentation = Field<InnerThoughtPresentation>(director,"innerThoughtPresentation");
        var inner = Field<AudioSource>(director,"innerVoice");
        var teacher = Field<AudioSource>(director,"teacherInstruction");
        var events = Field<AttentionDistraction[]>(director,"distractions");
        var body = Field<TMPro.TMP_Text>(presentation,"body");
        var dialogue = Field<TMPro.TMP_Text>(director,"dialogueText");
        var speaker = Field<TMPro.TMP_Text>(director,"dialogueSpeaker");
        var phrases = new HashSet<string>();
        var students = new HashSet<string>();
        var completed = new HashSet<int>();
        float[] played = new float[9];
        bool chatPaused=false, bagFirst=false, bagSecond=false, hum=false, question=false;
        int frame=Time.frameCount;
        await Task.Delay(200);
        Check(Time.frameCount>frame,"Frames must advance.");
        Check(!teacher.isPlaying && !inner.isPlaying,"Introduction must be silent.");
        float peak=0; float[] samples=new float[1024]; float[] eventPeaks=new float[11]; bool peakWarning=false;
        float carPlayed=0,sneezePlayed=0,humPlayed=0;
        EditorApplication.CallbackFunction meter=()=>
        {
            // Sample playback on every Editor frame, including while screenshot checks await a render.
            int voiceEvent = director.DistractionIndex;
            if(voiceEvent>=0 && voiceEvent<9 && inner.isPlaying && inner.clip==events[voiceEvent].innerVoice)
                played[voiceEvent]=Mathf.Max(played[voiceEvent],inner.time);
            if(events[5].sound.isPlaying) sneezePlayed=Mathf.Max(sneezePlayed,events[5].sound.time);
            if(events[8].sound.isPlaying) carPlayed=Mathf.Max(carPlayed,events[8].sound.time);
            if(inner.isPlaying && inner.clip==events[8].hummingClip) humPlayed=Mathf.Max(humPlayed,inner.time);
            for(int ch=0;ch<2;ch++)
            {
                AudioListener.GetOutputData(samples,ch);
                foreach(float s in samples)
                {
                    peak=Mathf.Max(peak,Mathf.Abs(s));
                    int index=Mathf.Clamp(director.DistractionIndex,0,10);
                    eventPeaks[index]=Mathf.Max(eventPeaks[index],Mathf.Abs(s));
                }
            }
            if(peak>.98f && !peakWarning)
            {
                peakWarning=true;
                Log("PEAK near limit at event="+director.DistractionIndex+" phase="+director.Phase+" sources="+
                    string.Join(",", UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Where(a=>a.isPlaying).Select(a=>a.name+":"+a.volume)));
            }
        };
        EditorApplication.update += meter;
        double start=EditorApplication.timeSinceStartup;
        try
        {
            lines.Clear();
            Log("Accelerated cue verification: seeks through idle lecture sections in this Play session only; scene timings unchanged.");
            session.StartClassroomImmediately();
            while(!session.IsRunning && EditorApplication.timeSinceStartup-start<3) await Task.Delay(30);
            Check(session.IsRunning,"Opening did not complete.");
            int lastEvent=-1;
            while(session.IsRunning && EditorApplication.timeSinceStartup-start<250)
            {
                int i=director.DistractionIndex;
                if (director.Phase == ClassroomExperienceDirector.ExperiencePhase.Waiting && i < events.Length)
                {
                    if (director.LectureElapsed < events[i].minimumLectureSeconds && teacher.time < events[i].minimumLectureSeconds - 0.1f)
                        teacher.time = Mathf.Min(events[i].minimumLectureSeconds + 0.04f, teacher.clip.length - 0.08f);
                    director.TriggerCurrentDistraction();
                }
                if(i!=lastEvent) { Log($"{EditorApplication.timeSinceStartup-start:F2}s event={i} lecture={director.LectureElapsed:F2}"); lastEvent=i; }
                if(i==0 && events[0].sound.isPlaying && events[0].sound.time>0.8f && !chatPaused)
                {
                    Check(Mathf.Abs(teacher.volume-0.92f*0.55f)<.01f,"Teacher should duck for classmates.");
                    float position=events[0].sound.time;
                    session.PauseSession(); await Task.Delay(350);
                    Check(!events[0].sound.isPlaying && Mathf.Abs(events[0].sound.time-position)<.08f,"Conversation pause drifted.");
                    session.BeginOrResume(); chatPaused=true;
                    Log("PASS: classmate conversation pause/resume; teacher at 55% during conversation.");
                }
                if(i==0 && Field<GameObject>(director,"dialoguePanel").activeSelf && (speaker.text=="STUDENT 1" || speaker.text=="STUDENT 2"))
                {
                    int caption=speaker.text=="STUDENT 1"?0:1;
                    Check(dialogue.text==events[0].stimulusSubtitles[caption].text,"Old conversation subtitle remained.");
                    if(students.Add(speaker.text)) { ScreenCapture.CaptureScreenshot("Builds/Android/Previews/Participant-Student"+(caption+1)+".png"); await Task.Delay(200); }
                    Check(!dialogue.isTextOverflowing,"Conversation subtitle overflows.");
                }
                if(i==4 && director.Phase==ClassroomExperienceDirector.ExperiencePhase.BeforeDialogue)
                {
                    Check(!teacher.isPlaying,"Lecture must stay paused throughout question and answer."); question=true;
                    if(speaker.text=="STUDENT 3")
                    {
                        Check(events[4].beforeDialogue[1].source.clip==events[4].beforeDialogue[1].clip,"Wrong student answer clip.");
                        Check(dialogue.text=="Ah, no. Everything's clear!","Wrong updated answer subtitle.");
                        if(students.Add("STUDENT 3")) { ScreenCapture.CaptureScreenshot("Builds/Android/Previews/Participant-Student3.png"); await Task.Delay(200); }
                    }
                }
                if(i<9 && director.Phase==ClassroomExperienceDirector.ExperiencePhase.Linger && presentation.IsVisible && !Field<bool>(director,"humming"))
                {
                    Check(AssetDatabase.GetAssetPath(inner.clip).StartsWith("Assets/Audio/RecordedVoices/Thought"),"Old AI thought remained.");
                    Check(Mathf.Abs(teacher.volume-0.92f*0.45f)<.01f,"Teacher should retain 45% volume under thoughts.");
                    string[] expected=events[i].innerThought.Split('\n');
                    Check(body.text==expected[presentation.SentenceIndex],"Thought subtitle mismatch.");
                    Check(!body.isTextOverflowing,"Thought subtitle overflows at event "+i);
                    if(phrases.Add(i+":"+presentation.SentenceIndex)) Log("PASS: phrase "+i+":"+presentation.SentenceIndex+" "+body.text);
                    if(i==1 && presentation.SentenceIndex==0 && !bagFirst)
                    {
                        Check(!Field<bool>(director,"followUpStarted"),"Backpack pull started before second phrase.");
                        ScreenCapture.CaptureScreenshot("Builds/Android/Previews/Participant-Pen.png"); await Task.Delay(200); bagFirst=true;
                    }
                    if(i==1 && presentation.SentenceIndex==1 && !bagSecond)
                    {
                        await Task.Delay(120);
                        Check(Field<bool>(director,"followUpStarted"),"Second phrase did not trigger backpack.");
                        Check(inner.time>=2.16f,"Backpack timing precedes spoken second phrase.");
                        ScreenCapture.CaptureScreenshot("Builds/Android/Previews/Participant-Backpack.png"); await Task.Delay(200); bagSecond=true;
                    }
                    completed.Add(i);
                }
                if(i==8 && Field<bool>(director,"humming") && inner.isPlaying) hum=true;
                if(i!=7) Check(events[7].sound.volume<=.91f,"Invalid clock mix.");
                await Task.Delay(30);
            }
            Check(!session.IsRunning && director.DistractionIndex==10 && completed.Count==9 && phrases.Count==18 && students.Count==3 && question && hum && bagFirst && bagSecond,"Missing voice, phrase, dialogue, follow-up or natural ending.");
            for(int i=0;i<9;i++) Check(played[i]>=events[i].innerVoice.length-.2f,"Thought cut short at event "+i);
            Check(carPlayed>=events[8].sound.clip.length-.2f && sneezePlayed>=events[5].sound.clip.length-.2f && humPlayed>=events[8].hummingClip.length-.2f,"Effect or humming cut short.");
            Check(!teacher.isPlaying && !inner.isPlaying,"Audio remained after ending.");
            Check(peak>0.001f && peak<0.99f,"Mixed output silent or clipping: "+peak);
            Log($"PASS: 9 complete recorded thoughts; 18 phrases; 3 students; pen-to-backpack; humming; natural end. Measured output peak={peak:F4}.");
            Log($"PASS: car={carPlayed:F3}/{events[8].sound.clip.length:F3}s; sneeze={sneezePlayed:F3}/{events[5].sound.clip.length:F3}s; humming={humPlayed:F3}/{events[8].hummingClip.length:F3}s.");
            var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
            if (flow != null)
            {
                flow.RestartExperience();
                while (session.IsTransitioning) await Task.Delay(25);
            }
            session.StartClassroomImmediately();
            while (session.IsTransitioning) await Task.Delay(25);
            await Task.Delay(850);
            Check(session.IsRunning && teacher.time<1.2f && director.DistractionIndex==0,"Replay failed.");
            session.EndSession();
            Log("PASS: replay and cleanup.");
            return new { passed=true,seconds=EditorApplication.timeSinceStartup-start,thoughts=completed.Count,phrases=phrases.Count,students=students.Count,peak };
        }
        finally
        {
            Log($"Finish state: event={director.DistractionIndex}, phase={director.Phase}, running={session.IsRunning}, paused={Field<bool>(session,"paused")}, peak={peak:F4}; eventPeaks="+string.Join(",",eventPeaks)+"; played="+string.Join(",",played));
            EditorApplication.update-=meter;
            if(EditorApplication.isPlaying && session!=null) session.EndSession();
        }
    }
}
