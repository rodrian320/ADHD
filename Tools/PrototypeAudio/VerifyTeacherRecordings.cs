using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEditor;
using UnityEngine;

public static class VerifyTeacherRecordings
{
    static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    static readonly List<string> log = new List<string>();
    static void Record(string line) { log.Add(line); System.IO.File.WriteAllLines("Builds/Android/TeacherRecordings-Verification.txt", log); }
    public static async Task<object> Run()
    {
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var opening = UnityEngine.Object.FindFirstObjectByType<ClassroomOpeningSequence>();
        var lecture = Field<AudioSource>(director, "teacherInstruction");
        var greeting = Field<AudioSource>(opening, "teacherGreeting");
        var events = Field<AttentionDistraction[]>(director, "distractions");
        int frame = Time.frameCount;
        await Task.Delay(250);
        Check(Time.frameCount > frame, "Editor frames are not advancing.");
        Check(!lecture.isPlaying && !greeting.isPlaying, "Intro should be silent.");
        Record("PASS: intro silent; player frames advancing.");
        session.BeginOrResume();
        await Task.Delay(100);
        session.PauseSession();
        float alpha = opening.CardOpacity;
        await Task.Delay(300);
        Check(opening.IsPaused && !session.IsRunning && Mathf.Abs(alpha - opening.CardOpacity) < .01f, "Opening pause failed.");
        session.EndSession();
        Check(!opening.IsPlaying && !lecture.isPlaying, "Cancel opening failed.");
        Record("PASS: fade can pause and end.");
        session.BeginOrResume();
        double start = EditorApplication.timeSinceStartup;
        await Task.Delay(100);
        Check(opening.CardOpacity > 0 && opening.CardOpacity < 1 && !greeting.isPlaying, "Expected silent intermediate fade.");
        while (!session.IsRunning && EditorApplication.timeSinceStartup - start < 3) await Task.Delay(50);
        Check(session.IsRunning && EditorApplication.timeSinceStartup - start < 1.5, "Direct fade did not start classroom promptly.");
        Check(!Field<GameObject>(session, "sessionPanel").activeSelf && Field<CanvasGroup>(opening, "curtain").alpha == 0, "Opening overlay remains.");
        await Task.Delay(600);
        Check(lecture.isPlaying && lecture.clip.name == "TeacherLecture" && lecture.time > .1f, "Real lecture did not start.");
        session.PauseSession();
        float time = lecture.time;
        float clock = director.LectureElapsed;
        await Task.Delay(500);
        Check(!lecture.isPlaying && Mathf.Abs(lecture.time - time) < .1f && director.LectureElapsed == clock, "Lecture pause moved position.");
        session.BeginOrResume();
        await Task.Delay(300);
        Check(lecture.isPlaying && lecture.time > time, "Lecture resume failed.");
        Record("PASS: silent direct fade <1.5s; overlay gone; real lecture pause/resume.");
        System.IO.Directory.CreateDirectory("Builds/Android/Previews");
        ScreenCapture.CaptureScreenshot("Builds/Android/Previews/TeacherRecordings-Lesson.png");
        await Task.Delay(250);
        int previousIndex = -1;
        var previousPhase = ClassroomExperienceDirector.ExperiencePhase.Idle;
        bool qaChecked = false, endingChecked = false;
        var seen = new HashSet<int>();
        while (session.IsRunning && EditorApplication.timeSinceStartup - start < 260)
        {
            if (director.DistractionIndex != previousIndex || director.Phase != previousPhase)
            {
                previousIndex = director.DistractionIndex; previousPhase = director.Phase;
                Record($"{EditorApplication.timeSinceStartup-start:F2}s event={previousIndex} phase={previousPhase} lecture={director.LectureElapsed:F3}");
                if (previousPhase == ClassroomExperienceDirector.ExperiencePhase.Cue) seen.Add(previousIndex);
            }
            if (director.DistractionIndex == 4 && director.Phase == ClassroomExperienceDirector.ExperiencePhase.BeforeDialogue && !qaChecked)
            {
                Check(events[4].beforeDialogue[0].source.clip.name == "Teacher05", "Question is not recording 5.");
                Check(!lecture.isPlaying && director.LectureElapsed >= 107.7f, "Question did not pause after recording 4.");
                float qaPosition = lecture.time;
                var voice = events[4].beforeDialogue[0].source;
                session.PauseSession();
                await Task.Delay(350);
                Check(!voice.isPlaying && !lecture.isPlaying && Mathf.Abs(lecture.time-qaPosition)<.1f, "QA pause failed.");
                session.BeginOrResume();
                await Task.Delay(150);
                Check(voice.isPlaying && !lecture.isPlaying, "Resuming QA restarted background too early.");
                qaChecked = true;
                Record("PASS: real recording 5; question/answer pause/resume keeps background suspended.");
            }
            if (director.DistractionIndex == 9 && director.Phase == ClassroomExperienceDirector.ExperiencePhase.AfterDialogue && !endingChecked)
            {
                Check(director.LectureElapsed >= lecture.clip.length - .1f && !lecture.isPlaying, "Ending cut off lecture.");
                Check(events[9].afterDialogue[0].source.clip.name == "TeacherEnding", "Ending is not the real recording.");
                Check(Field<TMPro.TMP_Text>(director, "dialogueText").text.Contains("materials ready"), "Ending subtitle differs from recording.");
                ScreenCapture.CaptureScreenshot("Builds/Android/Previews/TeacherRecordings-Ending.png");
                await Task.Delay(250);
                endingChecked = true;
                Record("PASS: full lecture completed before real ending; matching ending subtitle.");
            }
            await Task.Delay(50);
        }
        Check(!session.IsRunning && !session.IsOpening && qaChecked && endingChecked && seen.Count == 10, "Full sequence incomplete.");
        Check(!lecture.isPlaying && !events[9].afterDialogue[0].source.isPlaying, "Audio remained after end.");
        Record("PASS: all ten events, natural finish, all audio stopped.");
        session.BeginOrResume();
        await Task.Delay(700);
        Check(session.IsRunning && lecture.time < 1 && director.DistractionIndex == 0, "Replay did not restart recording 1.");
        session.EndSession();
        Record("PASS: replay starts recording 1 from the beginning; end cleans up.");
        return new { passed=true, seconds=EditorApplication.timeSinceStartup-start, events=seen.Count };
    }
}
