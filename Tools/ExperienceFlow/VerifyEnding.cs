using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEngine;

public static class VerifyEnding
{
    private const string Output = "Builds/Verification/Ending";
    private static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(o);
    private static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    private static async Task Until(Func<bool> condition, string why)
    {
        float end = Time.realtimeSinceStartup + 12;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(25);
        Check(condition(), why);
    }
    private static void CheckLayout(GameObject panel)
    {
        Canvas.ForceUpdateCanvases();
        foreach (var text in panel.GetComponentsInChildren<TMP_Text>())
        {
            text.ForceMeshUpdate(); var size = text.GetRenderedValues();
            Check(!text.isTextOverflowing && size.x <= text.rectTransform.rect.width + 2 && size.y <= text.rectTransform.rect.height + 2,
                "Text overflows: " + text.text + " / " + size + " vs " + text.rectTransform.rect.size);
        }
    }
    private static async Task Capture(string name, GameObject panel)
    {
        CheckLayout(panel); ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/" + name));
        await Task.Delay(250); Check(File.Exists(Output + "/" + name), "Missing screenshot " + name);
    }
    private static async Task SupportiveConversation(ClassroomConversationController conversation)
    {
        while (conversation.Phase != ClassroomConversationController.ConversationPhase.Choosing) Check(conversation.DeveloperNextLine(), "Couldn't skip intro.");
        conversation.Choose(Array.FindIndex(conversation.Content.responses, r => r.allowsProgress));
        while (conversation.Phase == ClassroomConversationController.ConversationPhase.SelectedResponse || conversation.Phase == ClassroomConversationController.ConversationPhase.Consequence) Check(conversation.DeveloperNextLine(), "Couldn't skip consequences.");
        await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Consequence reaction failed.");
        conversation.Advance();
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first."); Directory.CreateDirectory(Output);
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var quiz = UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
        var ending = UnityEngine.Object.FindFirstObjectByType<ExperienceEndingController>();
        var gm = UnityEngine.Object.FindFirstObjectByType<DeveloperFlowPanel>();
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var q1 = flow.Definition.Get(ExperienceFlowController.FlowStage.QuizOne).quiz;
        var q2 = flow.Definition.Get(ExperienceFlowController.FlowStage.QuizTwo).quiz;
        string signature1 = JsonUtility.ToJson(q1), signature2 = JsonUtility.ToJson(q2);
        var reflection = flow.Definition.Get(ExperienceFlowController.FlowStage.Reflection).reflection;
        var content = Field<ExperienceEndingContent>(ending, "ending");
        string reflectionSignature = JsonUtility.ToJson(reflection), endingSignature = JsonUtility.ToJson(content);
        var next = Field<UnityEngine.UI.Button>(quiz, "nextButton");
        var options = Field<UnityEngine.UI.Button[]>(ending, "answerButtons");
        try
        {
            int frame = Time.frameCount; await Task.Delay(150); Check(Time.frameCount > frame, "Player loop frozen.");
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Initial seat failed.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.QuizOne); await Until(() => !session.IsTransitioning, "Quiz 1 seat failed.");
            for (int i = 0; i < q1.questions.Length; i++) { quiz.Answer(Array.FindIndex(q1.questions[i].answers, a => a.correct)); quiz.Advance(); }
            var firstQuiz = quiz.ResultsByQuiz[q1.quizId];
            await Until(() => flow.Stage == ExperienceFlowController.FlowStage.DialogueTwo && !session.IsTransitioning, "Meeting fade/caption failed."); await SupportiveConversation(conversation);
            Check(flow.Stage == ExperienceFlowController.FlowStage.QuizTwo && quiz.Content == q2 && perspective.IsMeetingView && quiz.QuestionIndex == 0,
                "Second dialogue didn't start quiz 2 in the meeting context.");
            Check(quiz.ResultsByQuiz[q1.quizId] == firstQuiz && firstQuiz.Completed && firstQuiz.Questions.All(q => q.Attempts.Count == 1), "Quiz 2 overwrote quiz 1.");
            session.BeginOrResume(); flow.Advance(); Check(quiz.QuestionIndex == 0 && quiz.Phase == LearningQuizController.QuizPhase.Question, "Quiz 2 bypassed an unanswered question.");
            float timer = quiz.DecisionSeconds; gm.Toggle(); await Task.Delay(150); quiz.Answer(1);
            Check(quiz.DecisionSeconds == timer && quiz.Results[0].Attempts.Count == 0, "Quiz 2 GM pause failed."); gm.Close();
            await Capture("Quiz-Two.png", quiz.Panel); int revision = director.PlaybackRevision;
            for (int q = 0; q < q2.questions.Length; q++)
            {
                for (int a = 0; a < q2.questions[q].answers.Length; a++)
                {
                    if (q2.questions[q].answers[a].correct) continue;
                    quiz.Answer(a); quiz.Answer(a); CheckLayout(quiz.Panel);
                    Check(quiz.QuestionIndex == q && quiz.Phase == LearningQuizController.QuizPhase.Feedback, "Wrong answer advanced quiz 2.");
                    session.PauseSession(); session.BeginOrResume(); next.onClick.Invoke();
                    Check(quiz.QuestionIndex == q && quiz.Phase == LearningQuizController.QuizPhase.Question, "Quiz 2 retry lost current question.");
                }
                quiz.Answer(Array.FindIndex(q2.questions[q].answers, a => a.correct)); CheckLayout(quiz.Panel); next.onClick.Invoke();
            }
            Check(flow.Stage == ExperienceFlowController.FlowStage.Reflection && ending.Phase == ExperienceEndingController.EndingPhase.Reflection &&
                quiz.ResultsByQuiz[q2.quizId].Completed && quiz.ResultsByQuiz[q2.quizId].Questions.All(q => q.IsCorrect && q.Attempts.Count == 4), "Quiz 2 didn't complete all questions.");
            Check(quiz.ResultsByQuiz[q1.quizId] == firstQuiz && director.PlaybackRevision == revision, "Quiz 2 retries restarted earlier content.");
            ending.Select(0); ending.Select(1);
            Check(options.Count(b => b.gameObject.activeSelf && b.GetComponentInChildren<TMP_Text>().text.StartsWith("Selected:")) == 1, "Single-choice reflection selected multiple answers.");
            ending.Select(0); timer = ending.DecisionSeconds; session.PauseSession(); await Task.Delay(150); ending.Select(1); ending.Advance();
            Check(ending.QuestionIndex == 0 && ending.DecisionSeconds == timer, "Paused reflection advanced.");
            gm.Toggle(); gm.Close(); Check(session.IsPaused, "GM lost reflection's manual pause."); session.BeginOrResume();
            await Capture("Reflection-One.png", ending.Panel);
            ending.Advance(); ending.Advance(); Check(ending.QuestionIndex == 1 && ending.Results.Count == 1, "Double Continue skipped a reflection question.");
            await Task.Delay(40); ending.Select(0); ending.Select(1); ending.Select(1); ending.Select(1);
            Check(options.Count(b => b.gameObject.activeSelf && b.GetComponentInChildren<TMP_Text>().text.StartsWith("Selected:")) == 2, "Multiple-choice reflection didn't toggle selections.");
            await Capture("Reflection-Multiple.png", ending.Panel); ending.Advance();
            Check(flow.Stage == ExperienceFlowController.FlowStage.Completed && session.IsCompletionMenuOpen && !session.IsFlowStep && ending.CompletionReached &&
                ending.ReflectionCompleted && ending.Results[1].SelectedAnswerIds.Count == 2 && !ending.Results[1].Skipped, "Reflection didn't preserve selections or complete.");
            Check(!quiz.Panel.activeSelf && !ending.Panel.activeSelf && !conversation.IsActive && !session.IsRunning, "Completion leaked story playback.");
            session.BeginOrResume(); flow.Advance(); Check(flow.Stage == ExperienceFlowController.FlowStage.Completed && !session.IsOpening, "Space/Continue restarted the completion screen.");
            await Capture("Completion.png", ending.CompletionPanel);
            gm.Toggle(); ending.OpenReview(); ending.EndExperience(); Check(ending.Phase == ExperienceEndingController.EndingPhase.Completion, "GM didn't block end-screen controls."); gm.Close();
            ending.OpenReview(); await Capture("Review.png", ending.CompletionPanel); ending.BackToCompletion();
            Check(ending.Phase == ExperienceEndingController.EndingPhase.Completion, "Review back failed.");
            ending.OpenReview();
            for (int i = 0; i < content.ideas.Length; i++) { CheckLayout(ending.CompletionPanel); ending.NextReview(); }
            Check(ending.Phase == ExperienceEndingController.EndingPhase.Completion && quiz.ResultsByQuiz[q1.quizId] == firstQuiz, "Review changed results or didn't return to end screen.");
            ending.EndExperience(); Check(Application.isPlaying && ending.Phase == ExperienceEndingController.EndingPhase.Ended && session.IsCompletionMenuOpen, "Editor end action failed.");
            Field<UnityEngine.UI.Button>(ending, "restartButton").onClick.Invoke(); await Until(() => !session.IsTransitioning, "End-screen restart didn't settle.");
            Check(flow.Stage == ExperienceFlowController.FlowStage.Ready && !session.IsCompletionMenuOpen && ending.Results.Count == 0 &&
                quiz.ResultsByQuiz.Count == 0 && conversation.Results.Count == 0 && perspective.IsTeacherView && perspective.IsMeetingView, "Restart didn't reset session results/context.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.QuizTwo);
            await Until(() => !session.IsTransitioning, "Direct quiz 2 didn't settle.");
            quiz.Answer(0); gm.Toggle(); Field<UnityEngine.UI.Button>(gm, "skipQuizButton").onClick.Invoke();
            Check(quiz.Results[0].DeveloperSkipped && !quiz.Results[0].IsCorrect && quiz.Results[0].Attempts.Count == 1, "GM skip fabricated a correct answer.");
            while (flow.Stage == ExperienceFlowController.FlowStage.QuizTwo) Check(quiz.DeveloperSkipQuestion(), "Couldn't GM-skip quiz 2.");
            ending.Skip(); await Task.Delay(40); ending.Skip();
            Check(ending.Results.All(r => r.Skipped && r.SelectedAnswerIds.Count == 0) && !quiz.ResultsByQuiz.ContainsKey(q1.quizId), "Optional skips fabricated answers or quiz 1 data.");
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Fresh restart failed.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Reflection); session.EndSession(); await Task.Delay(1500);
            Check(!ending.Panel.activeSelf && !ending.CompletionPanel.activeSelf && flow.Stage == ExperienceFlowController.FlowStage.Ended, "Cancelled transition displayed a stale ending.");
            Check(JsonUtility.ToJson(q1) == signature1 && JsonUtility.ToJson(q2) == signature2 && JsonUtility.ToJson(reflection) == reflectionSignature &&
                JsonUtility.ToJson(content) == endingSignature, "Runtime changed authored ending assets.");
            Check(Camera.allCameras.Count(c => c.enabled) == 1 && UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(l => l.enabled) == 1, "Camera/listener count changed.");
            string result = "PASS: Quiz 1 and conversation 2 hand off to Quiz 2; four questions/every feedback/retries; separate quiz records; pause/GM and seating gates; optional single/multiple reflection, deselection, duplicate-click protection and skips; completion menu, review all seven ideas/back/end/restart; keyboard guard; records retained until restart then cleared; developer skips never fabricate answers; cancelled transition cleanup; authored assets unchanged; one camera/listener. Screenshots checked for text overflow.";
            File.WriteAllText(Output + "/Desktop.txt", result); return result;
        }
        finally { gm.Close(); flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Cleanup failed."); }
    }
}
