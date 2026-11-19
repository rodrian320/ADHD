using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEngine;

public sealed class ConfigurationHeadProbe : ClassroomViewController
{
    public override Camera ViewCamera => GetComponent<Camera>();
    public override bool IsHeadTracked => true;
    public override string InputHint => string.Empty;
    public override void Recenter() => NotifyRecentered();
    public override void SetSeatAnchor(Transform anchor) { transform.SetPositionAndRotation(anchor.position, anchor.rotation); NotifyRecentered(); }
}
public static class VerifyConfiguration
{
    public static object Authoring()
    {
        Check(!Application.isPlaying, "Stop Play first.");
        var vr = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        var layout = Field<VRInterfaceLayout>(vr, "layout");
        var label = Field<TMP_Text>(vr, "recenterLabel");
        var custom = UnityEngine.Object.Instantiate(layout);
        string name = label.transform.parent.name;
        try
        {
            Set(vr, "layout", custom); label.transform.parent.name = "Renamed authoring control";
            PrototypeConfigurationSetup.ConfigureScene();
            PrototypeConfigurationSetup.ValidateSceneReferences();
            Check(Field<VRInterfaceLayout>(vr, "layout") == custom && Field<TMP_Text>(vr, "recenterLabel") == label,
                "Migration overwrote a custom profile or depended on a renamed control.");
            PrototypeConfigurationSetup.ConfigureScene();
            Check(Field<VRInterfaceLayout>(vr, "layout") == custom, "Repeated migration wasn't idempotent.");
            const string result = "PASS: scene references and scripts valid; repeated authoring migration preserves custom profile references and renamed controls.";
            Directory.CreateDirectory("Builds/Verification/CodeMaintenance");
            File.WriteAllText("Builds/Verification/CodeMaintenance/Authoring.txt", result);
            return result;
        }
        finally { Set(vr, "layout", layout); label.transform.parent.name = name; UnityEngine.Object.DestroyImmediate(custom); }
    }
    private static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);
    private static void Set(object o, string name, object value) => o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(o, value);
    private static void Check(bool ok, string reason) { if (!ok) throw new Exception(reason); }
    private static async Task Until(Func<bool> condition, string reason)
    {
        float end = Time.realtimeSinceStartup + 12;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(25);
        Check(condition(), reason);
    }
    private static async Task Switch(ExperienceModeController mode, ClassroomViewController provider, bool vr)
    {
        mode.enabled = false; Set(mode, "vrView", provider);
        Set(mode, "requestedMode", vr ? ExperienceModeController.ExperienceMode.VR : ExperienceModeController.ExperienceMode.Desktop);
        mode.enabled = true; await Until(() => mode.IsReady, "Mode didn't become ready.");
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first.");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var quiz = UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var vrUI = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        var definition = flow.Definition;
        var ui = Field<ExperienceUIContent>(conversation, "presentation");
        var originalVR = Field<ClassroomViewController>(mode, "vrView");
        var originalLayout = Field<VRInterfaceLayout>(vrUI, "layout");
        string definitionSignature = JsonUtility.ToJson(definition), uiSignature = JsonUtility.ToJson(ui), layoutSignature = JsonUtility.ToJson(originalLayout);
        var flowCopy = UnityEngine.Object.Instantiate(definition);
        var uiCopy = UnityEngine.Object.Instantiate(ui);
        var conversationCopy = UnityEngine.Object.Instantiate(definition.Get(ExperienceFlowController.FlowStage.DialogueOne).conversation);
        var layoutCopy = UnityEngine.Object.Instantiate(originalLayout);
        var clip = AudioClip.Create("Configuration verification silence", 88200, 1, 44100, false);
        GameObject probeObject = null;
        var rectBindings = Field<VRRectLayout[]>(vrUI, "rectLayouts");
        var names = rectBindings.Select(b => b.target.name).ToArray();
        var recenter = Field<TMP_Text>(vrUI, "recenterLabel"); string recenterName = recenter.transform.parent.name;
        try
        {
            Check(definition.Validate(out string why), why);
            // A visible speaker name is editable content, not a routing key.
            conversationCopy.introduction[0].speaker = "Mr. Jason";
            conversationCopy.introduction[0].voice = clip;
            Check(conversationCopy.introduction[0].role == ConversationSpeaker.Teacher, "Teacher role wasn't migrated.");
            flowCopy.Get(ExperienceFlowController.FlowStage.DialogueOne).conversation = conversationCopy;
            Set(flow, "definition", flowCopy);
            uiCopy.chooseResponse = "Configured response prompt"; uiCopy.answerFeedbackFormat = "Configured: {0} / {1}";
            Set(conversation, "presentation", uiCopy); Set(quiz, "presentation", uiCopy);
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueOne);
            await Until(() => !session.IsTransitioning, "Teacher seating failed.");
            Check(Field<AudioSource>(conversation, "teacherVoice").isPlaying && !Field<AudioSource>(conversation, "aaronVoice").isPlaying,
                "Renaming the teacher broke audio routing.");
            while (conversation.Phase != ClassroomConversationController.ConversationPhase.Choosing) Check(conversation.DeveloperNextLine(), "Couldn't reach choices.");
            Check(Field<TMP_Text>(conversation, "heading").text == uiCopy.chooseResponse, "Choice prompt ignored configured content.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.QuizOne);
            await Until(() => !session.IsTransitioning, "Quiz seating failed."); quiz.Answer(0);
            Check(Field<TMP_Text>(quiz, "feedbackText").text.StartsWith("Configured:"), "Quiz feedback ignored configured format.");
            flowCopy.Get(ExperienceFlowController.FlowStage.ReturnToMeeting).next = ExperienceFlowController.FlowStage.Reflection;
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.ReturnToMeeting);
            await Until(() => !session.IsTransitioning, "Meeting seating failed."); flow.Advance();
            Check(flow.Stage == ExperienceFlowController.FlowStage.Reflection, "Flow destination is still hard-coded.");
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Restart failed.");
            // UI objects may be renamed without changing their serialized bindings.
            foreach (var binding in rectBindings) binding.target.name = "Renamed for configuration verification";
            recenter.transform.parent.name = "Renamed recenter control";
            layoutCopy.canvasSize = new Vector2(1400, 900); layoutCopy.menuScale = .0022f;
            Set(vrUI, "layout", layoutCopy);
            probeObject = new GameObject("Configuration tracked head", typeof(Camera), typeof(AudioListener));
            probeObject.GetComponent<Camera>().enabled = probeObject.GetComponent<AudioListener>().enabled = false;
            var probe = probeObject.AddComponent<ConfigurationHeadProbe>();
            await Switch(mode, probe, true);
            Check(vrUI.IsVRLayout && ((RectTransform)session.transform).rect.size == layoutCopy.canvasSize &&
                Mathf.Approximately(session.transform.localScale.x, layoutCopy.menuScale), "VR layout ignored configured dimensions.");
            Check(recenter.text == ui.recenterSeat && rectBindings.All(b => b.target.rect.size == b.size), "Renamed HUD bindings failed.");
            probeObject.GetComponent<Camera>().enabled = probeObject.GetComponent<AudioListener>().enabled = false;
            await Switch(mode, originalVR, false);
            Check(!vrUI.IsVRLayout && session.GetComponent<Canvas>().renderMode == RenderMode.ScreenSpaceOverlay, "Desktop layout didn't restore.");
            Check(JsonUtility.ToJson(definition) == definitionSignature && JsonUtility.ToJson(ui) == uiSignature && JsonUtility.ToJson(originalLayout) == layoutSignature,
                "Configuration tests changed authored assets.");
            Directory.CreateDirectory("Builds/Verification/CodeMaintenance");
            string result = "PASS: teacher display-name edits preserve role-based audio routing; custom choice prompts and quiz feedback render from content; chapter destinations follow the flow asset; renamed HUD controls work through references; custom VR dimensions/scales apply; Desktop layout restores; authored assets unchanged.";
            File.WriteAllText("Builds/Verification/CodeMaintenance/Configuration.txt", result); return result;
        }
        finally
        {
            if (probeObject != null) { probeObject.GetComponent<Camera>().enabled = false; probeObject.GetComponent<AudioListener>().enabled = false; }
            if (mode.IsHeadTracked) await Switch(mode, originalVR, false);
            Set(flow, "definition", definition); Set(conversation, "presentation", ui); Set(quiz, "presentation", ui); Set(vrUI, "layout", originalLayout);
            for (int i = 0; i < rectBindings.Length; i++) rectBindings[i].target.name = names[i];
            recenter.transform.parent.name = recenterName;
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Cleanup failed.");
            UnityEngine.Object.Destroy(flowCopy); UnityEngine.Object.Destroy(uiCopy); UnityEngine.Object.Destroy(conversationCopy);
            UnityEngine.Object.Destroy(layoutCopy); UnityEngine.Object.Destroy(clip); if (probeObject != null) UnityEngine.Object.Destroy(probeObject);
        }
    }
}
