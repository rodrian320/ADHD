using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

public sealed class UITrackedProbe : ClassroomViewController
{
    public override Camera ViewCamera => GetComponent<Camera>();
    public override bool IsHeadTracked => true;
    public override string InputHint => "VR UI verification";
    public override void Recenter() => NotifyRecentered();
}

public static class VerifyVRUI
{
    const string Output = "Builds/Verification/VRMigrationStep3";
    static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }

    public static object PrepareDesktop()
    {
        Check(!Application.isPlaying, "Stop Play first.");
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var data = new SerializedObject(mode);
        data.FindProperty("requestedMode").enumValueIndex = 0;
        data.ApplyModifiedPropertiesWithoutUndo();
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(mode.gameObject.scene);
        return true;
    }

    static async Task Select(ExperienceModeController mode, ExperienceModeController.ExperienceMode requested, ClassroomViewController view)
    {
        mode.enabled = false;
        Set(mode, "requestedMode", requested); Set(mode, "vrView", view);
        mode.enabled = true;
        float deadline = Time.realtimeSinceStartup + 5;
        while (!mode.IsReady && Time.realtimeSinceStartup < deadline) await Task.Delay(50);
        Check(mode.IsReady, "Mode did not initialize.");
        await Task.Delay(150);
    }

    static async Task Click(XRRayInteractor ray, UnityEngine.UI.Button button)
    {
        var rect = button.GetComponent<RectTransform>();
        ray.transform.rotation = Quaternion.LookRotation(rect.TransformPoint(rect.rect.center) - ray.transform.position);
        await Task.Delay(180);
        Check(ray.TryGetCurrentUIRaycastResult(out var hit) && hit.gameObject == button.gameObject,
            "Ray missed " + button.name + "; hit=" + (hit.gameObject != null ? hit.gameObject.name : "none"));
        ray.uiPressInput.QueueManualState(true, 1);
        await Task.Delay(100);
        ray.uiPressInput.QueueManualState(false, 0);
        await Task.Delay(650);
    }

    public static async Task<object> Run()
    {
        Directory.CreateDirectory(Output);
        Check(Application.isPlaying, "Enter Play first.");
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var ui = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var canvas = session.GetComponent<Canvas>();
        var originalView = Field<ClassroomViewController>(mode, "vrView");
        var originalSettings = InputSystem.settings;
        var settings = UnityEngine.Object.Instantiate(originalSettings);
        GameObject probeObject = null;
        InputDevice controller = null;
        try
        {
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings = settings;
            Check(mode.ActiveMode == ExperienceModeController.ExperienceMode.Desktop && !ui.IsVRLayout && canvas.renderMode == RenderMode.ScreenSpaceOverlay,
                "Desktop layout changed.");
            Check(UnityEngine.XR.Management.XRGeneralSettings.Instance.Manager.activeLoader == null, "Desktop started XR.");
            int frame = Time.frameCount; await Task.Delay(150); Check(Time.frameCount > frame, "Frames stalled.");
            Vector3 eye = mode.ViewCamera.transform.position;
            probeObject = new GameObject("UI Tracked Probe", typeof(Camera), typeof(AudioListener));
            probeObject.transform.position = eye;
            var probe = probeObject.AddComponent<UITrackedProbe>();
            probe.ViewCamera.enabled = false;
            probe.GetComponent<AudioListener>().enabled = false;
            probe.ViewCamera.fieldOfView = 80;
            probe.ViewCamera.nearClipPlane = .05f;
            await Select(mode, ExperienceModeController.ExperienceMode.VR, probe);
            Check(ui.IsVRLayout && canvas.renderMode == RenderMode.WorldSpace && ui.SubtitleCanvas.renderMode == RenderMode.WorldSpace, "VR canvases missing.");
            Check(EventSystem.current.GetComponents<BaseInputModule>().Count(m => m.isActiveAndEnabled) == 1, "More than one active input module.");
            Check(Field<UnityEngine.UI.Button>(session, "primaryButton").interactable, "Begin is disabled.");
            var pointers = UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsSortMode.None);
            Check(pointers.Length == 2, "Both hands should be present in VR.");
            foreach (var pointer in pointers)
            {
                pointer.enabled = false;
                pointer.GetComponent<TrackedPoseDriver>().enabled = false;
                var r = pointer.GetComponent<XRRayInteractor>();
                r.uiPressInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
                r.enabled = true;
            }
            var ray = pointers.First(p => p.name.StartsWith("Right")).GetComponent<XRRayInteractor>();
            var leftRay = pointers.First(p => p.name.StartsWith("Left")).GetComponent<XRRayInteractor>();
            leftRay.transform.position = eye + new Vector3(-.25f, -.3f, .2f);
            leftRay.transform.rotation = Quaternion.LookRotation(Vector3.left);
            ray.transform.position = eye + new Vector3(.25f, -.3f, .2f);
            var primary = Field<UnityEngine.UI.Button>(session, "primaryButton");
            var pause = Field<UnityEngine.UI.Button>(session, "pauseButton");
            var end = Field<UnityEngine.UI.Button>(session, "endButton");
            ScreenCapture.CaptureScreenshot(Output + "/VR-Introduction.png");
            await Task.Delay(150);
            await Click(ray, primary);
            Check(session.IsRunning && !ui.IsMenuVisible, "Trigger did not start lesson.");
            director.enabled = false;
            await Click(ray, pause);
            Check(session.IsPaused && ui.IsMenuVisible, "Trigger did not pause.");
            probe.transform.rotation = Quaternion.Euler(0, 45, 0);
            await Task.Delay(800);
            Check(Quaternion.Angle(canvas.transform.rotation, probe.transform.rotation) < 4, "Menu did not follow a large head turn.");
            Check(Quaternion.Angle(ui.SubtitleCanvas.transform.rotation, probe.transform.rotation) < 8, "Captions did not follow a large head turn.");
            probe.transform.rotation = Quaternion.identity;
            await Task.Delay(800);
            await Click(leftRay, primary);
            Check(session.IsRunning, "Left-hand trigger did not continue.");

            InputSystem.RegisterLayout("{\"name\":\"ClassroomUITestControllerFloat\",\"extend\":\"XRController\",\"controls\":[{\"name\":\"secondaryButton\",\"layout\":\"Button\",\"format\":\"FLT\"}]}");
            controller = InputSystem.AddDevice("ClassroomUITestControllerFloat");
            InputSystem.SetDeviceUsage(controller, UnityEngine.InputSystem.CommonUsages.LeftHand);
            var secondary = controller.GetChildControl<ButtonControl>("secondaryButton");
            InputSystem.QueueDeltaStateEvent(secondary, 1f); await Task.Delay(150);
            InputSystem.QueueDeltaStateEvent(secondary, 0f); await Task.Delay(150);
            Check(session.IsPaused, "Y did not pause.");
            await Click(ray, end);
            Check(!session.IsRunning && !session.IsPaused && ui.IsMenuVisible, "End button failed.");
            await Click(ray, primary);
            Check(session.IsRunning, "Restart button failed.");

            var thought = UnityEngine.Object.FindFirstObjectByType<InnerThoughtPresentation>();
            thought.Show("This pen is out of ink!\nMaybe I should look for a different one inside my bag.", null, new[] { 0f, 3f }, 7);
            var spoken = ui.SubtitleCanvas.transform.Find("HUD/SpokenDialogue");
            spoken.gameObject.SetActive(true);
            spoken.Find("Speaker").GetComponent<TMP_Text>().text = "STUDENT 2";
            spoken.Find("Dialogue").GetComponent<TMP_Text>().text = "Yeah! There are still places. You should join us!";
            await Task.Delay(300);
            var cue = ui.SubtitleCanvas.GetComponentInChildren<DistractionCueGraphic>(true);
            cue.Show(GameObject.Find("PlaceholderArt/Room/BoardText").transform);
            await Task.Delay(150);
            Check(!cue.IsOffscreen, "Front target projected outside VR canvas.");
            ScreenCapture.CaptureScreenshot(Output + "/VR-Captions-Board.png");
            await Task.Delay(150);
            Check(thought.IsVisible && spoken.GetComponentInParent<Canvas>() == ui.SubtitleCanvas, "Caption presenter lost references.");
            Check(ui.SubtitleCanvas.GetComponentsInChildren<TMP_Text>().Where(t => t.name == "Dialogue" || t.name == "Thought").All(t => !t.isTextOverflowing), "Caption text overflowed.");
            session.EndSession();
            probe.ViewCamera.enabled = false;
            probe.GetComponent<AudioListener>().enabled = false;
            await Select(mode, ExperienceModeController.ExperienceMode.Desktop, originalView);
            Check(!ui.IsVRLayout && canvas.renderMode == RenderMode.ScreenSpaceOverlay && canvas.transform.Find("SafeArea/HUD") != null, "Desktop layout was not restored.");
            Check(EventSystem.current.GetComponents<BaseInputModule>().Count(m => m.isActiveAndEnabled) == 1, "Desktop input module restore failed.");
            Check(Field<UnityEngine.UI.Button>(session, "recenterButton").GetComponentInChildren<TMP_Text>().text == "Face teacher", "Desktop label changed.");
            File.WriteAllText(Output + "/UI-Interaction.txt", "PASS: Desktop no XR; frame advance; VR canvases; one active input module; right trigger Begin/Pause/End/Restart; left trigger Continue; Y pause input; stable menu; following captions; visible non-overflowing thought/dialogue; world-canvas cue; Desktop layout restored. Controller ray presses were simulated through XRUIInputModule, not direct onClick calls. Real headset/controller comfort still requires wearer feedback.");
            return new { passed = true, xrRaycastClicks = true, bothHands = true, pauseShortcut = true, captions = true, desktopRestore = true };
        }
        finally
        {
            session.EndSession();
            director.enabled = true;
            if (probeObject != null)
            {
                probeObject.GetComponent<Camera>().enabled = false;
                probeObject.GetComponent<AudioListener>().enabled = false;
            }
            await Select(mode, ExperienceModeController.ExperienceMode.Desktop, originalView);
            if (probeObject != null) UnityEngine.Object.Destroy(probeObject);
            if (controller != null) InputSystem.RemoveDevice(controller);
            InputSystem.settings = originalSettings;
            UnityEngine.Object.Destroy(settings);
        }
    }
}
