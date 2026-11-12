using System;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class CloseupHeadProbe : ClassroomViewController
{
    public Camera sourceCamera;
    public override Camera ViewCamera => sourceCamera;
    public override bool IsHeadTracked => true;
    public override string InputHint => "Closeup geometry probe";
    public override void Recenter() { }
}

public static class VerifyAttentionCloseup
{
    static void Check(bool ok, string why) { if (!ok) throw new Exception(why); }
    static void Ref(SerializedObject data, string name, UnityEngine.Object value) => data.FindProperty(name).objectReferenceValue = value;
    public static object Install()
    {
        Check(!Application.isPlaying, "Stop Play first.");
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var window = director.GetComponent<AttentionCloseupWindow>();
        if (window == null) window = Undo.AddComponent<AttentionCloseupWindow>(director.gameObject);
        var data = new SerializedObject(window);
        Ref(data, "director", director);
        Ref(data, "view", mode);
        Ref(data, "session", UnityEngine.Object.FindFirstObjectByType<PrototypeSession>());
        Ref(data, "panelMaterial", AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Prototype/Materials/VRPanel.mat"));
        data.ApplyModifiedPropertiesWithoutUndo();
        data = new SerializedObject(director);
        Ref(data, "closeupWindow", window);
        data.ApplyModifiedPropertiesWithoutUndo();
        data = new SerializedObject(mode);
        data.FindProperty("requestedMode").enumValueIndex = 0;
        data.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(director.gameObject.scene);
        EditorSceneManager.SaveScene(director.gameObject.scene);
        return "Closeup installed; Desktop selected for preview.";
    }
    static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(obj);
    public static async Task<object> Preview()
    {
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        session.BeginOrResume();
        float deadline = Time.realtimeSinceStartup + 15;
        while (!session.IsRunning && Time.realtimeSinceStartup < deadline) await Task.Delay(100);
        Check(session.IsRunning, "Session failed to start.");
        var items = Field<AttentionDistraction[]>(director, "distractions");
        items[0].minimumLectureSeconds = 0;
        items[0].lingerSeconds = 120;
        director.TriggerCurrentDistraction();
        await Task.Delay(600);
        return Array.ConvertAll(items, x => x.name + " -> " + x.target.name);
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first.");
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var window = director.GetComponent<AttentionCloseupWindow>();
        var pull = UnityEngine.Object.FindFirstObjectByType<AttentionPullController>();
        session.BeginOrResume();
        float deadline = Time.realtimeSinceStartup + 15;
        while (!session.IsRunning && Time.realtimeSinceStartup < deadline) await Task.Delay(100);
        Check(session.IsRunning, "Session failed to start.");
        var items = Field<AttentionDistraction[]>(director, "distractions");
        items[0].minimumLectureSeconds = 0;
        Check(director.TriggerCurrentDistraction(), "First event did not trigger.");
        var rotation = mode.ViewCamera.transform.rotation;
        int frame = Time.frameCount;
        await Task.Delay(1800);
        Check(Time.frameCount > frame + 5, "Player loop did not advance.");
        Check(window.IsVisible, "Closeup is invisible.");
        Check(!pull.IsPulling, "Main-view pull still active.");
        Check(Quaternion.Angle(rotation, mode.ViewCamera.transform.rotation) < .1f, "Main view rotated.");
        var camera = Field<Camera>(window, "insertCamera");
        Check(camera.targetTexture != null && camera.targetTexture.IsCreated(), "No live render texture.");
        Check(camera.GetComponent<AudioListener>() == null, "Extra listener.");
        // Save actual rendered insert for composition review.
        var previous = RenderTexture.active;
        RenderTexture.active = camera.targetTexture;
        var image = new Texture2D(1024, 576, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1024, 576), 0, 0); image.Apply();
        System.IO.Directory.CreateDirectory("Builds/Verification/AttentionCloseup");
        System.IO.File.WriteAllBytes("Builds/Verification/AttentionCloseup/Insert.png", image.EncodeToPNG());
        UnityEngine.Object.Destroy(image); RenderTexture.active = previous;
        session.PauseSession();
        await Task.Delay(150);
        Check(!window.IsVisible && !camera.enabled, "Pause left window visible.");
        session.BeginOrResume();
        await Task.Delay(400);
        Check(window.IsVisible, "Resume failed.");
        // Exercise the world-space branch without needing an attached headset.
        var probeObject = new GameObject("Closeup geometry probe");
        var probe = probeObject.AddComponent<CloseupHeadProbe>();
        probe.sourceCamera = mode.ViewCamera;
        var viewField = typeof(AttentionCloseupWindow).GetField("view", BindingFlags.Instance | BindingFlags.NonPublic);
        var targetField = typeof(AttentionCloseupWindow).GetField("target", BindingFlags.Instance | BindingFlags.NonPublic);
        viewField.SetValue(window, probe);
        targetField.SetValue(window, null);
        await Task.Delay(100);
        var root = Field<GameObject>(window, "root");
        Check(root.GetComponent<Canvas>().renderMode == RenderMode.WorldSpace, "VR canvas is not world-space.");
        Check(Mathf.Abs(((RectTransform)root.transform).rect.width * root.transform.lossyScale.x - 1.7f) < .01f, "VR size incorrect.");
        var position = root.transform.position;
        var orientation = root.transform.rotation;
        var headRotation = mode.ViewCamera.transform.rotation;
        mode.ViewCamera.transform.rotation *= Quaternion.Euler(0, 25, 0);
        await Task.Delay(100);
        Check(Vector3.Distance(position, root.transform.position) < .001f && Quaternion.Angle(orientation, root.transform.rotation) < .1f, "Window follows head.");
        mode.ViewCamera.transform.rotation = headRotation;
        viewField.SetValue(window, mode);
        UnityEngine.Object.Destroy(probeObject);
        session.EndSession();
        await Task.Delay(150);
        Check(!window.IsVisible, "End left window visible.");
        window.enabled = false;
        await Task.Delay(100);
        Check(Field<GameObject>(window, "root") == null, "Disable leaked window.");
        window.enabled = true;
        return "PASS: frames, live insert, unchanged main camera, pause/resume/end, VR world-space size/fixed placement and cleanup. Physical headset comfort not tested.";
    }
}
