using System;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEngine;

public static class VerifySwarmHint
{
    static T Read<T>(object o, string n) => (T)o.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);
    static void Set(object o, string n, object v) => o.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(o, v);
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first.");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var hint = UnityEngine.Object.FindFirstObjectByType<AttentionSwarmHint>();
        var view = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        Check(hint != null && !director.GetComponent<AttentionDirectionHint>().enabled && !director.GetComponent<AttentionCloseupWindow>().enabled, "Experiments overlap.");
        session.BeginOrResume();
        float deadline = Time.realtimeSinceStartup + 15;
        while (!session.IsRunning && Time.realtimeSinceStartup < deadline) await Task.Delay(100);
        Check(session.IsRunning, "Session failed to start.");
        var item = Read<AttentionDistraction[]>(director, "distractions")[0];
        item.minimumLectureSeconds = 0; item.lingerSeconds = 120;
        var originalTarget = item.target;
        Check(director.TriggerCurrentDistraction(), "Trigger failed.");
        int frames = Time.frameCount;
        var rotation = view.ViewCamera.transform.rotation;
        await Task.Delay(900);
        Check(Time.frameCount > frames + 5, "Game is frozen.");
        Check(hint.VisibleAlpha > .9f, "Swarm invisible.");
        var mesh = Read<Mesh>(hint, "mesh");
        Check(mesh.vertexCount == 192, "Particle mesh missing.");
        var vertex = mesh.vertices[0];
        System.IO.Directory.CreateDirectory("Builds/Verification/SwarmHint");
        ScreenCapture.CaptureScreenshot("Builds/Verification/SwarmHint/Offscreen.png");
        await Task.Delay(500);
        Check(Vector3.Distance(vertex, mesh.vertices[0]) > .01f, "Particles not moving.");
        Check(Quaternion.Angle(rotation, view.ViewCamera.transform.rotation) < .1f, "Camera rotated.");
        var camera = view.ViewCamera.transform;
        Check(Vector3.Dot(hint.SwarmCenter - camera.position, camera.right) < 0, "Behind-left target gives wrong direction.");
        Check(Vector3.Angle(camera.forward, hint.SwarmCenter - camera.position) < 38, "Offscreen cue outside visible cone.");
        session.PauseSession();
        await Task.Delay(150);
        Check(!Read<MeshRenderer>(hint, "meshRenderer").enabled, "Pause did not hide swarm.");
        var time = Read<float>(hint, "elapsed");
        await Task.Delay(100);
        Check(Read<float>(hint, "elapsed") == time, "Paused timer advanced.");
        session.BeginOrResume();
        await Task.Delay(150);
        Check(Read<MeshRenderer>(hint, "meshRenderer").enabled, "Resume failed.");
        var probe = new GameObject("Swarm test target");
        try
        {
            probe.transform.position = camera.position + camera.forward * 3;
            item.target = probe.transform;
            await Task.Delay(900);
            Check(Vector3.Distance(hint.SwarmCenter, probe.transform.position - camera.forward * .35f) < .05f, "Swarm did not settle at target.");
            ScreenCapture.CaptureScreenshot("Builds/Verification/SwarmHint/OnTarget.png");
            await Task.Delay(2000);
            Check(hint.TargetAcquired && hint.VisibleAlpha == 0, "Acquisition did not fade swarm.");
            probe.transform.position = camera.position + camera.right * 4;
            await Task.Delay(100);
            Check(hint.VisibleAlpha == 0, "Acquired swarm reappeared.");
            item.target = originalTarget;
            Set(hint, "maximumSeconds", 1f);
            await Task.Delay(1900);
            Check(!hint.TargetAcquired && hint.VisibleAlpha == 0, "Timeout failed.");
            session.EndSession();
            await Task.Delay(100);
            Check(!Read<MeshRenderer>(hint, "meshRenderer").enabled, "End cleanup failed.");
        }
        finally
        {
            item.target = originalTarget;
            Set(hint, "maximumSeconds", 12f);
            UnityEngine.Object.Destroy(probe);
        }
        return "PASS: moving 48-particle mesh, visible rear-target guidance, no camera motion, pause/resume, target settling, acquisition, timeout and end. Screenshots captured. Physical Quest rendering/comfort still needs user testing.";
    }
}
