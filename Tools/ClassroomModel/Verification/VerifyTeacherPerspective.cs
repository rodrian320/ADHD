using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using Unity.XR.CoreUtils;
using UnityEngine;

public static class VerifyTeacherPerspective
{
    private static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    private static void Check(bool ok, string why) { if (!ok) throw new Exception(why); }
    private static async Task Until(Func<bool> condition, string why)
    {
        float end = Time.realtimeSinceStartup + 8;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(20);
        Check(condition(), why);
    }

    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play in Desktop mode first.");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var view = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var gm = UnityEngine.Object.FindFirstObjectByType<DeveloperFlowPanel>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        Check(!view.IsHeadTracked, "Run Desktop verification without a live headset.");
        var panel = Field<GameObject>(session, "conversationPanel");
        var events = Field<UnityEngine.UI.Button[]>(gm, "eventButtons");
        string output = Path.GetFullPath("Builds/Verification/TeacherPerspective");
        Directory.CreateDirectory(output);
        bool cinematic = Field<bool>(perspective, "animateDesktopTransitions");
        Set(perspective, "animateDesktopTransitions", false);
        try
        {
            gm.Close(); flow.RestartExperience();
            await Until(() => !session.IsTransitioning, "Initial teacher view did not settle.");
            session.StartClassroomImmediately();
            await Until(() => session.IsRunning && !session.IsTransitioning, "Student seat didn't settle before classroom completion.");
            Vector3 originalEye = view.ViewCamera.transform.position;
            session.CompleteClassroom();
            Check(session.IsTransitioning && perspective.IsTransitioning && !panel.activeSelf && !session.IsRunning, "Classroom completion did not start a gated transition.");
            Check(Vector3.Distance(originalEye, view.ViewCamera.transform.position) < .001f && !perspective.Aaron.activeSelf, "Seat moved before fading out.");
            await Task.Delay(120);
            session.PauseSession();
            await Task.Delay(200);
            Check(session.IsPaused && session.IsTransitioning && Vector3.Distance(originalEye, view.ViewCamera.transform.position) < .001f,
                "Paused transition kept moving.");
            Check(Field<Canvas>(perspective, "fadeCanvas").sortingOrder < Field<Canvas>(perspective, "interfaceCanvas").sortingOrder, "Fade blocked the pause menu.");
            gm.Toggle(); gm.Close();
            Check(session.IsPaused, "GM resumed a pre-existing transition pause.");
            session.BeginOrResume();
            await Until(() => perspective.IsTeacherView, "Teacher seat was never applied.");
            Check(perspective.FadeOpacity > .98f, "Seat changed without a full black cover.");
            await Until(() => !session.IsTransitioning, "Teacher fade did not finish.");
            Check(Vector3.Distance(view.ViewCamera.transform.position, perspective.TeacherSeat.position) < .001f, "Wrong teacher eye position.");
            Check(perspective.Aaron.activeSelf && panel.activeInHierarchy && view.SessionInputEnabled, "Teacher view is not visible or free to look around.");
            var head = perspective.Aaron.GetComponentsInChildren<Renderer>().First(r => r.name == "Head");
            Vector3 face = view.ViewCamera.WorldToViewportPoint(head.bounds.center);
            float distance = Vector3.Distance(head.bounds.center, view.ViewCamera.transform.position);
            Check(face.z > 0 && face.x > .15f && face.x < .85f && face.y > .29f && face.y < .85f, "Aaron's face is outside the clear viewing area: " + face);
            Check(distance > 1.5f && distance < 3.2f, "Aaron is too close or too far: " + distance);
            Check(!Field<GameObject>(perspective, "teacherVisual").activeSelf, "Teacher sees a duplicate self.");
            Canvas.ForceUpdateCanvases();
            Check(panel.GetComponentsInChildren<TMPro.TMP_Text>().All(t => !t.isTextOverflowing), "Conversation panel text overflows.");
            
            await Task.Delay(250);

            Field<UnityEngine.UI.Button>(session, "conversationPause").onClick.Invoke();
            Check(session.IsPaused && !panel.activeSelf, "Conversation Pause did not open the pause menu.");
            session.BeginOrResume();
            Check(panel.activeSelf && view.SessionInputEnabled && flow.Stage == ExperienceFlowController.FlowStage.DialogueOne,
                "Conversation resume advanced or disabled looking.");
            var eye = view.ViewCamera.transform.position;
            Field<UnityEngine.UI.Button>(session, "conversationRecenter").onClick.Invoke();
            Check(Vector3.Distance(eye, view.ViewCamera.transform.position) < .001f && view.SeatAnchor == perspective.TeacherSeat,
                "Recenter sent teacher back to student seat.");

            gm.Toggle(); events[8].onClick.Invoke();
            Check(session.IsTransitioning && !session.IsRunning && director.Phase == ClassroomExperienceDirector.ExperiencePhase.Idle,
                "Classroom audio started before the return transition.");
            await Task.Delay(80);
            gm.Toggle(); await Task.Delay(100);
            Check(gm.IsOpen && session.IsPaused && perspective.FadeOpacity == 0, "GM cannot interrupt a return transition.");
            gm.Close();
            await Until(() => session.IsRunning && !session.IsTransitioning, "Student return did not start the requested event.");
            Check(director.DistractionIndex == 8 && !perspective.IsTeacherView && !perspective.Aaron.activeSelf,
                "GM event callback was lost or Aaron remained in first person.");
            Check(Vector3.Distance(view.ViewCamera.transform.position, originalEye) < .001f && Field<GameObject>(perspective, "teacherVisual").activeSelf,
                "Classroom seat or teacher model was not restored.");

            session.CompleteClassroom();
            await Task.Delay(80);
            gm.Toggle(); events[2].onClick.Invoke();
            await Until(() => session.IsRunning && !session.IsTransitioning, "Early fade cancellation failed.");
            await Task.Delay(1300);
            Check(!perspective.IsTeacherView && !perspective.Aaron.activeSelf && director.DistractionIndex == 2,
                "Cancelled transition later changed the view.");
            session.CompleteClassroom();
            await Until(() => perspective.IsTeacherView, "Late cancellation setup failed.");
            gm.Toggle(); events[5].onClick.Invoke();
            await Until(() => session.IsRunning && !session.IsTransitioning, "Late fade cancellation failed.");
            Check(director.DistractionIndex == 5 && !perspective.IsTeacherView, "Late jump callback was lost.");

            session.CompleteClassroom();
            session.EndSession();
            await Task.Delay(1300);
            Check(!session.IsRunning && !session.IsTransitioning && !session.IsFlowStep, "End left a stale transition callback.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueOne);
            await Until(() => !session.IsTransitioning, "Conversation jump failed.");
            Field<UnityEngine.UI.Button>(session, "conversationContinue").onClick.Invoke();
            Check(flow.Stage == ExperienceFlowController.FlowStage.DialogueOne, "Next skipped the conversation.");
            var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
            for (int i = 0; i < 20 && conversation.IsActive; i++)
            {
                if (conversation.Phase == ClassroomConversationController.ConversationPhase.Choosing) conversation.Choose(1);
                else if (conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation) conversation.Advance();
                else if (conversation.Phase == ClassroomConversationController.ConversationPhase.Reaction)
                    await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Reaction did not finish.");
                else Check(conversation.DeveloperNextLine(), "Conversation failed to advance.");
            }
            Check(flow.Stage == ExperienceFlowController.FlowStage.QuizOne && !panel.activeSelf, "Conversation Continue failed.");
            flow.RestartExperience();
            await Until(() => !session.IsTransitioning, "Restart did not return to teacher view.");
            Check(flow.Stage == ExperienceFlowController.FlowStage.Ready && perspective.IsTeacherView && perspective.IsMeetingView && perspective.Aaron.activeSelf,
                "Restart left teacher state behind.");
            Check(UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c => c.enabled) == 1 &&
                UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a => a.enabled) == 1, "Camera/listener count changed.");
            string result = "PASS (fade-only fallback mode): existing classroom hands off through fade; seat changes only under full cover; pause and GM suspend transitions without hiding controls; teacher eye, Aaron distance and unobstructed face; compact panel and free look; local recenter; deferred GM event playback on student return; early/late cancellation; stop, Continue and restart; Aaron and teacher visibility; single camera/listener. Teacher.png is a desktop preview; real Quest comfort remains to be checked.";
            File.WriteAllText(Path.Combine(output, "Desktop.txt"), result);
            return result;
        }
        finally
        {
            gm.Close(); flow.RestartExperience();
            await Until(() => !session.IsTransitioning, "Cleanup failed.");
            Set(perspective, "animateDesktopTransitions", cinematic);
        }
    }

    // Exercise the actual Quest provider's rig math without starting OpenXR.
    public static object RigMath()
    {
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var rig = new GameObject("Seat math fixture"); rig.SetActive(false);
        try
        {
            var offset = new GameObject("Camera offset"); offset.transform.SetParent(rig.transform, false);
            var camera = new GameObject("Tracked head", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(offset.transform, false); camera.enabled = false;
            var origin = rig.AddComponent<XROrigin>();
            origin.Origin = rig; origin.Camera = camera; origin.CameraFloorOffsetObject = offset;
            var provider = rig.AddComponent<QuestPreviewViewController>();
            Set(provider, "origin", origin); Set(provider, "headsetCamera", camera); Set(provider, "ready", true);
            camera.transform.localPosition = new Vector3(.12f, 1.31f, -.08f);
            camera.transform.localRotation = Quaternion.Euler(12, 28, 7);
            Vector3 local = camera.transform.localPosition; Quaternion rotation = camera.transform.localRotation;
            provider.SetSeatAnchor(perspective.TeacherSeat);
            Check(Vector3.Distance(camera.transform.position, perspective.TeacherSeat.position) < .001f, "Quest rig missed teacher seat.");
            Check(camera.transform.localPosition == local && Quaternion.Angle(camera.transform.localRotation, rotation) < .001f,
                "Seat switch overwrote tracked head pose.");
            Vector3 eye = camera.transform.position; Quaternion facing = camera.transform.rotation;
            camera.transform.localRotation *= Quaternion.Euler(0, 35, 0);
            facing = camera.transform.rotation; eye = camera.transform.position;
            provider.SetSeatAnchor(perspective.TeacherSeat);
            Check(Vector3.Distance(camera.transform.position, eye) < .001f && Quaternion.Angle(camera.transform.rotation, facing) < .001f,
                "Same-seat context change recentered the tracked head.");
            rotation = camera.transform.localRotation;
            provider.SetSeatAnchor(perspective.StudentSeat);
            Check(Vector3.Angle(Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up), perspective.StudentSeat.forward) < .1f,
                "Student arrival did not face the blackboard.");
            Check(Quaternion.Angle(camera.transform.localRotation, rotation) < .001f, "Student arrival overwrote tracked rotation.");
            provider.SetSeatAnchor(perspective.TeacherSeat);
            Check(Vector3.Angle(Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up), perspective.TeacherSeat.forward) < .1f,
                "Teacher return did not face Aaron.");
            local = camera.transform.localPosition; rotation = camera.transform.localRotation;
            eye = camera.transform.position; facing = camera.transform.rotation;
            provider.SetTransitionPose(eye + Vector3.right, Quaternion.Euler(0, 90, 0));
            Check(Vector3.Distance(camera.transform.position, eye) < .001f && Quaternion.Angle(camera.transform.rotation, facing) < .001f,
                "Desktop cinematic API moved the Quest head.");
            camera.transform.localPosition += new Vector3(.1f, .05f, .02f);
            local = camera.transform.localPosition;
            provider.Recenter();
            Check(Vector3.Distance(camera.transform.position, perspective.TeacherSeat.position) < .001f && camera.transform.localPosition == local,
                "Quest recenter did not use current teacher seat.");
            provider.SetSeatAnchor(perspective.StudentSeat);
            Check(Vector3.Distance(camera.transform.position, perspective.StudentSeat.position) < .001f && camera.transform.localPosition == local,
                "Quest return missed student seat or changed tracking.");
            string result = "PASS: actual QuestPreviewViewController uses XROrigin for teacher/student seat changes and explicit recenter; same-seat context changes do not recenter; cross-seat changes align destination heading and preserve tracked local pose; desktop cinematic API does not move the Quest head; no OpenXR session started.";
            Directory.CreateDirectory("Builds/Verification/TeacherPerspective");
            File.WriteAllText("Builds/Verification/TeacherPerspective/RigMath.txt", result);
            return result;
        }
        finally { UnityEngine.Object.DestroyImmediate(rig); }
    }
}


