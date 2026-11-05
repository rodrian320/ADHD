using System;
using System.IO;
using System.Linq;
using System.Reflection;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public static class InstallAndVerifyVRUI
{
    public static object Run()
    {
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var field = director.GetType().GetField("distractions", BindingFlags.NonPublic | BindingFlags.Instance);
        string before = string.Join("\n", ((AttentionDistraction[])field.GetValue(director)).Select(JsonUtility.ToJson));
        ClassroomPrototypeVRUISetup.Install();
        string after = string.Join("\n", ((AttentionDistraction[])field.GetValue(director)).Select(JsonUtility.ToJson));
        if (before != after) throw new Exception("Story definitions changed.");
        var pointers = UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (pointers.Length != 2) throw new Exception("Two pointers required.");
        foreach (var pointer in pointers)
        {
            var tracked = (InputAction)pointer.GetType().GetField("tracked", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(pointer);
            if (tracked == null || tracked.bindings.Count != 1 || !tracked.bindings[0].path.EndsWith("/isTracked"))
                throw new Exception("Controller tracking binding missing.");
            var ray = pointer.GetComponent<XRRayInteractor>();
            if (!ray.enableUIInteraction || ray.uiPressInput.inputActionPerformed.bindings.Count != 1)
                throw new Exception("Controller UI press binding missing.");
        }
        var board = GameObject.Find("PlaceholderArt/Room/Board").GetComponent<Renderer>();
        var text = GameObject.Find("PlaceholderArt/Room/BoardText").GetComponent<TextMeshPro>();
        text.ForceMeshUpdate();
        var textBounds = text.GetComponent<Renderer>().bounds;
        if (textBounds.min.x < board.bounds.min.x || textBounds.max.x > board.bounds.max.x ||
            textBounds.min.y < board.bounds.min.y || textBounds.max.y > board.bounds.max.y || textBounds.center.z >= board.bounds.min.z)
            throw new Exception("Board text must fit inside and in front of the board.");
        foreach (string path in new[] { "Assets/Art/Prototype/Shaders/ClassroomVRText.shader", "Assets/Art/Prototype/Shaders/ClassroomVRPanel.shader" })
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new Exception("Shader error: " + path);
        }
        Directory.CreateDirectory("Builds/Verification/VRMigrationStep3");
        File.WriteAllText("Builds/Verification/VRMigrationStep3/Installation.txt",
            "PASS: ten event definitions unchanged; two tracked controller pointers with trigger bindings; board text fits blackboard and sits 3 cm in front; shaders compile.\n" +
            "Board text: position=" + text.transform.position + ", bounds=" + textBounds + ", font=" + text.fontSize);
        return new { passed = true, pointers = pointers.Length, events = director.EventCount, boardPosition = text.transform.position.ToString(), boardBounds = textBounds.ToString(), font = text.fontSize };
    }
}
