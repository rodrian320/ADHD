using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// A simulated provider tests the view contract; it does not validate a real headset.
public sealed class MigrationTrackedViewProbe : ClassroomViewController
{
    public bool Ready = true;
    public int Recenters;
    public override Camera ViewCamera => GetComponent<Camera>();
    public override bool IsHeadTracked => true;
    public override bool IsAvailable => Ready && ViewCamera != null;
    public override string InputHint => "Simulated tracked provider";
    public override void Recenter() { Recenters++; NotifyRecentered(); }
    private void Update() => transform.localPosition += Vector3.right * Time.unscaledDeltaTime * 0.01f;
}

public static class VerifyVRDesktopRegression
{
    static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);
    static void Set(object obj, string name, object value) => obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(obj, value);
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    static async Task MouseState(Mouse mouse, Vector2 position, bool held)
    {
        InputSystem.QueueStateEvent(mouse, new UnityEngine.InputSystem.LowLevel.MouseState { position = position, buttons = (ushort)(held ? 1 : 0) });
        await Task.Delay(100);
    }
    static async Task Select(ExperienceModeController mode, ExperienceModeController.ExperienceMode value, ClassroomViewController vr)
    {
        mode.enabled = false;
        Set(mode, "requestedMode", value);
        Set(mode, "vrView", vr);
        mode.enabled = true;
        float deadline = Time.realtimeSinceStartup + 15;
        while (!mode.IsReady && Time.realtimeSinceStartup < deadline) await Task.Delay(50);
        Check(mode.IsReady, "Mode initialization timed out.");
    }
    static void SingleView() => Check(Camera.allCameras.Count(c => c.enabled) == 1 &&
        UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a => a.isActiveAndEnabled) == 1,
        "Expected one rendering camera and one enabled listener.");

    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play mode first.");
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var desktop = UnityEngine.Object.FindFirstObjectByType<DesktopLookController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var pull = UnityEngine.Object.FindFirstObjectByType<AttentionPullController>();
        var teacher = Field<AudioSource>(director, "teacherInstruction");
        var message = Field<TMPro.TMP_Text>(session, "message");
        var originalMode = mode.RequestedMode;
        var originalVr = Field<ClassroomViewController>(mode, "vrView");
        var oldMouse = Mouse.current;
        var oldKeyboard = Keyboard.current;
        var originalSettings = InputSystem.settings;
        var testSettings = UnityEngine.Object.Instantiate(originalSettings);
        Mouse mouse = null;
        Keyboard keyboard = null;
        GameObject probeObject = null;
        try
        {
            // Automation runs in an unfocused Editor; do not change the project's input asset.
            testSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            testSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings = testSettings;
            session.EndSession();
            // Restore the introduction after a prior test run, without changing serialized content.
            typeof(PrototypeSession).GetMethod("ShowIntroduction", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(session, null);
            Check(mode.ActiveMode == ExperienceModeController.ExperienceMode.Desktop && string.IsNullOrEmpty(mode.FallbackReason), "Desktop should be the default.");
            SingleView();
            int frame = Time.frameCount; await Task.Delay(200);
            Check(Time.frameCount > frame, "Frames are not advancing.");
            Check(message.text.Contains("left mouse button") && !message.text.Contains("phone"), "Desktop intro instructions are wrong.");
            ScreenCapture.CaptureScreenshot("Builds/Verification/VRMigrationStep3/Desktop-Introduction.png");
            await Task.Delay(200); // Capture before Begin changes the card's buttons.
            session.BeginOrResume(); await Task.Delay(700);
            Check(session.IsRunning && desktop.SessionInputEnabled, "Desktop did not start.");
            director.enabled = false; // Isolate input from timed automatic view pulls.
            mouse = InputSystem.AddDevice<Mouse>("MigrationTestMouse");
            keyboard = InputSystem.AddDevice<Keyboard>("MigrationTestKeyboard");
            Vector2 free = new Vector2(Screen.width * .45f, Screen.height * .42f);
            Quaternion before = desktop.transform.localRotation;
            await MouseState(mouse, free, false);
            await MouseState(mouse, free, true);
            await MouseState(mouse, free + Vector2.right * 100, true);
            await MouseState(mouse, free + Vector2.right * 100, false);
            Check(Quaternion.Angle(before, desktop.transform.localRotation) > 5, "Mouse drag did not rotate the view. yaw=" + desktop.transform.localEulerAngles.y + ", input=" + desktop.SessionInputEnabled + ", currentMouse=" + Mouse.current?.name);
            await Task.Delay(200);
            before = desktop.transform.localRotation;
            var button = Field<UnityEngine.UI.Button>(session, "recenterButton");
            var rect = button.GetComponent<RectTransform>();
            Vector2 onUi = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            await MouseState(mouse, onUi, false);
            await MouseState(mouse, onUi, true);
            await MouseState(mouse, free, true);
            await MouseState(mouse, free, false);
            Check(Quaternion.Angle(before, desktop.transform.localRotation) < .2f, "Dragging from a button rotated the view.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R)); await Task.Delay(100);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); await Task.Delay(100);
            Check(Quaternion.Angle(desktop.transform.localRotation, Quaternion.identity) < .1f, "R did not recenter.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape)); await Task.Delay(100);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); await Task.Delay(100);
            Check(!session.IsRunning && !desktop.SessionInputEnabled, "Esc did not pause interaction.");
            Field<UnityEngine.UI.Button>(session, "primaryButton").onClick.Invoke(); await Task.Delay(100);
            Check(session.IsRunning && desktop.SessionInputEnabled, "Continue button did not resume.");
            session.EndSession(); director.enabled = true;

            await Select(mode, ExperienceModeController.ExperienceMode.VR, null);
            Check(mode.ActiveMode == ExperienceModeController.ExperienceMode.Desktop && !string.IsNullOrEmpty(mode.FallbackReason), "Missing VR provider should explicitly fall back.");
            session.BeginOrResume(); await Task.Delay(600);
            Check(session.IsRunning, "Fallback preview did not start.");
            SingleView(); session.EndSession();

            probeObject = new GameObject("MigrationTrackedViewProbe", typeof(Camera), typeof(AudioListener));
            var probe = probeObject.AddComponent<MigrationTrackedViewProbe>();
            probe.ViewCamera.enabled = false;
            probe.GetComponent<AudioListener>().enabled = false;
            await Select(mode, ExperienceModeController.ExperienceMode.VR, probe);
            Check(mode.ActiveMode == ExperienceModeController.ExperienceMode.VR && mode.IsHeadTracked && !desktop.enabled, "Configured tracked provider was not selected.");
            SingleView();
            session.BeginOrResume(); await Task.Delay(700);
            Check(session.IsRunning && probe.Recenters == 0, "Opening reset tracked orientation.");
            var rotation = probe.transform.localRotation;
            pull.Begin(teacher.transform, 2, 120, 180, true);
            mode.AddGuidedPitch(30); mode.AddGuidedYaw(30); mode.SetOpeningPitch(8);
            Check(!pull.IsPulling && Quaternion.Angle(rotation, probe.transform.localRotation) < .01f, "Scripted rotation reached the tracked provider.");
            session.PauseSession();
            float audioTime = teacher.time;
            Vector3 trackedPosition = probe.transform.localPosition;
            await Task.Delay(300);
            Check(!teacher.isPlaying && Mathf.Abs(teacher.time - audioTime) < .05f, "Paused lecture advanced.");
            Check(probe.enabled && probe.ViewCamera.enabled && probe.transform.localPosition != trackedPosition, "Pausing stopped simulated tracking.");
            session.BeginOrResume(); await Task.Delay(150);
            Check(session.IsRunning && teacher.isPlaying, "Tracked-mode resume failed.");
            session.EndSession();
            trackedPosition = probe.transform.localPosition; await Task.Delay(150);
            Check(probe.transform.localPosition != trackedPosition && probe.Recenters == 0, "Ending stopped or reset simulated tracking.");
            probe.Ready = false;
            await Select(mode, ExperienceModeController.ExperienceMode.VR, probe);
            Check(mode.ActiveMode == ExperienceModeController.ExperienceMode.Desktop && !probe.ViewCamera.enabled && desktop.enabled, "Unavailable provider did not fall back cleanly.");
            SingleView();
            string report = "PASS: Desktop default; mouse drag; UI drag exclusion; R recenter; Esc pause; Continue; VR missing/unavailable fallback; one camera/listener; tracked-provider contract keeps tracking during pause/end and blocks scripted rotation. Tracking checks used a simulated provider, NOT hardware.\n";
            File.WriteAllText("Builds/Verification/VRMigrationStep3/ViewModes.txt", report);
            return new { passed = true, desktopInput = true, fallback = true, simulatedTrackingContract = true, headsetTested = false };
        }
        finally
        {
            session.EndSession();
            director.enabled = true;
            await Select(mode, originalMode, originalVr);
            if (probeObject != null) UnityEngine.Object.Destroy(probeObject);
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (oldMouse != null && oldMouse.added) oldMouse.MakeCurrent();
            if (oldKeyboard != null && oldKeyboard.added) oldKeyboard.MakeCurrent();
            InputSystem.settings = originalSettings;
            UnityEngine.Object.Destroy(testSettings);
        }
    }
}
