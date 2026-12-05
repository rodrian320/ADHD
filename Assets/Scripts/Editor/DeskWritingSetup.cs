using System;
using System.Linq;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public static class DeskWritingSetup
{
    [MenuItem("Prototype/40 Install desk pen and writing")]
    public static void Install()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play first.");
        var desk = GameObject.Find("PlaceholderArt/Furniture/Desk_0_1");
        if (desk == null) throw new InvalidOperationException("Open the classroom scene first.");
        var scene = desk.scene;
        EditorSceneManager.SaveScene(scene);
        const string backup = "Builds/Verification/DeskWriting";
        System.IO.Directory.CreateDirectory(backup);
        if (!System.IO.File.Exists(backup + "/Before.unity")) System.IO.File.Copy(scene.path, backup + "/Before.unity");
        var pencil = desk.transform.Find("Pencil");
        var paper = desk.transform.Find("Paper");
        Get<BoxCollider>(desk.transform.Find("Top").gameObject);
        Get<BoxCollider>(paper.gameObject);
        var body = Get<Rigidbody>(pencil.gameObject);
        body.mass = .02f; body.useGravity = true; body.isKinematic = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.linearDamping = 1; body.angularDamping = 3;
        var collider = Get<BoxCollider>(pencil.gameObject);
        collider.size = new Vector3(.025f, .018f, .228f);
        var grab = Get<XRGrabInteractable>(pencil.gameObject);
        grab.interactionLayers = 1 << 7;
        grab.movementType = XRBaseInteractable.MovementType.Kinematic;
        grab.throwOnDetach = false;
        grab.attachEaseInTime = .08f;
        grab.useDynamicAttach = false;
        grab.colliders.Clear(); grab.colliders.Add(collider);
        var attach = pencil.Find("Grip");
        if (attach == null) { attach = new GameObject("Grip").transform; Undo.RegisterCreatedObjectUndo(attach.gameObject, "Pen grip"); attach.SetParent(pencil, false); }
        attach.localPosition = new Vector3(0, 0, .065f);
        grab.attachTransform = attach;
        var manager = UnityEngine.Object.FindFirstObjectByType<XRInteractionManager>();
        grab.interactionManager = manager;
        var pointers = UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var hands = pointers.Select(p => CreateHand(p.transform.parent, p.name.StartsWith("Left") ? "LeftHand" : "RightHand", pencil, manager)).ToArray();
        var activity = Get<DeskWritingInteraction>(desk);
        const string materialPath = "Assets/Art/Prototype/Materials/WritingPaper.mat";
        var writingMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (writingMaterial == null) {
            writingMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(writingMaterial, materialPath);
        }
        Set(activity, "paperMaterial", writingMaterial);
        Set(activity, "session", UnityEngine.Object.FindFirstObjectByType<PrototypeSession>());
        Set(activity, "view", UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>());
        Set(activity, "pencil", pencil); Set(activity, "paper", paper); Set(activity, "grab", grab);
        var so = new SerializedObject(activity); var array = so.FindProperty("hands"); array.arraySize = hands.Length;
        for (int i=0; i<hands.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = hands[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    private static DeskWritingHand CreateHand(Transform parent, string hand, Transform pencil, XRInteractionManager manager)
    {
        var existing = parent.Find(hand + " Desk Grab");
        var root = existing != null ? existing.gameObject : new GameObject(hand + " Desk Grab");
        if (existing == null) Undo.RegisterCreatedObjectUndo(root, "Desk grab hand");
        root.SetActive(false); root.transform.SetParent(parent, false);
        string device = "<XRController>{" + hand + "}/";
        var driver = Get<TrackedPoseDriver>(root);
        driver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
        driver.positionInput = new InputActionProperty(new InputAction(hand + " pen position", InputActionType.Value, device + "pointerPosition", expectedControlType: "Vector3"));
        driver.rotationInput = new InputActionProperty(new InputAction(hand + " pen rotation", InputActionType.Value, device + "pointerRotation", expectedControlType: "Quaternion"));
        driver.trackingStateInput = new InputActionProperty(new InputAction(hand + " pen tracking", InputActionType.Value, device + "trackingState", expectedControlType: "Integer"));
        ControllerPoseBindings.Ensure(driver);
        var sphere = Get<SphereCollider>(root); sphere.radius = .095f; sphere.isTrigger = true;
        var direct = Get<XRDirectInteractor>(root);
        direct.improveAccuracyWithSphereCollider = true;
        direct.interactionManager = manager; direct.interactionLayers = 1 << 7;
        direct.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.StateChange;
        direct.selectInput = new XRInputButtonReader(hand + " grip", hand + " grip value", inputSourceMode: XRInputButtonReader.InputSourceMode.InputAction) {
            inputActionPerformed = new InputAction(hand + " grip", InputActionType.Button, device + "gripPressed"),
            inputActionValue = new InputAction(hand + " grip value", InputActionType.Value, device + "grip")
        };
        var cueTransform = root.transform.Find("Nearby pen cue");
        GameObject cue;
        if (cueTransform != null) cue = cueTransform.gameObject;
        else { cue = GameObject.CreatePrimitive(PrimitiveType.Sphere); cue.name = "Nearby pen cue"; Undo.RegisterCreatedObjectUndo(cue, "Pen reach cue"); UnityEngine.Object.DestroyImmediate(cue.GetComponent<Collider>()); }
        cue.transform.SetParent(root.transform, false); cue.transform.localScale = Vector3.one * .018f;
        cue.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Prototype/Materials/Paper.mat");
        var result = Get<DeskWritingHand>(root);
        Set(result, "interactor", direct); Set(result, "pencil", pencil); Set(result, "cue", cue.GetComponent<Renderer>());
        result.TrackingInput = new InputAction(hand + " pen tracked", InputActionType.Value, device + "isTracked");
        direct.enabled = false; cue.GetComponent<Renderer>().enabled = false;
        EditorUtility.SetDirty(result); root.SetActive(true);
        return result;
    }
    private static T Get<T>(GameObject go) where T : Component
    { var component = go.GetComponent<T>(); return component != null ? component : Undo.AddComponent<T>(go); }
    private static void Set(UnityEngine.Object target, string name, UnityEngine.Object value)
    { var so = new SerializedObject(target); so.FindProperty(name).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
}
