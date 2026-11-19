using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEngine;

public static class VerifyMeeting
{
    private const string Output = "Builds/Verification/Meeting";
    private static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);
    private static void Set(object o, string name, object value) => o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(o, value);
    private static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    private static async Task Until(Func<bool> condition, string why, float seconds = 12)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(20);
        Check(condition(), why);
    }
    private static void SkipTo(ClassroomConversationController c, ClassroomConversationController.ConversationPhase phase)
    {
        for (int i = 0; i < 20 && c.Phase != phase; i++) Check(c.DeveloperNextLine(), "Can't advance " + c.Phase);
        Check(c.Phase == phase, "Did not reach " + phase);
    }
    private static async Task Capture(string name, GameObject panel)
    {
        Canvas.ForceUpdateCanvases(); await Task.Delay(60);
        foreach (var text in panel.GetComponentsInChildren<TMP_Text>())
        {
            text.ForceMeshUpdate(); var size = text.GetRenderedValues();
            Check(!text.isTextOverflowing && size.x <= text.rectTransform.rect.width + 2 && size.y <= text.rectTransform.rect.height + 2,
                "Text overflow: " + text.text + " / " + size + " vs " + text.rectTransform.rect.size);
        }
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/" + name));
        await Task.Delay(250); Check(File.Exists(Output + "/" + name), "Missing capture " + name);
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first.");
        Directory.CreateDirectory(Output);
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var quiz = UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
        var gm = UnityEngine.Object.FindFirstObjectByType<DeveloperFlowPanel>();
        var view = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var first = flow.Definition.Get(ExperienceFlowController.FlowStage.DialogueOne).conversation;
        var second = flow.Definition.Get(ExperienceFlowController.FlowStage.DialogueTwo).conversation;
        string firstSignature = JsonUtility.ToJson(first), secondSignature = JsonUtility.ToJson(second);
        var peers = Field<GameObject[]>(perspective, "meetingHiddenObjects");
        var visibility = Field<bool[]>(perspective, "classroomVisibility");
        var board = Field<TMP_Text>(perspective, "contextBoard"); string boardText = Field<string>(perspective, "classroomBoardText");
        var panel = Field<GameObject>(conversation, "panel");
        var next = Field<UnityEngine.UI.Button>(session, "conversationContinue");
        var buttons = Field<UnityEngine.UI.Button[]>(conversation, "responseButtons");
        var pose = perspective.Aaron.GetComponent<AaronConversationPose>();
        AudioClip clip = null; ClassroomConversation copy = null;
        try
        {
            Check(second.Validate(out string why), why);
            Check(!view.IsHeadTracked && peers.Length > 0, "Use Desktop and configure the meeting context.");
            int frame = Time.frameCount; await Task.Delay(120); Check(Time.frameCount > frame, "Player loop is frozen.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueOne);
            await Until(() => !session.IsTransitioning, "First teacher seat did not settle.");
            SkipTo(conversation, ClassroomConversationController.ConversationPhase.Choosing);
            conversation.Choose(0); SkipTo(conversation, ClassroomConversationController.ConversationPhase.Explanation);
            conversation.Advance(); SkipTo(conversation, ClassroomConversationController.ConversationPhase.Choosing);
            conversation.Choose(1); SkipTo(conversation, ClassroomConversationController.ConversationPhase.Explanation); conversation.Advance();
            Check(flow.Stage == ExperienceFlowController.FlowStage.QuizOne, "First dialogue did not lead to quiz.");
            var firstResult = conversation.Results[first.conversationId];
            Check(firstResult.Completed && firstResult.Attempts.Count == 2, "First dialogue result incomplete.");
            for (int i = 0; i < quiz.Content.questions.Length; i++)
            { quiz.Answer(Array.FindIndex(quiz.Content.questions[i].answers, a => a.correct)); quiz.Advance(); }
            Check(flow.Stage == ExperienceFlowController.FlowStage.ReturnToMeeting && session.IsTransitioning && !perspective.IsMeetingView,
                "Return didn't force a fade from the first teacher seat.");
            flow.Advance(); Check(flow.Stage == ExperienceFlowController.FlowStage.ReturnToMeeting, "Advance bypassed fade.");
            await Until(() => perspective.IsMeetingView, "Meeting context never switched.");
            Check(perspective.FadeOpacity > .98f && peers.All(p => !p.activeSelf) && board.text.Contains("AFTER CLASS"),
                "Environment changed outside full cover or didn't become private.");
            session.PauseSession(); float alpha = perspective.FadeOpacity;
            await Task.Delay(160); Check(session.IsPaused && perspective.IsTransitioning && perspective.FadeOpacity == 0, "Pause did not suspend the meeting fade.");
            gm.Toggle(); gm.Close(); Check(session.IsPaused, "GM lost a prior pause.");
            session.BeginOrResume(); await Until(() => !session.IsTransitioning, "Meeting fade did not resume.");
            Check(perspective.IsTeacherView && perspective.IsMeetingView && perspective.Aaron.activeSelf, "Teacher identity lost.");
            await Capture("Return-to-Meeting.png", Field<GameObject>(session, "sessionPanel"));
            var seat = view.SeatAnchor; int revision = director.PlaybackRevision;
            session.BeginOrResume();
            Check(flow.Stage == ExperienceFlowController.FlowStage.DialogueTwo && conversation.Content == second && !session.IsTransitioning,
                "Return didn't start second dialogue in the same seat.");
            Check(conversation.FirstChoiceId == null && conversation.Attempts.Count == 0 && conversation.Results[first.conversationId] == firstResult,
                "Second dialogue overwrote first dialogue records.");
            SkipTo(conversation, ClassroomConversationController.ConversationPhase.Choosing);
            session.BeginOrResume(); flow.Advance(); Check(conversation.Phase == ClassroomConversationController.ConversationPhase.Choosing, "Continue bypassed second choice.");
            await Capture("Second-Choices.png", panel);
            buttons[0].onClick.Invoke(); buttons[1].onClick.Invoke();
            Check(conversation.Attempts.Count == 1 && conversation.FirstChoiceId == second.responses[0].id, "Double choice submitted twice.");
            SkipTo(conversation, ClassroomConversationController.ConversationPhase.Explanation);
            Check(pose.TargetPose == ConversationPose.Withdrawn && next.GetComponentInChildren<TMP_Text>().text == "Try again", "Unsupportive result didn't offer retry.");
            await Capture("Second-Withdrawn.png", panel);
            next.onClick.Invoke(); SkipTo(conversation, ClassroomConversationController.ConversationPhase.Choosing);
            conversation.Choose(0); SkipTo(conversation, ClassroomConversationController.ConversationPhase.Explanation); next.onClick.Invoke();
            SkipTo(conversation, ClassroomConversationController.ConversationPhase.Choosing);
            float decision = conversation.PhaseElapsed;
            gm.Toggle(); await Task.Delay(180); conversation.Choose(1);
            Check(conversation.PhaseElapsed == decision && conversation.Attempts.Count == 2, "GM did not freeze the second dialogue."); gm.Close();
            conversation.Choose(1); SkipTo(conversation, ClassroomConversationController.ConversationPhase.Explanation);
            Check(pose.TargetPose == ConversationPose.Relieved && conversation.AttemptNumber == 3 && conversation.Attempts.Count == 3 &&
                conversation.FirstChoiceId == second.responses[0].id && conversation.LastChoiceId == second.responses[1].id,
                "Supportive retry lost first answer or expected pose.");
            await Capture("Second-Supportive.png", panel);
            Check(view.SeatAnchor == seat && director.PlaybackRevision == revision && peers.All(p => !p.activeSelf), "Local retries restarted classroom/context.");
            next.onClick.Invoke();
            Check(flow.Stage == ExperienceFlowController.FlowStage.QuizTwo && !conversation.IsActive && !Field<GameObject>(conversation, "dimmer").activeSelf,
                "Second dialogue did not hand off to quiz 2 placeholder.");
            var secondResult = conversation.Results[second.conversationId];
            Check(secondResult.Completed && secondResult.Attempts.Count == 3 && conversation.Results[first.conversationId] == firstResult,
                "Two completed dialogues didn't retain separate results.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueTwo);
            SkipTo(conversation, ClassroomConversationController.ConversationPhase.Choosing);
            Check(conversation.FirstChoiceId == null && conversation.Results[first.conversationId] == firstResult, "Fresh second run cleared first dialogue.");
            conversation.Choose(1); SkipTo(conversation, ClassroomConversationController.ConversationPhase.Explanation); next.onClick.Invoke();
            Check(flow.Stage == ExperienceFlowController.FlowStage.QuizTwo && conversation.AttemptNumber == 1, "Correct first choice forced retry.");
            // GM dialogue tools target the currently loaded second conversation.
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueTwo);
            gm.Toggle(); Field<UnityEngine.UI.Button>(gm, "nextDialogueButton").onClick.Invoke();
            Check(conversation.Content == second && conversation.Phase == ClassroomConversationController.ConversationPhase.Introduction, "GM next line targeted wrong conversation.");
            gm.Toggle(); Field<UnityEngine.UI.Button>(gm, "replayDialogueButton").onClick.Invoke();
            Check(conversation.AttemptNumber == 2 && conversation.Content == second, "GM replay targeted wrong conversation.");
            // Leaving the meeting restores classroom context, including originally disabled peers.
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueOne);
            await Until(() => !session.IsTransitioning, "Return to first context did not settle.");
            Check(!perspective.IsMeetingView && board.text == boardText && peers.Select((p, i) => p.activeSelf == visibility[i]).All(v => v),
                "First dialogue retained the after-class backdrop.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.ReturnToMeeting); session.EndSession();
            await Task.Delay(1500); Check(flow.Stage == ExperienceFlowController.FlowStage.Ended && !perspective.IsTransitioning && !perspective.IsMeetingView,
                "Cancelled early meeting transition fired later.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.ReturnToMeeting);
            await Until(() => perspective.IsMeetingView, "Meeting context did not switch for late cancellation.");
            session.StartClassroomImmediately();
            await Until(() => session.IsRunning && !session.IsTransitioning, "Late cancellation didn't restore classroom.");
            Check(!perspective.IsMeetingView && !perspective.IsTeacherView && board.text == boardText && peers.Select((p, i) => p.activeSelf == visibility[i]).All(v => v),
                "Classroom jump leaked meeting context.");
            // Optional audio uses the second asset's clips and is cancelled on navigation.
            copy = ScriptableObject.CreateInstance<ClassroomConversation>(); JsonUtility.FromJsonOverwrite(secondSignature, copy);
            clip = AudioClip.Create("Second conversation verification silence", 88200, 1, 44100, false);
            copy.introduction[0].voice = copy.introduction[1].voice = clip;
            flow.Definition.Get(ExperienceFlowController.FlowStage.DialogueTwo).conversation = copy;
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueTwo);
            await Until(() => !session.IsTransitioning, "Recorded second dialogue did not settle.");
            var teacher = Field<AudioSource>(conversation, "teacherVoice"); var aaron = Field<AudioSource>(conversation, "aaronVoice");
            Check(teacher.isPlaying, "Second asset's teacher clip did not play.");
            session.PauseSession(); float time = teacher.time; await Task.Delay(150);
            Check(!teacher.isPlaying && Math.Abs(teacher.time - time) < .03f, "Second teacher clip didn't pause."); session.BeginOrResume();
            conversation.DeveloperNextLine(); Check(aaron.isPlaying && !teacher.isPlaying, "Second asset's Aaron clip didn't route correctly.");
            gm.Toggle(); Field<UnityEngine.UI.Button[]>(gm, "eventButtons")[3].onClick.Invoke();
            Check(!teacher.isPlaying && !aaron.isPlaying && !conversation.IsActive, "GM event jump leaked second dialogue audio.");
            await Until(() => session.IsRunning && !session.IsTransitioning, "GM event jump didn't finish seating.");
            Check(!perspective.IsMeetingView && peers.Select((p, i) => p.activeSelf == visibility[i]).All(v => v), "GM event didn't restore the class.");
            Check(JsonUtility.ToJson(first) == firstSignature && JsonUtility.ToJson(second) == secondSignature, "Authored conversations changed.");
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Restart did not settle.");
            Check(conversation.Results.Count == 0, "Full restart retained prior session's dialogue results.");
            Check(Camera.allCameras.Count(c => c.enabled) == 1 && UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(l => l.enabled) == 1,
                "Camera/listener count changed.");
            string result = "PASS: first dialogue and quiz feed forced meeting fade; classroom context changes only under black cover; teacher identity and seat preserved; peer visibility and board restored; pause/GM and early/late transition cancellation; second dialogue A/repeated A/B and correct-first paths; text layout; two independent dialogue result records; GM next/replay/jumps; optional second-asset audio pause/routing/stop; no class restart on local retry; source assets unchanged; full restart clears results; one camera/listener.";
            File.WriteAllText(Output + "/Desktop.txt", result); return result;
        }
        finally
        {
            gm.Close(); flow.Definition.Get(ExperienceFlowController.FlowStage.DialogueTwo).conversation = second;
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Cleanup did not settle.");
            if (clip != null) UnityEngine.Object.Destroy(clip);
            if (copy != null) UnityEngine.Object.Destroy(copy);
        }
    }
}
