using System;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ClassroomPrototypeDesktopSetup
{
    [MenuItem("Prototype/14 Prepare Desktop and VR modes")]
    public static void Install()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode first.");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var opening = UnityEngine.Object.FindFirstObjectByType<ClassroomOpeningSequence>();
        var pull = UnityEngine.Object.FindFirstObjectByType<AttentionPullController>();
        var cue = UnityEngine.Object.FindFirstObjectByType<DistractionCueGraphic>(FindObjectsInactive.Include);
        if (session == null || director == null || opening == null || pull == null || cue == null)
            throw new InvalidOperationException("The classroom flow is incomplete.");
        var sessionData = new SerializedObject(session);
        var previousView = sessionData.FindProperty("look").objectReferenceValue as ClassroomViewController;
        var camera = previousView != null ? previousView.ViewCamera : null;
        if (camera == null) throw new InvalidOperationException("The current view camera is missing.");
        var legacy = camera.GetComponent<PhoneLookController>();
        var desktop = camera.GetComponent<DesktopLookController>();
        if (desktop == null)
        {
            desktop = Undo.AddComponent<DesktopLookController>(camera.gameObject);
            if (legacy != null)
            {
                var oldData = new SerializedObject(legacy);
                var newData = new SerializedObject(desktop);
                foreach (string property in new[] { "attentionOffset", "responsiveness", "pitchLimit", "dragDegreesPerPixel" })
                    newData.CopyFromSerializedProperty(oldData.FindProperty(property));
                newData.ApplyModifiedProperties();
            }
        }
        var mode = director.GetComponent<ExperienceModeController>();
        if (mode == null) mode = Undo.AddComponent<ExperienceModeController>(director.gameObject);
        Assign(mode, "desktopView", desktop);
        foreach (var component in new Component[] { session, director, opening, pull, cue })
            Assign(component, "look", mode);

        // The user's narrative remains unchanged. Device instructions are supplied by the view.
        string narrative = sessionData.FindProperty("introductionText").stringValue;
        const string oldControls = "\n\nHold the phone sideways and rotate physically to look around.\nYou can pause or stop at any time.";
        if (narrative.EndsWith(oldControls, StringComparison.Ordinal))
            narrative = narrative.Substring(0, narrative.Length - oldControls.Length);
        sessionData.Update();
        sessionData.FindProperty("introductionText").stringValue = narrative;
        sessionData.ApplyModifiedProperties();
        var message = sessionData.FindProperty("message").objectReferenceValue as TMP_Text;
        if (message != null)
        {
            Undo.RecordObject(message, "Update Desktop introduction");
            message.text = narrative + "\n\n" + desktop.IntroductionInstructions + "\nYou can pause or stop at any time.";
            EditorUtility.SetDirty(message);
        }
        var inputHint = sessionData.FindProperty("inputHint").objectReferenceValue as TMP_Text;
        if (inputHint != null)
        {
            Undo.RecordObject(inputHint, "Update Desktop controls");
            inputHint.text = desktop.InputHint;
            EditorUtility.SetDirty(inputHint);
        }
        if (legacy != null) Undo.DestroyObjectImmediate(legacy);
        EditorSceneManager.MarkSceneDirty(scene);
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = mode.gameObject;
        Debug.Log("Desktop/VR mode foundation installed. Desktop is ready; VR requires the next migration step.");
    }

    private static void Assign(UnityEngine.Object target, string name, UnityEngine.Object value)
    {
        var data = new SerializedObject(target);
        data.FindProperty(name).objectReferenceValue = value;
        data.ApplyModifiedProperties();
    }
}
