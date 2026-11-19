using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public sealed class FlowHeadProbe : ClassroomViewController
{
    public override Camera ViewCamera => GetComponent<Camera>();
    public override bool IsHeadTracked => true;
    public override string InputHint => "Flow VR verification";
    public override void Recenter() => NotifyRecentered();
    public override void SetSeatAnchor(Transform anchor)
    {
        transform.SetPositionAndRotation(anchor.position, anchor.rotation);
        NotifyRecentered();
    }
}

public static class VerifyExperienceFlow
{
    private const string Output = "Builds/Verification/ExperienceFlow";
    private static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    private static void Check(bool ok, string why) { if (!ok) throw new Exception(why); }
    private static async Task Until(Func<bool> condition, string why, float seconds = 15)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(30);
        Check(condition(), why);
    }
    private static async Task KeyPress(Keyboard keyboard, Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        await Task.Delay(80);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        await Task.Delay(80);
    }

    private static async Task CompleteConversation()
    {
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        if (conversation == null) return;
        for (int i = 0; i < 20 && conversation.IsActive; i++)
        {
            if (conversation.Phase == ClassroomConversationController.ConversationPhase.Choosing) conversation.Choose(1);
            else if (conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation || conversation.Phase == ClassroomConversationController.ConversationPhase.ReplayPrompt) conversation.Advance();
            else if (conversation.Phase == ClassroomConversationController.ConversationPhase.Reaction)
                await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Reaction did not finish.");
            else Check(conversation.DeveloperNextLine(), "Conversation could not advance.");
        }
    }
    private static async Task ToExplanation(ClassroomConversationController conversation)
    {
        while (conversation.Phase == ClassroomConversationController.ConversationPhase.SelectedResponse || conversation.Phase == ClassroomConversationController.ConversationPhase.Consequence)
            Check(conversation.DeveloperNextLine(), "Consequence could not advance.");
        await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Consequence reaction did not finish.");
    }

    // Batch Editors have no Game view render target. Temporarily render the same
    // Canvas through the existing camera, then restore all capture-only changes.
    private static void CaptureDesktop(PrototypeSession session, Camera camera, string path)
    {
        var canvas = session.GetComponent<Canvas>();
        var mode = canvas.renderMode; var worldCamera = canvas.worldCamera;
        float distance = canvas.planeDistance;
        var target = camera.targetTexture; var active = RenderTexture.active;
        var texture = new RenderTexture(1440, 1080, 24);
        var pixels = new Texture2D(1440, 1080, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = texture;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera; canvas.planeDistance = camera.nearClipPlane + .001f;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = texture;
            pixels.ReadPixels(new Rect(0, 0, 1440, 1080), 0, 0); pixels.Apply();
            File.WriteAllBytes(path, pixels.EncodeToPNG());
            Check(File.Exists(path), "Capture was not saved.");
        }
        finally
        {
            camera.targetTexture = target; RenderTexture.active = active;
            canvas.renderMode = mode; canvas.worldCamera = worldCamera; canvas.planeDistance = distance;
            Canvas.ForceUpdateCanvases();
            texture.Release(); UnityEngine.Object.Destroy(texture); UnityEngine.Object.Destroy(pixels);
        }
    }

    public static async Task<object> Desktop()
    {
        Check(Application.isPlaying, "Enter Play first.");
        Directory.CreateDirectory(Output);
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var gm = UnityEngine.Object.FindFirstObjectByType<DeveloperFlowPanel>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var primary = Field<UnityEngine.UI.Button>(session, "primaryButton");
        var stageButtons = Field<UnityEngine.UI.Button[]>(gm, "stageButtons");
        var eventButtons = Field<UnityEngine.UI.Button[]>(gm, "eventButtons");
        var settings = InputSystem.settings;
        var clone = UnityEngine.Object.Instantiate(settings);
        Keyboard keyboard = null;
        int ended = 0, completed = 0, exited = 0;
        Action endedHandler = () => ended++;
        Action completeHandler = () => completed++;
        Action exitHandler = () => exited++;
        session.SessionEnded += endedHandler;
        session.ClassroomCompleted += completeHandler;
        session.ClassroomExited += exitHandler;
        try
        {
            clone.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            clone.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = clone;
            keyboard = InputSystem.AddDevice<Keyboard>();
            gm.Close(); flow.RestartExperience(); ended = 0;
            await Until(() => !session.IsTransitioning, "Initial seat did not settle.");
            int frame = Time.frameCount;
            await Until(() => Time.frameCount > frame + 2, "Player loop is frozen.");
            Check(flow.Stage == ExperienceFlowController.FlowStage.Ready && !gm.IsOpen, "Initial state is wrong.");
            await KeyPress(keyboard, Key.P);
            Check(gm.IsOpen && !session.IsPaused && !session.IsRunning, "P at start changed the session.");
            Canvas.ForceUpdateCanvases();
            var panelRect = (RectTransform)Field<GameObject>(gm, "panel").transform;
            foreach (var button in panelRect.GetComponentsInChildren<UnityEngine.UI.Button>())
            {
                var r = (RectTransform)button.transform;
                Check(r.rect.width > 50 && r.rect.height >= 30, "Zero/small button: " + button.name);
                var corners = new Vector3[4]; r.GetWorldCorners(corners);
                foreach (var corner in corners) Check(panelRect.rect.Contains(panelRect.InverseTransformPoint(corner)), "Button outside GM panel: " + button.name);
                Check(!button.GetComponentInChildren<TMP_Text>().isTextOverflowing, "Button text overflow: " + button.name);
            }
            CaptureDesktop(session, mode.ViewCamera, Output + "/GM-Desktop.png");
            await KeyPress(keyboard, Key.P);
            Check(!gm.IsOpen && !session.IsRunning, "Closing GM unexpectedly started the lesson.");

            primary.onClick.Invoke();
            var menus = UnityEngine.Object.FindFirstObjectByType<ExperienceMenuController>();
            Check(menus.IsSetup, "Begin bypassed comfort setup.");
            Field<UnityEngine.UI.Button>(menus, "doneButton").onClick.Invoke();
            await Until(() => flow.Stage == ExperienceFlowController.FlowStage.OpeningMeeting, "Opening context didn't continue automatically.");
            Check(flow.Stage == ExperienceFlowController.FlowStage.OpeningMeeting && session.IsFlowStep, "Normal Begin bypassed the opening meeting.");
            gm.Toggle();
            Check(session.IsPaused && session.IsFlowStep, "GM did not pause opening.");
            gm.Close();
            var openingConversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
            while (flow.Stage == ExperienceFlowController.FlowStage.OpeningMeeting) Check(openingConversation.DeveloperNextLine(), "Opening meeting couldn't advance.");
            await Until(() => !session.IsTransitioning, "Memory seat did not settle.");
            primary.onClick.Invoke();
            await Until(() => session.IsRunning, "Opening did not resume.");
            Check(flow.Stage == ExperienceFlowController.FlowStage.Classroom, "Classroom stage did not start.");
            gm.Toggle();
            float elapsed = director.PhaseElapsed, lecture = director.LectureElapsed;
            session.BeginOrResume();
            Check(session.IsPaused, "Keyboard Continue escaped the GM modal.");
            await Task.Delay(200);
            Check(director.PhaseElapsed == elapsed && director.LectureElapsed == lecture, "GM did not freeze playback.");
            gm.Close();
            Check(session.IsRunning, "Closing GM did not resume its own pause.");
            session.PauseSession(); gm.Toggle(); gm.Close();
            Check(session.IsPaused, "Closing GM resumed a pre-existing pause.");
            session.BeginOrResume();

            string eventsBefore = JsonUtility.ToJson(director);
            for (int i = 0; i < eventButtons.Length; i++)
            {
                gm.Toggle(); eventButtons[i].onClick.Invoke();
                await Until(() => !session.IsTransitioning, "Event jump seat did not settle.");
                Check(!gm.IsOpen && session.IsRunning && director.DistractionIndex == i && director.Phase != ClassroomExperienceDirector.ExperiencePhase.Idle,
                    "Event jump failed: " + i);
                await Task.Delay(35);
            }
            Check(eventsBefore == JsonUtility.ToJson(director), "GM rewrote event content or timing.");
            int revision = director.PlaybackRevision;
            gm.Toggle(); eventButtons[8].onClick.Invoke();
            Check(director.PlaybackRevision > revision, "Playback revision did not change.");
            await Task.Delay(180);
            Check(UnityEngine.Object.FindFirstObjectByType<PassingCarStimulus>().IsMoving, "Car event failed to start.");
            gm.Toggle(); stageButtons[(int)ExperienceFlowController.FlowStage.DialogueOne].onClick.Invoke();
            await Until(() => !session.IsTransitioning, "Teacher perspective did not settle.");
            Check(flow.Stage == ExperienceFlowController.FlowStage.DialogueOne && session.IsFlowStep && !session.IsRunning,
                "Jump to post-classroom placeholder failed.");
            Check(director.Phase == ClassroomExperienceDirector.ExperiencePhase.Idle && !UnityEngine.Object.FindFirstObjectByType<PassingCarStimulus>().IsMoving,
                "Jump leaked classroom motion.");
            Check(UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).All(s => !s.isPlaying), "Jump leaked audio.");
            var swarm = UnityEngine.Object.FindFirstObjectByType<AttentionSwarmHint>();
            var mesh = Field<MeshRenderer>(swarm, "meshRenderer");
            Check(mesh == null || !mesh.enabled, "Jump leaked attention hint.");

            // Let the real final teacher dialogue and recovery complete naturally.
            gm.Toggle(); eventButtons[9].onClick.Invoke();
            await Until(() => session.IsRunning && !session.IsTransitioning, "Classroom return did not complete.");
            int exitsBeforeCompletion = exited;
            await Until(() => flow.Stage == ExperienceFlowController.FlowStage.DialogueOne && !session.IsTransitioning, "Natural completion did not hand off to flow.", 20);
            Check(completed == 1 && ended == 0, "Classroom completion ended the whole session or fired twice.");
            Check(exited == exitsBeforeCompletion + 1, "Classroom exit fired more than once.");
            Check(session.IsFlowStep && !session.IsPaused, "Completion did not show a continuation.");
            CaptureDesktop(session, mode.ViewCamera, Output + "/After-Classroom.png");
            session.PauseSession(); primary.onClick.Invoke();
            Check(!session.IsPaused && flow.Stage == ExperienceFlowController.FlowStage.DialogueOne, "Continue advanced instead of resuming placeholder.");
            gm.Toggle(); gm.Close();
            Check(flow.Stage == ExperienceFlowController.FlowStage.DialogueOne, "GM close advanced the flow.");
            await CompleteConversation();
            Check(flow.Stage == ExperienceFlowController.FlowStage.QuizOne, "Continue did not advance.");
            var quiz = UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
            for (int q = 0; q < quiz.Content.questions.Length; q++)
            {
                quiz.Answer(Array.FindIndex(quiz.Content.questions[q].answers, a => a.correct)); quiz.Advance();
            }
            await Until(() => !session.IsTransitioning, "Return-to-meeting transition did not settle.");
            await Until(() => flow.Stage == ExperienceFlowController.FlowStage.DialogueTwo, "Return caption didn't continue.");
            await CompleteConversation();
            for (int q = 0; q < quiz.Content.questions.Length; q++)
            { quiz.Answer(Array.FindIndex(quiz.Content.questions[q].answers, a => a.correct)); quiz.Advance(); }
            var ending = UnityEngine.Object.FindFirstObjectByType<ExperienceEndingController>();
            ending.Skip(); await Task.Delay(40); ending.Skip();
            Check(flow.Stage == ExperienceFlowController.FlowStage.Completed && ended == 1 && !session.IsFlowStep,
                "Ending did not complete exactly once.");

            for (int i = 2; i <= 7; i++)
            {
                gm.Toggle(); stageButtons[i].onClick.Invoke();
                await Until(() => !session.IsTransitioning, "Stage jump seat did not settle.");
                Check((int)flow.Stage == i && session.IsFlowStep && !session.IsPaused, "Stage jump failed: " + i);
            }
            gm.Toggle(); stageButtons[0].onClick.Invoke();
            await Until(() => !session.IsTransitioning, "Return to start did not settle.");
            Check(flow.Stage == ExperienceFlowController.FlowStage.Ready && !session.IsFlowStep, "Restart left stale continuation.");
            gm.Toggle(); eventButtons[8].onClick.Invoke();
            await Until(() => session.IsRunning && !session.IsTransitioning, "Event jump didn't finish the teacher-to-student transition.");
            gm.Toggle(); Field<UnityEngine.UI.Button>(gm, "skipEventButton").onClick.Invoke();
            Check(director.DistractionIndex == 9 && session.IsRunning, "Skip current event failed.");
            gm.Toggle(); Field<UnityEngine.UI.Button>(gm, "finishClassroomButton").onClick.Invoke();
            Check(flow.Stage == ExperienceFlowController.FlowStage.DialogueOne, "Finish classroom button failed.");
            gm.Toggle(); Field<UnityEngine.UI.Button>(gm, "endSessionButton").onClick.Invoke();
            Check(flow.Stage == ExperienceFlowController.FlowStage.Ended && !session.IsFlowStep && !gm.IsOpen && !session.IsPaused,
                "Stop session left stale state.");
            primary.onClick.Invoke();
            if (menus.IsSetup) Field<UnityEngine.UI.Button>(menus, "doneButton").onClick.Invoke();
            await Until(() => flow.Stage == ExperienceFlowController.FlowStage.OpeningMeeting && !session.IsTransitioning, "Restarted context didn't reach opening.");
            await Until(() => !session.IsTransitioning, "Restarted opening seat didn't settle.");
            while (flow.Stage == ExperienceFlowController.FlowStage.OpeningMeeting) Check(openingConversation.DeveloperNextLine(), "Restarted opening couldn't advance.");
            await Until(() => !session.IsTransitioning, "Restarted memory didn't settle.");
            primary.onClick.Invoke();
            await Until(() => session.IsRunning, "Start again failed.");
            Check(director.DistractionIndex == 0 && flow.Stage == ExperienceFlowController.FlowStage.Classroom, "Retry did not start from event one.");
            Check(UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c => c.enabled) == 1 &&
                UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a => a.enabled) == 1, "Camera/listener count changed.");
            string result = "PASS: advancing player loop; P toggles; nonzero, contained buttons without overflow; opening and classroom pause/resume; GM modal blocks Continue; pre-existing pause preserved; all 10 event jumps; event content/timing unchanged; same-event restart revision; car/audio/hint cleanup; real final dialogue completes into Conversation 1 without SessionEnded; both dialogues, both quizzes, meeting transition, optional reflection and completion; all later-stage jumps; return to start; skip event; finish classroom; explicit stop and retry; one camera/listener. Screenshots: GM-Desktop.png, After-Classroom.png.";
            File.WriteAllText(Output + "/Desktop.txt", result);
            return result;
        }
        finally
        {
            gm.Close(); flow.RestartExperience();
            await Until(() => !session.IsTransitioning, "Cleanup seat did not settle.");
            session.SessionEnded -= endedHandler; session.ClassroomCompleted -= completeHandler;
            session.ClassroomExited -= exitHandler;
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = settings;
            UnityEngine.Object.Destroy(clone);
        }
    }

    private static async Task Switch(ExperienceModeController mode, ClassroomViewController view, bool vr)
    {
        mode.enabled = false;
        Set(mode, "requestedMode", vr ? ExperienceModeController.ExperienceMode.VR : ExperienceModeController.ExperienceMode.Desktop);
        Set(mode, "vrView", view); mode.enabled = true;
        await Until(() => mode.IsReady, "Mode switch failed.");
        await Task.Delay(150);
    }

    private static async Task ClickXR(InputDevice device, XRRayInteractor ray, UnityEngine.UI.Button button, Vector3 origin)
    {
        Canvas.ForceUpdateCanvases();
        await Task.Delay(60);
        var rect = (RectTransform)button.transform;
        Vector3 target = rect.TransformPoint(rect.rect.center);
        InputSystem.QueueDeltaStateEvent(device.GetChildControl<QuaternionControl>("pointerRotation"), Quaternion.Inverse(ray.transform.parent.rotation) * Quaternion.LookRotation(target + Vector3.up * .04f - origin));
        await Task.Delay(40);
        InputSystem.QueueDeltaStateEvent(device.GetChildControl<Vector3Control>("pointerPosition"), ray.transform.parent.InverseTransformPoint(origin));
        InputSystem.QueueDeltaStateEvent(device.GetChildControl<QuaternionControl>("pointerRotation"), Quaternion.Inverse(ray.transform.parent.rotation) * Quaternion.LookRotation(target - origin));
        await Task.Delay(250);
        Check(ray.TryGetCurrentUIRaycastResult(out var hit) && hit.gameObject == button.gameObject, "XR ray missed " + button.name + ": " + hit.gameObject);
        var outline = button.GetComponent<UIButtonOutline>();
        Check(outline == null || Field<GameObject>(outline, "outline").activeInHierarchy, "XR hover outline missing: " + button.name);
        await TriggerXR(device);
    }

    private static async Task TriggerXR(InputDevice device)
    {
        InputSystem.QueueDeltaStateEvent(device.GetChildControl<ButtonControl>("triggerPressed"), 1f);
        InputSystem.QueueDeltaStateEvent(device.GetChildControl<AxisControl>("trigger"), 1f);
        await Task.Delay(100);
        InputSystem.QueueDeltaStateEvent(device.GetChildControl<ButtonControl>("triggerPressed"), 0f);
        InputSystem.QueueDeltaStateEvent(device.GetChildControl<AxisControl>("trigger"), 0f);
        await Task.Delay(150);
    }

    private static void CheckQuizLayout(LearningQuizController quiz)
    {
        Canvas.ForceUpdateCanvases();
        foreach (var text in quiz.Panel.GetComponentsInChildren<TMP_Text>())
        {
            text.ForceMeshUpdate(); var size = text.GetRenderedValues();
            Check(!text.isTextOverflowing && size.x <= text.rectTransform.rect.width + 2 && size.y <= text.rectTransform.rect.height + 2,
                "VR quiz text overflow: " + text.text);
        }
    }

    private static void CheckConversationLayout(ClassroomConversationController conversation)
    {
        Canvas.ForceUpdateCanvases();
        var roots = new[] { Field<GameObject>(conversation, "panel"), conversation.SubtitlePanel }.Where(p => p != null && p.activeInHierarchy);
        foreach (var text in roots.SelectMany(root => root.GetComponentsInChildren<TMP_Text>()).Distinct())
        {
            text.ForceMeshUpdate(); var size = text.GetRenderedValues();
            Check(!text.isTextOverflowing && size.x <= text.rectTransform.rect.width + 2 && size.y <= text.rectTransform.rect.height + 2,
                "VR conversation text overflow: " + text.text);
        }
        if (conversation.Phase == ClassroomConversationController.ConversationPhase.Choosing)
            foreach (var button in Field<UnityEngine.UI.Button[]>(conversation, "responseButtons"))
                Check(button.GetComponentInChildren<TMP_Text>().textInfo.lineCount <= 3, "VR dialogue card exceeds three lines.");
    }
    private static void CheckPanelText(GameObject panel)
    {
        Canvas.ForceUpdateCanvases();
        foreach (var text in panel.GetComponentsInChildren<TMP_Text>())
        {
            text.ForceMeshUpdate(); var size = text.GetRenderedValues();
            Check(!text.isTextOverflowing && size.x <= text.rectTransform.rect.width + 2 && size.y <= text.rectTransform.rect.height + 2,
                "VR ending text overflow: " + text.text);
        }
    }

    public static async Task<object> PointerLatency()
    {
        Check(Application.isPlaying, "Enter Play first.");
        const string output = "Builds/Verification/FiveRefinements";
        Directory.CreateDirectory(output);
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var ui = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        var original = Field<ClassroomViewController>(mode, "vrView");
        var settings = InputSystem.settings; var clone = UnityEngine.Object.Instantiate(settings);
        var head = new GameObject("Pointer latency head", typeof(Camera), typeof(AudioListener));
        var probe = head.AddComponent<FlowHeadProbe>();
        InputDevice left = null, right = null;
        UnityEditor.EditorApplication.CallbackFunction sample = null;
        int choiceFrame = -1, leftFrame = -1, rightFrame = -1;
        float choiceTime = -1, leftTime = -1, rightTime = -1;
        try
        {
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Reset");
            clone.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            clone.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = clone; await Switch(mode, probe, true);
            InputSystem.RegisterLayout(@"{""name"":""LatencyController"",""extend"":""XRController"",""controls"":[
                {""name"":""isTracked"",""layout"":""Button"",""format"":""FLT""},
                {""name"":""trackingState"",""layout"":""Integer"",""format"":""INT""},
                {""name"":""pointerPosition"",""layout"":""Vector3""},
                {""name"":""pointerRotation"",""layout"":""Quaternion""},
                {""name"":""triggerPressed"",""layout"":""Button"",""format"":""FLT""},
                {""name"":""trigger"",""layout"":""Axis""}]}");
            left=InputSystem.AddDevice("LatencyController"); right=InputSystem.AddDevice("LatencyController");
            InputSystem.SetDeviceUsage(left, UnityEngine.InputSystem.CommonUsages.LeftHand);
            InputSystem.SetDeviceUsage(right, UnityEngine.InputSystem.CommonUsages.RightHand);
            foreach (var device in new[]{left,right})
            {
                InputSystem.QueueDeltaStateEvent(device.GetChildControl<ButtonControl>("isTracked"), 1f);
                InputSystem.QueueDeltaStateEvent(device.GetChildControl<IntegerControl>("trackingState"), 3);
            }
            await Task.Delay(150);
            var pointers=UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsSortMode.None);
            var lp=pointers.First(p=>p.name.StartsWith("Left")); var rp=pointers.First(p=>p.name.StartsWith("Right"));
            sample=()=>{
                if(conversation.Phase!=ClassroomConversationController.ConversationPhase.Choosing || !conversation.InformationPanel.activeInHierarchy) return;
                if(choiceFrame<0) {choiceFrame=Time.frameCount;choiceTime=Time.realtimeSinceStartup;}
                if(leftFrame<0 && lp.GetComponent<LineRenderer>().enabled && lp.GetComponent<LineRenderer>().positionCount>=2)
                {leftFrame=Time.frameCount;leftTime=Time.realtimeSinceStartup;}
                if(rightFrame<0 && rp.GetComponent<LineRenderer>().enabled && rp.GetComponent<LineRenderer>().positionCount>=2)
                {rightFrame=Time.frameCount;rightTime=Time.realtimeSinceStartup;}
            };
            UnityEditor.EditorApplication.update+=sample;
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.ReturnToMeeting);
            await Until(()=>choiceFrame>=0,"Choices did not appear",90);
            await Until(()=>leftFrame>=0 && rightFrame>=0,"Pointer lines absent with tracked controllers",5);
            UnityEditor.EditorApplication.update-=sample; sample=null;
            var report=new {leftFrames=leftFrame-choiceFrame,rightFrames=rightFrame-choiceFrame,
                leftSeconds=leftTime-choiceTime,rightSeconds=rightTime-choiceTime,simulatedTracking=true};
            File.WriteAllText(output+"/PointerLatencyAfter.json",Newtonsoft.Json.JsonConvert.SerializeObject(report));
            Check(leftTime-choiceTime<.2f && rightTime-choiceTime<.2f,"Pointers delayed more than .2 seconds");
            // Losing one controller must neither leave its stale ray visible nor
            // prevent the other hand from interacting. Recovery needs no movement.
            InputSystem.QueueDeltaStateEvent(left.GetChildControl<ButtonControl>("isTracked"), 0f);
            await Task.Delay(100);
            Check(!lp.GetComponent<LineRenderer>().enabled && !lp.GetComponent<XRRayInteractor>().enableUIInteraction,
                "Untracked hand retained UI interaction");
            Check(rp.GetComponent<LineRenderer>().enabled, "Other hand was hidden by tracking loss");
            InputSystem.QueueDeltaStateEvent(left.GetChildControl<ButtonControl>("isTracked"), 1f);
            await Task.Delay(100);
            Check(lp.GetComponent<LineRenderer>().enabled && lp.GetComponent<XRRayInteractor>().enableUIInteraction,
                "Stationary hand did not recover its pointer");
            await ClickXR(right,rp.GetComponent<XRRayInteractor>(),Field<UnityEngine.UI.Button[]>(conversation,"responseButtons")[1],probe.transform.position+new Vector3(.25f,-.3f,.2f));
            Check(conversation.Phase==ClassroomConversationController.ConversationPhase.SelectedResponse,"Choice ray click failed");
            await Task.Delay(100);
            Check(!lp.GetComponent<LineRenderer>().enabled && !rp.GetComponent<LineRenderer>().enabled,"Rays remain visible during dialogue");
            Check(lp.GetComponent<XRRayInteractor>().enabled && rp.GetComponent<XRRayInteractor>().enabled &&
                !lp.GetComponent<XRRayInteractor>().enableUIInteraction && !rp.GetComponent<XRRayInteractor>().enableUIInteraction,
                "Narration must keep ray samples ready but disable UI interaction");
            return report;
        }
        finally
        {
            if(sample!=null) UnityEditor.EditorApplication.update-=sample;
            if(left!=null) InputSystem.RemoveDevice(left); if(right!=null) InputSystem.RemoveDevice(right);
            InputSystem.settings=settings; UnityEngine.Object.Destroy(clone);
            flow.RestartExperience(); await Switch(mode,original,false); UnityEngine.Object.Destroy(head);
        }
    }

    public static async Task<object> VR()
    {
        Check(Application.isPlaying, "Enter Play first.");
        Directory.CreateDirectory(Output);
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var gm = UnityEngine.Object.FindFirstObjectByType<DeveloperFlowPanel>();
        var ui = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        var original = Field<ClassroomViewController>(mode, "vrView");
        var settings = InputSystem.settings; var clone = UnityEngine.Object.Instantiate(settings);
        var probeObject = new GameObject("Flow head probe", typeof(Camera), typeof(AudioListener));
        probeObject.transform.SetPositionAndRotation(mode.ViewCamera.transform.position, Quaternion.identity);
        var probe = probeObject.AddComponent<FlowHeadProbe>();
        InputDevice left = null, right = null;
        try
        {
            flow.RestartExperience();
            await Until(() => !session.IsTransitioning, "Initial VR seat did not settle.");
            clone.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            clone.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = clone;
            await Switch(mode, probe, true);
            Check(ui.IsVRLayout, "VR layout did not activate.");
            InputSystem.RegisterLayout(@"{""name"":""FlowControllerProbe"",""extend"":""XRController"",""controls"":[
                {""name"":""isTracked"",""layout"":""Button"",""format"":""FLT""},
                {""name"":""trackingState"",""layout"":""Integer"",""format"":""INT""},
                {""name"":""pointerPosition"",""layout"":""Vector3""},
                {""name"":""pointerRotation"",""layout"":""Quaternion""},
                {""name"":""triggerPressed"",""layout"":""Button"",""format"":""FLT""},
                {""name"":""trigger"",""layout"":""Axis"",""format"":""FLT""},
                {""name"":""secondaryButton"",""layout"":""Button"",""format"":""FLT""}]}");
            left = InputSystem.AddDevice("FlowControllerProbe"); right = InputSystem.AddDevice("FlowControllerProbe");
            InputSystem.SetDeviceUsage(left, UnityEngine.InputSystem.CommonUsages.LeftHand);
            InputSystem.SetDeviceUsage(right, UnityEngine.InputSystem.CommonUsages.RightHand);
            foreach (var device in new[] {left, right})
            {
                InputSystem.QueueDeltaStateEvent(device.GetChildControl<ButtonControl>("isTracked"), 1f);
                InputSystem.QueueDeltaStateEvent(device.GetChildControl<IntegerControl>("trackingState"), 3);
            }
            await Task.Delay(150);
            var pointers = UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsSortMode.None);
            var lray = pointers.First(p => p.name.StartsWith("Left")).GetComponent<XRRayInteractor>();
            var rray = pointers.First(p => p.name.StartsWith("Right")).GetComponent<XRRayInteractor>();
            var openingPerspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
            Check(openingPerspective.IsTeacherView && openingPerspective.IsMeetingView, "XR opening didn't begin as the teacher.");
            CheckPanelText(Field<GameObject>(session, "sessionPanel"));
            await ClickXR(right, rray, Field<UnityEngine.UI.Button>(session, "primaryButton"), probe.transform.position + new Vector3(.25f, -.3f, .2f));
            var menus = UnityEngine.Object.FindFirstObjectByType<ExperienceMenuController>();
            Check(menus.IsSetup, "XR Begin bypassed comfort setup.");
            CheckPanelText(Field<GameObject>(menus, "panel"));
            await ClickXR(left, lray, Field<UnityEngine.UI.Button>(menus, "practiceButton"), probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            Check(menus.HasPracticed, "XR selection practice failed.");
            await ClickXR(right, rray, Field<UnityEngine.UI.Button>(menus, "handButton"), probe.transform.position + new Vector3(.25f, -.3f, .2f));
            await Task.Delay(80); Check(rray.enabled && lray.enabled, "Left hand preference disabled the other controller.");
            var leftMarker = Field<UnityEngine.UI.Image>(pointers.First(p => p.name.StartsWith("Left")), "hitMarker");
            var rightMarker = Field<UnityEngine.UI.Image>(pointers.First(p => p.name.StartsWith("Right")), "hitMarker");
            Check(leftMarker.rectTransform.rect.width > rightMarker.rectTransform.rect.width, "Left hand preference didn't enlarge its cursor.");
            await ClickXR(left, lray, Field<UnityEngine.UI.Button>(menus, "handButton"), probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            await Task.Delay(80); Check(rray.enabled && lray.enabled, "Right hand preference disabled the other controller.");
            Check(rightMarker.rectTransform.rect.width > leftMarker.rectTransform.rect.width, "Right hand preference didn't enlarge its cursor.");
            await ClickXR(right, rray, Field<UnityEngine.UI.Button>(menus, "handButton"), probe.transform.position + new Vector3(.25f, -.3f, .2f));
            await ClickXR(left, lray, Field<UnityEngine.UI.Button>(menus, "doneButton"), probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            await Until(() => flow.Stage == ExperienceFlowController.FlowStage.OpeningMeeting, "XR opening context didn't continue.");
            var openingConversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
            Check(flow.Stage == ExperienceFlowController.FlowStage.OpeningMeeting, "XR Begin bypassed the opening meeting.");
            while (flow.Stage == ExperienceFlowController.FlowStage.OpeningMeeting)
            {
                CheckConversationLayout(openingConversation);
                Check(openingConversation.DeveloperNextLine(), "XR opening narration could not advance.");
            }
            await Until(() => session.IsRunning && !session.IsTransitioning, "XR memory didn't continue automatically.");
            await Task.Delay(80);
            Check(!ui.IsMenuVisible && !lray.enableUIInteraction && !rray.enableUIInteraction, "Passive classroom kept controller UI rays active.");
            Check(!Field<GameObject>(session, "hud").GetComponentsInChildren<UnityEngine.UI.Button>().Any(), "Passive classroom kept visible buttons.");
            Check(!openingPerspective.IsTeacherView, "XR memory didn't switch to student seat.");
            Vector3 eye = probe.transform.position;
            gm.Toggle();
            await ClickXR(right, rray, Field<UnityEngine.UI.Button[]>(gm, "eventButtons")[8], eye + new Vector3(.25f, -.3f, .2f));
            await Until(() => session.IsRunning && !session.IsTransitioning, "XR event jump didn't finish seating.");
            Check(session.IsRunning && !gm.IsOpen && flow.Stage == ExperienceFlowController.FlowStage.Classroom, "Right XR trigger did not jump.");
            gm.Toggle();
            await ClickXR(left, lray, Field<UnityEngine.UI.Button>(gm, "finishClassroomButton"), eye + new Vector3(-.25f, -.3f, .2f));
            await Until(() => !session.IsTransitioning, "VR teacher seat did not settle.");
            Check(session.IsFlowStep && flow.Stage == ExperienceFlowController.FlowStage.DialogueOne, "Left XR trigger did not finish classroom.");
            var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
            while (conversation.Phase != ClassroomConversationController.ConversationPhase.Choosing)
                Check(conversation.DeveloperNextLine(), "XR introduction could not advance.");
            float conversationDepth = Vector3.Dot(Field<GameObject>(conversation, "panel").transform.position - probe.transform.position, probe.transform.forward);
            CheckConversationLayout(conversation);
            Check(Mathf.Abs(conversationDepth - 1.5f) < .05f, "Conversation cards aren't 1.5m in front.");
            await ClickXR(left, lray, Field<UnityEngine.UI.Button[]>(conversation, "responseButtons")[0], probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            await Task.Delay(80);
            Check(!Field<UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals.XRInteractorLineVisual>(pointers.First(p => p.name.StartsWith("Left")), "line").enabled,
                "Controller ray remained over the former choice after selection.");
            Check(!lray.enableUIInteraction && !rray.enableUIInteraction, "Narrated consequence kept its UI interactors active.");
            await ToExplanation(conversation);
            await ClickXR(right, rray, Field<UnityEngine.UI.Button>(session, "conversationContinue"), probe.transform.position + new Vector3(.25f, -.3f, .2f));
            Check(conversation.Phase == ClassroomConversationController.ConversationPhase.ReplayPrompt, "XR replay prompt missing.");
            await ClickXR(left, lray, Field<UnityEngine.UI.Button>(session, "conversationContinue"), probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            Check(conversation.AttemptNumber == 2, "XR local retry failed.");
            while (conversation.Phase != ClassroomConversationController.ConversationPhase.Choosing)
                Check(conversation.DeveloperNextLine(), "XR replay could not advance.");
            await ClickXR(right, rray, Field<UnityEngine.UI.Button[]>(conversation, "responseButtons")[1], probe.transform.position + new Vector3(.25f, -.3f, .2f));
            await ToExplanation(conversation);
            await ClickXR(left, lray, Field<UnityEngine.UI.Button>(session, "conversationContinue"), probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            Check(flow.Stage == ExperienceFlowController.FlowStage.QuizOne, "XR Continue failed.");
            Check(conversation.FirstChoiceId == conversation.Content.responses[0].id && conversation.LastChoiceId == conversation.Content.responses[1].id,
                "XR replay overwrote the first choice.");
            var quiz = UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
            var quizAnswers = Field<UnityEngine.UI.Button[]>(quiz, "answerButtons");
            var quizNext = Field<UnityEngine.UI.Button>(quiz, "nextButton");
            CheckQuizLayout(quiz);
            await ClickXR(left, lray, quizAnswers[0], probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            Check(quiz.Phase == LearningQuizController.QuizPhase.Feedback && !quiz.Results[0].IsCorrect, "Left XR quiz answer failed.");
            CheckQuizLayout(quiz);
            await ClickXR(right, rray, quizNext, probe.transform.position + new Vector3(.25f, -.3f, .2f));
            Check(quiz.Phase == LearningQuizController.QuizPhase.Question && quiz.QuestionIndex == 0, "Right XR quiz retry failed.");
            await ClickXR(right, rray, quizAnswers[1], probe.transform.position + new Vector3(.25f, -.3f, .2f));
            await ClickXR(left, lray, quizNext, probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            Check(quiz.QuestionIndex == 1 && quiz.Results[0].FirstAnswerId == quiz.Content.questions[0].answers[0].id &&
                quiz.Results[0].FinalAnswerId == quiz.Content.questions[0].answers[1].id, "XR quiz retry lost first/final answer.");
            for (int q = 1; q < quiz.Content.questions.Length; q++)
            {
                CheckQuizLayout(quiz);
                if (q == 2)
                {
                    // Same pose as question 2. XRI defers stationary hover refresh until input changes;
                    // pressing the trigger must still raycast the newly visible answer and submit it.
                    await TriggerXR(left);
                    Check(quiz.Phase == LearningQuizController.QuizPhase.Feedback && quiz.Results[q].IsCorrect,
                        "Stationary XR trigger didn't refresh the answer hit.");
                }
                else await ClickXR(left, lray, quizAnswers[1], probe.transform.position + new Vector3(-.25f, -.3f, .2f));
                CheckQuizLayout(quiz);
                if (q == 2) await TriggerXR(right);
                else await ClickXR(right, rray, quizNext, probe.transform.position + new Vector3(.25f, -.3f, .2f));
            }
            Check(flow.Stage == ExperienceFlowController.FlowStage.ReturnToMeeting && !quiz.Panel.activeSelf, "XR quiz completion failed.");
            await Until(() => !session.IsTransitioning, "XR return-to-meeting fade did not settle.");
            Check(UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>().IsMeetingView, "XR meeting context was not applied.");
            await Until(() => flow.Stage == ExperienceFlowController.FlowStage.DialogueTwo, "XR return caption didn't continue.");
            Check(flow.Stage == ExperienceFlowController.FlowStage.DialogueTwo, "XR return card didn't start second dialogue.");
            var firstResult = conversation.Results[flow.Definition.Get(ExperienceFlowController.FlowStage.DialogueOne).conversation.conversationId];
            while (conversation.Phase != ClassroomConversationController.ConversationPhase.Choosing)
                Check(conversation.DeveloperNextLine(), "XR second introduction could not advance.");
            await ClickXR(left, lray, Field<UnityEngine.UI.Button[]>(conversation, "responseButtons")[0], probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            await ToExplanation(conversation);
            CheckConversationLayout(conversation);
            await ClickXR(right, rray, Field<UnityEngine.UI.Button>(session, "conversationContinue"), probe.transform.position + new Vector3(.25f, -.3f, .2f));
            Check(conversation.Phase == ClassroomConversationController.ConversationPhase.ReplayPrompt, "Second XR replay prompt missing.");
            await ClickXR(left, lray, Field<UnityEngine.UI.Button>(session, "conversationContinue"), probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            Check(conversation.AttemptNumber == 2, "XR second local retry failed.");
            while (conversation.Phase != ClassroomConversationController.ConversationPhase.Choosing)
                Check(conversation.DeveloperNextLine(), "XR second replay could not advance.");
            CheckConversationLayout(conversation);
            await ClickXR(right, rray, Field<UnityEngine.UI.Button[]>(conversation, "responseButtons")[1], probe.transform.position + new Vector3(.25f, -.3f, .2f));
            await ToExplanation(conversation);
            CheckConversationLayout(conversation);
            await ClickXR(left, lray, Field<UnityEngine.UI.Button>(session, "conversationContinue"), probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            Check(flow.Stage == ExperienceFlowController.FlowStage.QuizTwo && conversation.Results[firstResult.ConversationId] == firstResult &&
                conversation.Results[conversation.Content.conversationId].Completed, "XR second dialogue didn't preserve both results or complete.");
            var responseLabels = Field<UnityEngine.UI.Button[]>(conversation, "responseButtons").Select(b => b.GetComponentInChildren<TMP_Text>().text).ToArray();
            for (int q = 0; q < quiz.Content.questions.Length; q++)
            {
                CheckQuizLayout(quiz);
                int correct = Array.FindIndex(quiz.Content.questions[q].answers, a => a.correct);
                await ClickXR(left, lray, quizAnswers[correct], probe.transform.position + new Vector3(-.25f, -.3f, .2f));
                CheckQuizLayout(quiz);
                await ClickXR(right, rray, quizNext, probe.transform.position + new Vector3(.25f, -.3f, .2f));
            }
            var ending = UnityEngine.Object.FindFirstObjectByType<ExperienceEndingController>();
            var reflectionAnswers = Field<UnityEngine.UI.Button[]>(ending, "answerButtons");
            Check(flow.Stage == ExperienceFlowController.FlowStage.Reflection, "XR quiz 2 didn't reach reflection.");
            await ClickXR(left, lray, reflectionAnswers[0], probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            InputSystem.QueueDeltaStateEvent(right.GetChildControl<ButtonControl>("secondaryButton"), 1f); await Task.Delay(100);
            InputSystem.QueueDeltaStateEvent(right.GetChildControl<ButtonControl>("secondaryButton"), 0f); await Task.Delay(100);
            Check(session.IsPaused, "XR reflection pause failed.");
            await ClickXR(left, lray, Field<UnityEngine.UI.Button>(session, "primaryButton"), probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            await ClickXR(right, rray, Field<UnityEngine.UI.Button>(ending, "nextButton"), probe.transform.position + new Vector3(.25f, -.3f, .2f));
            Check(ending.Results[0].SelectedAnswerIds.Count == 1, "XR reflection selection was lost on pause.");
            await ClickXR(left, lray, reflectionAnswers[0], probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            await ClickXR(right, rray, reflectionAnswers[1], probe.transform.position + new Vector3(.25f, -.3f, .2f));
            await ClickXR(left, lray, Field<UnityEngine.UI.Button>(ending, "nextButton"), probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            Check(flow.Stage == ExperienceFlowController.FlowStage.Completed && session.IsCompletionMenuOpen && ending.Results[1].SelectedAnswerIds.Count == 2,
                "XR multiple reflection/completion failed.");
            CheckPanelText(ending.CompletionPanel);
            await ClickXR(right, rray, Field<UnityEngine.UI.Button>(ending, "reviewButton"), probe.transform.position + new Vector3(.25f, -.3f, .2f));
            var endContent = Field<ExperienceEndingContent>(ending, "ending");
            for (int i = 0; i < endContent.ideas.Length; i++)
            {
                CheckPanelText(ending.CompletionPanel);
                await ClickXR(left, lray, Field<UnityEngine.UI.Button>(ending, "reviewNextButton"), probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            }
            await ClickXR(right, rray, Field<UnityEngine.UI.Button>(ending, "endButton"), probe.transform.position + new Vector3(.25f, -.3f, .2f));
            Check(ending.Phase == ExperienceEndingController.EndingPhase.Ended, "XR end action failed.");
            await ClickXR(left, lray, Field<UnityEngine.UI.Button>(ending, "restartButton"), probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            await Until(() => !session.IsTransitioning, "XR end-screen restart didn't settle.");
            Check(flow.Stage == ExperienceFlowController.FlowStage.Ready && quiz.ResultsByQuiz.Count == 0 && ending.Results.Count == 0, "XR restart didn't clear results.");
            await ClickXR(left, lray, Field<UnityEngine.UI.Button>(menus, "settingsButton"), probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            Check(menus.IsOpen, "XR settings entry failed.");
            InputSystem.QueueDeltaStateEvent(right.GetChildControl<ButtonControl>("secondaryButton"), 1f); await Task.Delay(100);
            InputSystem.QueueDeltaStateEvent(right.GetChildControl<ButtonControl>("secondaryButton"), 0f); await Task.Delay(100);
            Check(!menus.IsOpen && flow.Stage == ExperienceFlowController.FlowStage.Ready, "B didn't return from settings.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.QuizOne);
            await Until(() => !session.IsTransitioning, "XR return to Quiz 1 context did not settle.");
            gm.Toggle();
            InputSystem.QueueDeltaStateEvent(left.GetChildControl<ButtonControl>("secondaryButton"), 1f);
            await Task.Delay(100);
            InputSystem.QueueDeltaStateEvent(left.GetChildControl<ButtonControl>("secondaryButton"), 0f);
            Check(!gm.IsOpen && !session.IsPaused && flow.Stage == ExperienceFlowController.FlowStage.QuizOne, "Y did not close GM without advancing flow.");
            session.PauseSession();
            await ClickXR(left, lray, Field<UnityEngine.UI.Button>(session, "primaryButton"), probe.transform.position + new Vector3(-.25f, -.3f, .2f));
            Check(!session.IsPaused && flow.Stage == ExperienceFlowController.FlowStage.QuizOne, "XR placeholder resume failed.");
            gm.Toggle();
            var fixedPosition = session.GetComponent<Canvas>().transform.position;
            probe.transform.rotation = Quaternion.Euler(12, 40, 0);
            await Task.Delay(150);
            Check(Vector3.Distance(fixedPosition, session.GetComponent<Canvas>().transform.position) < .001f, "GM moved with head.");
            gm.Close();
            probe.ViewCamera.enabled = probe.GetComponent<AudioListener>().enabled = false;
            await Switch(mode, original, false);
            Check(!ui.IsVRLayout && session.GetComponent<Canvas>().renderMode == RenderMode.ScreenSpaceOverlay && !gm.IsOpen,
                "Desktop layout did not restore.");
            Check(EventSystem.current.GetComponents<BaseInputModule>().Count(m => m.isActiveAndEnabled) == 1, "Input module count changed.");
            Check(Field<UnityEngine.UI.Button[]>(conversation, "responseButtons").Select((b, i) => b.GetComponentInChildren<TMP_Text>().text == responseLabels[i]).All(ok => ok),
                "VR restoration overwrote dynamic response labels.");
            string result = "PASS: simulated tracked head with actual left/right XR input/raycast path; teacher opening, linear conversation and student memory transition; classroom and both dialogue branches/retries; both quizzes; meeting fade; optional reflection single/multiple choices and pause/resume; completion, all review cards, end and restart; records cleared on restart; VR text fits; GM/Y; fixed menu and Desktop restore with one input module. Physical Quest rendering and comfort still require headset testing.";
            File.WriteAllText(Output + "/VR.txt", result);
            return result;
        }
        finally
        {
            gm.Close(); session.EndSession();
            probe.ViewCamera.enabled = probe.GetComponent<AudioListener>().enabled = false;
            await Switch(mode, original, false);
            if (left != null) InputSystem.RemoveDevice(left);
            if (right != null) InputSystem.RemoveDevice(right);
            InputSystem.settings = settings;
            UnityEngine.Object.Destroy(clone); UnityEngine.Object.Destroy(probeObject);
            flow.RestartExperience();
            await Until(() => !session.IsTransitioning, "VR cleanup seat did not settle.");
        }
    }
}
