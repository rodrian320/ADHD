using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEngine;

public static class VerifyConversationOne
{
    private static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    private static void Check(bool ok, string why) { if (!ok) throw new Exception(why); }
    private static async Task Until(Func<bool> condition, string why, float seconds = 12)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(25);
        Check(condition(), why);
    }
    private static void SkipTo(ClassroomConversationController conversation, ClassroomConversationController.ConversationPhase phase)
    {
        for (int i = 0; i < 15 && conversation.Phase != phase; i++)
            Check(conversation.DeveloperNextLine(), "Could not skip a line from " + conversation.Phase);
        Check(conversation.Phase == phase, "Did not reach " + phase);
    }
    private static async Task Capture(string filename, GameObject panel, Camera camera, GameObject aaron)
    {
        Canvas.ForceUpdateCanvases();
        foreach (var text in panel.GetComponentsInChildren<TMP_Text>())
        {
            text.ForceMeshUpdate();
            var rendered = text.GetRenderedValues();
            Check(!text.isTextOverflowing && rendered.x <= text.rectTransform.rect.width + 2 && rendered.y <= text.rectTransform.rect.height + 2,
                "Text overflows: " + text.name + " / " + text.text + " / " + rendered + " vs " + text.rectTransform.rect.size);
        }
        var head = aaron.GetComponentsInChildren<Renderer>().First(r => r.name == "Head");
        var screen = camera.WorldToScreenPoint(head.bounds.center);
        Check(!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)panel.transform, screen, null), "Panel covers Aaron's face.");
        string path = Path.GetFullPath("Builds/Verification/ConversationOne/" + filename);
        ScreenCapture.CaptureScreenshot(path);
        await Task.Delay(250);
        Check(File.Exists(path), "Screenshot missing: " + filename);
    }

    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play in Desktop mode.");
        Directory.CreateDirectory("Builds/Verification/ConversationOne");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var gm = UnityEngine.Object.FindFirstObjectByType<DeveloperFlowPanel>();
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var view = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var pose = perspective.Aaron.GetComponent<AaronConversationPose>();
        var buttons = Field<UnityEngine.UI.Button[]>(conversation, "responseButtons");
        var next = Field<UnityEngine.UI.Button>(conversation, "nextButton");
        var panel = Field<GameObject>(conversation, "panel");
        var firstStep = flow.Definition.Get(ExperienceFlowController.FlowStage.DialogueOne);
        var original = firstStep.conversation;
        string signature = JsonUtility.ToJson(original);
        AudioClip voice = null;
        ClassroomConversation copy = null;
        try
        {
            Check(original.Validate(out string reason), reason);
            Check(!view.IsHeadTracked, "Use Desktop for visual checks.");
            gm.Close(); flow.RestartExperience();
            await Until(() => !session.IsTransitioning, "Start did not settle.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueOne);
            Check(conversation.Phase == ClassroomConversationController.ConversationPhase.WaitingForSeat, "Dialogue started before teacher arrival.");
            await Until(() => !session.IsTransitioning, "Teacher view did not settle.");
            int revision = director.PlaybackRevision;
            await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Choosing, "Introduction did not play automatically.");
            Check(!next.gameObject.activeSelf && buttons.All(b => b.gameObject.activeInHierarchy), "Choices are not exclusive with Next.");
            Check(buttons[0].colors.normalColor == buttons[1].colors.normalColor, "Choices reveal their outcome through colour.");
            session.BeginOrResume();
            Check(conversation.Phase == ClassroomConversationController.ConversationPhase.Choosing, "Continue bypassed a required choice.");
            float decision = conversation.PhaseElapsed;
            session.PauseSession(); conversation.Choose(0);
            await Task.Delay(200);
            Check(conversation.Attempts.Count == 0 && conversation.PhaseElapsed == decision, "Paused choice or decision time advanced.");
            session.BeginOrResume();
            await Capture("Choices.png", panel, view.ViewCamera, perspective.Aaron);
            buttons[0].onClick.Invoke(); buttons[1].onClick.Invoke();
            Check(conversation.Attempts.Count == 1 && conversation.FirstChoiceId == original.responses[0].id &&
                conversation.LastChoiceId == original.responses[0].id, "Double click selected two responses.");
            gm.Toggle(); Field<UnityEngine.UI.Button>(gm, "nextDialogueButton").onClick.Invoke();
            Check(!gm.IsOpen && !session.IsPaused && conversation.Phase == ClassroomConversationController.ConversationPhase.Consequence,
                "GM Next line failed.");
            await Task.Delay(200);
            var head = Field<Transform>(pose, "head");
            session.PauseSession();
            Quaternion headRotation = head.localRotation;
            float elapsed = conversation.PhaseElapsed;
            await Task.Delay(180);
            Check(Quaternion.Angle(headRotation, head.localRotation) < .001f && conversation.PhaseElapsed == elapsed, "Pause did not freeze the reaction.");
            session.BeginOrResume();
            SkipTo(conversation, ClassroomConversationController.ConversationPhase.Explanation);
            Check(pose.TargetPose == ConversationPose.Withdrawn && next.GetComponentInChildren<TMP_Text>().text == "Try again", "Unsupportive outcome is wrong.");
            await Capture("Withdrawn-Explanation.png", panel, view.ViewCamera, perspective.Aaron);
            next.onClick.Invoke();
            Check(conversation.AttemptNumber == 2 && conversation.FirstChoiceId == original.responses[0].id, "Retry erased the first choice.");
            Check(director.PlaybackRevision == revision && perspective.IsTeacherView && flow.Stage == ExperienceFlowController.FlowStage.DialogueOne,
                "Retry restarted the classroom or changed perspective.");
            SkipTo(conversation, ClassroomConversationController.ConversationPhase.Choosing);
            conversation.Choose(0);
            SkipTo(conversation, ClassroomConversationController.ConversationPhase.Explanation);
            next.onClick.Invoke();
            Check(conversation.AttemptNumber == 3 && conversation.Attempts.Count == 2, "Repeated unsupportive response deadlocked.");
            SkipTo(conversation, ClassroomConversationController.ConversationPhase.Choosing);
            conversation.Choose(1);
            SkipTo(conversation, ClassroomConversationController.ConversationPhase.Explanation);
            Check(conversation.FirstChoiceId == original.responses[0].id && conversation.LastChoiceId == original.responses[1].id &&
                conversation.Attempts.Count == 3 && pose.TargetPose == ConversationPose.Writing, "Supportive replay result is wrong.");
            await Task.Delay(250);
            await Capture("Supportive-Explanation.png", panel, view.ViewCamera, perspective.Aaron);
            next.onClick.Invoke();
            Check(flow.Stage == ExperienceFlowController.FlowStage.QuizOne && !conversation.IsActive && !Field<GameObject>(conversation, "dimmer").activeSelf,
                "Supportive result did not hand off cleanly.");

            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueOne);
            await Until(() => !session.IsTransitioning, "Fresh conversation did not settle.");
            Check(conversation.FirstChoiceId == null && conversation.Attempts.Count == 0 && conversation.AttemptNumber == 1, "Fresh entry retained old answers.");
            SkipTo(conversation, ClassroomConversationController.ConversationPhase.Choosing);
            conversation.Choose(1);
            SkipTo(conversation, ClassroomConversationController.ConversationPhase.Explanation);
            next.onClick.Invoke();
            Check(flow.Stage == ExperienceFlowController.FlowStage.QuizOne && conversation.AttemptNumber == 1, "Supportive first choice forced a replay.");

            // Optional recordings use a private runtime copy, never the authored asset.
            copy = ScriptableObject.CreateInstance<ClassroomConversation>();
            JsonUtility.FromJsonOverwrite(signature, copy);
            voice = AudioClip.Create("Conversation verification silence", 88200, 1, 44100, false);
            copy.introduction[0].voice = copy.introduction[1].voice = voice;
            firstStep.conversation = copy;
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueOne);
            await Until(() => !session.IsTransitioning, "Recorded conversation did not settle.");
            var teacher = Field<AudioSource>(conversation, "teacherVoice");
            var aaron = Field<AudioSource>(conversation, "aaronVoice");
            await Task.Delay(150);
            Check(teacher.isPlaying && teacher.spatialBlend == 0, "Teacher recording did not play from the player.");
            session.PauseSession(); float time = teacher.time;
            await Task.Delay(180);
            Check(Mathf.Abs(teacher.time - time) < .03f, "Paused recording advanced.");
            session.BeginOrResume(); await Task.Delay(150);
            Check(teacher.isPlaying && teacher.time > time, "Recording did not resume.");
            conversation.DeveloperNextLine();
            Check(aaron.isPlaying && aaron.spatialBlend == 1 && !teacher.isPlaying, "Aaron voice routing is wrong.");
            gm.Toggle(); Field<UnityEngine.UI.Button>(gm, "replayDialogueButton").onClick.Invoke();
            Check(conversation.Phase == ClassroomConversationController.ConversationPhase.Introduction && conversation.AttemptNumber == 2,
                "GM Replay failed.");
            gm.Toggle(); Field<UnityEngine.UI.Button[]>(gm, "eventButtons")[2].onClick.Invoke();
            Check(!conversation.IsActive && !teacher.isPlaying && !aaron.isPlaying, "Leaving dialogue leaked audio.");
            await Until(() => session.IsRunning && !session.IsTransitioning, "GM classroom return failed.");
            Check(director.DistractionIndex == 2 && pose.TargetPose == ConversationPose.Neutral, "GM return kept a stale reaction.");
            Check(JsonUtility.ToJson(original) == signature, "Verification modified authored content.");
            string result = "PASS: text-only introduction plays automatically; both neutral-looking choice cards; no Continue bypass; choice time and pose freeze during pause; duplicate selection ignored; unsupportive consequence, explanation and repeated local retries; first choice retained; supportive first/replayed choices continue; fresh entry resets attempts; optional 2D teacher / 3D Aaron recordings pause/resume; GM next/replay/exit; no classroom restart during replay; no stale audio, dimmer or poses; authored content unchanged. Choices.png and both explanation screenshots checked for text overflow and face clearance. Real Quest comfort and final recordings remain to be checked.";
            File.WriteAllText("Builds/Verification/ConversationOne/Desktop.txt", result);
            return result;
        }
        finally
        {
            gm.Close(); conversation.Stop(); firstStep.conversation = original;
            flow.RestartExperience();
            await Until(() => !session.IsTransitioning, "Cleanup did not settle.");
            if (voice != null) UnityEngine.Object.Destroy(voice);
            if (copy != null) UnityEngine.Object.Destroy(copy);
        }
    }
}
