using System;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// TEMPORARY teacher framing and foreground props; runtime camera tuning is serialized.
public static class PerspectivePresentationSetup
{
    [MenuItem("Prototype/30 Prepare desktop perspective camera and teacher framing")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play first.");
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var comfort = UnityEngine.Object.FindFirstObjectByType<ExperienceComfortController>();
        if (perspective == null || comfort == null) throw new InvalidOperationException("Prepare the teacher perspective and comfort setup first.");
        var data = new SerializedObject(perspective);
        data.FindProperty("comfort").objectReferenceValue = comfort;
        if (data.FindProperty("presentationRevision").intValue < 1)
        {
            Vector3 student = perspective.StudentSeat.position;
            perspective.TeacherSeat.position = new Vector3(student.x, student.y + .2f, student.z + 2.3f);
            perspective.TeacherSeat.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(student - perspective.TeacherSeat.position, Vector3.up), Vector3.up);
            data.FindProperty("animateDesktopTransitions").boolValue = true;
            data.FindProperty("desktopTravelSeconds").floatValue = 2.2f;
            data.FindProperty("desktopTravelHeight").floatValue = .15f;
            data.FindProperty("presentationRevision").intValue = 1;
            EditorUtility.SetDirty(perspective.TeacherSeat);
        }
        var label = perspective.Aaron.transform.Find("Name");
        if (label != null) label.rotation = Quaternion.LookRotation(label.position - perspective.TeacherSeat.position, Vector3.up);
        var props = GameObject.Find("TeacherContextProps")?.transform;
        if (props == null)
        {
            // Find inactive authored props too, so repeated installs do not duplicate them.
            foreach (var candidate in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (candidate.name == "TeacherContextProps") { props = candidate; break; }
        }
        if (props == null)
        {
            props = new GameObject("TeacherContextProps").transform;
            props.position = new Vector3(perspective.StudentSeat.position.x, .852f, perspective.StudentSeat.position.z + 1.1f);
            var folder = GameObject.CreatePrimitive(PrimitiveType.Cube);
            folder.name = "MissingAssignmentFolder_TEMP"; folder.transform.SetParent(props, false);
            folder.transform.localScale = new Vector3(.4f, .008f, .3f);
            UnityEngine.Object.DestroyImmediate(folder.GetComponent<Collider>());
            const string materialPath = "Assets/Art/Prototype/Materials/TeacherFolder_TEMP.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Prototype/Materials/StudentNavy.mat"));
                material.color = new Color(.75f, .64f, .42f); AssetDatabase.CreateAsset(material, materialPath);
            }
            folder.GetComponent<Renderer>().sharedMaterial = material;
            var text = new GameObject("Label", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            text.transform.SetParent(props, false); text.transform.localPosition = Vector3.up * .006f;
            text.transform.localRotation = Quaternion.Euler(90, 180, 0);
            text.rectTransform.sizeDelta = new Vector2(.37f, .26f); text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = .27f; text.alignment = TextAlignmentOptions.Center; text.color = new Color(.1f, .12f, .15f);
            text.text = "AARON\nMissing assignment";
        }
        data.FindProperty("teacherContextProps").objectReferenceValue = props.gameObject;
        data.ApplyModifiedProperties(); props.gameObject.SetActive(false);
        PrototypeConfigurationSetup.ValidateSceneReferences(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(perspective.gameObject.scene); EditorSceneManager.SaveScene(perspective.gameObject.scene);
    }
}
