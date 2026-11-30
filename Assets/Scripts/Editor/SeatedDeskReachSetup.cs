using System;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SeatedDeskReachSetup
{
    [MenuItem("Prototype/43 Apply seated desk reach")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Exit Play first.");
        var writing = UnityEngine.Object.FindFirstObjectByType<DeskWritingInteraction>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        if (writing == null || perspective == null) throw new InvalidOperationException("Open the classroom scene.");
        var desk = writing.transform;
        var paper = desk.Find("Paper"); var chair = desk.Find("ChairSeat"); var top = desk.Find("Top");
        if (paper == null || chair == null || top == null) throw new InvalidOperationException("Desk references missing.");
        var seat = perspective.StudentSeat;
        Undo.RecordObject(seat, "Seated view position");
        var seatLocal = desk.InverseTransformPoint(seat.position);
        seatLocal.z = chair.localPosition.z;
        seat.position = desk.TransformPoint(seatLocal);
        // Keep the full sheet on the desktop, with a 3.5 cm margin at the near edge.
        float paperZ = top.localPosition.z - top.localScale.z * .5f + paper.localScale.z * .5f + .035f;
        Vector3 shift = new Vector3(0, 0, paperZ - paper.localPosition.z);
        foreach (var prop in new[] { paper, writing.Pencil, desk.Find("FirstStepPlaceholder") })
        {
            if (prop == null) continue;
            Undo.RecordObject(prop, "Bring desk props within seated reach");
            prop.localPosition += shift;
        }
        foreach (var hand in UnityEngine.Object.FindObjectsByType<TrackedHandInteraction>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var data = new SerializedObject(hand); data.FindProperty("seatedGrabRadius").floatValue = .30f; data.ApplyModifiedProperties();
            var sphere = hand.GrabInteractor.GetComponent<SphereCollider>();
            Undo.RecordObject(sphere, "Seated pen reach"); sphere.radius = .30f;
        }
        EditorSceneManager.MarkSceneDirty(desk.gameObject.scene);
        EditorSceneManager.SaveScene(desk.gameObject.scene);
    }
}
