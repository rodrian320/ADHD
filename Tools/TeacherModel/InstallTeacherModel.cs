using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ClassroomPrototype;

public static class InstallTeacherModel
{
    const string Source = "Assets/Art/Models/teacher animation fbx/teacher_animation.fbx";
    const string Folder = "Assets/Art/Models/TeacherRuntime";

    // Measure visible skin vertices, not the conservative animation culling bounds.
    static Bounds VisibleBounds(GameObject root)
    {
        bool first = true;
        Bounds bounds = default;
        foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var mesh = new Mesh();
            try
            {
                skin.BakeMesh(mesh, true);
                foreach (var vertex in mesh.vertices)
                {
                    var point = skin.transform.TransformPoint(vertex);
                    if (first) { bounds = new Bounds(point, Vector3.zero); first = false; }
                    else bounds.Encapsulate(point);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(mesh); }
        }
        if (first) throw new InvalidOperationException("Teacher has no skinned vertices.");
        return bounds;
    }

    public static object AlignAndVerify()
    {
        var parent = GameObject.Find("PlaceholderArt/People/Teacher").transform;
        var visual = parent.Find("TeacherVisual").gameObject;
        var renderers = parent.Find("PlaceholderVisual").GetComponentsInChildren<Renderer>(true);
        var target = renderers[0].bounds;
        foreach (var r in renderers) target.Encapsulate(r.bounds);
        var bounds = VisibleBounds(visual);
        visual.transform.localScale *= target.size.y / bounds.size.y;
        bounds = VisibleBounds(visual);
        visual.transform.position += new Vector3(parent.position.x - bounds.center.x, target.min.y - bounds.min.y, parent.position.z - bounds.center.z);
        bounds = VisibleBounds(visual);
        if (Mathf.Abs(bounds.size.y - target.size.y) > .001f || Mathf.Abs(bounds.min.y - target.min.y) > .001f)
            throw new InvalidOperationException("Teacher size alignment failed.");
        EditorSceneManager.MarkSceneDirty(visual.scene);
        EditorSceneManager.SaveScene(visual.scene);
        return new { height = bounds.size.y, originalHeight = target.size.y, soleY = bounds.min.y, scale = visual.transform.localScale.x, position = visual.transform.position.ToString() };
    }

    public static object Install()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != "Assets/Scenes/ClassroomPrototype.unity")
            throw new InvalidOperationException("Open ClassroomPrototype in edit mode.");
        var parent = GameObject.Find("PlaceholderArt/People/Teacher").transform;
        var old = parent.Find("PlaceholderVisual").gameObject;
        if (parent.Find("TeacherVisual") != null || AssetDatabase.IsValidFolder(Folder))
            throw new InvalidOperationException("Teacher replacement already exists; inspect before changing it.");
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
        var sourceClip = AssetDatabase.LoadAllAssetsAtPath(Source).OfType<AnimationClip>().Single(c => !c.name.StartsWith("__preview__"));
        var oldRenderers = old.GetComponentsInChildren<Renderer>();
        var target = oldRenderers[0].bounds;
        foreach (var renderer in oldRenderers) target.Encapsulate(renderer.bounds);
        var backup = "Library/TeacherReplacementBackup/" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
        System.IO.Directory.CreateDirectory(backup);
        System.IO.File.Copy(scene.path, backup + "/ClassroomPrototype.disk.unity");
        if (!EditorSceneManager.SaveScene(scene, backup + "/ClassroomPrototype.before.unity", true))
            throw new InvalidOperationException("Unable to create scene restore point.");

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Replace teacher with animated model");
        AssetDatabase.CreateFolder("Assets/Art/Models", "TeacherRuntime");
        var clip = UnityEngine.Object.Instantiate(sourceClip);
        clip.name = "TeacherIdle";
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, Folder + "/TeacherIdle.anim");
        var controller = AnimatorController.CreateAnimatorControllerAtPath(Folder + "/Teacher.controller");
        var state = controller.layers[0].stateMachine.AddState("Idle");
        state.motion = clip;
        controller.layers[0].stateMachine.defaultState = state;
        var visual = new GameObject("TeacherVisual");
        Undo.RegisterCreatedObjectUndo(visual, "Create teacher visual");
        visual.transform.SetParent(parent, false);
        var actor = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
        Undo.RegisterCreatedObjectUndo(actor, "Instantiate teacher model");
        actor.transform.SetParent(visual.transform, false);
        // The placeholder's eyes face -Z; the supplied teacher faces +Z.
        actor.transform.localRotation = Quaternion.Euler(0, 180, 0);
        var animator = actor.GetComponent<Animator>();
        if (animator == null) animator = Undo.AddComponent<Animator>(actor);
        var avatar = AvatarBuilder.BuildGenericAvatar(actor, "");
        if (!avatar.isValid) throw new InvalidOperationException("Invalid generic avatar.");
        avatar.name = "TeacherGeneric";
        AssetDatabase.CreateAsset(avatar, Folder + "/TeacherGeneric.asset");
        animator.avatar = avatar;
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        clip.SampleAnimation(actor, 0);
        var measured = VisibleBounds(actor);
        visual.transform.localScale = Vector3.one * (target.size.y / measured.size.y);
        measured = VisibleBounds(actor);
        // Preserve the original stance centre and sole height without stretching the character.
        visual.transform.position += new Vector3(parent.position.x - measured.center.x,
            target.min.y - measured.min.y, parent.position.z - measured.center.z);
        measured = VisibleBounds(actor);
        PrefabUtility.RecordPrefabInstancePropertyModifications(actor.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        foreach (var controllerObject in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ClassroomPerspectiveController>(true)))
        {
            var serialized = new SerializedObject(controllerObject);
            if (serialized.FindProperty("teacherVisual").objectReferenceValue != old)
                throw new InvalidOperationException("Unexpected teacher visibility reference.");
            serialized.FindProperty("teacherVisual").objectReferenceValue = visual;
            serialized.ApplyModifiedProperties();
        }
        Undo.RecordObject(old, "Disable placeholder teacher");
        old.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        Undo.CollapseUndoOperations(group);
        Selection.activeGameObject = visual;
        return new { backup, originalHeight = target.size.y, newHeight = measured.size.y,
            oldSoleY = target.min.y, newSoleY = measured.min.y,
            scale = visual.transform.localScale.x, clipSeconds = clip.length, avatarValid = avatar.isValid };
    }
}

