using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public static class VerifyQuizOne
{
    private const string Output = "Builds/Verification/QuizOne";
    private static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(o);
    private static void Set(object o, string name, object value) => o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(o, value);
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    private static async Task Until(Func<bool> condition, string why)
    {
        float end = Time.realtimeSinceStartup + 12;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(30);
        Check(condition(), why);
    }
    private static void CheckLayout(GameObject panel)
    {
        Canvas.ForceUpdateCanvases();
        foreach (var text in panel.GetComponentsInChildren<TMP_Text>())
        {
            text.ForceMeshUpdate(); var rendered = text.GetRenderedValues(); var area = text.rectTransform.rect.size;
            Check(!text.isTextOverflowing && rendered.x <= area.x + 2 && rendered.y <= area.y + 2,
                "Text overflow: " + text.text + " / " + rendered + " vs " + area);
        }
        foreach (var button in panel.GetComponentsInChildren<UnityEngine.UI.Button>())
        {
            var rect = (RectTransform)button.transform;
            Check(rect.rect.width > 100 && rect.rect.height > 30, "Small button: " + button.name);
        }
    }
    private static async Task Capture(string name, GameObject panel)
    {
        CheckLayout(panel);
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/" + name));
        await Task.Delay(250);
        Check(File.Exists(Output + "/" + name), "Missing capture " + name);
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first.");
        Directory.CreateDirectory(Output);
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var quiz = UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
        var gm = UnityEngine.Object.FindFirstObjectByType<DeveloperFlowPanel>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var next = Field<UnityEngine.UI.Button>(quiz, "nextButton");
        var buttons = Field<UnityEngine.UI.Button[]>(quiz, "answerButtons");
        var quizStep = flow.Definition.Get(ExperienceFlowController.FlowStage.QuizOne);
        var source = quizStep.quiz;
        var signature = JsonUtility.ToJson(source);
        ClassroomQuiz copy = null;
        try
        {
            Check(source.Validate(out string why), why);
            Check(!mode.IsHeadTracked, "Use Desktop for these captures.");
            int frame = Time.frameCount; await Task.Delay(150); Check(Time.frameCount > frame, "Player loop frozen.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.QuizOne);
            Check(quiz.Phase == LearningQuizController.QuizPhase.WaitingForSeat, "Quiz didn't wait for teacher seating.");
            quiz.Answer(1); Check(quiz.Results[0].Attempts.Count == 0, "Answered through fade.");
            await Until(() => quiz.Phase == LearningQuizController.QuizPhase.Question && !session.IsTransitioning, "Quiz didn't start.");
            Check(perspective.IsTeacherView && quiz.Panel.activeInHierarchy && !session.IsRunning, "Wrong quiz presentation.");
            int revision = director.PlaybackRevision;
            await Task.Delay(250);
            session.BeginOrResume(); flow.Advance(); next.onClick.Invoke();
            Check(quiz.QuestionIndex == 0 && quiz.Phase == LearningQuizController.QuizPhase.Question, "Continue bypassed an unanswered question.");
            quiz.Answer(-1); quiz.Answer(99); Check(quiz.Results[0].Attempts.Count == 0, "Invalid answers were recorded.");
            await Capture("Question.png", quiz.Panel);
            // Real EventSystem raycast should reach each answer, not an overlapping decoration.
            foreach (var button in buttons)
            {
                var data = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, button.transform.position) };
                var hits = new System.Collections.Generic.List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits);
                Check(hits.Count > 0 && hits[0].gameObject == button.gameObject, "Desktop raycast blocked: " + button.name);
            }
            float elapsed = quiz.DecisionSeconds;
            session.PauseSession(); await Task.Delay(200); quiz.Answer(1);
            Check(quiz.DecisionSeconds == elapsed && quiz.Results[0].Attempts.Count == 0 && !quiz.Panel.activeInHierarchy, "Pause didn't freeze/hide quiz.");
            gm.Toggle(); gm.Close(); Check(session.IsPaused, "GM closed a prior manual pause.");
            session.BeginOrResume(); Check(quiz.Panel.activeInHierarchy && quiz.QuestionIndex == 0, "Resume lost the question.");
            gm.Toggle(); elapsed = quiz.DecisionSeconds; await Task.Delay(150); quiz.Answer(1); flow.Advance();
            Check(quiz.DecisionSeconds == elapsed && quiz.Results[0].Attempts.Count == 0, "GM didn't block quiz input/timer."); gm.Close();
            for (int q = 0; q < source.questions.Length; q++)
            {
                var current = source.questions[q];
                Check(quiz.QuestionIndex == q && quiz.Phase == LearningQuizController.QuizPhase.Question, "Question order changed.");
                for (int a = 0; a < current.answers.Length; a++)
                {
                    if (current.answers[a].correct) continue;
                    await Task.Delay(80);
                    buttons[a].onClick.Invoke(); buttons[a].onClick.Invoke();
                    Check(quiz.Phase == LearningQuizController.QuizPhase.Feedback && quiz.QuestionIndex == q, "Wrong answer advanced.");
                    CheckLayout(quiz.Panel);
                    if (q == 0 && a == 0) await Capture("Retry-Feedback.png", quiz.Panel);
                    var first = quiz.Results[q].FirstAnswerId; int attempts = quiz.Results[q].Attempts.Count;
                    session.PauseSession(); session.BeginOrResume();
                    Check(quiz.Phase == LearningQuizController.QuizPhase.Feedback && quiz.Results[q].Attempts.Count == attempts, "Feedback resume submitted again.");
                    next.onClick.Invoke();
                    Check(quiz.Phase == LearningQuizController.QuizPhase.Question && quiz.Results[q].FirstAnswerId == first && quiz.DecisionSeconds == 0,
                        "Retry lost first answer or didn't reset attempt timer.");
                }
                int correct = Array.FindIndex(current.answers, a => a.correct);
                buttons[correct].onClick.Invoke();
                Check(quiz.Results[q].Attempts.Count == current.answers.Length && quiz.Results[q].IsCorrect &&
                    quiz.Results[q].FinalAnswerId == current.answers[correct].id && quiz.Results[q].FirstAnswerId != quiz.Results[q].FinalAnswerId,
                    "First/final answer or attempts incorrect.");
                CheckLayout(quiz.Panel);
                if (q == source.questions.Length - 1) await Capture("Correct-Feedback.png", quiz.Panel);
                next.onClick.Invoke();
            }
            Check(flow.Stage == ExperienceFlowController.FlowStage.ReturnToMeeting && quiz.IsCompleted && !quiz.Panel.activeSelf &&
                quiz.Results.All(r => r.IsCorrect && !r.DeveloperSkipped), "Quiz completion didn't hand off cleanly.");
            next.onClick.Invoke(); Check(flow.Stage == ExperienceFlowController.FlowStage.ReturnToMeeting, "Double Continue skipped a stage.");
            Check(director.PlaybackRevision == revision, "Quiz retry restarted the classroom.");
            // New GM entry starts fresh. Development skips are distinct from participant answers.
            gm.Toggle(); Field<UnityEngine.UI.Button[]>(gm, "stageButtons")[(int)ExperienceFlowController.FlowStage.QuizOne].onClick.Invoke();
            Check(quiz.Results.All(r => r.Attempts.Count == 0) && !quiz.IsCompleted, "Fresh quiz retained earlier answers.");
            gm.Toggle(); CheckLayout(Field<GameObject>(gm, "panel"));
            Field<UnityEngine.UI.Button>(gm, "skipQuizButton").onClick.Invoke();
            Check(quiz.QuestionIndex == 1 && quiz.Results[0].DeveloperSkipped && quiz.Results[0].Attempts.Count == 0 && !session.IsPaused, "GM skip forged an answer or stayed paused.");
            quiz.DeveloperSkipQuestion(); quiz.DeveloperSkipQuestion();
            Check(flow.Stage == ExperienceFlowController.FlowStage.ReturnToMeeting && quiz.IsCompleted && quiz.Results.All(r => r.DeveloperSkipped && !r.IsCorrect), "GM completion mislabeled results.");
            // The reusable interface accommodates two and three answers without phantom buttons.
            copy = ScriptableObject.CreateInstance<ClassroomQuiz>(); JsonUtility.FromJsonOverwrite(signature, copy);
            copy.questions[0].answers = copy.questions[0].answers.Take(2).ToArray();
            copy.questions[1].answers = copy.questions[1].answers.Take(3).ToArray();
            quizStep.quiz = copy;
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.QuizOne);
            Check(buttons.Count(b => b.gameObject.activeSelf) == 2, "Two-answer layout kept extra cards.");
            quiz.Answer(1); quiz.Advance();
            Check(buttons.Count(b => b.gameObject.activeSelf) == 3, "Three-answer layout kept extra cards.");
            quiz.Answer(1); quiz.Advance(); quiz.Answer(1); quiz.Advance();
            Check(quiz.Results.All(r => r.Attempts.Count == 1 && r.IsCorrect), "Correct first answers forced retries.");
            quizStep.quiz = source;
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.QuizOne);
            quiz.Answer(0); session.EndSession(); quiz.Advance(); quiz.Answer(1);
            Check(!quiz.IsActive && !quiz.Panel.activeSelf && quiz.Results[0].Attempts.Count == 1, "End leaked quiz input.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.QuizOne);
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Classroom);
            await Until(() => session.IsRunning && !session.IsTransitioning, "Classroom return failed.");
            Check(!quiz.IsActive && !quiz.Panel.activeSelf && !perspective.IsTeacherView, "Classroom jump leaked quiz or teacher seat.");
            // Cancel a direct GM jump before its seat transition finishes.
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.QuizOne);
            session.EndSession(); await Task.Delay(1500);
            Check(!quiz.IsActive && !quiz.Panel.activeSelf && flow.Stage == ExperienceFlowController.FlowStage.Ended, "Cancelled transition started a stale quiz.");
            Check(JsonUtility.ToJson(source) == signature, "Runtime changed authored quiz asset.");
            Check(Camera.allCameras.Count(c => c.enabled) == 1 && UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(l => l.enabled) == 1,
                "Camera/listener count changed.");
            string result = "PASS: advancing Desktop frames; teacher seating/fade and cancelled transition; actual UI raycasts; all three questions and every answer feedback fit; wrong/repeated answers retry only current question; first/final answers and attempts retained; correct-first path; no Continue bypass/double submission; pause/GM timer and input freeze; manual pause preserved; GM skip never fabricates a correct answer; 2/3/4 answer layouts; new run resets results; completion to Return to meeting; stop/classroom jumps clean; source asset unchanged; one active camera/listener.";
            File.WriteAllText(Output + "/Desktop.txt", result); return result;
        }
        finally
        {
            gm.Close(); quizStep.quiz = source;
            if (copy != null) UnityEngine.Object.Destroy(copy);
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Cleanup failed.");
        }
    }
}
