using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEngine;

public sealed class InformationReadingHead : ClassroomViewController
{
    public override Camera ViewCamera => GetComponent<Camera>();
    public override bool IsHeadTracked => true;
    public override string InputHint => string.Empty;
    public override void Recenter() => NotifyRecentered();
    public override void SetSeatAnchor(Transform anchor) { transform.SetPositionAndRotation(anchor.position, anchor.rotation); NotifyRecentered(); }
}
public static class VerifyInformationReading
{
    private const string Output = "Builds/Verification/InformationReading";
    private static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(obj);
    private static void Set(object obj, string name, object value) => obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(obj, value);
    private static void Check(bool value, string reason) { if (!value) throw new Exception(reason); }
    private static async Task Until(Func<bool> condition, string reason)
    {
        float end = Time.realtimeSinceStartup + 18;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(25);
        Check(condition(), reason);
    }
    private static void Fits(GameObject panel)
    {
        Canvas.ForceUpdateCanvases();
        foreach (var text in panel.GetComponentsInChildren<TMP_Text>())
        {
            text.ForceMeshUpdate(); var preferred = text.GetPreferredValues(text.text, text.rectTransform.rect.width, float.PositiveInfinity);
            Check(!text.isTextOverflowing && preferred.x <= text.rectTransform.rect.width + 2 && preferred.y <= text.rectTransform.rect.height + 2,
                text.name + " doesn't fit: font=" + text.fontSize + " needs=" + preferred + " box=" + text.rectTransform.rect.size + " " + text.text);
        }
    }
    private static void Separate(Transform reference, params Transform[] regions)
    {
        Canvas.ForceUpdateCanvases();
        var bounds = regions.Select(region => RectTransformUtility.CalculateRelativeRectTransformBounds(reference, region)).ToArray();
        for (int i = 0; i < bounds.Length; i++)
            for (int j = i + 1; j < bounds.Length; j++)
                Check(bounds[i].max.y <= bounds[j].min.y + .1f || bounds[j].max.y <= bounds[i].min.y + .1f ||
                    bounds[i].max.x <= bounds[j].min.x + .1f || bounds[j].max.x <= bounds[i].min.x + .1f,
                    "UI regions overlap: " + regions[i].name + " / " + regions[j].name);
    }
    private static void Reflection(GameObject panel)
    {
        var card = panel.transform.Find("Card");
        UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)card);
        Fits(panel);
        Separate(card, new[] { "Progress", "Question", "Instruction", "Answers", "Buttons" }.Select(name => card.Find(name)).ToArray());
    }
    private static void AspectRatios(GameObject source, UnityEngine.UI.CanvasScaler scaler)
    {
        // Test the same hierarchy at the logical Canvas sizes produced by common Game-window ratios.
        foreach (var pixels in new[] { new Vector2(1280, 720), new Vector2(1280, 800), new Vector2(1024, 768), new Vector2(1280, 640) })
        {
            float scale = Mathf.Pow(pixels.x / scaler.referenceResolution.x, 1 - scaler.matchWidthOrHeight) *
                Mathf.Pow(pixels.y / scaler.referenceResolution.y, scaler.matchWidthOrHeight);
            var canvasObject = new GameObject("Reading layout fixture", typeof(RectTransform), typeof(Canvas));
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            canvas.transform.position = Vector3.one * 10000;
            ((RectTransform)canvas.transform).sizeDelta = pixels / scale;
            var clone = UnityEngine.Object.Instantiate(source, canvas.transform, false);
            try { Reflection(clone); }
            finally { UnityEngine.Object.DestroyImmediate(canvasObject); }
        }
    }
    private static async Task Capture(string name)
    {
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/" + name + ".png")); await Task.Delay(180);
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first."); Directory.CreateDirectory(Output);
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var ending = UnityEngine.Object.FindFirstObjectByType<ExperienceEndingController>();
        var cc = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var comfort = UnityEngine.Object.FindFirstObjectByType<ExperienceComfortController>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var vr = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        var originalView = Field<ClassroomViewController>(mode, "vrView"); var originalMode = mode.RequestedMode;
        var probeObject = new GameObject("Information reading simulated head", typeof(Camera), typeof(AudioListener));
        var probe = probeObject.AddComponent<InformationReadingHead>();
        probe.ViewCamera.enabled = probe.GetComponent<AudioListener>().enabled = false;
        int originalSize = comfort.SubtitleSize, reflectionChecks = 0, explanationChecks = 0;
        var wordCounts = new System.Collections.Generic.List<int>();
        try
        {
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1)
                {
                    mode.enabled = false; Set(mode, "requestedMode", ExperienceModeController.ExperienceMode.VR); Set(mode, "vrView", probe); mode.enabled = true;
                    await Until(() => mode.IsReady && vr.IsVRLayout, "VR conversion.");
                }
                for (int size = 1; size <= 2; size++)
                {
                    comfort.ChangeSubtitleSize(size - comfort.SubtitleSize);
                    flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Reflection);
                    await Until(() => !session.IsTransitioning && ending.Phase == ExperienceEndingController.EndingPhase.Reflection, "Reflection seat.");
                    for (int question = 0; question < 2; question++)
                    {
                        await Task.Delay(100); Reflection(ending.Panel);
                        var scaler = Field<Canvas>(vr, "mainCanvas").GetComponent<UnityEngine.UI.CanvasScaler>();
                        if (pass == 0) AspectRatios(ending.Panel, scaler);
                        ending.Select(0); await Task.Delay(70); Reflection(ending.Panel);
                        if (pass == 0) AspectRatios(ending.Panel, scaler);
                        reflectionChecks++;
                        if (size == 2) await Capture((pass == 0 ? "Desktop" : "VR") + "-Reflection-" + question);
                        ending.Advance(); await Task.Delay(50);
                    }
                }
                foreach (var stage in new[] { ExperienceFlowController.FlowStage.DialogueOne, ExperienceFlowController.FlowStage.DialogueTwo })
                    for (int response = 0; response < 2; response++)
                    {
                        flow.DeveloperGoTo(stage); await Until(() => !session.IsTransitioning, "Conversation seat.");
                        while (cc.Phase == ClassroomConversationController.ConversationPhase.Introduction) Check(cc.DeveloperNextLine(), "Skip intro.");
                        cc.Choose(response);
                        while (cc.Phase == ClassroomConversationController.ConversationPhase.SelectedResponse || cc.Phase == ClassroomConversationController.ConversationPhase.Consequence)
                            Check(cc.DeveloperNextLine(), "Skip response.");
                        await Until(() => cc.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Explanation."); await Task.Delay(100);
                        var selected = cc.Content.responses[response]; int words = Regex.Matches(selected.explanation, @"\S+").Count;
                        Check(words >= 40 && words <= 60, "Explanation isn't 40-60 words."); if (pass == 0) wordCounts.Add(words);
                        var info = cc.InformationPanel; Fits(info);
                        Separate(info.transform, Field<TMP_Text>(cc, "informationHeading").transform, Field<TMP_Text>(cc, "informationMessage").transform,
                            Field<TMP_Text>(cc, "difficulty").transform, Field<UnityEngine.UI.Button>(cc, "nextButton").transform);
                        Check(!string.IsNullOrWhiteSpace(Field<TMP_Text>(cc, "difficulty").text) && !string.IsNullOrWhiteSpace(selected.explanationTitle), "Missing title/difficulty label.");
                        Check(Field<TMP_Text>(cc, "difficulty").text == selected.primaryDifficultyLabel && !selected.primaryDifficultyLabel.Contains("/"), "Explanation doesn't use one concise primary tag.");
                        var next = Field<UnityEngine.UI.Button>(cc, "nextButton"); Check(next.gameObject.activeInHierarchy && next.interactable, "Continue is missing or locked.");
                        var dimmer = Field<GameObject>(cc, "dimmer"); float dim = dimmer.GetComponent<UnityEngine.UI.Image>().color.a;
                        Check(dimmer.activeInHierarchy && dim > 0 && dim < .35f && mode.ViewCamera.enabled, "Background isn't visible with gentle dimming.");
                        explanationChecks++;
                        if (response == 1) await Capture((pass == 0 ? "Desktop" : "VR") + "-Explanation-" + stage);
                        cc.Advance(); await Task.Delay(50);
                    }
            }
            string report = "PASS: " + reflectionChecks + " reflection question/size/mode cases; hints, question, answers and actions do not overlap; selected labels fit; logical 16:9, 16:10, 4:3 and 2:1 layouts; " + explanationChecks +
                " explanation cases at largest size; title, difficulty label, enabled Continue and gentle dimmer; explanation word counts=" + string.Join(",", wordCounts) + ". One page per explanation. Human reading time is not measured or forced.";
            File.WriteAllText(Output + "/Result.txt", report); return report;
        }
        finally
        {
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Reset.");
            comfort.ChangeSubtitleSize(originalSize - comfort.SubtitleSize);
            mode.enabled = false; probe.ViewCamera.enabled = probe.GetComponent<AudioListener>().enabled = false;
            Set(mode, "vrView", originalView); Set(mode, "requestedMode", originalMode); mode.enabled = true;
            await Until(() => mode.IsReady && !vr.IsVRLayout, "Desktop restore.");
            UnityEngine.Object.Destroy(probeObject);
        }
    }
}
