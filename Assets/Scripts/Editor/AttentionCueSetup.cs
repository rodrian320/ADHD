using System;
using System.Linq;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// TEMPORARY cue appearance. Timing, gain, gaze thresholds and text live in a profile.
public static class AttentionCueSetup
{
    [MenuItem("Prototype/29 Prepare gradual attention cues")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play first.");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var view = director.GetComponent<ExperienceModeController>();
        var comfort = director.GetComponent<ExperienceComfortController>();
        const string path = "Assets/Resources/AttentionCues.asset";
        var profile = AssetDatabase.LoadAssetAtPath<AttentionCueProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<AttentionCueProfile>(); profile.returnPrompt = "Return to teacher.";
            AssetDatabase.CreateAsset(profile, path);
        }
        var guidance = director.GetComponent<AttentionCueController>();
        if (guidance == null) guidance = Undo.AddComponent<AttentionCueController>(director.gameObject);
        ExperienceComfortSetup.Set(guidance, "session", session); ExperienceComfortSetup.Set(guidance, "view", view);
        ExperienceComfortSetup.Set(guidance, "director", director); ExperienceComfortSetup.Set(guidance, "profile", profile);
        var events = new SerializedObject(director).FindProperty("distractions");
        // Return-to-teacher events already have an authored teacher target.
        ExperienceComfortSetup.Set(guidance, "teacherTarget", events.GetArrayElementAtIndex(3).FindPropertyRelative("target").objectReferenceValue);
        var hud = ExperienceComfortSetup.Ref<GameObject>(session, "hud"); var prompt = hud.transform.Find("ReturnToTeacherPrompt");
        if (prompt == null)
        {
            prompt = ExperienceComfortSetup.Rect("ReturnToTeacherPrompt", hud.transform, new Vector2(.32f, .57f), new Vector2(.68f, .63f));
            prompt.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(.04f, .06f, .08f, .9f);
            var text = ExperienceComfortSetup.Text("Text", prompt, profile.returnPrompt, TMP_Settings.defaultFontAsset, 25, Vector2.zero, Vector2.one);
            text.alignment = TextAlignmentOptions.Center;
        }
        ExperienceComfortSetup.Set(guidance, "returnPrompt", prompt.gameObject); ExperienceComfortSetup.Set(guidance, "returnPromptText", prompt.GetComponentInChildren<TMP_Text>(true));
        prompt.gameObject.SetActive(false);
        var swarm = director.GetComponent<AttentionSwarmHint>();
        ExperienceComfortSetup.Set(swarm, "guidance", guidance); ExperienceComfortSetup.Set(swarm, "comfort", comfort);
        foreach (var output in UnityEngine.Object.FindObjectsByType<ComfortAudioOutput>(FindObjectsInactive.Include, FindObjectsSortMode.None)) ExperienceComfortSetup.Set(output, "guidance", guidance);
        var vr = director.GetComponent<VRClassroomUI>(); var data = new SerializedObject(vr); var rectangles = data.FindProperty("rectLayouts");
        bool found = false;
        for (int i = 0; i < rectangles.arraySize; i++) found |= rectangles.GetArrayElementAtIndex(i).FindPropertyRelative("target").objectReferenceValue == prompt;
        if (!found)
        {
            rectangles.arraySize++; var item = rectangles.GetArrayElementAtIndex(rectangles.arraySize - 1);
            item.FindPropertyRelative("target").objectReferenceValue = prompt;
            item.FindPropertyRelative("size").vector2Value = new Vector2(600, 60);
            item.FindPropertyRelative("position").vector2Value = new Vector2(0, 35);
        }
        data.ApplyModifiedProperties();
        var phoneMotion = UnityEngine.Object.FindObjectsByType<ClassroomPropMotion>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .First(m => new SerializedObject(m).FindProperty("kind").enumValueIndex == 0);
        var screen = phoneMotion.transform.Find("NotificationScreen_TEMP");
        if (screen == null)
        {
            var original = phoneMotion.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name.IndexOf("Screen", StringComparison.OrdinalIgnoreCase) >= 0);
            if (original != null) screen = UnityEngine.Object.Instantiate(original.gameObject, original.transform.parent).transform;
            else
            {
                screen = GameObject.CreatePrimitive(PrimitiveType.Cube).transform; screen.SetParent(phoneMotion.transform, false);
                screen.localScale = new Vector3(.07f, .001f, .12f); screen.position = phoneMotion.transform.position + Vector3.up * .014f;
                UnityEngine.Object.DestroyImmediate(screen.GetComponent<Collider>());
            }
            screen.name = "NotificationScreen_TEMP"; screen.position += Vector3.up * .002f;
            const string materialPath = "Assets/Art/Prototype/Materials/PhoneNotification_TEMP.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null) { material = new Material(Shader.Find("Unlit/Color")); material.color = new Color(.3f, .65f, .7f); AssetDatabase.CreateAsset(material, materialPath); }
            screen.GetComponent<Renderer>().sharedMaterial = material;
        }
        ExperienceComfortSetup.Set(phoneMotion, "notificationScreen", screen.GetComponent<Renderer>()); ExperienceComfortSetup.Set(phoneMotion, "comfort", comfort);
        var phoneData = new SerializedObject(phoneMotion); phoneData.FindProperty("screenLitColor").colorValue = new Color(.3f, .65f, .7f); phoneData.ApplyModifiedProperties();
        screen.gameObject.SetActive(false);
        PrototypeConfigurationSetup.ValidateSceneReferences(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(session.gameObject.scene); EditorSceneManager.SaveScene(session.gameObject.scene);
    }
}
