using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEngine;

public sealed class OptimizationReadingHead : ClassroomViewController
{
    public override Camera ViewCamera => GetComponent<Camera>();
    public override bool IsHeadTracked => true;
    public override string InputHint => string.Empty;
    public override void Recenter() => NotifyRecentered();
    public override void SetSeatAnchor(Transform anchor)
    {
        transform.SetPositionAndRotation(anchor.position, anchor.rotation);
        NotifyRecentered();
    }
}

public static class VerifyDocumentOptimizations
{
    private const string Output = "Builds/Verification/DesignOptimizations";
    private static T Field<T>(object target, string name) => (T)target.GetType()
        .GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType()
        .GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }
    private static async Task Until(Func<bool> condition, string message, float seconds = 20)
    {
        float deadline = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < deadline) await Task.Delay(25);
        Check(condition(), message);
    }

    public static object Authoring()
    {
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var perspective = director.GetComponent<ClassroomPerspectiveController>();
        var events = Field<AttentionDistraction[]>(director, "distractions");
        var targets = events.SelectMany(item => new[] { item.target, item.followUpTarget }).Where(target => target != null).Distinct().ToArray();
        var angles = targets.Select(target => {
            var local = perspective.StudentSeat.InverseTransformPoint(target.position);
            return new { target.name, yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg,
                pitch = Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg };
        }).ToArray();
        Check(angles.All(target => Mathf.Abs(target.yaw) <= 70 && Mathf.Abs(target.pitch) <= 45), "A required classroom target remains outside the seated viewing range.");
        Check(events[1].sound != null && events[1].sound.clip != null && events[1].sound.spatialBlend == 1, "Pen scratch is not spatially connected.");
        Check(!events[2].sound.loop && events[2].maximumSoundSeconds > 0, "Phone is not a bounded single notification.");
        Check(events[0].sound.GetComponent<AudioLowPassFilter>() != null, "Speech clarity filter missing.");
        Check(events.Last().endFocusTarget != null && events.Last().endFocusSeconds > 2, "Missing end-of-lesson page beat.");
        var captions = Resources.Load<LectureSubtitleContent>("TeacherLectureSubtitles");
        Check(captions.Validate(out string reason), reason);
        Check(captions.lines.All(line => line.endSeconds - line.startSeconds >= 1), "An unreadably short caption remains.");
        var choices = Field<GameObject>(director.GetComponent<ClassroomConversationController>(), "choices");
        Check(choices.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>() != null &&
            choices.GetComponent<UnityEngine.UI.VerticalLayoutGroup>() == null, "Choices are not side by side.");
        Directory.CreateDirectory(Output);
        string json = Newtonsoft.Json.JsonConvert.SerializeObject(new {
            targets = angles, captions = captions.lines.Length,
            minimumCaptionSeconds = captions.lines.Min(line => line.endSeconds - line.startSeconds)
        }, Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText(Output + "/Authoring.json", json);
        return json;
    }

    private static void Fits(TMP_Text text)
    {
        text.ForceMeshUpdate();
        Vector2 required = text.GetPreferredValues(text.text, text.rectTransform.rect.width, float.PositiveInfinity);
        Check(required.y <= text.rectTransform.rect.height + 2 && !text.isTextOverflowing, "Text overflows: " + text.text);
    }

    private static void Capture(Camera camera, Canvas canvas, string name)
    {
        var target = RenderTexture.GetTemporary(1280, 800, 24);
        var previousTarget = camera.targetTexture;
        var previousActive = RenderTexture.active;
        var previousMode = canvas.renderMode;
        var previousCamera = canvas.worldCamera;
        float previousDistance = canvas.planeDistance;
        Texture2D texture = null;
        try
        {
            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + .05f;
            }
            camera.targetTexture = target;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            texture = new Texture2D(1280, 800, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
            texture.Apply();
            File.WriteAllBytes(Output + "/" + name + ".png", texture.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            canvas.renderMode = previousMode;
            canvas.worldCamera = previousCamera;
            canvas.planeDistance = previousDistance;
            Canvas.ForceUpdateCanvases();
            if (texture != null) UnityEngine.Object.Destroy(texture);
            RenderTexture.ReleaseTemporary(target);
        }
    }

    private static async Task ReachChoice(ExperienceFlowController flow, ClassroomConversationController conversation,
        ExperienceFlowController.FlowStage stage)
    {
        Check(flow.DeveloperGoTo(stage), "Could not enter dialogue.");
        await Until(() => !Field<PrototypeSession>(conversation, "session").IsTransitioning, "Dialogue seat did not settle.");
        while (conversation.Phase != ClassroomConversationController.ConversationPhase.Choosing)
        {
            Check(conversation.DeveloperNextLine(), "Could not reach dialogue choice.");
            await Task.Delay(30);
        }
        await Task.Delay(150);
        Canvas.ForceUpdateCanvases();
    }

    private static void Look(DesktopLookController desktop, Vector3 direction)
    {
        Vector3 local = desktop.transform.parent.InverseTransformDirection(direction.normalized);
        Set(desktop, "viewYaw", Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg);
        Set(desktop, "viewPitch", -Mathf.Asin(Mathf.Clamp(local.y, -1, 1)) * Mathf.Rad2Deg);
    }

    public static async Task<object> Attention()
    {
        Check(Application.isPlaying, "Enter Play first.");
        Directory.CreateDirectory(Output);
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = director.GetComponent<ExperienceFlowController>();
        var mode = director.GetComponent<ExperienceModeController>();
        var cues = director.GetComponent<AttentionCueController>();
        var desktop = Field<ClassroomViewController>(mode, "activeView") as DesktopLookController;
        Check(desktop != null, "Use Desktop mode for attention simulation.");
        var events = Field<AttentionDistraction[]>(director, "distractions");
        try
        {
            session.StartClassroomImmediately();
            await Until(() => session.IsRunning && !session.IsTransitioning, "Classroom start failed.");
            director.DeveloperJumpToEvent(1);
            await Task.Delay(100);
            Check(events[1].sound.isPlaying, "Pen scratch does not play through the normal cue entry.");
            director.DeveloperJumpToEvent(2);
            Look(desktop, mode.ViewCamera.transform.position - events[2].target.position);
            await Task.Delay(150);
            Check(events[2].sound.isPlaying, "Phone notification did not start.");
            await Until(() => !events[2].sound.isPlaying, "Phone notification did not stop after its configured duration.", 3);
            var phoneMotion = events[2].target.GetComponent<ClassroomPropMotion>();
            var screen = Field<Renderer>(phoneMotion, "notificationScreen");
            await Task.Delay(100);
            Vector3 resting = phoneMotion.transform.localPosition;
            await Task.Delay(200);
            Check(Vector3.Distance(resting, phoneMotion.transform.localPosition) < .00001f, "Phone continues vibrating after its notification.");
            await Until(() => screen.gameObject.activeInHierarchy, "Phone's brief visual cue did not appear.");
            session.PauseSession();
            float elapsed = cues.Elapsed;
            await Task.Delay(250);
            Check(cues.Elapsed == elapsed, "Notification timer advanced during pause.");
            session.BeginOrResume();
            await Until(() => cues.Elapsed > cues.Profile.visualDelay + cues.Profile.phoneScreenSeconds + .1f, "Phone screen timer did not resume.");
            Check(!screen.gameObject.activeSelf && !events[2].sound.isPlaying, "Phone screen or vibration repeats indefinitely.");
            director.DeveloperJumpToEvent(2);
            await Task.Delay(100);
            Check(events[2].sound.isPlaying, "Replaying the phone event did not restart one notification.");

            director.DeveloperJumpToEvent(0);
            Look(desktop, mode.ViewCamera.transform.position - events[0].target.position);
            var filter = events[0].sound.GetComponent<AudioLowPassFilter>();
            await Until(() => filter.cutoffFrequency < cues.Profile.unattendedSpeechCutoff + 2000, "Unattended speech did not become less distinct.");
            float unattendedCutoff = filter.cutoffFrequency;
            Look(desktop, events[0].target.position - mode.ViewCamera.transform.position);
            await Until(() => cues.Acquired && filter.cutoffFrequency > unattendedCutoff + 3000, "Looking at classmates did not make their speech clearer.");
            Check(cues.GainFor(events[0].sound) >= cues.Profile.naturalAudioGain * cues.Profile.maximumStimulusGain,
                "Attending to speech reduced its intelligibility gain.");
            Check(cues.GainFor(events[0].sound, true) < cues.GainFor(events[0].sound), "Reduced audio did not reduce overlapping classmate speech.");

            director.DeveloperJumpToEvent(events.Length - 1);
            await Until(() => director.Phase == ClassroomExperienceDirector.ExperiencePhase.ClosingBeat, "Closing page beat did not follow the teacher's final line.");
            Check(director.GuidanceTarget == events.Last().endFocusTarget, "Closing beat points away from the page.");
            Quaternion rotation = mode.ViewCamera.transform.rotation;
            session.PauseSession();
            float phaseElapsed = director.PhaseElapsed;
            await Task.Delay(250);
            Check(director.PhaseElapsed == phaseElapsed, "Page beat advanced while paused.");
            session.BeginOrResume();
            await Task.Delay(800);
            Check(Quaternion.Angle(rotation, mode.ViewCamera.transform.rotation) < .1f, "Page cue rotates the camera.");
            Check(cues.Level < 3, "A strong distraction appears in the closing page beat.");
            await Until(() => flow.Stage == ExperienceFlowController.FlowStage.DialogueOne, "Page beat blocked the first conversation.");
            const string result = "PASS: spatial pen scratch; single bounded phone vibration, short screen window, pause and replay; gaze increases classmate speech clarity; closing page beat follows the final teacher line, pauses correctly, never rotates the camera and continues into dialogue one.";
            File.WriteAllText(Output + "/Attention.txt", result);
            return result;
        }
        finally
        {
            if (session.IsPaused) session.BeginOrResume();
            flow.RestartExperience();
        }
    }

    public static async Task<object> SubtitleSettings()
    {
        Check(Application.isPlaying, "Enter Play first.");
        Directory.CreateDirectory(Output);
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var menus = UnityEngine.Object.FindFirstObjectByType<ExperienceMenuController>();
        var comfort = UnityEngine.Object.FindFirstObjectByType<ExperienceComfortController>();
        var ui = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        var original = Field<ClassroomViewController>(mode, "vrView");
        var originalMode = mode.RequestedMode;
        int size = comfort.SubtitleSize;
        bool instant = comfort.InstantSubtitles;
        var head = new GameObject("Subtitle settings verification", typeof(Camera), typeof(AudioListener));
        var probe = head.AddComponent<OptimizationReadingHead>();
        probe.ViewCamera.enabled = probe.GetComponent<AudioListener>().enabled = false;
        try
        {
            flow.RestartExperience(); await Until(() => !Field<PrototypeSession>(menus, "session").IsTransitioning, "Settings reset");
            mode.enabled = false;
            Set(mode, "requestedMode", ExperienceModeController.ExperienceMode.VR);
            Set(mode, "vrView", probe); mode.enabled = true;
            await Until(() => mode.IsReady && ui.IsVRLayout, "VR settings layout");
            comfort.ChangeSubtitleSize(10); menus.OpenSettings();
            await Task.Delay(150); Canvas.ForceUpdateCanvases();
            var panel = Field<GameObject>(menus, "panel");
            foreach (var text in panel.GetComponentsInChildren<TMP_Text>()) Fits(text);
            var toggle = Field<UnityEngine.UI.Button>(menus, "instantSubtitlesButton");
            var rect = (RectTransform)toggle.transform;
            Check(rect.rect.width > 50 && rect.rect.height > 30, "VR toggle too small");
            Check(toggle.GetComponent<UIButtonOutline>() != null, "VR toggle lacks hover outline");
            toggle.onClick.Invoke(); Check(comfort.InstantSubtitles != instant, "VR toggle failed");
            Capture(probe.ViewCamera, Field<Canvas>(ui, "mainCanvas"), "VR-Subtitle-Settings");
            File.WriteAllText(Output + "/SubtitleSettings.txt", "PASS: simulated VR settings, largest subtitle preference, no text overflow, visible full-size toggle, hover component, shared preference changes. Physical controller/headset validation remains pending.");
            return "PASS: simulated VR subtitle settings";
        }
        finally
        {
            menus.Close(); if (comfort.InstantSubtitles != instant) comfort.ToggleInstantSubtitles();
            comfort.ChangeSubtitleSize(size - comfort.SubtitleSize);
            mode.enabled = false; probe.ViewCamera.enabled = probe.GetComponent<AudioListener>().enabled = false;
            Set(mode, "requestedMode", originalMode); Set(mode, "vrView", original); mode.enabled = true;
            await Until(() => mode.IsReady, "Restore mode"); UnityEngine.Object.Destroy(head);
            flow.RestartExperience();
        }
    }

    public static async Task<object> Reading()
    {
        Check(Application.isPlaying, "Enter Play first.");
        Directory.CreateDirectory(Output);
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var perspective = flow.GetComponent<ClassroomPerspectiveController>();
        var conversation = flow.GetComponent<ClassroomConversationController>();
        var comfort = flow.GetComponent<ExperienceComfortController>();
        var ui = flow.GetComponent<VRClassroomUI>();
        var originalProvider = Field<ClassroomViewController>(mode, "vrView");
        var originalMode = mode.RequestedMode;
        int originalSize = comfort.SubtitleSize;
        var probeObject = new GameObject("Reading verification head", typeof(Camera), typeof(AudioListener));
        var probe = probeObject.AddComponent<OptimizationReadingHead>();
        probe.ViewCamera.enabled = probe.GetComponent<AudioListener>().enabled = false;
        var protectedTargets = Field<Transform[]>(ui, "thoughtProtectedTargets");
        GameObject obstruction = null;
        try
        {
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1)
                {
                    mode.enabled = false;
                    Set(mode, "requestedMode", ExperienceModeController.ExperienceMode.VR);
                    Set(mode, "vrView", probe);
                    mode.enabled = true;
                    await Until(() => mode.IsReady && ui.IsVRLayout, "VR reading layout did not initialize.");
                }
                comfort.ChangeSubtitleSize(10);
                foreach (var stage in new[] { ExperienceFlowController.FlowStage.DialogueOne, ExperienceFlowController.FlowStage.DialogueTwo })
                {
                    await ReachChoice(flow, conversation, stage);
                    var buttons = Field<UnityEngine.UI.Button[]>(conversation, "responseButtons");
                    var first = (RectTransform)buttons[0].transform;
                    var second = (RectTransform)buttons[1].transform;
                    Check(first.position.x != second.position.x, "Choice cards are stacked.");
                    foreach (var button in buttons)
                    {
                        var text = button.GetComponentInChildren<TMP_Text>();
                        Fits(text);
                        Check(text.textInfo.lineCount <= 3, "A choice exceeds three lines at the largest size.");
                    }
                    if (pass == 1)
                    {
                        var face = perspective.Aaron.GetComponentsInChildren<Renderer>().First(renderer => renderer.name == "Head").bounds;
                        var panel = (RectTransform)conversation.InformationPanel.transform;
                        Capture(probe.ViewCamera, Field<Canvas>(ui, "mainCanvas"), "VR-Choice-" + stage);
                        for (int corner = 0; corner < 8; corner++)
                        {
                            Vector3 point = face.center + Vector3.Scale(face.extents,
                                new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                            var local = panel.InverseTransformPoint(point);
                            Check(!RectTransformUtility.RectangleContainsScreenPoint(panel, probe.ViewCamera.WorldToScreenPoint(point), probe.ViewCamera),
                                "Choice background covers Aaron's face. face=" + face + " panel=" + panel.rect + " faceCornerInPanel=" + local);
                        }
                    }
                    if (pass == 0) Capture(mode.ViewCamera, Field<Canvas>(ui, "mainCanvas"), "Desktop-Choice-" + stage);
                    await Task.Delay(100);
                }
            }
            session.StartClassroomImmediately();
            await Until(() => session.IsRunning && !session.IsTransitioning, "Student seat setup failed.");
            var thoughts = flow.GetComponent<InnerThoughtPresentation>();
            var panelRect = Field<RectTransform>(ui, "thoughtPanel");
            obstruction = new GameObject("Temporary protected object");
            obstruction.transform.position = panelRect.TransformPoint(panelRect.rect.center);
            Set(ui, "thoughtProtectedTargets", new[] { obstruction.transform });
            thoughts.Show("I am trying to follow the lesson.", null, null, 5);
            await Task.Delay(1800);
            Check(!RectTransformUtility.RectangleContainsScreenPoint(panelRect,
                probe.ViewCamera.WorldToScreenPoint(obstruction.transform.position), probe.ViewCamera), "Thoughts did not move away from the protected object.");
            Fits(Field<TMP_Text>(thoughts, "body"));
            var relative = probe.transform.InverseTransformPoint(panelRect.position);
            float pitch = Mathf.Atan2(relative.y, relative.z) * Mathf.Rad2Deg;
            Check(pitch >= -15 && pitch <= -10, "Thought avoidance left the lower reading range.");
            Check(!thoughts.ValidateText(new string('A', 200), out _), "Long thought validation is missing.");
            Capture(probe.ViewCamera, Field<Canvas>(ui, "mainCanvas"), "Thought-Avoidance");
            await Task.Delay(100);
            const string result = "PASS: both conversations at largest text size in Desktop and simulated VR; side-by-side cards, at most three lines and Aaron's face unobstructed; thought avoidance stays below gaze and rejects long authoring text.";
            File.WriteAllText(Output + "/Reading.txt", result);
            return result;
        }
        finally
        {
            Set(ui, "thoughtProtectedTargets", protectedTargets);
            if (obstruction != null) UnityEngine.Object.Destroy(obstruction);
            flow.GetComponent<InnerThoughtPresentation>().Hide();
            session.EndSession();
            comfort.ChangeSubtitleSize(originalSize - comfort.SubtitleSize);
            mode.enabled = false;
            probe.ViewCamera.enabled = probe.GetComponent<AudioListener>().enabled = false;
            Set(mode, "requestedMode", originalMode);
            Set(mode, "vrView", originalProvider);
            mode.enabled = true;
            await Until(() => mode.IsReady, "Mode restoration failed.");
            UnityEngine.Object.Destroy(probeObject);
            flow.RestartExperience();
        }
    }
}
