using System;
using System.Linq;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ClassroomMeetingSetup
{
    [MenuItem("Prototype/22 Prepare return to meeting and second conversation")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play before installing.");
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var controller = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var people = GameObject.Find("PlaceholderArt/People")?.transform;
        var board = GameObject.Find("PlaceholderArt/Room/BoardText")?.GetComponent<TMPro.TMP_Text>();
        if (flow == null || perspective == null || controller == null || people == null || board == null)
            throw new InvalidOperationException("Open the classroom scene and install the first conversation first.");
        const string path = "Assets/Resources/ClassroomConversationTwo.asset";
        var content = AssetDatabase.LoadAssetAtPath<ClassroomConversation>(path);
        if (content == null)
        {
            content = ScriptableObject.CreateInstance<ClassroomConversation>();
            content.conversationId = "missing_assignment";
            content.difficultyLabel = "Task paralysis / Time blindness / Executive dysfunction / Rejection sensitivity";
            content.introduction = new[] {
                Line("Teacher", "We don't have to figure everything out right now. Which part feels hardest?", ConversationPose.Neutral),
                Line("Aaron", "I don't really know where to start. I think about everything I have to do, and then I run out of time.", ConversationPose.Hesitant),
                Line("Aaron", "Then I know you'll be disappointed that it isn't done, so I keep avoiding it.", ConversationPose.Withdrawn)
            };
            content.responses = new[] {
                new ConversationResponse {
                    id = "manage_time_better",
                    text = "You had enough time. You need to manage it better and make yourself start earlier.",
                    consequence = new[] { Line("Aaron", "I know. I'll try harder next time.", ConversationPose.Withdrawn) },
                    finalPose = ConversationPose.Withdrawn,
                    explanationTitle = "Still without a starting point",
                    explanation = "Aaron already knew that the assignment mattered. Starting felt overwhelming, and judging how much time remained was difficult. General advice to try harder or manage time better does not give him a clearer starting point. Feeling blamed can also make him less willing to explain the problem or ask for help.",
                    allowsProgress = false
                },
                new ConversationResponse {
                    id = "choose_first_step_together",
                    text = "It sounds like getting started and organizing the steps felt overwhelming. Would it help if we chose the first step together?",
                    consequence = new[] {
                        Line("Aaron", "I could read the first question and write down a few ideas.", ConversationPose.Relieved),
                        Line("Teacher", "Sounds like a good starting point. Let's check in again later.", ConversationPose.Relieved)
                    },
                    finalPose = ConversationPose.Relieved,
                    explanationTitle = "A first step and a check-in",
                    explanation = "Wanting to complete an assignment and being able to begin it are not always the same. Choosing one first step reduces the number of decisions Aaron must manage. The teacher avoids blame and offers a check-in, helping Aaron stay involved in solving the problem and leave with a specific plan.",
                    allowsProgress = true
                }
            };
            AssetDatabase.CreateAsset(content, path);
        }
        if (!content.Validate(out string reason)) throw new InvalidOperationException(reason);
        var first = AssetDatabase.LoadAssetAtPath<ClassroomConversation>("Assets/Resources/ClassroomConversationOne.asset");
        if (first == null || first.conversationId == content.conversationId) throw new InvalidOperationException("The two conversations need distinct IDs.");
        var definition = PrototypeConfigurationSetup.LoadOrCreateFlow();
        definition.Get(ExperienceFlowController.FlowStage.DialogueTwo).conversation = content;
        EditorUtility.SetDirty(definition);
        Set(perspective, "contextBoard", board);
        var data = new SerializedObject(perspective);
        var hidden = data.FindProperty("meetingHiddenObjects");
        if (hidden.arraySize == 0)
        {
            var students = people.Cast<Transform>().Where(t => t.name != "Teacher" && t.gameObject != perspective.Aaron).ToArray();
            hidden.arraySize = students.Length;
            for (int i = 0; i < students.Length; i++) hidden.GetArrayElementAtIndex(i).objectReferenceValue = students[i].gameObject;
            data.ApplyModifiedProperties();
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(flow.gameObject.scene);
        PrototypeConfigurationSetup.ConfigureScene();
        if (!EditorSceneManager.SaveScene(flow.gameObject.scene)) throw new InvalidOperationException("Scene save failed.");
        Debug.Log("Return to the private after-class meeting and second conversation installed. Existing content assets retained.");
    }
    private static ConversationLine Line(string speaker, string text, ConversationPose pose) => new ConversationLine {
        speaker = speaker, role = speaker == "Teacher" ? ConversationSpeaker.Teacher : ConversationSpeaker.Aaron, text = text, pose = pose };
    private static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
    { var data = new SerializedObject(target); data.FindProperty(field).objectReferenceValue = value; data.ApplyModifiedProperties(); }
}
