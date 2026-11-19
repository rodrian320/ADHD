using System;
using System.Linq;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Stage = ClassroomPrototype.ExperienceFlowController.FlowStage;

// TEMPORARY prototype authoring defaults. Existing conversation assets remain editable.
public static class ClassroomOpeningMeetingSetup
{
    [MenuItem("Prototype/25 Prepare teacher opening and classroom memory")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play before installing.");
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        if (flow == null || session == null || perspective == null) throw new InvalidOperationException("Install the experience flow and teacher seat first.");
        const string path = "Assets/Resources/ClassroomOpeningMeeting.asset";
        var content = AssetDatabase.LoadAssetAtPath<ClassroomConversation>(path);
        if (content == null)
        {
            content = ScriptableObject.CreateInstance<ClassroomConversation>();
            content.schemaVersion = 1; content.conversationId = "opening_missing_assignment"; content.mode = ConversationMode.Linear;
            content.introduction = new[] {
                Line("Teacher", ConversationSpeaker.Teacher, "Aaron, you're the only one who hasn't handed in the assignment. Can you tell me what happened?", ConversationPose.Neutral),
                Line("Aaron", ConversationSpeaker.Aaron, "I'm sorry, Mr. Jason. I was going to do it.", ConversationPose.Hesitant),
                Line("Teacher", ConversationSpeaker.Teacher, "You seemed to understand it in class. I'm not sure what's getting in the way.", ConversationPose.Hesitant),
                Line("Teacher", ConversationSpeaker.Teacher, "Aaron?", ConversationPose.Withdrawn),
                Line("Teacher", ConversationSpeaker.Teacher, "Are you listening?", ConversationPose.Withdrawn)
            };
            content.responses = Array.Empty<ConversationResponse>();
            AssetDatabase.CreateAsset(content, path);
        }
        if (!content.Validate(out string reason)) throw new InvalidOperationException(reason);
        var definition = flow.Definition;
        if (definition.Get(Stage.OpeningMeeting) == null)
            definition.steps = definition.steps.Concat(new[] { new ExperienceFlowStep {
                stage = Stage.OpeningMeeting, next = Stage.ClassroomMemory, kind = FlowStepKind.Conversation,
                heading = "Opening meeting", action = "Next", meetingContext = true, conversation = content
            } }).ToArray();
        if (definition.Get(Stage.ClassroomMemory) == null)
            definition.steps = definition.steps.Concat(new[] { new ExperienceFlowStep {
                stage = Stage.ClassroomMemory, next = Stage.Classroom, kind = FlowStepKind.Card, studentContext = true,
                heading = "Earlier, in Aaron's classroom", action = "Listen to the teacher",
                body = "You are now experiencing the earlier lesson from Aaron's seat.\n\nListen to the teacher and try to follow the assignment instructions."
            } }).ToArray();
        if (definition.designRevision < 1) definition.openingStage = Stage.OpeningMeeting;
        if (!definition.labels.Any(l => l.stage == Stage.OpeningMeeting)) definition.labels = definition.labels.Concat(new[] { new FlowStageLabel { stage = Stage.OpeningMeeting, text = "Opening meeting" } }).ToArray();
        if (!definition.labels.Any(l => l.stage == Stage.ClassroomMemory)) definition.labels = definition.labels.Concat(new[] { new FlowStageLabel { stage = Stage.ClassroomMemory, text = "Classroom memory" } }).ToArray();
        EditorUtility.SetDirty(definition);
        var viewData = new SerializedObject(perspective); viewData.FindProperty("startInMeeting").boolValue = true; viewData.ApplyModifiedProperties();
        var data = new SerializedObject(session);
        if (definition.designRevision < 1)
        {
            data.FindProperty("introductionTitle").stringValue = "Open Tabs - Teacher's perspective";
            data.FindProperty("introductionText").stringValue = "You are Aaron's teacher, Mr. Jason.\nAaron hasn't handed in his assignment. Again.\n\nYou are meeting him after class to understand what happened.";
        }
        data.FindProperty("showSceneBehindIntroduction").boolValue = true;
        data.ApplyModifiedProperties();
        var canvas = session.GetComponent<Canvas>(); var gm = flow.GetComponent<DeveloperFlowPanel>();
        var parent = canvas.transform.Find("DeveloperPanel/Content");
        var hint = parent.Find("Hint"); if (hint != null) hint.gameObject.SetActive(false);
        var tools = parent.Find("OpeningTools");
        if (tools == null)
        {
            var go = new GameObject("OpeningTools", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            go.layer = 5; go.transform.SetParent(parent, false); tools = go.transform;
            var rect = (RectTransform)tools; rect.anchorMin = new Vector2(0, .73f); rect.anchorMax = new Vector2(1, .81f); rect.offsetMin = rect.offsetMax = Vector2.zero;
            var layout = go.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>(); layout.spacing = 12;
            layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            var font = parent.GetComponentInChildren<TMP_Text>(true).font;
            PrototypeUIAuthoring.CreateButton("OpeningMeeting", tools, "Opening meeting", font, 20);
            PrototypeUIAuthoring.CreateButton("ClassroomMemory", tools, "Classroom memory", font, 20);
        }
        var gmData = new SerializedObject(gm);
        gmData.FindProperty("openingMeetingButton").objectReferenceValue = tools.Find("OpeningMeeting").GetComponent<UnityEngine.UI.Button>();
        gmData.FindProperty("memoryButton").objectReferenceValue = tools.Find("ClassroomMemory").GetComponent<UnityEngine.UI.Button>(); gmData.ApplyModifiedProperties();
        PrototypeConfigurationSetup.ConfigureScene();
        if (!definition.Validate(out reason)) throw new InvalidOperationException(reason);
        PrototypeConfigurationSetup.ValidateSceneReferences(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
        if (!EditorSceneManager.SaveScene(session.gameObject.scene)) throw new InvalidOperationException("Scene save failed.");
    }
    private static ConversationLine Line(string name, ConversationSpeaker role, string text, ConversationPose pose) => new ConversationLine { speaker = name, role = role, text = text, pose = pose };
}
