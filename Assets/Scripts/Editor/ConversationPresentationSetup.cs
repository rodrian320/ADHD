using System;
using System.Linq;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// TEMPORARY placeholder geometry and one-time narrative presentation defaults.
public static class ConversationPresentationSetup
{
    [MenuItem("Prototype/28 Prepare dialogue replay and placeholder consequences")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play first.");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var controller = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var flow = controller.GetComponent<ExperienceFlowController>();
        var canvas = session.GetComponent<Canvas>();
        const string layoutPath = "Assets/Resources/ConversationPresentation.asset";
        var layout = AssetDatabase.LoadAssetAtPath<ConversationPresentationProfile>(layoutPath);
        if (layout == null)
        {
            layout = ScriptableObject.CreateInstance<ConversationPresentationProfile>();
            layout.dialogueMin = new Vector2(.1f, .025f); layout.dialogueMax = new Vector2(.9f, .38f);
            layout.informationMin = new Vector2(.1f, .025f); layout.informationMax = new Vector2(.9f, .57f);
            AssetDatabase.CreateAsset(layout, layoutPath);
        }
        ExperienceComfortSetup.Set(controller, "panelLayout", layout);
        var content = AssetDatabase.LoadAssetAtPath<ExperienceUIContent>("Assets/Resources/ExperienceUI.asset");
        if (string.IsNullOrWhiteSpace(content.replayPrompt))
        {
            content.replayHeading = "Try a different response";
            content.replayPrompt = "Try the conversation again and see how a different response affects Aaron.";
            content.replayAction = "Try the conversation again"; EditorUtility.SetDirty(content);
        }
        var pose = ExperienceComfortSetup.Ref<AaronConversationPose>(controller, "aaronPose");
        var exit = GameObject.Find("AaronConversationExit")?.transform;
        if (exit == null)
        {
            exit = new GameObject("AaronConversationExit").transform;
            exit.position = pose.transform.position + new Vector3(.95f, 0, -2.6f);
        }
        var waypoint = GameObject.Find("AaronConversationAisle")?.transform;
        if (waypoint == null)
        {
            waypoint = new GameObject("AaronConversationAisle").transform;
            waypoint.position = pose.transform.position + new Vector3(.95f, 0, 0);
        }
        ExperienceComfortSetup.Set(pose, "exitTarget", exit); ExperienceComfortSetup.Set(pose, "exitWaypoint", waypoint);
        var desk = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(t => t.name == "Desk_0_1");
        var mark = desk.Find("FirstStepPlaceholder");
        if (mark == null)
        {
            mark = new GameObject("FirstStepPlaceholder", typeof(TextMeshPro)).transform;
            mark.SetParent(desk, false); mark.position = desk.Find("Paper").position + Vector3.up * .008f;
            mark.rotation = Quaternion.Euler(90, 0, 0);
            var text = mark.GetComponent<TextMeshPro>(); text.font = TMP_Settings.defaultFontAsset; text.fontSize = .35f;
            text.rectTransform.sizeDelta = new Vector2(.33f, .3f); text.alignment = TextAlignmentOptions.Center; text.color = new Color(.1f, .15f, .2f);
            text.text = "Essay notes\n__________\n__________";
        }
        mark.gameObject.SetActive(false); ExperienceComfortSetup.Set(pose, "writingMark", mark.gameObject);
        var vr = controller.GetComponent<VRClassroomUI>(); ExperienceComfortSetup.Set(vr, "conversation", controller);
        foreach (string name in new[] { "ClassroomOpeningMeeting", "ClassroomConversationOne", "ClassroomConversationTwo" })
        {
            var conversation = AssetDatabase.LoadAssetAtPath<ClassroomConversation>("Assets/Resources/" + name + ".asset");
            if (conversation.schemaVersion >= 3) continue;
            if (name == "ClassroomConversationTwo") conversation.responses[1].choiceText = "It sounds overwhelming. Would it help if we chose the first step together?";
            if (conversation.schemaVersion >= 2) { conversation.schemaVersion = 3; EditorUtility.SetDirty(conversation); continue; }
            foreach (var line in conversation.introduction) line.holdAfterSeconds = .4f;
            if (conversation.mode == ConversationMode.Linear)
            {
                conversation.introduction[3].pauseBeforeSeconds = 1.4f;
                conversation.introduction[4].pauseBeforeSeconds = .7f;
            }
            else
            {
                foreach (var line in conversation.introduction.Where(l => l.role == ConversationSpeaker.Aaron)) line.pauseBeforeSeconds = .7f;
                foreach (var response in conversation.responses) response.reactionSeconds = 1.4f;
                if (name == "ClassroomConversationOne")
                {
                    conversation.responses[1].endAction = ConversationAction.ReturnToPage; conversation.responses[1].reactionSeconds = 2.5f;
                }
                else
                {
                    conversation.responses[0].difficultyLabel = "Task paralysis / Time blindness / Rejection sensitivity";
                    conversation.responses[1].difficultyLabel = "Task paralysis / Time blindness / Executive dysfunction / Rejection sensitivity";
                    foreach (var response in conversation.responses) { response.endAction = ConversationAction.Leave; response.reactionSeconds = 3.5f; }
                }
            }
            conversation.schemaVersion = 3; EditorUtility.SetDirty(conversation);
        }
        foreach (var button in canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true)) AddOutline(button);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(session.gameObject.scene); EditorSceneManager.SaveScene(session.gameObject.scene);
    }
    private static void AddOutline(UnityEngine.UI.Button button)
    {
        if (button.GetComponent<UIButtonOutline>() != null) return;
        var outline = ExperienceComfortSetup.Rect("HoverOutline", button.transform, Vector2.zero, Vector2.one);
        // Four non-interactive strips make the hover state readable without colour alone.
        Border("Top", outline, new Vector2(0, .97f), Vector2.one);
        Border("Bottom", outline, Vector2.zero, new Vector2(1, .03f));
        Border("Left", outline, Vector2.zero, new Vector2(.008f, 1));
        Border("Right", outline, new Vector2(.992f, 0), Vector2.one);
        var component = Undo.AddComponent<UIButtonOutline>(button.gameObject); ExperienceComfortSetup.Set(component, "outline", outline.gameObject);
        outline.gameObject.SetActive(false);
    }
    private static void Border(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var image = ExperienceComfortSetup.Rect(name, parent, min, max).gameObject.AddComponent<UnityEngine.UI.Image>();
        image.color = new Color(1, .9f, .65f); image.raycastTarget = false;
    }
}
