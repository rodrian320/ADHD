using System;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TransitionComfortSetup
{
    [MenuItem("Prototype/37 Prepare transition pause and seated VR continuity")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play first.");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var canvas = session.GetComponent<Canvas>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var memory = UnityEngine.Object.FindFirstObjectByType<ClassroomMemoryTransition>();
        ExperienceComfortSetup.Set(perspective, "interfaceCanvas", canvas);
        ExperienceComfortSetup.Set(memory, "interfaceCanvas", canvas);
        EditorUtility.SetDirty(ExperienceComfortSetup.Ref<MemoryTransitionProfile>(memory, "profile"));
        // Timings and the first memory's authored image/audio treatment are preserved.
        PrototypeConfigurationSetup.ValidateSceneReferences(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(perspective.gameObject.scene); EditorSceneManager.SaveScene(perspective.gameObject.scene);
    }
}
