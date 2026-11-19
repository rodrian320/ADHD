using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEngine;

// Inject the display-focus callback to test application behavior without claiming a real headset event.
public static class VerifyXRFocusPause
{
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
    static readonly BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance;
    static void Check(bool ok, string why) { if (!ok) throw new Exception(why); }
    static async Task Until(Func<bool> ok)
    {
        float end = Time.realtimeSinceStartup + 15;
        while (!ok() && Time.realtimeSinceStartup < end) await Task.Delay(30);
        Check(ok(), "Timed out waiting for story state");
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first");
        var provider = Find<QuestPreviewViewController>(); var session = Find<PrototypeSession>();
        var flow = Find<ExperienceFlowController>(); var director = Find<ClassroomExperienceDirector>();
        var conversation = Find<ClassroomConversationController>(); var quiz = Find<LearningQuizController>();
        var ready = provider.GetType().GetField("ready", Flags);
        var callback = provider.GetType().GetMethod("OnDisplayFocusChanged", Flags);
        bool original = (bool)ready.GetValue(provider);
        try
        {
            ready.SetValue(provider, true);
            foreach (var stage in new[] { ExperienceFlowController.FlowStage.OpeningMeeting, ExperienceFlowController.FlowStage.Classroom, ExperienceFlowController.FlowStage.QuizTwo })
            {
                flow.DeveloperGoTo(stage); await Until(() => !session.IsTransitioning); await Task.Delay(400);
                callback.Invoke(provider, new object[] { false }); Check(session.IsPaused, "Focus loss failed to pause " + stage);
                float elapsed = director.LectureElapsed, line = conversation.PhaseElapsed, decision = quiz.DecisionSeconds;
                await Task.Delay(350);
                Check(Mathf.Abs(director.LectureElapsed - elapsed) < .04f && Mathf.Abs(conversation.PhaseElapsed - line) < .02f && Mathf.Abs(quiz.DecisionSeconds - decision) < .02f, "Story clock advanced during focus loss");
                callback.Invoke(provider, new object[] { true }); Check(session.IsPaused, "Focus return automatically resumed");
                session.BeginOrResume(); Check(!session.IsPaused, "Manual resume failed");
            }
            ready.SetValue(provider, false);
            callback.Invoke(provider, new object[] { false }); Check(!session.IsPaused, "Inactive provider paused Desktop");
            Directory.CreateDirectory("Builds/Verification/OptimizationReview");
            File.WriteAllText("Builds/Verification/OptimizationReview/FocusPause.json", "{\"status\":\"PASS\",\"callbackInjection\":true,\"opening\":true,\"classroom\":true,\"quiz\":true,\"manualResume\":true,\"realSystemMenu\":false}");
            return "PASS: injected XR focus loss pauses opening, classroom and quiz; focus return requires manual resume. Physical system-menu test pending.";
        }
        finally { ready.SetValue(provider, original); flow.RestartExperience(); }
    }
}
