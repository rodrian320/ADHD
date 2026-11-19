using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public static class VerifyReadingMemory
{
    private const string Output = "Builds/Verification/ReadingMemory";
    private static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);
    private static void Check(bool value, string reason) { if (!value) throw new Exception(reason); }
    private static async Task Until(Func<bool> condition, string reason, float seconds = 18)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(25);
        Check(condition(), reason);
    }
    private static void Fits(GameObject root)
    {
        Canvas.ForceUpdateCanvases();
        foreach (var text in root.GetComponentsInChildren<TMP_Text>())
        {
            text.ForceMeshUpdate(); var preferred = text.GetPreferredValues(text.text, text.rectTransform.rect.width, float.PositiveInfinity);
            Check(!text.isTextOverflowing && preferred.y <= text.rectTransform.rect.height + 2 && preferred.x <= text.rectTransform.rect.width + 2,
                "Text doesn't fit: " + text.name + " size=" + text.fontSize + " needs=" + preferred.y + " box=" + text.rectTransform.rect.height + " " + text.text);
        }
    }
    private static async Task Capture(string name)
    {
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/" + name + ".png")); await Task.Delay(200);
    }
    private static async Task Explain(ClassroomConversationController cc, int response)
    {
        while (cc.Phase == ClassroomConversationController.ConversationPhase.Introduction) Check(cc.DeveloperNextLine(), "Introduction.");
        await Task.Delay(60); Fits(cc.InformationPanel); cc.Choose(response);
        while (cc.Phase == ClassroomConversationController.ConversationPhase.SelectedResponse || cc.Phase == ClassroomConversationController.ConversationPhase.Consequence)
            Check(cc.DeveloperNextLine(), "Response.");
        await Until(() => cc.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Reaction."); await Task.Delay(80);
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first."); Directory.CreateDirectory(Output);
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var cc = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var memory = UnityEngine.Object.FindFirstObjectByType<ClassroomMemoryTransition>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var comfort = UnityEngine.Object.FindFirstObjectByType<ExperienceComfortController>();
        var gm = UnityEngine.Object.FindFirstObjectByType<DeveloperFlowPanel>();
        var director = Field<PlayableDirector>(UnityEngine.Object.FindFirstObjectByType<ConversationSequencePlayer>(), "director");
        var lecture = Field<AudioSource>(UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>(), "teacherInstruction");
        int oldSize = comfort.SubtitleSize;
        try
        {
            gm.Close(); flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Reset.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.OpeningMeeting);
            await Until(() => cc.IsSequencePlaying && director.time > .25, "Opening."); await Task.Delay(70);
            Check(cc.SubtitlePanel.activeInHierarchy && !cc.InformationPanel.activeInHierarchy, "Speech isn't using its own subtitle panel.");
            Check(!Field<GameObject>(cc, "panel").GetComponentsInChildren<UnityEngine.UI.Button>().Any(), "Passive conversation has active buttons.");
            Fits(cc.SubtitlePanel); await Capture("Subtitles");
            var signal = ((TimelineAsset)director.playableAsset).GetOutputTracks().OfType<SignalTrack>().SelectMany(t => t.GetMarkers()).OfType<SignalEmitter>().Single();
            director.time = signal.time + .01; director.Evaluate();
            await Until(() => memory.IsLeadIn && session.IsClassroomPreview && memory.CoverOpacity > .03f, "Memory cue/sound bridge didn't begin during the final lines.");
            Check(flow.Stage == ExperienceFlowController.FlowStage.OpeningMeeting && perspective.IsTeacherView && lecture.isPlaying,
                "Classroom audio didn't precede the classroom image.");
            Check(memory.CoverOpacity < 1 && Quaternion.Angle(mode.ViewCamera.transform.rotation, perspective.TeacherSeat.rotation) < 40,
                "Memory transition is still a turn through the classroom.");
            await Capture("Sound-Bridge");
            session.PauseSession(); float cover = memory.CoverOpacity, audioTime = lecture.time; double timelineTime = director.time;
            await Task.Delay(200);
            Check(Math.Abs(director.time - timelineTime) < .01 && Mathf.Abs(lecture.time - audioTime) < .08f && Mathf.Abs(cover - memory.CoverOpacity) < .001f, "Memory didn't pause as a unit.");
            session.BeginOrResume(); float previewTime = lecture.time;
            await Until(() => !perspective.IsTeacherView, "Memory never reached Aaron's seat.");
            Check(Mathf.Max(perspective.FadeOpacity, memory.CoverOpacity) > .98f, "Seat switch wasn't covered.");
            await Until(() => !memory.IsActive && !session.IsTransitioning, "Memory reveal.");
            Check(!perspective.Aaron.activeInHierarchy, "Aaron's external model leaked into his first-person memory view.");
            Check(Vector3.Distance(mode.ViewCamera.transform.position, perspective.StudentSeat.position) < .001f && lecture.time > previewTime + 1,
                "Memory missed the student seat or restarted its sound bridge.");
            await Capture("Memory-Reveal");
            await Until(() => session.IsRunning, "Caption didn't continue.");
            Check(!Field<GameObject>(session, "hud").GetComponentsInChildren<UnityEngine.UI.Button>().Any(), "Classroom has passive buttons.");
            comfort.ChangeSubtitleSize(10); await Task.Delay(80);
            foreach (var stage in new[] { ExperienceFlowController.FlowStage.DialogueOne, ExperienceFlowController.FlowStage.DialogueTwo })
                foreach (int response in new[] { 0, 1 })
                {
                    flow.DeveloperGoTo(stage); await Until(() => !session.IsTransitioning, "Dialogue seat.");
                    await Explain(cc, response);
                    Check(cc.InformationPanel.activeInHierarchy && !cc.SubtitlePanel.activeInHierarchy, "Explanation shares subtitle presentation.");
                    var rect = (RectTransform)cc.InformationPanel.transform;
                    Check(Mathf.Abs((rect.anchorMin.y + rect.anchorMax.y) * .5f - .5f) < .01f, "Information panel isn't centered.");
                    Fits(cc.InformationPanel);
                    if (stage == ExperienceFlowController.FlowStage.DialogueOne && response == 0) await Capture("Information-Large");
                }
            var quiz = UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
            foreach (var stage in new[] { ExperienceFlowController.FlowStage.QuizOne, ExperienceFlowController.FlowStage.QuizTwo })
            {
                flow.DeveloperGoTo(stage); await Until(() => !session.IsTransitioning, "Quiz seat.");
                for (int i = 0; i < quiz.Content.questions.Length; i++)
                {
                    await Task.Delay(60); Fits(quiz.Panel);
                    quiz.Answer(Array.FindIndex(quiz.Content.questions[i].answers, a => a.correct)); await Task.Delay(60); Fits(quiz.Panel); quiz.Advance();
                }
            }
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.OpeningMeeting); await Until(() => cc.IsSequencePlaying && !session.IsTransitioning, "Cancel opening.");
            director.time = signal.time + .05; director.Evaluate(); await Until(() => memory.IsActive && session.IsClassroomPreview, "Cancel prelude.");
            Check(cc.DeveloperReplay(), "Memory prelude replay."); await Task.Delay(100);
            Check(!memory.IsActive && !session.IsClassroomPreview && !lecture.isPlaying && director.time < 1, "Replay kept the previous memory veil or sound bridge.");
            director.time = signal.time + .05; director.Evaluate(); await Until(() => memory.IsActive && session.IsClassroomPreview, "Second cancel prelude.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.QuizOne); await Until(() => !session.IsTransitioning, "Cancel settled."); await Task.Delay(300);
            Check(!memory.IsActive && !lecture.isPlaying && flow.Stage == ExperienceFlowController.FlowStage.QuizOne && memory.LectureGain == 1,
                "Cancelled memory leaked cover, sound or callback.");
            const string report = "PASS: separate lower subtitle and centered information surfaces; passive speech and classroom have no buttons; large-text choices/explanations and both quizzes fit; native Timeline cue fades during final teacher lines; classroom sound starts while teacher context is still visible; no room traversal; pause freezes sound, Timeline and veil; covered exact student-seat change; continuous audio through handoff; automatic reveal; cancellation clears audio/veil/callback.";
            File.WriteAllText(Output + "/Desktop.txt", report); return report;
        }
        finally
        {
            comfort.ChangeSubtitleSize(oldSize - comfort.SubtitleSize); gm.Close(); flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Cleanup.");
        }
    }
    public static object CaptionGeometry()
    {
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var lecture = UnityEngine.Object.FindFirstObjectByType<LectureSubtitlePresenter>();
        var hud = Field<GameObject>(session, "hud").transform;
        var roots = new[] { Field<GameObject>(lecture, "panel"), Field<GameObject>(director, "dialoguePanel"), Field<GameObject>(director, "innerThoughtPanel") };
        Canvas.ForceUpdateCanvases();
        var bounds = roots.Select(root => RectTransformUtility.CalculateRelativeRectTransformBounds(hud, root.transform)).ToArray();
        for (int i = 0; i < bounds.Length; i++)
            for (int j = i + 1; j < bounds.Length; j++)
                Check(bounds[i].max.y <= bounds[j].min.y + 1 || bounds[j].max.y <= bounds[i].min.y + 1, "Concurrent caption panels overlap.");
        var text = Field<TMP_Text>(lecture, "text");
        foreach (var line in lecture.Content.lines)
        {
            var size = text.GetPreferredValues(line.text, text.rectTransform.rect.width, float.PositiveInfinity);
            Check(size.x <= text.rectTransform.rect.width + 2 && size.y <= text.rectTransform.rect.height + 2, "Lecture caption doesn't fit: " + line.text);
        }
        return "PASS: lecture, nearby speech and inner-thought panels do not overlap; all 57 lecture captions fit.";
    }
}
