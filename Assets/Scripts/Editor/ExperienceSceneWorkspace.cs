using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ClassroomPrototype;

[InitializeOnLoad]
public static class ExperienceSceneWorkspace
{
    public const string Entry = "Assets/Scenes/SharedSystems.unity";
    public static readonly string[] Paths = { Entry, "Assets/Scenes/Classroom.unity", "Assets/Scenes/Homework.unity" };

    static ExperienceSceneWorkspace()
    {
        EditorSceneManager.sceneOpened += (_, __) => Preview();
        EditorSceneManager.sceneSaving += (scene, _) => SetPreview(scene, false);
        EditorSceneManager.sceneSaved += _ => Preview();
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    SetPreview(SceneManager.GetSceneAt(i), false);
            if (state == PlayModeStateChange.EnteredEditMode)
                Preview();
        };
        EditorApplication.delayCall += () =>
        {
            var entry = AssetDatabase.LoadAssetAtPath<SceneAsset>(Entry);
            if (entry != null)
                EditorSceneManager.playModeStartScene = entry;
            Preview();
        };
    }

    private static void SetPreview(Scene scene, bool value)
    {
        if (!scene.isLoaded)
            return;
        foreach (var root in scene.GetRootGameObjects())
        {
            var part = root.GetComponent<ExperienceScenePart>();
            if (part != null && part.content != null)
            {
                part.content.SetActive(value);
                // The bedroom starts hidden in gameplay, but must be visible while authoring.
                if (part.partId == 2)
                {
                    var bedroom = part.content.transform.Find("HomeworkEnvironment");
                    if (bedroom != null)
                        bedroom.gameObject.SetActive(value);
                }
            }
        }
    }

    public static void Preview()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;
        for (int i = 0; i < SceneManager.sceneCount; i++)
            SetPreview(SceneManager.GetSceneAt(i), true);
    }

    private static void Open(int index)
    {
        if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        EditorSceneManager.OpenScene(Paths[index], OpenSceneMode.Single);
        Preview();
    }

    [MenuItem("Tools/Open Tabs/Scenes/Shared systems")] public static void OpenShared() => Open(0);
    [MenuItem("Tools/Open Tabs/Scenes/Classroom")] public static void OpenClassroom() => Open(1);
    [MenuItem("Tools/Open Tabs/Scenes/Homework")] public static void OpenHomework() => Open(2);
    [MenuItem("Tools/Open Tabs/Scenes/Open all")]
    public static void OpenAll()
    {
        if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        EditorSceneManager.OpenScene(Paths[0], OpenSceneMode.Single);
        for (int i = 1; i < Paths.Length; i++)
            EditorSceneManager.OpenScene(Paths[i], OpenSceneMode.Additive);
        Preview();
    }
}
