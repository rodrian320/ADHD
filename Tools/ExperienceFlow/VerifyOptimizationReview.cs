using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEngine;

public static class VerifyOptimizationReview
{
    const string Root = "Builds/Verification/OptimizationReview/";
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();
    static T Field<T>(object o, string n) => (T)o.GetType().GetField(n, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(o);
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    static void Progress(string message) => File.WriteAllText(Root + "Progress.txt", message);
    static async Task Until(Func<bool> check, string reason, float timeout = 90)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (!check() && Time.realtimeSinceStartup < end) await Task.Delay(30);
        Check(check(), reason);
    }
    public static string Start()
    {
        Directory.CreateDirectory(Root);
        File.WriteAllText(Root + "Result.json", "{\"status\":\"RUNNING\"}");
        _ = Run(); return "Started; see OptimizationReview/Progress.txt and Result.json";
    }
    static async Task Run()
    {
        UnityEditor.EditorApplication.CallbackFunction sample = null;
        try
        {
            Check(Application.isPlaying, "Enter Play first");
            var session = Find<PrototypeSession>(); var flow = Find<ExperienceFlowController>();
            var menus = Find<ExperienceMenuController>(); var comfort = Find<ExperienceComfortController>();
            var subtitles = Find<LectureSubtitlePresenter>(); var director = Find<ClassroomExperienceDirector>();
            var conversation = Find<ClassroomConversationController>(); var quiz = Find<LearningQuizController>();
            var ending = Find<ExperienceEndingController>();
            int frame = Time.frameCount;
            await Until(() => Time.frameCount > frame + 5, "Player loop frozen", 10);
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Initial reset");
            session.BeginOrResume(); Check(menus.IsSetup, "Setup missing");
            var toggle = Field<UnityEngine.UI.Button>(menus, "instantSubtitlesButton");
            Check(toggle != null && toggle.gameObject.activeInHierarchy, "Instant subtitles control missing");
            toggle.onClick.Invoke(); Check(comfort.InstantSubtitles, "Setting did not enable");
            // Exercise every presenter with its real configured text and the same shared preference.
            var writers = new[] { Field<SubtitleTypewriter>(subtitles, "typewriter"), Field<SubtitleTypewriter>(director, "subtitleTypewriter"),
                Field<SubtitleTypewriter>(conversation, "subtitleTypewriter"), Field<SubtitleTypewriter>(Find<InnerThoughtPresentation>(), "typewriter") };
            var target = UnityEngine.Object.Instantiate(Field<TMP_Text>(subtitles, "text"), Field<GameObject>(menus, "panel").transform);
            target.gameObject.SetActive(true);
            target.text = "A short subtitle must become readable quickly.";
            foreach (var writer in writers)
            {
                writer.Apply(target, 0, 1.8f); Check(target.maxVisibleCharacters == int.MaxValue, "Instant preference not bound");
            }
            toggle.onClick.Invoke(); Check(!comfort.InstantSubtitles, "Setting did not disable");
            foreach (var writer in writers)
            {
                writer.Apply(target, .1f, 1.8f); Check(target.maxVisibleCharacters > 0 && target.maxVisibleCharacters < target.textInfo.characterCount, "Short caption lost reveal");
                writer.Apply(target, .31f, 1.8f); Check(target.maxVisibleCharacters == int.MaxValue, "Short caption too slow");
                writer.Apply(target, .1f, 4f); Check(target.maxVisibleCharacters < target.textInfo.characterCount, "Long caption lost reveal");
            }
            UnityEngine.Object.Destroy(target.gameObject);
            await Task.Delay(60);
            Canvas.ForceUpdateCanvases();
            foreach (var text in Field<GameObject>(menus, "panel").GetComponentsInChildren<TMP_Text>())
            { text.ForceMeshUpdate(); Check(!text.isTextOverflowing, "Settings overflow: " + text.text); }
            ScreenCapture.CaptureScreenshot(Path.GetFullPath(Root + "Settings-Desktop.png"));
            await Task.Delay(200);
            Progress("Settings and all four subtitle bindings PASS; natural full playback starting");
            var seen = new HashSet<int>(); var events = new HashSet<int>(); var stages = new List<string>();
            sample = () => {
                if (subtitles.SentenceIndex >= 0) seen.Add(subtitles.SentenceIndex);
                if (session.IsRunning && director.DistractionIndex >= 0 && director.DistractionIndex < 10) events.Add(director.DistractionIndex);
                string stage = flow.Stage.ToString(); if (stages.Count == 0 || stages[stages.Count-1] != stage) { stages.Add(stage); Progress(stage + "; captions=" + seen.Count); }
            };
            UnityEditor.EditorApplication.update += sample;
            Field<UnityEngine.UI.Button>(menus, "doneButton").onClick.Invoke();
            await Until(() => flow.Stage == ExperienceFlowController.FlowStage.OpeningMeeting && conversation.PhaseElapsed > 1, "Opening not started");
            session.PauseSession(); float paused = conversation.PhaseElapsed;
            await Task.Delay(400); Check(Mathf.Abs(conversation.PhaseElapsed - paused) < .02f, "Opening advances while paused");
            session.BeginOrResume();
            await Until(() => session.IsRunning && director.LectureElapsed > 12, "Classroom not reached");
            session.PauseSession(); float lectureTime = director.LectureElapsed;
            await Task.Delay(400); Check(Mathf.Abs(director.LectureElapsed - lectureTime) < .04f, "Lecture advances while paused");
            menus.OpenSettings(); toggle.onClick.Invoke(); Check(comfort.InstantSubtitles, "Pause setting failed");
            menus.Back(); Check(session.IsPaused, "Settings back auto-resumed"); session.BeginOrResume();
            await Until(() => flow.Stage == ExperienceFlowController.FlowStage.DialogueTwo && conversation.Phase == ClassroomConversationController.ConversationPhase.Choosing, "Natural classroom route failed", 260);
            Check(!stages.Contains("DialogueOne") && !stages.Contains("QuizOne"), "Scene 3 bypass changed");
            Check(seen.Count == subtitles.Content.lines.Length, "Caption coverage " + seen.Count + "/" + subtitles.Content.lines.Length);
            Check(events.Count == 10, "Missing classroom events");
            conversation.Choose(0);
            await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Negative consequence");
            conversation.Advance(); Check(conversation.Phase == ClassroomConversationController.ConversationPhase.ReplayPrompt, "Missing replay prompt");
            conversation.Advance(); await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Choosing, "Replay choice");
            conversation.Choose(1); await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Positive consequence");
            Check(conversation.FirstChoiceId == conversation.Content.responses[0].id && conversation.LastChoiceId == conversation.Content.responses[1].id, "Replay overwrote first choice");
            conversation.Advance(); await Until(() => quiz.Phase == LearningQuizController.QuizPhase.Question, "Quiz not started");
            session.PauseSession(); float decision = quiz.DecisionSeconds; await Task.Delay(350);
            Check(Mathf.Abs(quiz.DecisionSeconds - decision) < .02f, "Quiz clock advances while paused"); session.BeginOrResume();
            int wrong = Array.FindIndex(quiz.Content.questions[0].answers, a => !a.correct);
            quiz.Answer(wrong); quiz.Advance(); Check(quiz.QuestionIndex == 0 && quiz.Phase == LearningQuizController.QuizPhase.Question, "Wrong answer bypassed retry");
            while (quiz.Phase == LearningQuizController.QuizPhase.Question)
            { quiz.Answer(Array.FindIndex(quiz.Content.questions[quiz.QuestionIndex].answers, a => a.correct)); quiz.Advance(); await Task.Delay(40); }
            await Until(() => ending.Phase == ExperienceEndingController.EndingPhase.Reflection, "Reflection missing");
            ending.Skip(); await Task.Delay(60); ending.Skip();
            await Until(() => ending.Phase == ExperienceEndingController.EndingPhase.Completion, "Completion missing");
            Check(Find<ExperienceLearningSession>().Capture().Completed, "Completion record missing");
            ending.OpenReview(); Check(ending.Phase == ExperienceEndingController.EndingPhase.Review, "Review missing"); ending.BackToCompletion();
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Full restart failed");
            Check(comfort.InstantSubtitles && conversation.Results.Count == 0 && quiz.ResultsByQuiz.Count == 0, "Restart lost preference or retained results");
            Progress("Natural complete route PASS; verifying first supportive choice and scene restart");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueTwo);
            await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Choosing, "Supportive branch choice");
            session.PauseSession(); menus.OpenSettings(); Field<UnityEngine.UI.Button>(menus, "restartSceneButton").onClick.Invoke();
            await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Choosing, "Restart scene failed");
            conversation.Choose(1); await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Direct supportive consequence");
            conversation.Advance(); await Until(() => quiz.Phase == LearningQuizController.QuizPhase.Question, "Direct supportive should reach quiz without replay");
            Check(conversation.AttemptNumber == 1, "Unexpected forced replay");
            flow.RestartExperience(); if (comfort.InstantSubtitles) comfort.ToggleInstantSubtitles();
            File.WriteAllText(Root + "Result.json", "{\"status\":\"PASS\",\"captionCount\":" + seen.Count + ",\"eventCount\":" + events.Count + ",\"naturalFullRoute\":true,\"negativeReplay\":true,\"firstSupportive\":true,\"pauseResume\":true,\"quizRetry\":true,\"sceneRestart\":true,\"fullRestart\":true,\"instantSetting\":true,\"shortReveal\":true,\"headsetTest\":false}");
            Progress("PASS");
        }
        catch (Exception e) { File.WriteAllText(Root + "Result.json", "{\"status\":\"FAIL\"}"); Progress(e.ToString()); }
        finally { if (sample != null) UnityEditor.EditorApplication.update -= sample; }
    }
}
