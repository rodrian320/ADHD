using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

// Delegate seat placement to the actual Quest provider without starting an OpenXR session.
public sealed class TransitionHeadProbe : ClassroomViewController
{
    public QuestPreviewViewController provider;
    public override Camera ViewCamera => provider.ViewCamera;
    public override bool IsHeadTracked => true;
    public override string InputHint => string.Empty;
    public int CinematicCalls;
    public override void SetSeatAnchor(Transform anchor) { provider.SetSeatAnchor(anchor); NotifyRecentered(); }
    public override void Recenter() { provider.Recenter(); NotifyRecentered(); }
    public override void SetTransitionPose(Vector3 position, Quaternion rotation) { CinematicCalls++; }
}
public sealed class TransitionRigMonitor : MonoBehaviour
{
    public Transform rig;
    public ClassroomPerspectiveController perspective;
    public ClassroomMemoryTransition memory;
    public bool observing;
    public int Moves, UncoveredMoves;
    private Vector3 position;
    private Quaternion rotation;
    public void Observe()
    { position = rig.position; rotation = rig.rotation; observing = true; }
    private void LateUpdate()
    {
        if (!observing) return;
        if (Vector3.Distance(position, rig.position) > .0001f || Quaternion.Angle(rotation, rig.rotation) > .01f)
        {
            Moves++;
            if (Mathf.Max(perspective.FadeOpacity, memory.CoverOpacity) < .98f) UncoveredMoves++;
        }
        position = rig.position; rotation = rig.rotation;
    }
}
public static class VerifyTransitionComfort
{
    private const string Output = "Builds/Verification/TransitionComfort";
    private static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);
    private static void Set(object obj, string name, object value) => obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(obj, value);
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    private static void CheckFacing(Camera camera, Transform seat, Canvas menu)
    {
        var forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
        Check(Vector3.Angle(forward, Vector3.ProjectOnPlane(seat.forward, Vector3.up)) < .1f,
            "Headset does not face destination seat: " + seat.name);
        Check(Vector3.Distance(camera.transform.position, seat.position) < .001f, "Eye position missed seat.");
        Check(Vector3.Dot(forward, menu.transform.position - camera.transform.position) > 0,
            "Panel is behind the player: " + seat.name);
    }
    private static async Task Until(Func<bool> condition, string message, float seconds = 22)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(20);
        Check(condition(), message);
    }
    private static async Task Capture(string name)
    { ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/" + name + ".png")); await Task.Delay(150); }
    public static async Task<object> VR()
    {
        Check(Application.isPlaying, "Enter Play first."); Directory.CreateDirectory(Output);
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var memory = UnityEngine.Object.FindFirstObjectByType<ClassroomMemoryTransition>();
        var ui = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        var originalProvider = Field<ClassroomViewController>(mode, "vrView"); var originalMode = mode.RequestedMode;
        var rig = new GameObject("Transition comfort XR fixture"); rig.SetActive(false);
        var offset = new GameObject("Floor offset"); offset.transform.SetParent(rig.transform, false);
        var head = new GameObject("Tracked head", typeof(Camera), typeof(AudioListener)); head.transform.SetParent(offset.transform, false);
        var camera = head.GetComponent<Camera>(); camera.enabled = head.GetComponent<AudioListener>().enabled = false;
        // Manual pose injection is deliberate; keep the actual pose-driver component present for XR origin validation.
        var trackedPose = head.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>(); trackedPose.enabled = false;
        camera.nearClipPlane = .05f;
        var origin = rig.AddComponent<XROrigin>(); origin.Origin = rig; origin.Camera = camera; origin.CameraFloorOffsetObject = offset;
        var provider = rig.AddComponent<QuestPreviewViewController>(); Set(provider, "origin", origin); Set(provider, "headsetCamera", camera);
        var wrapperObject = new GameObject("Transition head adapter");
        var probe = wrapperObject.AddComponent<TransitionHeadProbe>(); probe.provider = provider;
        var monitor = wrapperObject.AddComponent<TransitionRigMonitor>(); monitor.rig = rig.transform; monitor.perspective = perspective; monitor.memory = memory;
        try
        {
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Initial view.");
            rig.SetActive(true); Set(provider, "ready", true);
            head.transform.localPosition = new Vector3(.12f, 1.3f, -.05f); head.transform.localRotation = Quaternion.Euler(8, 23, 4);
            mode.enabled = false; Set(mode, "requestedMode", ExperienceModeController.ExperienceMode.VR); Set(mode, "vrView", probe); mode.enabled = true;
            await Until(() => mode.IsReady && ui.IsVRLayout && !session.IsTransitioning, "VR ready.");
            head.transform.localRotation *= Quaternion.Euler(0, 31, 0);
            var localRotation = head.transform.localRotation; var localPosition = head.transform.localPosition;
            monitor.Observe();
            var menu = Field<Canvas>(ui, "mainCanvas");

            // Preserve the first memory's native sound bridge and covered seat handoff.
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.OpeningMeeting);
            var cc = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
            await Until(() => cc.IsSequencePlaying && !session.IsTransitioning, "Opening meeting.");
            var director = Field<PlayableDirector>(UnityEngine.Object.FindFirstObjectByType<ConversationSequencePlayer>(), "director");
            var cue = ((TimelineAsset)director.playableAsset).GetOutputTracks().OfType<SignalTrack>().SelectMany(track => track.GetMarkers()).OfType<SignalEmitter>().Single();
            director.time = cue.time + .03; director.Evaluate();
            await Until(() => memory.CoverOpacity > .05f, "Memory lead-in.");
            session.PauseSession(); float cover = memory.CoverOpacity;
            await Task.Delay(180);
            Check(Mathf.Abs(memory.CoverOpacity - cover) < .001f && Field<CanvasGroup>(memory, "group").alpha == 1 &&
                Field<Canvas>(memory, "canvas").sortingOrder < menu.sortingOrder, "Paused memory revealed the scene or covered the menu.");
            Check(camera.enabled && head.GetComponent<AudioListener>().enabled, "Pause disabled tracking camera/listener.");
            session.BeginOrResume();
            await Until(() => !memory.IsActive && !session.IsTransitioning && session.IsRunning, "Memory handoff.");
            Check(monitor.Moves == 1 && monitor.UncoveredMoves == 0, "Memory didn't use a single covered seat change.");
            Check(head.transform.localPosition == localPosition && Quaternion.Angle(head.transform.localRotation, localRotation) < .001f,
                "Memory overwrote tracked local head pose.");
            CheckFacing(camera, perspective.StudentSeat, menu);

            int moves = monitor.Moves;
            head.transform.localRotation = Quaternion.Euler(-12, 157, -9);
            localRotation = head.transform.localRotation;
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueOne);
            await Until(() => !session.IsTransitioning, "Classroom to teacher."); await Task.Delay(80);
            Check(monitor.Moves == moves + 1 && monitor.UncoveredMoves == 0, "Classroom exit moved the VR rig without cover or interpolated it.");
            CheckFacing(camera, perspective.TeacherSeat, menu);
            Check(Quaternion.Angle(head.transform.localRotation, localRotation) < .001f,
                "Return to teacher overwrote tracked head pose.");
            await Capture("Back-To-Teacher");
            moves = monitor.Moves; var eye = camera.transform.position; var facing = camera.transform.rotation;
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.QuizOne); await Task.Delay(100);
            Check(!session.IsTransitioning && monitor.Moves == moves && Quaternion.Angle(camera.transform.rotation, facing) < .001f,
                "Quiz reoriented the player at the same teacher seat.");

            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.ReturnToMeeting);
            await Until(() => perspective.IsTransitioning && perspective.FadeOpacity >= .999f, "Meeting context fade.");
            session.PauseSession(); float opacity = perspective.FadeOpacity;
            head.transform.localRotation *= Quaternion.Euler(0, 7, 0); var freeHead = head.transform.localRotation;
            await Task.Delay(200);
            Check(Mathf.Abs(perspective.FadeOpacity - opacity) < .001f && Field<Canvas>(perspective, "fadeCanvas").sortingOrder < menu.sortingOrder,
                "Pause removed the transition cover or obscured controls.");
            Check(head.transform.localRotation == freeHead && camera.enabled, "Tracking pose was locked during pause.");
            await Capture("Paused-Context-Fade");
            var pixels = new Texture2D(2, 2);
            try
            {
                Check(pixels.LoadImage(File.ReadAllBytes(Output + "/Paused-Context-Fade.png")), "Could not read rendered cover capture.");
                var corner = pixels.GetPixel(Mathf.FloorToInt(pixels.width * .95f), Mathf.FloorToInt(pixels.height * .9f));
                Check(Mathf.Max(corner.r, corner.g, corner.b) < .03f, "Full VR cover is logically opaque but the rendered scene remains visible: " + corner);
            }
            finally { UnityEngine.Object.Destroy(pixels); }
            session.BeginOrResume();
            await Until(() => !session.IsTransitioning, "Meeting fade completion.");
            Check(monitor.Moves == moves && Vector3.Distance(camera.transform.position, eye) < .001f, "Same-seat meeting replay moved the rig.");
            await Until(() => flow.Stage == ExperienceFlowController.FlowStage.DialogueTwo, "Return caption.");
            foreach (var stage in new[] { ExperienceFlowController.FlowStage.QuizTwo, ExperienceFlowController.FlowStage.Reflection, ExperienceFlowController.FlowStage.Completed })
            {
                flow.DeveloperGoTo(stage); await Until(() => !session.IsTransitioning, "Later stage."); await Task.Delay(70);
                Check(monitor.Moves == moves && head.transform.localRotation == freeHead, "Later UI chapter reset the VR pose: " + stage);
            }
            await Capture("Reflection-And-Completion-Seat");

            // Cancellation before relocation cannot fire the old callback or leave a veil.
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueTwo); await Until(() => !session.IsTransitioning, "Replay setup.");
            int callbacks = 0; perspective.EnterStudentView(() => callbacks++);
            await Until(() => perspective.FadeOpacity > .1f && perspective.FadeOpacity < .9f, "Cancel setup.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Reflection);
            await Until(() => !session.IsTransitioning, "Cancel settled."); await Task.Delay(1400);
            Check(callbacks == 0 && monitor.Moves == moves && !memory.IsActive && perspective.FadeOpacity == 0, "Cancelled transition leaked pose, callback or cover.");
            Check(probe.CinematicCalls == 0 && monitor.UncoveredMoves == 0, "Desktop camera motion reached VR.");
            string report = "PASS: actual Quest rig placement under simulated tracking; first memory J-cut preserved; one covered relocation per viewpoint change; destination heading and panel in front on student and teacher arrival; no visible rig interpolation; local tracking preserved; quiz/context replay/dialogue two/reflection/completion retain the same rig; both covers freeze under pause with menus above; head pose stays live; cancelled transition clears callbacks/cover; desktop cinematic calls=" + probe.CinematicCalls + ", uncovered rig moves=" + monitor.UncoveredMoves + ".";
            File.WriteAllText(Output + "/VR.txt", report); return report;
        }
        finally
        {
            monitor.observing = false;
            if (session.IsPaused) session.BeginOrResume();
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Cleanup.");
            mode.enabled = false; camera.enabled = head.GetComponent<AudioListener>().enabled = false;
            Set(mode, "vrView", originalProvider); Set(mode, "requestedMode", originalMode); mode.enabled = true;
            await Until(() => mode.IsReady, "Restore original mode.");
            UnityEngine.Object.Destroy(wrapperObject); UnityEngine.Object.Destroy(rig);
        }
    }
}
