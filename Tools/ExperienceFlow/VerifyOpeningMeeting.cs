using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEngine;

public static class VerifyOpeningMeeting
{
    private const string Output = "Builds/Verification/Opening";
    private static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);
    private static void Check(bool ok, string why) { if (!ok) throw new Exception(why); }
    private static async Task Until(Func<bool> condition, string why, float seconds = 12)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(20);
        Check(condition(), why);
    }
    private static async Task Capture(string name, GameObject panel)
    {
        Canvas.ForceUpdateCanvases(); await Task.Delay(50);
        foreach (var text in panel.GetComponentsInChildren<TMP_Text>())
        {
            text.ForceMeshUpdate(); var size = text.GetRenderedValues();
            Check(!text.isTextOverflowing && size.x <= text.rectTransform.rect.width + 2 && size.y <= text.rectTransform.rect.height + 2,
                "Text overflows: " + text.text + " / " + size + " vs " + text.rectTransform.rect.size);
        }
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/" + name)); await Task.Delay(250);
        Check(File.Exists(Output + "/" + name), "Missing screenshot " + name);
    }
    private static void Supportive(ClassroomConversationController conversation)
    {
        while (conversation.Phase != ClassroomConversationController.ConversationPhase.Choosing) Check(conversation.DeveloperNextLine(), "Couldn't skip intro.");
        conversation.Choose(Array.FindIndex(conversation.Content.responses, r => r.allowsProgress));
        while (conversation.Phase != ClassroomConversationController.ConversationPhase.Explanation) Check(conversation.DeveloperNextLine(), "Couldn't skip consequence.");
        conversation.Advance();
    }
    private static void CompleteQuiz(LearningQuizController quiz)
    {
        int count = quiz.Content.questions.Length;
        for (int i = 0; i < count; i++) { quiz.Answer(Array.FindIndex(quiz.Content.questions[i].answers, a => a.correct)); quiz.Advance(); }
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first."); Directory.CreateDirectory(Output);
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var gm = UnityEngine.Object.FindFirstObjectByType<DeveloperFlowPanel>();
        var quiz = UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
        var ending = UnityEngine.Object.FindFirstObjectByType<ExperienceEndingController>();
        var openingStep = flow.Definition.Get(ExperienceFlowController.FlowStage.OpeningMeeting);
        var source = openingStep.conversation; string signature = JsonUtility.ToJson(source);
        var peers = Field<GameObject[]>(perspective, "meetingHiddenObjects"); var board = Field<TMP_Text>(perspective, "contextBoard");
        var panel = Field<GameObject>(session, "sessionPanel"); var conversationPanel = Field<GameObject>(conversation, "panel");
        var teacherLecture = Field<AudioSource>(director, "teacherInstruction");
        AudioClip clip = null; ClassroomConversation copy = null;
        try
        {
            Check(!mode.IsHeadTracked && flow.Definition.Validate(out _), "Use Desktop and a valid flow for screenshots.");
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Initial meeting didn't settle.");
            Check(flow.Stage == ExperienceFlowController.FlowStage.Ready && perspective.IsTeacherView && perspective.IsMeetingView && perspective.Aaron.activeSelf && peers.All(p => !p.activeSelf),
                "Opening did not start as the teacher in a quiet meeting.");
            Check(mode.SeatAnchor == perspective.TeacherSeat && !Field<GameObject>(perspective, "teacherVisual").activeSelf && !teacherLecture.isPlaying,
                "Teacher seat/visibility or initial silence is wrong.");
            string initialBoard = board.text; Vector3 initialEye = mode.ViewCamera.transform.position;
            Check(Field<TMP_Text>(session, "message").text.Contains("Aaron's teacher"), "Introduction still describes the player as a student.");
            await Capture("Teacher-Start.png", panel);
            Field<UnityEngine.UI.Button>(session, "primaryButton").onClick.Invoke();
            Check(flow.Stage == ExperienceFlowController.FlowStage.OpeningMeeting && conversation.Content == source && !session.IsRunning && !teacherLecture.isPlaying,
                "Begin bypassed the original conversation.");
            await Capture("Opening-Conversation.png", conversationPanel);
            await Until(() => Field<TMP_Text>(conversation, "heading").text == "AARON", "Text-only opening didn't advance automatically.");
            Check(!Field<GameObject>(conversation, "choices").activeSelf && conversation.Attempts.Count == 0, "Opening incorrectly presented assessment choices.");
            session.PauseSession(); float elapsed = conversation.PhaseElapsed; await Task.Delay(160);
            Check(conversation.PhaseElapsed == elapsed && !teacherLecture.isPlaying, "Opening pause didn't freeze narration.");
            gm.Toggle(); gm.Close(); Check(session.IsPaused, "GM lost an existing pause."); session.BeginOrResume();
            await Task.Delay(300); Field<UnityEngine.UI.Button>(session, "conversationContinue").onClick.Invoke();
            Check(Field<TMP_Text>(conversation, "message").text == source.introduction[2].text, "Opening Next didn't advance one line.");
            gm.Toggle(); Field<UnityEngine.UI.Button>(gm, "replayDialogueButton").onClick.Invoke();
            Check(conversation.AttemptNumber == 2 && Field<TMP_Text>(conversation, "message").text == source.introduction[0].text, "GM opening replay failed.");
            while (flow.Stage == ExperienceFlowController.FlowStage.OpeningMeeting) Check(conversation.DeveloperNextLine(), "Opening couldn't finish.");
            Check(flow.Stage == ExperienceFlowController.FlowStage.ClassroomMemory && session.IsTransitioning && perspective.IsTeacherView && !teacherLecture.isPlaying,
                "Memory transition didn't gate seating/audio.");
            await Until(() => !perspective.IsTeacherView, "Student seat never applied.");
            Check(perspective.FadeOpacity > .98f && !perspective.Aaron.activeSelf && peers.Select((p, i) => p.activeSelf == Field<bool[]>(perspective, "classroomVisibility")[i]).All(v => v),
                "Classroom context changed outside full cover.");
            session.PauseSession(); await Task.Delay(150);
            Check(perspective.FadeOpacity == 0 && session.IsTransitioning && !teacherLecture.isPlaying, "Paused memory transition was not frozen.");
            session.BeginOrResume(); await Until(() => !session.IsTransitioning, "Memory transition didn't resume.");
            Check(mode.SeatAnchor == perspective.StudentSeat && !perspective.IsMeetingView && !session.IsRunning && !teacherLecture.isPlaying,
                "Memory card started the lesson before Continue.");
            await Capture("Classroom-Memory.png", panel);
            var openingResult = conversation.Results[source.conversationId];
            Check(openingResult.Completed && openingResult.Attempts.Count == 0 && openingResult.FirstChoiceId == null, "Linear opening fabricated dialogue-choice data.");
            session.BeginOrResume();
            Check(flow.Stage == ExperienceFlowController.FlowStage.Classroom && session.IsRunning && teacherLecture.isPlaying && !session.IsOpening, "Memory Continue didn't start the classroom exactly once.");
            session.CompleteClassroom(); await Until(() => !session.IsTransitioning, "First dialogue didn't settle.");
            Check(!perspective.IsMeetingView && peers.Any(p => p.activeSelf), "First dialogue incorrectly used the private meeting.");
            Supportive(conversation); CompleteQuiz(quiz); await Until(() => !session.IsTransitioning, "Return meeting didn't settle.");
            Check(flow.Stage == ExperienceFlowController.FlowStage.ReturnToMeeting && perspective.IsMeetingView && peers.All(p => !p.activeSelf) && board.text == initialBoard &&
                Vector3.Distance(initialEye, mode.ViewCamera.transform.position) < .001f && mode.SeatAnchor == perspective.TeacherSeat,
                "Return to original meeting did not match the opening.");
            await Capture("Returned-Meeting.png", panel);
            flow.Advance(); Supportive(conversation); CompleteQuiz(quiz); ending.Skip(); await Task.Delay(40); ending.Skip();
            Check(flow.Stage == ExperienceFlowController.FlowStage.Completed && session.IsCompletionMenuOpen && conversation.Results[source.conversationId] == openingResult &&
                quiz.ResultsByQuiz.Count == 2, "Opening-to-ending chain or records failed.");
            Field<UnityEngine.UI.Button>(ending, "restartButton").onClick.Invoke(); await Until(() => !session.IsTransitioning, "Restart didn't return to original meeting.");
            Check(flow.Stage == ExperienceFlowController.FlowStage.Ready && perspective.IsTeacherView && perspective.IsMeetingView && conversation.Results.Count == 0 &&
                quiz.ResultsByQuiz.Count == 0 && ending.Results.Count == 0, "Restart didn't restore teacher identity and clear results.");
            gm.Toggle(); Field<UnityEngine.UI.Button>(gm, "openingMeetingButton").onClick.Invoke();
            Check(flow.Stage == ExperienceFlowController.FlowStage.OpeningMeeting && !session.IsPaused, "GM opening entry failed.");
            gm.Toggle(); Field<UnityEngine.UI.Button>(gm, "memoryButton").onClick.Invoke();
            gm.Toggle(); Field<UnityEngine.UI.Button[]>(gm, "eventButtons")[2].onClick.Invoke();
            await Until(() => session.IsRunning && !session.IsTransitioning, "Event jump during opening didn't settle.");
            await Task.Delay(1400); Check(flow.Stage == ExperienceFlowController.FlowStage.Classroom && director.DistractionIndex == 2 && !perspective.IsTeacherView,
                "Cancelled opening callback resumed an old chapter.");
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Ready reset failed.");
            // Optional recordings on a linear conversation wait, pause, resume and stop correctly.
            copy = UnityEngine.Object.Instantiate(source); clip = AudioClip.Create("Opening verification silence", 88200, 1, 44100, false);
            copy.introduction[0].voice = copy.introduction[1].voice = clip; openingStep.conversation = copy;
            session.BeginOrResume(); var teacher = Field<AudioSource>(conversation, "teacherVoice"); var aaron = Field<AudioSource>(conversation, "aaronVoice");
            Check(teacher.isPlaying && teacher.spatialBlend == 0, "Opening teacher clip didn't play.");
            conversation.Advance(); Check(teacher.isPlaying, "Normal Next cut off opening recording.");
            session.PauseSession(); float time = teacher.time; await Task.Delay(150); Check(!teacher.isPlaying && Math.Abs(time - teacher.time) < .03f, "Opening recording didn't pause.");
            session.BeginOrResume(); await Until(() => aaron.isPlaying, "Opening clip didn't auto-advance to Aaron.");
            Check(aaron.spatialBlend == 1 && !teacher.isPlaying, "Opening actor audio routing failed.");
            session.EndSession(); await Task.Delay(150); Check(!teacher.isPlaying && !aaron.isPlaying && !conversation.IsActive, "Ending opening leaked recordings.");
            openingStep.conversation = source;
            Check(JsonUtility.ToJson(source) == signature, "Opening playback changed authored content.");
            Check(Camera.allCameras.Count(c => c.enabled) == 1 && UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(l => l.enabled) == 1, "Active camera/listener count changed.");
            string result = "PASS: teacher-view quiet opening; role text and placeholder actor; linear auto/manual narration with no choice records; pause/GM/replay; covered student-seat transition and explicit memory card; lecture waits for Continue; first dialogue after class; return matches original teacher seat/environment; both quizzes/reflection/completion/restart; direct GM opening/memory/event entries and cancellation; optional linear audio wait/pause/routing/stop; source asset unchanged; one camera/listener.";
            File.WriteAllText(Output + "/Desktop.txt", result); return result;
        }
        finally
        {
            gm.Close(); openingStep.conversation = source; flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Cleanup failed.");
            if (clip != null) UnityEngine.Object.Destroy(clip); if (copy != null) UnityEngine.Object.Destroy(copy);
        }
    }
}
