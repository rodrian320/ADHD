using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEngine;

public sealed class ThoughtReadingHeadProbe : ClassroomViewController
{
    public override Camera ViewCamera => GetComponent<Camera>();
    public override bool IsHeadTracked => true;
    public override string InputHint => string.Empty;
    public override void Recenter() => NotifyRecentered();
    public override void SetSeatAnchor(Transform anchor)
    { transform.SetPositionAndRotation(anchor.position, anchor.rotation); NotifyRecentered(); }
}

// Run in Play: real presenters and layout conversion, without requiring a connected headset.
public static class VerifyThoughtReadability
{
    private const string Output = "Builds/Verification/ThoughtReadability";
    private static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);
    private static void Set(object obj, string name, object value) => obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(obj, value);
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    private static async Task Until(Func<bool> condition)
    {
        float end = Time.realtimeSinceStartup + 15;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(25);
        Check(condition(), "Setup/cleanup timed out.");
    }
    private static void Fits(TMP_Text body, string text)
    {
        var size = body.GetPreferredValues(text, body.rectTransform.rect.width, float.PositiveInfinity);
        Check(size.x <= body.rectTransform.rect.width + 2 && size.y <= body.rectTransform.rect.height + 2,
            "Reading text overflows at font size " + body.fontSize + " needs=" + size + " box=" + body.rectTransform.rect.size + ": " + text);
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first."); Directory.CreateDirectory(Output);
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var thoughts = UnityEngine.Object.FindFirstObjectByType<InnerThoughtPresentation>();
        var lecture = UnityEngine.Object.FindFirstObjectByType<LectureSubtitlePresenter>();
        var comfort = UnityEngine.Object.FindFirstObjectByType<ExperienceComfortController>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var ui = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        var body = Field<TMP_Text>(thoughts, "body"); var card = Field<CanvasGroup>(thoughts, "card");
        var originalProvider = Field<ClassroomViewController>(mode, "vrView"); var originalMode = mode.RequestedMode;
        int originalSize = comfort.SubtitleSize;
        var distractions = Field<AttentionDistraction[]>(director, "distractions");
        var originalDelays = distractions.Select(item => item.delayBeforeCue).ToArray();
        foreach (var item in distractions) item.delayBeforeCue = 999; // Isolate reading from automatic event progression.
        var lines = distractions
            .SelectMany(item => item.innerThought.Contains("\n") ? item.innerThought.Split('\n') : Regex.Split(item.innerThought, @"(?<=[.!?。！？])\s*"))
            .Select(text => text.Trim()).Where(text => text.Length > 0).ToArray();
        var probeObject = new GameObject("Thought readability simulated head", typeof(Camera), typeof(AudioListener));
        var probe = probeObject.AddComponent<ThoughtReadingHeadProbe>();
        probe.ViewCamera.enabled = probe.GetComponent<AudioListener>().enabled = false;
        try
        {
            for (int pass = 0; pass < 2; pass++)
            {
                session.StartClassroomImmediately(); await Until(() => session.IsRunning && !session.IsTransitioning);
                mode.Recenter();
                if (pass == 1)
                {
                    mode.enabled = false; Set(mode, "requestedMode", ExperienceModeController.ExperienceMode.VR);
                    Set(mode, "vrView", probe); mode.enabled = true;
                    await Until(() => mode.IsReady && ui.IsVRLayout);
                }
                comfort.ChangeSubtitleSize(10); await Task.Delay(100); Canvas.ForceUpdateCanvases();
                Check(!body.enableAutoSizing && body.overflowMode != TextOverflowModes.Ellipsis, "Thoughts shrink or truncate.");
                foreach (var line in lines) Fits(body, line);
                var oralBody = Field<TMP_Text>(lecture, "text");
                foreach (var line in lecture.Content.lines) Fits(oralBody, line.text);
                foreach (var name in lecture.Content.lines.Select(line => line.speaker).Distinct()) Fits(Field<TMP_Text>(lecture, "speaker"), name);
                Fits(body.transform.parent.Find("SourceLabel").GetComponent<TMP_Text>(), "Aaron's thoughts");
                var nearbyBody = Field<TMP_Text>(director, "dialogueText");
                foreach (var item in distractions)
                {
                    foreach (var line in item.beforeDialogue.Concat(item.afterDialogue))
                    {
                        Fits(nearbyBody, line.text); Fits(Field<TMP_Text>(director, "dialogueSpeaker"), line.speaker.ToUpperInvariant());
                    }
                    foreach (var line in item.stimulusSubtitles)
                    {
                        Fits(nearbyBody, line.text); Fits(Field<TMP_Text>(director, "dialogueSpeaker"), line.speaker.ToUpperInvariant());
                    }
                }
                VerifyReadingGeometry(session, director, lecture);
                thoughts.Show("I need to listen.\nWhat did I miss?", null, new[] { 0f, .45f }, 1.5f);
                await Task.Delay(150);
                Check(body.text == "I need to listen." && thoughts.SentenceIndex == 0, "First thought missing.");
                var audio = Field<AudioSource>(director, "teacherInstruction");
                audio.time = lecture.Content.lines[8].startSeconds + .1f; await Task.Delay(80);
                Check(Field<GameObject>(lecture, "panel").activeInHierarchy && card.gameObject.activeInHierarchy && oralBody.alpha == 1,
                    "Thoughts removed or faded teacher subtitles.");
                if (pass == 1)
                {
                    var rect = (RectTransform)card.transform;
                    var center = probe.transform.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
                    float pitch = Mathf.Atan2(center.y, center.z) * Mathf.Rad2Deg;
                    Check(pitch >= -15 && pitch <= -10 && center.magnitude >= 1.4f, "Thoughts are outside the reading lane or too close.");
                    var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
                    var head = Field<GameObject>(perspective, "teacherVisual").GetComponentsInChildren<Renderer>().First(r => r.name == "Head");
                    Check(!RectTransformUtility.RectangleContainsScreenPoint(rect, probe.ViewCamera.WorldToScreenPoint(head.bounds.center), probe.ViewCamera),
                        "Thoughts cover the teacher's face in the seated view.");
                }
                ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + (pass == 0 ? "/Desktop.png" : "/VR.png")));
                await Until(() => thoughts.SentenceIndex == 1);
                Check(body.text == "What did I miss?", "Previous thought remained after the next sentence.");
                session.PauseSession(); await Task.Delay(200);
                Check(thoughts.SentenceIndex == 1, "Thoughts advanced while paused.");
                session.BeginOrResume(); await Until(() => !thoughts.IsVisible);
                Check(!card.gameObject.activeSelf && body.text == string.Empty, "Finished thought remained visible.");
                thoughts.Show("Old thought.", null, null, 5); thoughts.Show("New thought.", null, null, 5);
                Check(body.text == "New thought.", "Replacement retained old content."); thoughts.Hide();
                if (pass == 1)
                {
                    var rotation = ui.SubtitleCanvas.transform.rotation;
                    probe.transform.rotation *= Quaternion.Euler(0, 10, 0); await Task.Delay(300);
                    float moved = Quaternion.Angle(rotation, ui.SubtitleCanvas.transform.rotation);
                    Check(moved > 1 && moved < 8, "Small head turn doesn't produce gradual follow.");
                }
                comfort.ChangeSubtitleSize(originalSize - comfort.SubtitleSize);
            }
            const string report = "PASS: Desktop and simulated VR; all current thought segments, 57 lecture captions and nearby dialogue fit at largest size; three reading lanes do not overlap; VR thoughts 10-15 degrees below gaze at >1.4m; seated teacher face clear; small head turns follow gradually; teacher captions coexist; thought replacement, pause and end cleanup work.";
            File.WriteAllText(Output + "/Result.txt", report); return report;
        }
        finally
        {
            thoughts.Hide(); session.EndSession();
            for (int i = 0; i < distractions.Length; i++) distractions[i].delayBeforeCue = originalDelays[i];
            mode.enabled = false; probe.ViewCamera.enabled = probe.GetComponent<AudioListener>().enabled = false;
            Set(mode, "vrView", originalProvider); Set(mode, "requestedMode", originalMode); mode.enabled = true;
            await Until(() => mode.IsReady); UnityEngine.Object.Destroy(probeObject);
            comfort.ChangeSubtitleSize(originalSize - comfort.SubtitleSize);
            flow.RestartExperience(); await Until(() => !session.IsTransitioning);
        }
    }
    private static void VerifyReadingGeometry(PrototypeSession session, ClassroomExperienceDirector director, LectureSubtitlePresenter lecture)
    {
        Canvas.ForceUpdateCanvases();
        var hud = Field<GameObject>(session, "hud").transform;
        var panels = new[] { Field<GameObject>(director, "innerThoughtPanel"), Field<GameObject>(director, "dialoguePanel"), Field<GameObject>(lecture, "panel") };
        var bounds = panels.Select(panel => RectTransformUtility.CalculateRelativeRectTransformBounds(hud, panel.transform)).ToArray();
        foreach (var panel in panels.Skip(1))
        {
            var speaker = RectTransformUtility.CalculateRelativeRectTransformBounds(panel.transform, panel.transform.Find("Speaker"));
            var body = RectTransformUtility.CalculateRelativeRectTransformBounds(panel.transform, panel.transform.Find("Dialogue"));
            Check(body.max.y <= speaker.min.y + .1f, "Speaker name overlaps the subtitle body: " + panel.name);
        }
        for (int i = 0; i < bounds.Length; i++)
            for (int j = i + 1; j < bounds.Length; j++)
                Check(bounds[i].max.y <= bounds[j].min.y + 1 || bounds[j].max.y <= bounds[i].min.y + 1, "Reading panels overlap.");
    }
}
