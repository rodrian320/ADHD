using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEngine;

public static class VerifyPerspectiveMotion
{
    private const string Output = "Builds/Verification/PerspectiveMotion";
    private static T Field<T>(object value, string name) => (T)value.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(value);
    private static void Check(bool value, string reason) { if (!value) throw new Exception(reason); }
    private static async Task Until(Func<bool> condition, string reason)
    {
        float end = Time.realtimeSinceStartup + 18;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(25);
        Check(condition(), reason);
    }
    private static async Task Capture(string name)
    {
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/" + name + ".png"));
        await Task.Delay(200); Check(File.Exists(Output + "/" + name + ".png"), "Screenshot missing.");
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first."); Directory.CreateDirectory(Output);
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var view = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var comfort = UnityEngine.Object.FindFirstObjectByType<ExperienceComfortController>();
        var gm = UnityEngine.Object.FindFirstObjectByType<DeveloperFlowPanel>();
        var lecture = Field<AudioSource>(UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>(), "teacherInstruction");
        Check(!view.IsHeadTracked, "Run this in Desktop mode.");
        bool originalReduced = comfort.ReducedVisuals;
        try
        {
            if (comfort.ReducedVisuals) comfort.ToggleVisuals();
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Teacher reset.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.OpeningMeeting);
            await Until(() => !session.IsTransitioning, "Opening seat.");
            Vector3 teacher = view.ViewCamera.transform.position;
            Quaternion teacherRotation = view.ViewCamera.transform.rotation;
            Check(Mathf.Abs(teacher.y - perspective.StudentSeat.position.y) > .15f, "Teacher/student eye levels have no distinction.");
            var actorHead = perspective.Aaron.GetComponentsInChildren<Renderer>().First(r => r.name == "Head");
            Vector3 face = view.ViewCamera.WorldToViewportPoint(actorHead.bounds.center);
            Check(face.z > 0 && Mathf.Abs(face.x - .5f) < .08f && face.y > .3f && face.y < .8f, "Teacher doesn't face Aaron head-on: " + face);
            Check(Field<GameObject>(perspective, "teacherContextProps").activeSelf, "Teacher folder isn't visible.");
            await Capture("Teacher");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.ClassroomMemory);
            await Until(() => Vector3.Distance(teacher, view.ViewCamera.transform.position) > .6f && Quaternion.Angle(teacherRotation, view.ViewCamera.transform.rotation) > 30, "No visible camera movement and turn.");
            Check(perspective.FadeOpacity < .1f && perspective.IsTeacherView, "Camera movement happened only behind black.");
            await Capture("Moving");
            session.PauseSession(); Vector3 paused = view.ViewCamera.transform.position; Quaternion pausedRotation = view.ViewCamera.transform.rotation;
            await Task.Delay(200);
            Check(Vector3.Distance(paused, view.ViewCamera.transform.position) < .001f && Quaternion.Angle(pausedRotation, view.ViewCamera.transform.rotation) < .01f, "Paused camera kept moving.");
            gm.Toggle(); gm.Close(); Check(session.IsPaused, "GM resumed manual pause."); session.BeginOrResume();
            await Until(() => !perspective.IsTeacherView, "Student context wasn't applied.");
            Check(perspective.FadeOpacity > .98f, "Actor/context changed while visible.");
            await Until(() => session.IsRunning && !session.IsTransitioning, "Motion didn't hand off to lesson.");
            Check(Vector3.Distance(view.ViewCamera.transform.position, perspective.StudentSeat.position) < .001f, "Motion ended at the wrong eye position.");
            Check(!perspective.Aaron.activeSelf && !Field<GameObject>(perspective, "teacherContextProps").activeSelf, "Teacher props leaked into student view.");
            Check(Quaternion.Angle(teacherRotation, view.ViewCamera.transform.rotation) > 140, "Teacher and student framing are too similar.");
            await Capture("Student");
            comfort.ToggleVisuals();
            Vector3 original = view.ViewCamera.transform.position;
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.OpeningMeeting);
            await Task.Delay(120);
            Check(Vector3.Distance(original, view.ViewCamera.transform.position) < .001f, "Reduced visual mode still moved the camera visibly: " + original + " -> " + view.ViewCamera.transform.position + ", setting=" + comfort.ReducedVisuals + ", bound=" + (Field<ExperienceComfortController>(perspective, "comfort") == comfort) + ", motion=" + Field<bool>(perspective, "desktopTransition") + ", fade=" + perspective.FadeOpacity);
            await Until(() => !session.IsTransitioning, "Reduced transition."); comfort.ToggleVisuals();
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.ClassroomMemory); await Task.Delay(300);
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueOne);
            await Until(() => !session.IsTransitioning, "Cancelled movement."); await Task.Delay(800);
            Check(flow.Stage == ExperienceFlowController.FlowStage.DialogueOne && Vector3.Distance(view.ViewCamera.transform.position, perspective.TeacherSeat.position) < .001f && !lecture.isPlaying,
                "Cancelled camera movement left a displaced view or stale audio callback.");
            const string result = "PASS: teacher faces Aaron head-on at a different seated eye level with assignment-folder foreground; visible desktop position/orientation interpolation before fade; pause and GM freeze motion; actor/context switch stays under black; exact student pose and prop cleanup; reduced visual mode keeps fade-only transition; cancellation restores the confirmed seat without leaked callback/audio.";
            File.WriteAllText(Output + "/Desktop.txt", result); return result;
        }
        finally
        {
            if (comfort.ReducedVisuals != originalReduced) comfort.ToggleVisuals();
            gm.Close(); flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Cleanup seat.");
        }
    }
}
