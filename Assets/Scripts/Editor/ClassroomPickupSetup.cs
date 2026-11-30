using System;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class ClassroomPickupSetup
{
    [MenuItem("Prototype/44 Install phone and backpack pickup")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Exit Play first.");
        var writing = UnityEngine.Object.FindFirstObjectByType<DeskWritingInteraction>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var phone = GameObject.Find("PlaceholderArt/SequenceProps/Phone");
        var bag = GameObject.Find("PlaceholderArt/SequenceProps/Backpack");
        if (writing == null || mode == null || phone == null || bag == null) throw new InvalidOperationException("Open the classroom scene.");
        var props = new[] { Configure(phone, writing, mode, .18f), Configure(bag, writing, mode, 1f) };
        // Keep props inside comfortable seated reach, separated from the writing grip.
        Undo.RecordObject(phone.transform, "Seated phone placement");
        phone.transform.position = new Vector3(.52f, phone.transform.position.y, -.51f);
        Undo.RecordObject(bag.transform, "Seated backpack placement");
        bag.transform.position = new Vector3(-.62f, bag.transform.position.y, -.92f);
        var pen = writing.GrabInteractable;
        Undo.RecordObject(pen, "Consistent surface distance");
        pen.distanceCalculationMode = XRBaseInteractable.DistanceCalculationMode.ColliderVolume;
        Undo.RecordObject(pen.attachTransform, "Lower writing grip");
        pen.attachTransform.localPosition = new Vector3(0, 0, .065f);
        Get<SingleOwnerGrab>(writing.GrabInteractable.gameObject);
        // Keep the existing narrative target identity and its offset as the bag moves.
        var target = GameObject.Find("DistractionTargets/BackpackTarget");
        if (target != null) Undo.SetTransformParent(target.transform, bag.transform, "Follow pickup bag");
        foreach (var hand in UnityEngine.Object.FindObjectsByType<TrackedHandInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var data = new SerializedObject(hand); var array = data.FindProperty("pickupProps"); array.arraySize = props.Length;
            for (int i = 0; i < props.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = props[i];
            data.ApplyModifiedProperties();
        }
        var debug = UnityEngine.Object.FindFirstObjectByType<HandGrabDebug>();
        if (debug != null)
        {
            var data = new SerializedObject(debug);
            data.FindProperty("showPanel").boolValue = false; data.FindProperty("showReach").boolValue = false;
            data.FindProperty("writeLog").boolValue = true; data.ApplyModifiedProperties();
        }
        EditorSceneManager.MarkSceneDirty(phone.scene); EditorSceneManager.SaveScene(phone.scene);
    }
    private static T Get<T>(GameObject obj) where T : Component
    {
        var existing = obj.GetComponent<T>();
        return existing != null ? existing : Undo.AddComponent<T>(obj);
    }
    private static XRGrabInteractable Configure(GameObject obj, DeskWritingInteraction writing, ExperienceModeController mode, float mass)
    {
        var body = Get<Rigidbody>(obj); Undo.RecordObject(body, "Pickup physics");
        body.mass = mass; body.useGravity = true; body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate; body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        body.linearDamping = .8f; body.angularDamping = 3;
        var collider = Get<BoxCollider>(obj); Undo.RecordObject(collider, "Pickup collider");
        collider.center = obj.name == "Phone" ? Vector3.zero : new Vector3(0, .30f, -.025f);
        collider.size = obj.name == "Phone" ? new Vector3(.12f, .032f, .23f) : new Vector3(.4f, .64f, .31f);
        collider.isTrigger = false;
        // One stable shape; decorative pieces must not create extra physical contacts.
        foreach (var child in obj.GetComponentsInChildren<Collider>(true))
            if (child != collider) { Undo.RecordObject(child, "Pickup shape"); child.enabled = false; }
        var grab = Get<XRGrabInteractable>(obj); Undo.RecordObject(grab, "Pickup interaction");
        grab.distanceCalculationMode = XRBaseInteractable.DistanceCalculationMode.ColliderVolume;
        grab.interactionManager = writing.GrabInteractable.interactionManager;
        grab.interactionLayers = 1 << 7; grab.movementType = XRBaseInteractable.MovementType.Kinematic;
        grab.throwOnDetach = false; grab.attachEaseInTime = .12f;
        grab.useDynamicAttach = true; grab.matchAttachPosition = true; grab.matchAttachRotation = true;
        grab.selectMode = InteractableSelectMode.Single;
        grab.colliders.Clear(); grab.colliders.Add(collider);
        Get<SingleOwnerGrab>(obj);
        var pickup = Get<ClassroomPickupProp>(obj); var data = new SerializedObject(pickup);
        data.FindProperty("writing").objectReferenceValue = writing; data.FindProperty("mode").objectReferenceValue = mode;
        data.ApplyModifiedProperties();
        return grab;
    }
}
