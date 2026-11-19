using System;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Incremental authoring: preserves the existing settings controls and authored subtitles.
public static class SubtitleAccessibilitySetup
{
    [MenuItem("Prototype/39 Apply subtitle accessibility")]
    public static void Install()
    {
        Apply();
        AssetDatabase.SaveAssets();
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    public static void Apply()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play before installing.");
        var menu = UnityEngine.Object.FindFirstObjectByType<ExperienceMenuController>();
        var comfort = UnityEngine.Object.FindFirstObjectByType<ExperienceComfortController>();
        if (menu == null || comfort == null) throw new InvalidOperationException("Comfort settings are required.");
        var panel = ExperienceComfortSetup.Ref<GameObject>(menu, "panel");
        var card = panel.transform.Find("Card");
        var row = card.Find("InstantSubtitles");
        if (row == null)
        {
            row = UnityEngine.Object.Instantiate(card.Find("Setting4").gameObject, card).transform;
            row.name = "InstantSubtitles";
            Undo.RegisterCreatedObjectUndo(row.gameObject, "Add instant subtitles setting");
            // Keep the existing row heights; recover space from the short instruction heading.
            ExperienceComfortSetup.Stretch((RectTransform)card.Find("Title"), new Vector2(0, .91f), Vector2.one);
            ExperienceComfortSetup.Stretch((RectTransform)card.Find("Instruction"), new Vector2(0, .83f), new Vector2(1, .90f));
            for (int i = 0; i < 7; i++)
            {
                float top = .82f - .09f * i;
                ExperienceComfortSetup.Stretch((RectTransform)(i == 6 ? row : card.Find("Setting" + i)),
                    new Vector2(0, top - .08f), new Vector2(1, top));
            }
        }
        var profile = ExperienceComfortSetup.Ref<ExperienceComfortProfile>(comfort, "profile");
        EditorUtility.SetDirty(profile);
        row.Find("Label").GetComponent<TMP_Text>().text = profile.instantSubtitlesLabel;
        var button = row.Find("Controls/Change").GetComponent<UnityEngine.UI.Button>();
        button.GetComponentInChildren<TMP_Text>().text = profile.disabledLabel;
        ExperienceComfortSetup.Set(menu, "instantSubtitlesButton", button);
        foreach (var component in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!(component is LectureSubtitlePresenter || component is ClassroomExperienceDirector ||
                component is ClassroomConversationController || component is InnerThoughtPresentation)) continue;
            var data = new SerializedObject(component);
            var writer = data.FindProperty("typewriter") ?? data.FindProperty("subtitleTypewriter");
            writer.FindPropertyRelative("comfort").objectReferenceValue = comfort;
            data.ApplyModifiedProperties();
        }
    }
}
