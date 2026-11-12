using System;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEngine;

public sealed class DirectionHeadProbe : ClassroomViewController
{
    public Camera sourceCamera;
    public override Camera ViewCamera => sourceCamera;
    public override bool IsHeadTracked => true;
    public override string InputHint => "Geometry test";
    public override void Recenter() { }
}

public static class VerifyDirectionHint
{
    public static async Task<object> Preview()
    {
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        session.BeginOrResume();
        float deadline = Time.realtimeSinceStartup + 15;
        while (!session.IsRunning && Time.realtimeSinceStartup < deadline) await Task.Delay(100);
        Check(session.IsRunning, "Session did not start");
        Read<AttentionDistraction[]>(director, "distractions")[0].minimumLectureSeconds = 0;
        Check(director.TriggerCurrentDistraction(), "Event failed to trigger");
        await Task.Delay(600);
        System.IO.Directory.CreateDirectory("Builds/Verification/DirectionHint");
        ScreenCapture.CaptureScreenshot("Builds/Verification/DirectionHint/Desktop.png");
        await Task.Delay(500);
        var hint = UnityEngine.Object.FindFirstObjectByType<AttentionDirectionHint>();
        var glow = Read<DirectionGlowGraphic>(hint, "glow");
        return new { hint.VisibleAlpha, hint.TargetAcquired, target = director.GuidanceTarget.position.ToString(),
            position = glow.rectTransform.position.ToString(), size = glow.rectTransform.rect.ToString(),
            scale = glow.rectTransform.lossyScale.ToString(), material = glow.material.name, vertices = glow.canvasRenderer.GetMesh().vertexCount };
    }
    static T Read<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(obj);
    static void Set(object obj, string name, object value) => obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(obj, value);
    static void Check(bool ok, string reason) { if (!ok) throw new Exception(reason); }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var view = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var hint = UnityEngine.Object.FindFirstObjectByType<AttentionDirectionHint>();
        Check(hint != null && !director.GetComponent<AttentionCloseupWindow>().enabled, "Wrong experiment enabled");
        session.BeginOrResume();
        float deadline = Time.realtimeSinceStartup + 15;
        while (!session.IsRunning && Time.realtimeSinceStartup < deadline) await Task.Delay(100);
        Check(session.IsRunning, "Session did not start");
        var items = Read<AttentionDistraction[]>(director, "distractions");
        var item = items[0];
        var originalTarget = item.target;
        float originalGate = item.minimumLectureSeconds, originalLinger = item.lingerSeconds;
        var probeObject = new GameObject("Direction test target");
        var head = probeObject.AddComponent<DirectionHeadProbe>();
        head.sourceCamera = view.ViewCamera;
        var camera = view.ViewCamera;
        var rotation = camera.transform.rotation;
        try
        {
            item.minimumLectureSeconds = 0;
            item.lingerSeconds = 120;
            item.target = probeObject.transform;
            item.target.position = camera.transform.position - camera.transform.right * 4 - camera.transform.forward * 3;
            Check(director.TriggerCurrentDistraction(), "Event failed to trigger");
            int frame = Time.frameCount;
            await Task.Delay(900);
            Check(Time.frameCount > frame + 5, "Frames are not advancing");
            Check(hint.VisibleAlpha > .9f, "Hint did not appear");
            Check(Read<DirectionGlowGraphic>(hint, "glow").canvasRenderer.GetMesh().vertexCount > 0, "Hint mesh was not rendered");
            Check(Read<DirectionGlowGraphic>(hint, "glow").rectTransform.anchoredPosition.x < 0, "Behind-left cue points wrong way");
            Check(Quaternion.Angle(rotation, camera.transform.rotation) < .1f, "Camera was rotated");
            Check(!UnityEngine.Object.FindFirstObjectByType<AttentionPullController>().IsPulling, "Scripted pull running");
            session.PauseSession();
            await Task.Delay(100);
            Check(hint.VisibleAlpha == 0, "Pause failed to hide hint");
            session.BeginOrResume();
            await Task.Delay(500);
            Check(hint.VisibleAlpha > .9f, "Resume failed");
            Set(hint, "view", head);
            await Task.Delay(100);
            var canvas = Read<Canvas>(hint, "canvas");
            Check(canvas.renderMode == RenderMode.WorldSpace && canvas.transform.parent == camera.transform, "VR placement failed");
            Check(Vector3.Distance(canvas.transform.localPosition, Vector3.forward * 1.5f) < .001f, "VR distance wrong");
            Check(!Read<CanvasGroup>(hint, "group").blocksRaycasts, "Hint blocks buttons");
            item.target.position = camera.transform.position + camera.transform.forward * 3;
            await Task.Delay(850);
            Check(hint.TargetAcquired && hint.VisibleAlpha == 0, "Looking at target failed to dismiss");
            item.target.position = camera.transform.position + camera.transform.right * 3;
            await Task.Delay(250);
            Check(hint.VisibleAlpha == 0, "Acquired cue reappeared");
            Set(hint, "view", view);
            item.target = originalTarget;
            await Task.Delay(500);
            Check(!hint.TargetAcquired && hint.VisibleAlpha > .9f, "Changing targets did not reset hint");
            Set(hint, "maximumSeconds", .7f);
            await Task.Delay(700);
            Check(hint.VisibleAlpha == 0, "Timeout did not dismiss cue");
            session.EndSession();
            await Task.Delay(100);
            Check(hint.VisibleAlpha == 0, "End failed to clear hint");
            return "PASS: advancing frames, behind-left direction, no camera pull, pause/resume, VR geometry, nonblocking UI, acquisition/latch, target change, timeout, end. Physical headset perception remains to test.";
        }
        finally
        {
            item.target = originalTarget;
            item.minimumLectureSeconds = originalGate;
            item.lingerSeconds = originalLinger;
            Set(hint, "view", view);
            Set(hint, "maximumSeconds", 8f);
            UnityEngine.Object.Destroy(probeObject);
        }
    }
}
