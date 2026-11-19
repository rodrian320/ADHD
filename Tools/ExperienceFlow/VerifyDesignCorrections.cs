using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEngine;

public static class VerifyDesignCorrections
{
    private const string Output = "Builds/Verification/DesignCorrections";
    private static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    private static void Check(bool condition, string reason) { if (!condition) throw new Exception(reason); }
    private static async Task Until(Func<bool> condition, string reason)
    {
        float end = Time.realtimeSinceStartup + 15;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(30);
        Check(condition(), reason);
    }
    private static void Layout(GameObject panel)
    {
        Canvas.ForceUpdateCanvases();
        foreach (var text in panel.GetComponentsInChildren<TMP_Text>())
        {
            text.ForceMeshUpdate();
            Check(!text.isTextOverflowing, "Text overflow: " + text.transform.parent.name + "/" + text.name + ": " + text.text);
        }
        foreach (var button in panel.GetComponentsInChildren<UnityEngine.UI.Button>())
            Check(((RectTransform)button.transform).rect.height >= 25, "Small or empty button: " + button.name);
    }
    public static async Task<object> Menus()
    {
        Check(Application.isPlaying, "Enter Play first."); Directory.CreateDirectory(Output);
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var menus = UnityEngine.Object.FindFirstObjectByType<ExperienceMenuController>();
        var comfort = UnityEngine.Object.FindFirstObjectByType<ExperienceComfortController>();
        var gm = UnityEngine.Object.FindFirstObjectByType<DeveloperFlowPanel>();
        gm.Close(); flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Initial teacher seat.");
        session.BeginOrResume();
        Check(menus.IsSetup && flow.Stage == ExperienceFlowController.FlowStage.Ready, "Begin bypassed setup.");
        Layout(Field<GameObject>(menus, "panel"));
        Field<UnityEngine.UI.Button>(menus, "practiceButton").onClick.Invoke(); Check(menus.HasPracticed, "Practice click.");
        comfort.ChangeSubtitleSize(1); comfort.ChangeDialogueVolume(-1); comfort.ChangeEffectsVolume(-1);
        comfort.ToggleAudio(); comfort.ToggleVisuals(); comfort.ChangeHand();
        Check(comfort.ReducedAudio && comfort.ReducedVisuals && !comfort.IsPreferredHand(false) && comfort.IsPreferredHand(true), "Comfort controls.");
        Layout(Field<GameObject>(menus, "panel"));
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/Comfort-Setup.png")); await Task.Delay(200);
        Field<UnityEngine.UI.Button>(menus, "doneButton").onClick.Invoke();
        Check(!menus.IsOpen && session.IsFlowStep, "Setup didn't start story.");
        session.PauseSession();
        Check(Field<UnityEngine.UI.Button>(menus, "resetViewButton").gameObject.activeInHierarchy, "Pause has no Reset View.");
        Layout(Field<GameObject>(session, "sessionPanel"));
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/Pause-Menu.png")); await Task.Delay(150);
        menus.OpenSettings();
        Check(menus.IsOpen && session.IsPaused, "Settings lost pause.");
        menus.Back(); Check(!menus.IsOpen && session.IsPaused, "Back resumed story.");
        session.BeginOrResume();
        flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Classroom);
        await Until(() => session.IsRunning && !session.IsTransitioning, "Classroom start.");
        var bindings = UnityEngine.Object.FindObjectsByType<ComfortAudioOutput>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < 9; i++) comfort.ChangeDialogueVolume(-1);
        await Task.Delay(350);
        Check(bindings.Where(b => b.Kind == ExperienceAudioKind.Dialogue && b.isActiveAndEnabled).All(b => b.TargetGain < .001f), "Dialogue mute.");
        for (int i = 0; i < 10; i++) comfort.ChangeDialogueVolume(1);
        await Task.Delay(350);
        Check(bindings.Any(b => b.Kind == ExperienceAudioKind.Dialogue && b.isActiveAndEnabled && b.TargetGain > .9f), "Audio gain didn't restore.");
        session.PauseSession(); menus.OpenSettings(); gm.Toggle();
        Check(gm.IsOpen && !menus.IsOpen && session.IsPaused, "GM over settings."); gm.Close();
        Check(session.IsPaused, "GM resumed preexisting pause.");
        Field<UnityEngine.UI.Button>(menus, "restartSceneButton").onClick.Invoke();
        await Until(() => session.IsRunning && !session.IsTransitioning, "Restart current scene.");
        Check(flow.Stage == ExperienceFlowController.FlowStage.Classroom, "Restart scene changed chapter.");
        flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Restart cleanup.");
        Check(comfort.ReducedVisuals, "Restart reset comfort settings.");
        comfort.ToggleAudio(); comfort.ToggleVisuals(); comfort.ChangeSubtitleSize(-1); comfort.ChangeEffectsVolume(1);
        comfort.ChangeHand(); comfort.ChangeHand();
        const string result = "PASS: Begin opens comfort setup; selection practice; all settings, subtitle scaling, independent audio mute/restore, hand preference, pause/settings/back, GM over settings, restart current scene, full restart keeps settings; no text overflow.";
        File.WriteAllText(Output + "/Menus.txt", result); return result;
    }

    public static async Task<object> Story()
    {
        Check(Application.isPlaying, "Enter Play first."); Directory.CreateDirectory(Output);
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var subtitles = UnityEngine.Object.FindFirstObjectByType<LectureSubtitlePresenter>();
        var lecture = Field<AudioSource>(director, "teacherInstruction");
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Story reset.");
        flow.DeveloperGoTo(ExperienceFlowController.FlowStage.OpeningContext);
        await Task.Delay(400);
        Check(flow.IsCaptionStage && Field<CanvasGroup>(flow, "captionGroup").alpha > 0 && !lecture.isPlaying, "Opening caption.");
        Layout(Field<GameObject>(flow, "captionPanel"));
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/Opening-Caption.png")); await Task.Delay(150);
        session.PauseSession(); float elapsed = Field<float>(flow, "captionElapsed");
        await Task.Delay(250); Check(Field<float>(flow, "captionElapsed") == elapsed, "Caption timer advanced while paused.");
        session.BeginOrResume();
        await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Introduction, "Automatic opening conversation.");
        while (flow.Stage == ExperienceFlowController.FlowStage.OpeningMeeting) Check(conversation.DeveloperNextLine(), "Opening line.");
        await Until(() => session.IsClassroomPreview, "Classroom audio preview.");
        Check(session.IsTransitioning && lecture.isPlaying && !session.IsRunning && perspective.FadeOpacity > 0, "Audio didn't start before reveal.");
        float previewTime = lecture.time;
        session.PauseSession(); await Task.Delay(200);
        Check(Mathf.Abs(lecture.time - previewTime) < .12f, "Preview audio did not pause.");
        session.BeginOrResume();
        await Until(() => !session.IsTransitioning, "Memory reveal."); await Task.Delay(250);
        Layout(Field<GameObject>(flow, "captionPanel"));
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/Memory-Caption.png")); await Task.Delay(150);
        await Until(() => session.IsRunning && !session.IsTransitioning, "Memory didn't continue automatically.");
        Check(flow.Stage == ExperienceFlowController.FlowStage.Classroom && lecture.time > previewTime + 1, "Lecture restarted at memory handoff.");
        Check(subtitles.Content.Validate(out _), "Invalid sentence timeline.");
        foreach (float time in new[] { 1f, 4f, 12f, 80f, 180f })
        {
            lecture.time = time; await Task.Delay(120);
            int expected = Array.FindIndex(subtitles.Content.lines, l => lecture.time >= l.startSeconds && lecture.time < l.endSeconds);
            Check(subtitles.SentenceIndex == expected, "Subtitle seek didn't follow recording at " + time);
        }
        director.DeveloperJumpToEvent(0); await Task.Delay(1200);
        Check(subtitles.SentenceIndex >= 0 && Field<GameObject>(director, "dialoguePanel").activeInHierarchy, "Lecture and nearby captions couldn't coexist.");
        Layout(Field<GameObject>(subtitles, "panel"));
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/Concurrent-Subtitles.png")); await Task.Delay(200);
        var captionText = Field<TMP_Text>(subtitles, "text");
        foreach (var line in subtitles.Content.lines) { captionText.text = line.text; Layout(Field<GameObject>(subtitles, "panel")); }
        flow.DeveloperGoTo(ExperienceFlowController.FlowStage.ReturnToMeeting);
        await Until(() => flow.Stage == ExperienceFlowController.FlowStage.DialogueTwo && !session.IsTransitioning, "Return caption didn't resume conversation.");
        flow.DeveloperGoTo(ExperienceFlowController.FlowStage.ClassroomMemory);
        await Until(() => session.IsClassroomPreview, "Second preview.");
        flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueOne);
        await Until(() => !session.IsTransitioning, "Cancelled preview seat.");
        await Task.Delay(400);
        Check(!lecture.isPlaying && !session.IsClassroomPreview && flow.Stage == ExperienceFlowController.FlowStage.DialogueOne, "Cancelled preview leaked audio/callback.");
        var events = Field<AttentionDistraction[]>(director, "distractions");
        Check(events.Last().afterDialogue[0].text.Contains("essay") && events.Last().afterDialogue[0].clip.name.Contains("TEMP"), "Essay closing wasn't updated with matching placeholder voice.");
        flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Story cleanup.");
        const string result = "PASS: timed opening context and pause; automatic linear meeting; classroom audio under cover and pause; automatic memory handoff preserves playback position; lecture captions follow audio seeks and coexist with nearby dialogue; all lecture captions fit; automatic return to meeting; cancellation removes preview audio and callbacks; matching temporary essay closing.";
        File.WriteAllText(Output + "/Story.txt", result); return result;
    }

    private static void SkipSpokenLines(ClassroomConversationController conversation)
    {
        while (conversation.Phase == ClassroomConversationController.ConversationPhase.Introduction ||
            conversation.Phase == ClassroomConversationController.ConversationPhase.SelectedResponse ||
            conversation.Phase == ClassroomConversationController.ConversationPhase.Consequence)
            Check(conversation.DeveloperNextLine(), "Cannot skip a spoken line.");
    }
    public static async Task<object> Dialogue()
    {
        Check(Application.isPlaying, "Enter Play first."); Directory.CreateDirectory(Output);
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var actor = Field<AaronConversationPose>(conversation, "aaronPose");
        var marker = Field<GameObject>(actor, "writingMark");
        flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueOne);
        await Until(() => !session.IsTransitioning, "First dialogue seat.");
        SkipSpokenLines(conversation);
        Check(conversation.WantsPointer && !Field<UnityEngine.UI.Button>(conversation, "nextButton").gameObject.activeSelf, "Choices and Next visibility.");
        conversation.Choose(0); Check(!conversation.WantsPointer && !Field<GameObject>(conversation, "choices").activeSelf, "Choice UI remained during consequence.");
        SkipSpokenLines(conversation); await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation, "First reaction.");
        conversation.Advance();
        Check(conversation.Phase == ClassroomConversationController.ConversationPhase.ReplayPrompt, "Missing replay prompt.");
        Layout(Field<GameObject>(conversation, "panel")); conversation.Advance();
        Check(conversation.Phase == ClassroomConversationController.ConversationPhase.Choosing && conversation.AttemptNumber == 2 && conversation.Attempts.Count == 1, "Replay didn't return to choice.");
        conversation.Choose(1); SkipSpokenLines(conversation);
        Check(conversation.Phase == ClassroomConversationController.ConversationPhase.Reaction && marker.activeSelf, "No return-to-page action.");
        session.PauseSession(); var head = Field<Transform>(actor, "head").localRotation;
        await Task.Delay(200); Check(Field<Transform>(actor, "head").localRotation == head, "Actor moved during pause."); session.BeginOrResume();
        await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Writing reaction.");
        Check(marker.activeSelf && conversation.FirstChoiceId != conversation.LastChoiceId, "Writing mark or first choice lost.");
        Layout(Field<GameObject>(conversation, "panel"));
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/Writing-Consequence.png")); await Task.Delay(200);
        conversation.Advance(); Check(flow.Stage == ExperienceFlowController.FlowStage.QuizOne && !marker.activeSelf, "Quiz handoff didn't reset writing action.");
        flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueTwo);
        await Until(() => !session.IsTransitioning, "Second dialogue seat."); SkipSpokenLines(conversation);
        Vector3 rest = actor.transform.position;
        conversation.Choose(0); SkipSpokenLines(conversation); await Task.Delay(500);
        Check(actor.transform.position != rest, "Actor didn't begin leaving.");
        session.PauseSession(); Vector3 pausedPosition = actor.transform.position; await Task.Delay(200);
        Check(actor.transform.position == pausedPosition, "Leaving action didn't pause."); session.BeginOrResume();
        await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Unsupportive leaving reaction.");
        Check(actor.GetComponentsInChildren<Renderer>(true).All(r => !r.enabled), "Actor didn't leave scene.");
        Check(!Field<TMP_Text>(conversation, "difficulty").text.Contains("Executive dysfunction"), "Wrong branch label.");
        conversation.Advance(); conversation.Advance();
        Check(actor.transform.position == rest && actor.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled), "Replay didn't restore actor.");
        conversation.Choose(1); SkipSpokenLines(conversation);
        await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Supportive leaving reaction.");
        Check(Field<TMP_Text>(conversation, "difficulty").text.Contains("Executive dysfunction"), "Supportive label missing.");
        Layout(Field<GameObject>(conversation, "panel"));
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/Leaving-Consequence.png")); await Task.Delay(200);
        conversation.Advance(); Check(flow.Stage == ExperienceFlowController.FlowStage.QuizTwo, "Second quiz handoff.");
        flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Dialogue cleanup.");
        const string result = "PASS: automatic speech without per-line Next; choice/pointer visibility; explicit replay prompt returns to choice and preserves initial decision; writing action, marker and pause; both leaving consequences and pause; replay restores actor position/visibility; branch-specific difficulty labels; both quiz handoffs; text fits.";
        File.WriteAllText(Output + "/Dialogue.txt", result); return result;
    }

    public static async Task<object> Cues()
    {
        Check(Application.isPlaying, "Enter Play first."); Directory.CreateDirectory(Output);
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var guidance = UnityEngine.Object.FindFirstObjectByType<AttentionCueController>();
        var comfort = UnityEngine.Object.FindFirstObjectByType<ExperienceComfortController>();
        var swarm = UnityEngine.Object.FindFirstObjectByType<AttentionSwarmHint>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var desktop = Field<ClassroomViewController>(mode, "activeView") as DesktopLookController;
        Check(desktop != null, "Run cues in Desktop mode.");
        flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Classroom);
        await Until(() => session.IsRunning && !session.IsTransitioning, "Cue classroom start.");
        var events = Field<AttentionDistraction[]>(director, "distractions");
        director.DeveloperJumpToEvent(7);
        Vector3 direction = Vector3.ProjectOnPlane(events[7].target.position - mode.ViewCamera.transform.position, Vector3.up);
        float toward = Vector3.SignedAngle(Vector3.forward, direction, Vector3.up);
        Set(desktop, "viewYaw", toward + 160); Set(desktop, "viewPitch", 0f);
        await Task.Delay(500);
        Check(guidance.Level == 1 && guidance.VisualStrength == 0 && swarm.VisibleAlpha == 0, "Visual cue started before natural sound period.");
        await Until(() => guidance.Level == 2, "Subtle cue didn't appear.");
        Check(guidance.VisualStrength == guidance.Profile.subtleVisualStrength, "Subtle cue strength.");
        session.PauseSession(); float elapsed = guidance.Elapsed;
        await Task.Delay(250); Check(guidance.Elapsed == elapsed, "Cue escalation advanced while paused."); session.BeginOrResume();
        await Until(() => guidance.Level == 3, "Stronger cue didn't appear.");
        var source = events[7].sound;
        Check(guidance.GainFor(source) <= guidance.Profile.maximumStimulusGain &&
            guidance.GainFor(source) > guidance.Profile.naturalAudioGain * guidance.Profile.maximumStimulusGain, "Audio cue didn't increase within authored maximum.");
        Set(desktop, "viewYaw", toward);
        var vertical = events[7].target.position - mode.ViewCamera.transform.position;
        Set(desktop, "viewPitch", -Mathf.Asin(vertical.normalized.y) * Mathf.Rad2Deg);
        await Until(() => guidance.Acquired, "Looking at source didn't acquire cue.");
        Check(guidance.Level == 0 && guidance.VisualStrength == 0 &&
            guidance.GainFor(source) <= guidance.Profile.noticedAudioGain * guidance.Profile.maximumStimulusGain, "Cue didn't reduce after gaze.");
        director.DeveloperJumpToEvent(7); Set(desktop, "viewYaw", toward + 160);
        comfort.ToggleVisuals(); comfort.ToggleAudio();
        await Until(() => guidance.Level == 2, "Reduced cue stage."); await Task.Delay(250);
        Check(swarm.VisibleAlpha <= guidance.VisualStrength * comfort.VisualScale + .02f, "Reduced visuals didn't reduce particles.");
        Check(source.GetComponent<ComfortAudioOutput>().TargetGain <= comfort.Profile.reducedEffectVolume, "Reduced audio didn't cap cue gain.");
        comfort.ToggleVisuals(); comfort.ToggleAudio();
        director.DeveloperJumpToEvent(6); Set(desktop, "viewYaw", 160f); Set(desktop, "viewPitch", 0f);
        await Until(() => Field<GameObject>(guidance, "returnPrompt").activeInHierarchy, "Missing delayed return-to-teacher prompt.");
        Layout(Field<GameObject>(guidance, "returnPrompt"));
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/Return-To-Teacher.png")); await Task.Delay(200);
        flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueOne);
        await Until(() => !session.IsTransitioning, "Cue cleanup seat."); await Task.Delay(100);
        Check(!Field<GameObject>(guidance, "returnPrompt").activeSelf && swarm.VisibleAlpha == 0, "Cue leaked into conversation.");
        flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Cue cleanup.");
        const string result = "PASS: natural sound before two-second visual cue; subtle and stronger levels; authored audio maximum; gaze reduces audio and visual cue; pause freezes escalation; comfort reduces cue gain/particles; delayed return-to-teacher prompt; no cue leakage into dialogue.";
        File.WriteAllText(Output + "/Cues.txt", result); return result;
    }

    public static async Task<object> Typography()
    {
        var comfort = UnityEngine.Object.FindFirstObjectByType<ExperienceComfortController>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        int originalSize = comfort.SubtitleSize;
        try
        {
            comfort.ChangeSubtitleSize(1);
            foreach (var stage in new[] { ExperienceFlowController.FlowStage.DialogueOne, ExperienceFlowController.FlowStage.DialogueTwo })
            {
                for (int choice = 0; choice < 2; choice++)
                {
                    flow.DeveloperGoTo(stage); await Until(() => !session.IsTransitioning, "Typography seat."); SkipSpokenLines(conversation);
                    Layout(Field<GameObject>(conversation, "panel"));
                    foreach (var button in Field<UnityEngine.UI.Button[]>(conversation, "responseButtons"))
                    {
                        var text = button.GetComponentInChildren<TMP_Text>(); text.ForceMeshUpdate();
                        Check(text.textInfo.lineCount <= 3, "Dialogue card exceeds three lines: " + text.text);
                    }
                    conversation.Choose(choice); SkipSpokenLines(conversation);
                    await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Typography consequence.");
                    Layout(Field<GameObject>(conversation, "panel"));
                }
            }
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Classroom);
            await Until(() => session.IsRunning && !session.IsTransitioning, "Typography classroom.");
            var presenter = UnityEngine.Object.FindFirstObjectByType<LectureSubtitlePresenter>();
            var panel = Field<GameObject>(presenter, "panel"); panel.SetActive(true);
            foreach (var line in presenter.Content.lines) { Field<TMP_Text>(presenter, "text").text = line.text; Layout(panel); }
            const string result = "PASS: every dialogue card uses at most three lines; all four explanations and every lecture caption fit at Large subtitle size.";
            File.WriteAllText(Output + "/Typography.txt", result); return result;
        }
        finally
        {
            comfort.ChangeSubtitleSize(originalSize - comfort.SubtitleSize);
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Typography cleanup.");
        }
    }

    public static async Task<object> LearningData()
    {
        Check(Application.isPlaying, "Enter Play first.");
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var menus = UnityEngine.Object.FindFirstObjectByType<ExperienceMenuController>();
        var learning = UnityEngine.Object.FindFirstObjectByType<ExperienceLearningSession>();
        var quiz = UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var ending = UnityEngine.Object.FindFirstObjectByType<ExperienceEndingController>();
        flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Learning data reset.");
        Check(learning.AnonymousSessionId == null && learning.Capture().Quizzes.Count == 0, "Ready has stale learning data.");
        session.BeginOrResume(); Field<UnityEngine.UI.Button>(menus, "doneButton").onClick.Invoke();
        string firstId = learning.AnonymousSessionId;
        Check(Guid.TryParseExact(firstId, "N", out _), "Missing anonymous session identifier.");
        flow.DeveloperGoTo(ExperienceFlowController.FlowStage.QuizOne); await Until(() => !session.IsTransitioning, "Learning quiz seat.");
        quiz.Answer(Array.FindIndex(quiz.Content.questions[0].answers, a => !a.correct));
        var first = learning.Capture(); string quizId = quiz.Content.quizId;
        quiz.Advance(); quiz.Answer(Array.FindIndex(quiz.Content.questions[0].answers, a => a.correct));
        var second = learning.Capture();
        Check(first.Quizzes[quizId].Questions[0].Attempts.Count == 1 && second.Quizzes[quizId].Questions[0].Attempts.Count == 2,
            "Later retry mutated an earlier capture.");
        flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueOne); await Until(() => !session.IsTransitioning, "Learning dialogue seat.");
        SkipSpokenLines(conversation); conversation.Choose(0); SkipSpokenLines(conversation);
        await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Learning consequence.");
        var chosen = learning.Capture(); string conversationId = conversation.Content.conversationId;
        chosen.Conversations[conversationId].Attempts[0].responseId = "capture-edit";
        Check(conversation.Attempts[0].responseId != "capture-edit", "Capture shared mutable choice attempts.");
        flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Reflection); await Until(() => !session.IsTransitioning, "Learning reflection seat.");
        ending.Select(0); ending.Advance(); await Task.Delay(50); ending.Select(0); ending.Select(1); ending.Advance();
        var finished = learning.Capture();
        Check(finished.Completed && finished.Stopped && finished.AnonymousSessionId == firstId && finished.Reflections.Count == 2,
            "Unified completion/reflection record is incomplete.");
        flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Learning restart.");
        Check(learning.Capture().Conversations.Count == 0 && learning.AnonymousSessionId == null && finished.Reflections.Count == 2,
            "Restart corrupted the capture or retained live results.");
        session.BeginOrResume(); Field<UnityEngine.UI.Button>(menus, "doneButton").onClick.Invoke();
        Check(learning.AnonymousSessionId != firstId, "New story reused the anonymous identifier.");
        flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Learning data cleanup.");
        const string result = "PASS: anonymous ID starts with the story; all chapter records share a session; quiz/choice captures are detached from later mutations; unified reflection/completion state; restart clears live results and next story has a new ID; captures remain readable.";
        File.WriteAllText(Output + "/LearningData.txt", result); return result;
    }
}
