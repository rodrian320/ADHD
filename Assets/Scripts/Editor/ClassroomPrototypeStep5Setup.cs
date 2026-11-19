using System;
using System.Linq;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ClassroomPrototypeStep5Setup
{
    [MenuItem("Prototype/05 Animate placeholder characters")]
    public static void Install()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ClassroomPrototypeBuilder.ScenePath)
            throw new InvalidOperationException("Open ClassroomPrototype in Edit mode before adding character motion.");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var opening = UnityEngine.Object.FindFirstObjectByType<ClassroomOpeningSequence>();
        string[] names = { "Teacher", "TalkingStudent", "TalkingFriend", "FocusedStudent" };
        var people = names.Select(n => GameObject.Find("PlaceholderArt/People/" + n)?.transform).ToArray();
        var teacher = GameObject.Find("DistractionTargets/TeacherTarget/TeacherInstruction")?.GetComponent<AudioSource>();
        var greeting = GameObject.Find("DistractionTargets/TeacherTarget/TeacherGreeting")?.GetComponent<AudioSource>();
        var chat = GameObject.Find("DistractionTargets/TalkingTarget/ClassmateConversation")?.GetComponent<AudioSource>();
        if (session == null || opening == null || teacher == null || greeting == null || chat == null || people.Any(p => p == null))
            throw new InvalidOperationException("The complete classroom scene is required.");
        // Validate every untouched character before mutating the scene. Re-running preserves replacements.
        foreach (Transform person in people)
        {
            if (person.Find("PlaceholderVisual") != null)
                continue;
            var parts = person.Cast<Transform>().ToArray();
            if (parts.Count(p => p.name == "Arm") != 2 || person.Find("Head") == null || person.Find("Torso") == null)
                throw new InvalidOperationException(person.name + " has custom art. Keep it and set up its own Animator instead.");
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Animate placeholder characters");
        for (int i = 0; i < people.Length; i++)
        {
            Transform person = people[i];
            if (person.Find("PlaceholderVisual") != null)
                continue;
            var parts = person.Cast<Transform>().ToArray();
            Transform torso = person.Find("Torso");
            Transform headMesh = person.Find("Head");
            var arms = parts.Where(p => p.name == "Arm").OrderBy(p => p.localPosition.x).ToArray();
            Vector3 hipPosition = torso.localPosition - Vector3.up * 0.27f;
            Vector3 neckPosition = headMesh.localPosition - Vector3.up * 0.14f;
            Vector3 leftShoulder = arms[0].localPosition + Vector3.up * 0.23f;
            Vector3 rightShoulder = arms[1].localPosition + Vector3.up * 0.23f;

            Transform visual = Group("PlaceholderVisual", person, Vector3.zero);
            Transform body = Group("UpperBodyPivot", visual, hipPosition);
            Transform head = Group("HeadPivot", body, neckPosition - hipPosition);
            Transform left = Group("LeftShoulder", body, leftShoulder - hipPosition);
            Transform right = Group("RightShoulder", body, rightShoulder - hipPosition);
            foreach (Transform part in parts)
            {
                Transform parent = part == arms[0] ? left : part == arms[1] ? right :
                    part.name == "Head" || part.name == "Hair" || part.name == "Eye" ? head :
                    part.name == "Torso" ? body : visual;
                Undo.SetTransformParent(part, parent, "Group placeholder mesh");
            }
            var motion = Undo.AddComponent<PlaceholderCharacterMotion>(visual.gameObject);
            var settings = new SerializedObject(motion);
            settings.FindProperty("role").enumValueIndex = i;
            settings.FindProperty("session").objectReferenceValue = session;
            settings.FindProperty("opening").objectReferenceValue = opening;
            settings.FindProperty("speech").objectReferenceValue = i == 0 ? teacher : i < 3 ? chat : null;
            settings.FindProperty("greeting").objectReferenceValue = i == 0 ? greeting : null;
            settings.FindProperty("upperBody").objectReferenceValue = body;
            settings.FindProperty("head").objectReferenceValue = head;
            settings.FindProperty("leftArm").objectReferenceValue = left;
            settings.FindProperty("rightArm").objectReferenceValue = right;
            settings.FindProperty("phaseOffset").floatValue = i * 1.37f;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
        Undo.CollapseUndoOperations(undoGroup);
        PlayerSettings.Android.bundleVersionCode = Mathf.Max(5, PlayerSettings.Android.bundleVersionCode);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        PrototypeConfigurationSetup.ConfigureScene();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = people[0].gameObject;
        Debug.Log("Placeholder character motion is ready. Hide PlaceholderVisual when replacing a character.");
    }

    private static Transform Group(string name, Transform parent, Vector3 position)
    {
        var group = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(group, "Create motion pivot");
        group.transform.SetParent(parent, false);
        group.transform.localPosition = position;
        return group.transform;
    }
}
