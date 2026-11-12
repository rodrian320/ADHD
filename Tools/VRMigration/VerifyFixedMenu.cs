using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public sealed class FixedMenuHeadProbe : ClassroomViewController
{
    public override Camera ViewCamera => GetComponent<Camera>();
    public override bool IsHeadTracked => true;
    public override string InputHint => "Tracked menu check";
    public override void Recenter() => NotifyRecentered();
}

public static class VerifyFixedMenu
{
    public static object PrepareDesktop()
    {
        Check(!Application.isPlaying, "Stop Play first.");
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var data = new SerializedObject(mode);
        data.FindProperty("requestedMode").enumValueIndex = (int)ExperienceModeController.ExperienceMode.Desktop;
        data.ApplyModifiedPropertiesWithoutUndo();
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(mode.gameObject.scene);
        return true;
    }

    static T Field<T>(object o, string n) => (T)o.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);
    static void Set(object o, string n, object v) => o.GetType().GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(o, v);
    static void Check(bool value, string why) { if (!value) throw new Exception(why); }
    static async Task Switch(ExperienceModeController mode, ClassroomViewController view, bool vr)
    {
        mode.enabled = false;
        Set(mode, "requestedMode", vr ? ExperienceModeController.ExperienceMode.VR : ExperienceModeController.ExperienceMode.Desktop);
        Set(mode, "vrView", view);
        mode.enabled = true;
        float deadline = Time.realtimeSinceStartup + 5;
        while (!mode.IsReady && Time.realtimeSinceStartup < deadline) await Task.Delay(50);
        Check(mode.IsReady, "Mode did not start.");
        await Task.Delay(100);
    }
    static void Pose(InputDevice device, XRRayInteractor ray, Vector3 position, Vector3 target)
    {
        InputSystem.QueueDeltaStateEvent(device.GetChildControl<Vector3Control>("pointerPosition"), ray.transform.parent.InverseTransformPoint(position));
        InputSystem.QueueDeltaStateEvent(device.GetChildControl<QuaternionControl>("pointerRotation"), Quaternion.Inverse(ray.transform.parent.rotation) * Quaternion.LookRotation(target - position));
    }
    static Vector3 Center(UnityEngine.UI.Button button)
    {
        var r = button.GetComponent<RectTransform>();
        return r.TransformPoint(r.rect.center);
    }
    static async Task Click(InputDevice device, XRRayInteractor ray, UnityEngine.UI.Button button, Vector3 origin)
    {
        Pose(device, ray, origin, Center(button));
        await Task.Delay(220);
        Check(ray.TryGetCurrentUIRaycastResult(out var hit) && hit.gameObject == button.gameObject, "Tracked ray missed " + button.name + ": " + hit.gameObject);
        InputSystem.QueueDeltaStateEvent(device.GetChildControl<ButtonControl>("triggerPressed"), 1f);
        InputSystem.QueueDeltaStateEvent(device.GetChildControl<AxisControl>("trigger"), 1f);
        await Task.Delay(120);
        InputSystem.QueueDeltaStateEvent(device.GetChildControl<ButtonControl>("triggerPressed"), 0f);
        InputSystem.QueueDeltaStateEvent(device.GetChildControl<AxisControl>("trigger"), 0f);
        await Task.Delay(600);
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play.");
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var ui = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        Check(mode.ActiveMode == ExperienceModeController.ExperienceMode.Desktop, "Start in Desktop.");
        var originalView = Field<ClassroomViewController>(mode, "vrView");
        var originalSettings = InputSystem.settings;
        var settings = UnityEngine.Object.Instantiate(originalSettings);
        var headObject = new GameObject("Menu head probe", typeof(Camera), typeof(AudioListener));
        var head = headObject.AddComponent<FixedMenuHeadProbe>();
        Vector3 eye = mode.ViewCamera.transform.position;
        head.transform.SetPositionAndRotation(eye, Quaternion.Euler(80, 0, 170));
        head.ViewCamera.nearClipPlane = .05f;
        head.ViewCamera.fieldOfView = 80;
        InputDevice left = null, right = null;
        try
        {
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;
            await Switch(mode, head, true);
            int frame = Time.frameCount;
            await Task.Delay(100);
            Check(Time.frameCount > frame, "Frames stalled.");
            var canvas = session.GetComponent<Canvas>();
            head.transform.rotation = Quaternion.identity;
            await Task.Delay(1000);
            Check(Quaternion.Angle(canvas.transform.rotation, head.transform.rotation) < 2, "Menu stayed at headset's initial downward pose.");
            Check(Vector3.Angle(canvas.transform.position - eye, head.transform.forward) < 2, "Menu did not return to gaze center.");

            InputSystem.RegisterLayout(@"{""name"":""TrackedMenuController"",""extend"":""XRController"",""controls"":[
                {""name"":""isTracked"",""layout"":""Button"",""format"":""FLT""},
                {""name"":""trackingState"",""layout"":""Integer"",""format"":""INT""},
                {""name"":""pointerPosition"",""layout"":""Vector3""},
                {""name"":""pointerRotation"",""layout"":""Quaternion""},
                {""name"":""triggerPressed"",""layout"":""Button"",""format"":""FLT""},
                {""name"":""trigger"",""layout"":""Axis"",""format"":""FLT""},
                {""name"":""secondaryButton"",""layout"":""Button"",""format"":""FLT""}]}");
            left = InputSystem.AddDevice("TrackedMenuController");
            right = InputSystem.AddDevice("TrackedMenuController");
            InputSystem.SetDeviceUsage(left, UnityEngine.InputSystem.CommonUsages.LeftHand);
            InputSystem.SetDeviceUsage(right, UnityEngine.InputSystem.CommonUsages.RightHand);
            var pointers = UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsSortMode.None);
            var leftRay = pointers.First(p => p.name.StartsWith("Left")).GetComponent<XRRayInteractor>();
            var rightRay = pointers.First(p => p.name.StartsWith("Right")).GetComponent<XRRayInteractor>();
            Check(pointers.All(p => p.enabled && p.GetComponent<TrackedPoseDriver>().enabled), "Test bypassed real tracking components.");
            Vector3 leftOrigin = eye + new Vector3(-.25f, -.3f, .2f), rightOrigin = eye + new Vector3(.25f, -.3f, .2f);
            Pose(left, leftRay, leftOrigin, leftOrigin + Vector3.left);
            Pose(right, rightRay, rightOrigin, rightOrigin + Vector3.right);
            await Task.Delay(150);
            Check(!leftRay.enabled && !rightRay.enabled, "Untracked rays should be disabled.");
            foreach (var d in new[] { left, right })
            {
                InputSystem.QueueDeltaStateEvent(d.GetChildControl<ButtonControl>("isTracked"), 1f);
                InputSystem.QueueDeltaStateEvent(d.GetChildControl<IntegerControl>("trackingState"), 3);
            }
            await Task.Delay(200);
            Check(leftRay.enabled && rightRay.enabled, "Tracked rays did not activate.");
            var card = canvas.transform.Find("SafeArea/SessionPanel/Card");
            Pose(right, rightRay, rightOrigin, card.position);
            await Task.Delay(250);
            Check(rightRay.TryGetCurrentUIRaycastResult(out var cardHit) && cardHit.gameObject == card.gameObject, "Ray passed through card background.");
            var cardLine = rightRay.GetComponent<LineRenderer>();
            Check(cardLine.enabled && Vector3.Distance(cardLine.GetPosition(cardLine.positionCount - 1), cardHit.worldPosition) < .03f, "Visible ray passed through card background.");
            var cardCursor = canvas.transform.Find("Right UI Pointer Hit Cursor");
            Check(cardCursor != null && cardCursor.gameObject.activeSelf, "Missing card cursor.");
            Check(Vector3.Distance(cardCursor.position, cardHit.worldPosition) < .003f, "Card cursor differs from real UI hit.");
            Check(cardCursor.GetComponentsInChildren<UnityEngine.UI.Graphic>().All(g => !g.raycastTarget), "Cursor intercepts clicks.");
            Check(rightRay.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals.XRInteractorLineVisual>().validColorGradient.Evaluate(0).r > .9f, "Card incorrectly shows green click feedback.");
            var pressedPosition = canvas.transform.position;
            InputSystem.QueueDeltaStateEvent(right.GetChildControl<ButtonControl>("triggerPressed"), 1f);
            await Task.Delay(100);
            head.transform.rotation = Quaternion.Euler(0, 40, 0);
            await Task.Delay(250);
            Check(Vector3.Distance(pressedPosition, canvas.transform.position) < .001f, "Panel moved while trigger was held.");
            InputSystem.QueueDeltaStateEvent(right.GetChildControl<ButtonControl>("triggerPressed"), 0f);
            head.transform.rotation = Quaternion.identity;
            await Task.Delay(150);
            var primary = Field<UnityEngine.UI.Button>(session, "primaryButton");
            Pose(right, rightRay, rightOrigin, Center(primary));
            await Task.Delay(200);
            var line = rightRay.GetComponent<LineRenderer>();
            Check(line.enabled && line.positionCount > 0 && Vector3.Distance(line.GetPosition(line.positionCount - 1), Center(primary)) < .03f,
                "Visible ray did not stop on button. enabled=" + line.enabled + ", points=" + line.positionCount +
                ", ray=" + rightRay.enabled + ", target=" + Center(primary) +
                ", end=" + (line.positionCount > 0 ? line.GetPosition(line.positionCount - 1).ToString() : "none"));
            Check(Vector3.Distance(cardCursor.position, Center(primary)) < .003f, "Button cursor differs from click target.");
            Check(rightRay.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals.XRInteractorLineVisual>().validColorGradient.Evaluate(0).r < .5f, "Button lacks green feedback.");
            var heldPosition = canvas.transform.position;
            head.transform.rotation = Quaternion.Euler(0, 15, 0);
            await Task.Delay(300);
            Check(Vector3.Distance(heldPosition, canvas.transform.position) < .001f, "Hovered target moved during small head turn.");
            head.transform.rotation = Quaternion.identity;
            await Click(right, rightRay, primary, rightOrigin);
            Check(session.IsRunning, "Tracked right trigger did not Begin.");
            director.enabled = false;
            await Click(right, rightRay, Field<UnityEngine.UI.Button>(session, "pauseButton"), rightOrigin);
            Check(session.IsPaused, "Pause failed.");
            head.transform.rotation = Quaternion.Euler(0, 55, 0);
            await Task.Delay(1000);
            Check(Quaternion.Angle(canvas.transform.rotation, Quaternion.identity) < .01f && Vector3.Distance(canvas.transform.position, heldPosition) < .001f, "Fixed menu moved with head turn.");
            head.transform.position += new Vector3(.2f, .1f, 0);
            await Task.Delay(200);
            Check(Vector3.Distance(canvas.transform.position, heldPosition) < .001f, "Fixed menu moved with head translation.");
            head.transform.position = eye;
            head.transform.rotation = Quaternion.identity;
            await Task.Delay(300);
            await Click(left, leftRay, primary, leftOrigin);
            Check(session.IsRunning, "Left trigger did not Continue.");
            InputSystem.QueueDeltaStateEvent(left.GetChildControl<ButtonControl>("secondaryButton"), 1f);
            await Task.Delay(100);
            InputSystem.QueueDeltaStateEvent(left.GetChildControl<ButtonControl>("secondaryButton"), 0f);
            await Task.Delay(100);
            Check(session.IsPaused, "Y did not pause.");
            await Click(right, rightRay, Field<UnityEngine.UI.Button>(session, "endButton"), rightOrigin);
            Check(!session.IsRunning && !session.IsPaused, "End failed.");
            InputSystem.QueueDeltaStateEvent(right.GetChildControl<ButtonControl>("isTracked"), 0f);
            await Task.Delay(120);
            Check(!rightRay.enabled && !line.enabled, "Lost controller left an active ray.");
            InputSystem.QueueDeltaStateEvent(right.GetChildControl<ButtonControl>("isTracked"), 1f);
            await Task.Delay(120);
            await Click(right, rightRay, primary, rightOrigin);
            Check(session.IsRunning, "Reacquired right trigger did not Restart.");
            session.EndSession();
            head.ViewCamera.enabled = head.GetComponent<AudioListener>().enabled = false;
            await Switch(mode, originalView, false);
            Check(!ui.IsVRLayout && canvas.renderMode == RenderMode.ScreenSpaceOverlay, "Desktop not restored.");
            Check(canvas.transform.Find("Right UI Pointer Hit Cursor") == null, "VR cursor survived Desktop restoration.");
            Check(!card.GetComponent<UnityEngine.UI.Image>().raycastTarget, "Desktop card settings changed.");
            Check(EventSystem.current.GetComponents<BaseInputModule>().Count(m => m.isActiveAndEnabled) == 1, "Duplicate input modules.");
            const string result = "PASS: full simulated controller pose/tracking/trigger path with QuestUIPointer and TrackedPoseDriver enabled; level fixed menu; background hit; real-hit cursor without raycast interception; amber background / green button; visible ray endpoint; menu unchanged under head rotation and translation; Begin/Pause/Continue/Y/End; tracking loss/reacquire/Restart; Desktop restoration. Physical Quest input still needs wearer confirmation.";
            File.WriteAllText("Builds/Verification/VRMigrationStep3/FixedMenu.txt", result);
            return result;
        }
        finally
        {
            session.EndSession(); director.enabled = true;
            head.ViewCamera.enabled = head.GetComponent<AudioListener>().enabled = false;
            await Switch(mode, originalView, false);
            if (left != null) InputSystem.RemoveDevice(left);
            if (right != null) InputSystem.RemoveDevice(right);
            InputSystem.settings = originalSettings;
            UnityEngine.Object.Destroy(settings);
            UnityEngine.Object.Destroy(headObject);
        }
    }
}
