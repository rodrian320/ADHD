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
    public override string IntroductionInstructions => Resources.Load<ExperienceUIContent>("ExperienceUI").vrIntroduction;
    public override void Recenter() => NotifyRecentered();
    public override void SetSeatAnchor(Transform anchor)
    {
        transform.SetPositionAndRotation(anchor.position, anchor.rotation);
        NotifyRecentered();
    }
}

public static class VerifyUIRefresh
{
    private const string Output = "Temp/UIReview/Implemented";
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
        await Until(() => UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>().IsReady && !UnityEngine.Object.FindFirstObjectByType<PrototypeSession>().IsTransitioning, "Not ready");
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
                    var head = perspective.Aaron.GetComponentsInChildren<Transform>(true).First(t => t.name == "mixamorig:Head");
                    var cam = mode.ViewCamera;
                    var face = cam.WorldToViewportPoint(head.position);
                    File.AppendAllText(Output + "/Face.txt", pass + " " + stage + " " + face + "\n");
                    var rect = (RectTransform)conversation.InformationPanel.transform;
                    var canvas = rect.GetComponentInParent<Canvas>();
                    Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : cam;
                    for (int corner=0;corner<8;corner++) {
                        var point = head.position + new Vector3((corner&1)==0?-.16f:.16f,(corner&2)==0?-.12f:.24f,(corner&4)==0?-.14f:.14f);
                        Check(!RectTransformUtility.RectangleContainsScreenPoint(rect,cam.WorldToScreenPoint(point),uiCam), "Choice panel overlaps Aaron head safety bounds");
                    }
                    var buttons = Field<UnityEngine.UI.Button[]>(conversation, "responseButtons");
                    var first = (RectTransform)buttons[0].transform;
                    var second = (RectTransform)buttons[1].transform;
                    Check(buttons.Length == 4, "Expected four response buttons.");
                    var third = (RectTransform)buttons[2].transform;
                    var fourth = (RectTransform)buttons[3].transform;
                    var cards = new[]{first,second,third,fourth};
                    for(int i=0;i<cards.Length;i++){
                        Check(Mathf.Abs(cards[i].anchoredPosition.x-first.anchoredPosition.x)<1 && Vector2.Distance(cards[i].rect.size,first.rect.size)<1,
                            "Responses must share a column and equal sizes.");
                        if(i>0)Check(cards[i-1].anchoredPosition.y-cards[i].anchoredPosition.y>=first.rect.height,"Response rows overlap or are out of order.");
                    }
                    foreach (var button in buttons)
                    {
                        var text = button.GetComponentInChildren<TMP_Text>();
                        Fits(text);
                        Check(text.textInfo.lineCount <= 6, "A choice exceeds six lines at the largest size.");
                    }
                    if (pass == 1)
                    {
                        Capture(probe.ViewCamera, Field<Canvas>(ui, "mainCanvas"), "VR-Choice-" + stage);
                    }
                    if (pass == 0) Capture(mode.ViewCamera, Field<Canvas>(ui, "mainCanvas"), "Desktop-Choice-" + stage);
                    var hover=buttons[1].GetComponent<UIButtonOutline>();
                    var outline=Field<GameObject>(hover,"outline");
                    var evt=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){pointerId=123};
                    hover.OnPointerEnter(evt);Check(outline.activeSelf,"Hover outline missing");
                    Capture(mode.ViewCamera,Field<Canvas>(ui,"mainCanvas"),(pass==0?"Desktop":"VR")+"-Hover-"+stage);
                    hover.OnPointerExit(evt);Check(!outline.activeSelf,"Hover persists after exit");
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
            const string result = "PASS: both conversations at largest text size in Desktop and simulated VR; four equal response rows in one column; head safety bounds checked in the calibrated seated view; thought avoidance stays below gaze and rejects long authoring text.";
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
    public static async Task<object> Screens() {
        Directory.CreateDirectory(Output);
        var flow=UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var session=UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var mode=UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var ui=UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        var menus=UnityEngine.Object.FindFirstObjectByType<ExperienceMenuController>();
        var ending=UnityEngine.Object.FindFirstObjectByType<ExperienceEndingController>();
        var quiz=UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
        var cc=UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var comfort=UnityEngine.Object.FindFirstObjectByType<ExperienceComfortController>();
        await Until(()=>mode.IsReady,"Mode not ready");
        comfort.ChangeSubtitleSize(10);await Task.Delay(100);
        Func<string,Task> snap=async name=>{await Task.Delay(100);Canvas.ForceUpdateCanvases();foreach(var t in Field<Canvas>(ui,"mainCanvas").GetComponentsInChildren<TMP_Text>()) if(t.gameObject.activeInHierarchy && t.rectTransform.rect.width>1 && t.rectTransform.rect.height>1) Fits(t);Capture(mode.ViewCamera,Field<Canvas>(ui,"mainCanvas"),(mode.IsHeadTracked?"VR-":"Desktop-")+name);};
        flow.RestartExperience();await Task.Delay(500);await snap("01-Welcome");
        menus.TryOpenSetup();await Task.Delay(200);await snap("02-Comfort");menus.Close();
        foreach(var stage in new[]{ExperienceFlowController.FlowStage.QuizOne,ExperienceFlowController.FlowStage.QuizTwo}){
            flow.DeveloperGoTo(stage);await Until(()=>!session.IsTransitioning,"Quiz transition");await Task.Delay(200);await snap("04-"+stage);
            quiz.Answer(Array.FindIndex(quiz.Content.questions[0].answers,a=>!a.correct));await snap("06-Retry-"+stage);quiz.Advance();
            quiz.Answer(Array.FindIndex(quiz.Content.questions[0].answers,a=>a.correct));await snap("05-Correct-"+stage);
        }
        await ReachChoice(flow,cc,ExperienceFlowController.FlowStage.DialogueTwo);
        cc.Choose(Array.FindIndex(cc.Content.responses,r=>r.allowsProgress));
        while(cc.Phase==ClassroomConversationController.ConversationPhase.SelectedResponse||cc.Phase==ClassroomConversationController.ConversationPhase.Consequence){cc.DeveloperNextLine();await Task.Delay(30);}
        await Until(()=>cc.Phase==ClassroomConversationController.ConversationPhase.Explanation,"Explanation");await snap("07-Explanation");
        flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Reflection);await Until(()=>!session.IsTransitioning,"Reflection transition");await Task.Delay(200);
        ending.Select(0);await snap("08-Reflection-Selected");
        var options=Field<UnityEngine.UI.Button[]>(ending,"answerButtons");
        Check(Field<GameObject>(options[0].GetComponent<UIButtonOutline>(),"outline").activeSelf,"Selection border missing");
        ending.Advance();await Task.Delay(100);await snap("08-Reflection-Two");ending.Skip();await Task.Delay(100);
        ending.ShowCompletion();await snap("10-Completion");ending.OpenReview();
        for(int i=0;i<7;i++){await snap("09-Idea-"+(i+1));ending.NextReview();}
        flow.RestartExperience();await Task.Delay(200);
        session.StartClassroomImmediately();await Until(()=>session.IsRunning&&!session.IsTransitioning,"Classroom transition");await Task.Delay(300);
        var thoughts=UnityEngine.Object.FindFirstObjectByType<InnerThoughtPresentation>();thoughts.Show("I forgot that it was happening.",null,null,5);await Task.Delay(800);await snap("03-Classroom");
        session.PauseSession();await Task.Delay(100);await snap("11-Pause");menus.OpenSettings();await snap("12-Settings");menus.Close();
        flow.RestartExperience();return "All screen captures completed; reflection selection persists.";
    }

    public static async Task<object> ScreensVR(){
     var mode=UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
     var original=Field<ClassroomViewController>(mode,"vrView");var requested=mode.RequestedMode;
     var go=new GameObject("UI verification head",typeof(Camera),typeof(AudioListener));var probe=go.AddComponent<OptimizationReadingHead>();
     try{mode.enabled=false;Set(mode,"vrView",probe);Set(mode,"requestedMode",ExperienceModeController.ExperienceMode.VR);mode.enabled=true;await Until(()=>mode.IsReady,"VR setup");return await Screens();}
     finally{mode.enabled=false;Set(mode,"vrView",original);Set(mode,"requestedMode",requested);mode.enabled=true;await Until(()=>mode.IsReady,"Restore mode");await Task.Delay(200);UnityEngine.Object.Destroy(go);}
    }

 public static async Task<object> FourResponseClicks(){
  var flow=UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
  var cc=UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
  foreach(var stage in new[]{ExperienceFlowController.FlowStage.DialogueOne,ExperienceFlowController.FlowStage.DialogueTwo}){
   for(int index=0;index<4;index++){
    await ReachChoice(flow,cc,stage);var buttons=Field<UnityEngine.UI.Button[]>(cc,"responseButtons");
    Check(buttons.Length==4&&buttons.All(b=>b.gameObject.activeInHierarchy),"Four active responses required");
    buttons[index].onClick.Invoke();Check(cc.LastChoiceId==cc.Content.responses[index].id,"Button selected the wrong response");
    if(index>=2){
     for(int step=0;step<8&&cc.Phase!=ClassroomConversationController.ConversationPhase.Explanation;step++){cc.DeveloperNextLine();await Task.Delay(50);}
     Check(cc.Phase==ClassroomConversationController.ConversationPhase.Explanation,"Placeholder explanation missing");
     cc.Advance();Check(cc.Phase==ClassroomConversationController.ConversationPhase.ReplayPrompt,"Placeholder replay missing");
     cc.Advance();Check(cc.Phase==ClassroomConversationController.ConversationPhase.Choosing,"Placeholder must return to choices");
    }
   }
  }
  flow.RestartExperience();return "PASS: all eight button bindings select distinct responses; both new placeholder options return to choices in both conversations.";
 }
 public static async Task<object> Insets(){
  Directory.CreateDirectory(Output);
  var menu=UnityEngine.Object.FindFirstObjectByType<ExperienceMenuController>();var mode=UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();var ui=UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();var comfort=UnityEngine.Object.FindFirstObjectByType<ExperienceComfortController>();
  await Until(()=>mode.IsReady,"Ready");comfort.ChangeSubtitleSize(10);menu.TryOpenSetup();await Task.Delay(200);
  var source=Field<GameObject>(menu,"panel");var scaler=Field<Canvas>(ui,"mainCanvas").GetComponent<UnityEngine.UI.CanvasScaler>();
  foreach(var pixels in new[]{new Vector2(1138,703),new Vector2(1280,720),new Vector2(1920,1080),new Vector2(1280,800),new Vector2(1024,768),new Vector2(2560,1080)}){
   float scale=Mathf.Pow(pixels.x/scaler.referenceResolution.x,1-scaler.matchWidthOrHeight)*Mathf.Pow(pixels.y/scaler.referenceResolution.y,scaler.matchWidthOrHeight);
   var go=new GameObject("Inset fixture",typeof(RectTransform),typeof(Canvas));go.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;go.transform.position=Vector3.one*10000;((RectTransform)go.transform).sizeDelta=pixels/scale;
   try {var clone=UnityEngine.Object.Instantiate(source,go.transform,false);await Task.Delay(150);Canvas.ForceUpdateCanvases();var card=(RectTransform)clone.transform.Find("Card");
    foreach(var text in clone.GetComponentsInChildren<TMP_Text>()){Fits(text);var corners=new Vector3[4];text.rectTransform.GetWorldCorners(corners);foreach(var pt in corners){var local=card.InverseTransformPoint(pt);Check(local.x>=card.rect.xMin+20&&local.x<=card.rect.xMax-20&&local.y>=card.rect.yMin+15&&local.y<=card.rect.yMax-15,"Card padding failed at "+pixels+" "+text.name);}}
   }finally{UnityEngine.Object.DestroyImmediate(go);}
  }
  Capture(mode.ViewCamera,Field<Canvas>(ui,"mainCanvas"),"Insets-Comfort");menu.Close();
  var session=UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();session.StartClassroomImmediately();await Until(()=>session.IsRunning&&!session.IsTransitioning,"Classroom");comfort.ToggleInstantSubtitles();await Task.Delay(500);
  var lecture=UnityEngine.Object.FindFirstObjectByType<LectureSubtitlePresenter>();var panel=Field<GameObject>(lecture,"panel");var body=Field<TMP_Text>(lecture,"text");var speaker=Field<TMP_Text>(lecture,"speaker");Fits(body);Fits(speaker);
  Check(speaker.rectTransform.anchoredPosition.y<=-19,"Speaker top padding missing");
  Capture(mode.ViewCamera,Field<Canvas>(ui,"mainCanvas"),"Insets-Caption");session.EndSession();return "PASS: comfort content fits with padding at 1138x703, 1280x720, 1920x1080, 1280x800, 1024x768, 2560x1080; maximum caption size fits with top padding.";
 }

}
