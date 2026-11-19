using System;
using System.Linq;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// TEMP placeholder renderer bindings. Runtime timing, visual response and mixing use authored references/profile.
public static class AttentionMechanicsSetup
{
    [MenuItem("Prototype/36 Unify attention cues and teacher return")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play first.");
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var session = director.GetComponent<PrototypeSession>();
        // Session lives on the UI root in the current scene.
        if (session == null) session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var cues = director.GetComponent<AttentionCueController>();
        var comfort = director.GetComponent<ExperienceComfortController>();
        var profile = cues.Profile;
        ExperienceComfortSetup.Set(director, "attentionCues", cues);
        var data = new SerializedObject(director); var events = data.FindProperty("distractions");
        if (profile.mechanicsRevision < 1)
        {
            profile.minimumTeacherGain = .85f; profile.teacherGainWithDistraction = .9f; profile.teacherGainWithThought = .85f;
            profile.maximumStimulusGain = .65f; profile.thoughtVoiceGain = .85f;
            profile.subtleLighten = .12f; profile.strongLighten = .25f;
            profile.peripheralCuesEnabled = true; profile.peripheralStrengthScale = .3f;
            profile.returnAfterDistraction = true; profile.minimumReturnSeconds = .75f; profile.maximumReturnSeconds = 6;
            for (int i = 0; i < events.arraySize; i++) events.GetArrayElementAtIndex(i).FindPropertyRelative("returnToTeacher").boolValue = true;
            data.ApplyModifiedProperties();
            var prompt = ExperienceComfortSetup.Ref<GameObject>(cues, "returnPrompt");
            ExperienceComfortSetup.Stretch((RectTransform)prompt.transform, new Vector2(.65f, .72f), new Vector2(.95f, .78f));
            var vr = director.GetComponent<VRClassroomUI>(); var vrData = new SerializedObject(vr);
            var rectangles = vrData.FindProperty("rectLayouts");
            for (int i = 0; i < rectangles.arraySize; i++)
            {
                var item = rectangles.GetArrayElementAtIndex(i);
                if (item.FindPropertyRelative("target").objectReferenceValue != prompt.transform) continue;
                item.FindPropertyRelative("size").vector2Value = new Vector2(480, 50);
                item.FindPropertyRelative("position").vector2Value = new Vector2(340, 220);
            }
            vrData.ApplyModifiedProperties();
            profile.mechanicsRevision = 1; EditorUtility.SetDirty(profile);
        }
        var actors = UnityEngine.Object.FindObjectsByType<PlaceholderCharacterMotion>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var targets = Enumerable.Range(0, events.arraySize).SelectMany(i => new[] {
            events.GetArrayElementAtIndex(i).FindPropertyRelative("target").objectReferenceValue as Transform,
            events.GetArrayElementAtIndex(i).FindPropertyRelative("followUpTarget").objectReferenceValue as Transform,
            events.GetArrayElementAtIndex(i).FindPropertyRelative("endFocusTarget").objectReferenceValue as Transform
        }).Append(cues.TeacherTarget).Where(target => target != null).Distinct();
        foreach (var target in targets)
        {
            var visual = target.GetComponent<AttentionTargetVisual>();
            bool created = visual == null;
            if (created) visual = Undo.AddComponent<AttentionTargetVisual>(target.gameObject);
            ExperienceComfortSetup.Set(visual, "session", session); ExperienceComfortSetup.Set(visual, "guidance", cues);
            ExperienceComfortSetup.Set(visual, "comfort", comfort);
            if (!created) continue;
            var movingCar = Enumerable.Range(0, events.arraySize)
                .Where(i => events.GetArrayElementAtIndex(i).FindPropertyRelative("target").objectReferenceValue == target)
                .Select(i => events.GetArrayElementAtIndex(i).FindPropertyRelative("movingCar").objectReferenceValue as PassingCarStimulus)
                .FirstOrDefault(car => car != null);
            var visualRoot = movingCar != null ? ExperienceComfortSetup.Ref<Transform>(movingCar, "car") : target;
            // This geometric prop has a separate marker; seed the explicit renderer reference once.
            if (target.name == "BackpackTarget")
                visualRoot = GameObject.Find("PlaceholderArt/SequenceProps/Backpack").transform;
            var renderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                var actor = actors.OrderBy(candidate => Vector3.Distance(candidate.transform.position, target.position)).FirstOrDefault();
                if (actor != null) renderers = actor.GetComponentsInChildren<Renderer>(true);
            }
            // Notification screen has its own fade; do not have two components write its property block.
            renderers = renderers.Where(renderer => !renderer.name.Contains("NotificationScreen_TEMP")).ToArray();
            if (renderers.Length == 0) throw new InvalidOperationException("Assign attention renderers for " + target.name);
            var visualData = new SerializedObject(visual); var array = visualData.FindProperty("renderers"); array.arraySize = renderers.Length;
            for (int i = 0; i < renderers.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            visualData.ApplyModifiedProperties();
        }
        foreach (var motion in UnityEngine.Object.FindObjectsByType<ClassroomPropMotion>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            ExperienceComfortSetup.Set(motion, "guidance", cues);
        // Historical overlays are not alternate cue owners. Disabling the swarm must not re-enable them or camera pull.
        director.GetComponent<AttentionCloseupWindow>().enabled = false;
        director.GetComponent<AttentionDirectionHint>().enabled = false;
        director.GetComponent<AttentionPullController>().enabled = false;
        PrototypeConfigurationSetup.ValidateSceneReferences(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(director.gameObject.scene); EditorSceneManager.SaveScene(director.gameObject.scene);
    }
}
