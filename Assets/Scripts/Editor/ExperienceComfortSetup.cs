using System;
using System.Collections.Generic;
using System.Linq;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// TEMPORARY placeholder authoring. Text, bindings and tuning are serialized for runtime use.
public static class ExperienceComfortSetup
{
    [MenuItem("Prototype/26 Prepare comfort settings and participant menus")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play before installing.");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var canvas = session.GetComponent<Canvas>();
        var font = canvas.GetComponentInChildren<TMP_Text>(true).font;
        const string path = "Assets/Resources/ExperienceComfort.asset";
        var profile = AssetDatabase.LoadAssetAtPath<ExperienceComfortProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<ExperienceComfortProfile>();
            profile.title = "Open Tabs"; profile.setupTitle = "Get comfortable"; profile.settingsTitle = "Settings";
            profile.instructions = "Adjust the experience to suit you. Your settings also apply when you restart.";
            profile.practicePrompt = "Point either controller at Test selection and press the trigger. You can adjust these settings again from Pause.";
            profile.practiceComplete = "Selection received. Sit comfortably, then begin when you are ready.";
            profile.subtitleLabel = "Subtitle size"; profile.dialogueLabel = "Dialogue volume"; profile.effectsLabel = "Sound effects";
            profile.visualLabel = "Reduced visual intensity"; profile.audioLabel = "Reduced audio intensity"; profile.handLabel = "Preferred controller";
            profile.settingsAction = "Settings"; profile.exitAction = "Exit Experience"; profile.restartSceneAction = "Restart Scene";
            profile.resetAction = "Reset seated view"; profile.practiceAction = "Test selection"; profile.beginAction = "Begin story"; profile.backAction = "Back";
            profile.enabledLabel = "On"; profile.disabledLabel = "Off";
            profile.leftLabel = "Left"; profile.rightLabel = "Right"; profile.eitherLabel = "Either";
            profile.subtitleSizeNames = new[] { "Small", "Standard", "Large" }; profile.subtitleSizeScales = new[] { .85f, 1f, 1.15f };
            AssetDatabase.CreateAsset(profile, path);
        }
        if (profile.handLabel == "Controller hand") { profile.handLabel = "Preferred controller"; EditorUtility.SetDirty(profile); }
        var comfort = flow.GetComponent<ExperienceComfortController>();
        if (comfort == null) comfort = Undo.AddComponent<ExperienceComfortController>(flow.gameObject);
        Set(comfort, "profile", profile);
        var director = flow.GetComponent<ClassroomExperienceDirector>();
        var directorData = new SerializedObject(director);
        var speech = new HashSet<AudioSource> { Ref<AudioSource>(director, "teacherInstruction"), Ref<AudioSource>(director, "innerVoice") };
        var conversation = flow.GetComponent<ClassroomConversationController>();
        speech.Add(Ref<AudioSource>(conversation, "teacherVoice")); speech.Add(Ref<AudioSource>(conversation, "aaronVoice"));
        var events = directorData.FindProperty("distractions");
        for (int i = 0; i < events.arraySize; i++)
        {
            var item = events.GetArrayElementAtIndex(i);
            if (item.FindPropertyRelative("waitForStimulusSpeech").boolValue) speech.Add(item.FindPropertyRelative("sound").objectReferenceValue as AudioSource);
            foreach (string field in new[] { "beforeDialogue", "afterDialogue" })
            {
                var lines = item.FindPropertyRelative(field);
                for (int n = 0; n < lines.arraySize; n++) speech.Add(lines.GetArrayElementAtIndex(n).FindPropertyRelative("source").objectReferenceValue as AudioSource);
            }
        }
        var comfortData = new SerializedObject(comfort);
        var sources = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < sources.Length; i++)
        {
            var output = sources[i].GetComponent<ComfortAudioOutput>();
            if (output == null) output = Undo.AddComponent<ComfortAudioOutput>(sources[i].gameObject);
            Set(output, "comfort", comfort);
            var outputData = new SerializedObject(output); outputData.FindProperty("kind").enumValueIndex = (int)(speech.Contains(sources[i]) ? ExperienceAudioKind.Dialogue : ExperienceAudioKind.Effect); outputData.ApplyModifiedProperties();
        }
        var texts = new[] { Ref<TMP_Text>(director, "dialogueText"), Ref<TMP_Text>(director, "dialogueSpeaker"), Ref<TMP_Text>(director, "innerThoughtText"), Ref<TMP_Text>(conversation, "message") };
        var subtitles = comfortData.FindProperty("subtitles");
        var allTexts = texts.Concat(Enumerable.Range(0, subtitles.arraySize).Select(i => subtitles.GetArrayElementAtIndex(i).objectReferenceValue as TMP_Text)).Where(t => t != null).Distinct().ToArray();
        subtitles.arraySize = allTexts.Length;
        for (int i = 0; i < allTexts.Length; i++) subtitles.GetArrayElementAtIndex(i).objectReferenceValue = allTexts[i];
        comfortData.ApplyModifiedProperties();
        var overlays = comfortData.FindProperty("visualOverlays"); overlays.arraySize = 1;
        overlays.GetArrayElementAtIndex(0).objectReferenceValue = ExperienceComfortSetup.Ref<GameObject>(conversation, "dimmer").GetComponent<UnityEngine.UI.Image>();
        comfortData.ApplyModifiedProperties();

        var menu = flow.GetComponent<ExperienceMenuController>();
        if (menu == null) menu = Undo.AddComponent<ExperienceMenuController>(flow.gameObject);
        var learning = flow.GetComponent<ExperienceLearningSession>();
        if (learning == null) learning = Undo.AddComponent<ExperienceLearningSession>(flow.gameObject);
        Set(learning, "session", session); Set(learning, "flow", flow); Set(learning, "conversation", conversation);
        Set(learning, "quiz", flow.GetComponent<LearningQuizController>()); Set(learning, "ending", flow.GetComponent<ExperienceEndingController>());
        Set(menu, "session", session); Set(menu, "flow", flow); Set(menu, "view", flow.GetComponent<ExperienceModeController>()); Set(menu, "comfort", comfort);
        var root = canvas.transform.Find("ComfortSettings");
        if (root == null)
        {
            root = Rect("ComfortSettings", canvas.transform, Vector2.zero, Vector2.one);
            var background = root.gameObject.AddComponent<UnityEngine.UI.Image>(); background.color = new Color(.025f, .045f, .06f, .98f);
            var card = Rect("Card", root, new Vector2(.08f, .04f), new Vector2(.92f, .96f));
            Text("Title", card, profile.setupTitle, font, 34, new Vector2(0, .89f), Vector2.one);
            Text("Instruction", card, profile.practicePrompt, font, 23, new Vector2(0, .77f), new Vector2(1, .9f));
            string[] labels = { profile.subtitleLabel, profile.dialogueLabel, profile.effectsLabel, profile.visualLabel, profile.audioLabel, profile.handLabel };
            for (int i = 0; i < labels.Length; i++)
            {
                float top = .76f - i * .095f;
                var row = Rect("Setting" + i, card, new Vector2(0, top - .08f), new Vector2(1, top));
                Text("Label", row, labels[i], font, 25, Vector2.zero, new Vector2(.53f, 1));
                var controls = Rect("Controls", row, new Vector2(.55f, 0), Vector2.one);
                var horizontal = controls.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>(); horizontal.spacing = 8;
                horizontal.childControlWidth = horizontal.childControlHeight = horizontal.childForceExpandWidth = horizontal.childForceExpandHeight = true;
                if (i < 3)
                {
                    PrototypeUIAuthoring.CreateButton("Decrease", controls, "-", font, 27);
                    var value = Text("Value", controls, "", font, 25, Vector2.zero, Vector2.one);
                    value.alignment = TextAlignmentOptions.Center; value.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 2;
                    PrototypeUIAuthoring.CreateButton("Increase", controls, "+", font, 27);
                }
                else PrototypeUIAuthoring.CreateButton("Change", controls, "", font, 24);
            }
            var actions = Rect("Actions", card, new Vector2(0, .075f), new Vector2(1, .16f));
            var layout = actions.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>(); layout.spacing = 12;
            layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            PrototypeUIAuthoring.CreateButton("Reset", actions, profile.resetAction, font, 23);
            PrototypeUIAuthoring.CreateButton("Practice", actions, profile.practiceAction, font, 23);
            var done = PrototypeUIAuthoring.CreateButton("Done", card, profile.beginAction, font, 25);
            Stretch((RectTransform)done.transform, new Vector2(.25f, -.015f), new Vector2(.75f, .055f));
        }
        var cardRoot = root.Find("Card");
        cardRoot.Find("Setting5/Label").GetComponent<TMP_Text>().text = profile.handLabel;
        Set(menu, "panel", root.gameObject); Set(menu, "title", cardRoot.Find("Title").GetComponent<TMP_Text>()); Set(menu, "instruction", cardRoot.Find("Instruction").GetComponent<TMP_Text>());
        var menuData = new SerializedObject(menu);
        foreach (string field in new[] { "decreaseButtons", "increaseButtons", "values" })
        {
            var array = menuData.FindProperty(field); array.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                string child = field == "values" ? "Value" : field == "decreaseButtons" ? "Decrease" : "Increase";
                var target = cardRoot.Find("Setting" + i + "/Controls/" + child);
                array.GetArrayElementAtIndex(i).objectReferenceValue = field == "values" ? (UnityEngine.Object)target.GetComponent<TMP_Text>() : target.GetComponent<UnityEngine.UI.Button>();
            }
        }
        menuData.ApplyModifiedProperties();
        Set(menu, "visualsButton", cardRoot.Find("Setting3/Controls/Change").GetComponent<UnityEngine.UI.Button>());
        Set(menu, "audioButton", cardRoot.Find("Setting4/Controls/Change").GetComponent<UnityEngine.UI.Button>());
        Set(menu, "handButton", cardRoot.Find("Setting5/Controls/Change").GetComponent<UnityEngine.UI.Button>());
        Set(menu, "resetButton", cardRoot.Find("Actions/Reset").GetComponent<UnityEngine.UI.Button>()); Set(menu, "practiceButton", cardRoot.Find("Actions/Practice").GetComponent<UnityEngine.UI.Button>());
        cardRoot.Find("Actions/Reset").gameObject.SetActive(false);
        Set(menu, "doneButton", cardRoot.Find("Done").GetComponent<UnityEngine.UI.Button>());
        var footer = Ref<UnityEngine.UI.Button>(session, "primaryButton").transform.parent;
        Set(menu, "settingsButton", Button("Settings", footer, profile.settingsAction, font));
        footer.Find("Settings").gameObject.SetActive(false);
        var pauseActions = footer.parent.Find("PauseActions");
        if (pauseActions == null)
        {
            pauseActions = Rect("PauseActions", footer.parent, Vector2.zero, Vector2.one);
            pauseActions.SetSiblingIndex(footer.GetSiblingIndex() + 1);
            var row = pauseActions.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>(); row.spacing = 12;
            row.childControlWidth = row.childControlHeight = row.childForceExpandWidth = row.childForceExpandHeight = true;
            var element = pauseActions.gameObject.AddComponent<UnityEngine.UI.LayoutElement>(); element.minHeight = element.preferredHeight = 66;
        }
        foreach (string name in new[] { "ResetView", "RestartScene" })
        { var existing = footer.Find(name); if (existing != null) existing.SetParent(pauseActions, false); }
        Set(menu, "resetViewButton", Button("ResetView", pauseActions, profile.resetAction, font));
        Set(menu, "restartSceneButton", Button("RestartScene", pauseActions, profile.restartSceneAction, font));
        Set(menu, "pauseActions", pauseActions.gameObject); pauseActions.gameObject.SetActive(false);
        Set(menu, "exitButton", Button("ExitExperience", footer, profile.exitAction, font));
        var pause = Button("ParticipantPause", canvas.transform, "Pause", font);
        Stretch((RectTransform)pause.transform, new Vector2(.8f, .91f), new Vector2(.97f, .985f)); Set(menu, "floatingPauseButton", pause); pause.gameObject.SetActive(false);
        Set(session, "menus", menu); Set(flow.GetComponent<VRClassroomUI>(), "menus", menu);
        foreach (var pointer in UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Set(pointer, "comfort", comfort); var data = new SerializedObject(pointer);
            data.FindProperty("leftHand").boolValue = pointer.name.Contains("Left"); data.ApplyModifiedProperties();
        }
        var sessionData = new SerializedObject(session); sessionData.FindProperty("introductionTitle").stringValue = profile.title;
        sessionData.FindProperty("introductionText").stringValue = "You begin as Aaron's teacher, Mr. Jason.\n\nChoose Begin to adjust comfort and controls before the story.";
        sessionData.ApplyModifiedProperties();
        var presentation = AssetDatabase.LoadAssetAtPath<ExperienceUIContent>("Assets/Resources/ExperienceUI.asset");
        presentation.begin = "Begin Experience";
        presentation.vrIntroduction = "Look around naturally. Point a controller and press the trigger to select. Use Pause whenever you need a break.";
        presentation.vrHint = "Point and press trigger to select. B / Y: back when available."; EditorUtility.SetDirty(presentation);
        foreach (var text in canvas.GetComponentsInChildren<TMP_Text>(true)) if (text.text == "CLASSROOM EXPERIENCE") text.text = "OPEN TABS";
        root.gameObject.SetActive(false);
        SubtitleAccessibilitySetup.Apply();
        PrototypeConfigurationSetup.ConfigureScene(); PrototypeConfigurationSetup.ValidateSceneReferences();
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(session.gameObject.scene); EditorSceneManager.SaveScene(session.gameObject.scene);
    }
    internal static T Ref<T>(UnityEngine.Object target, string name) where T : UnityEngine.Object => new SerializedObject(target).FindProperty(name).objectReferenceValue as T;
    internal static void Set(UnityEngine.Object target, string name, UnityEngine.Object value)
    { var data = new SerializedObject(target); data.FindProperty(name).objectReferenceValue = value; data.ApplyModifiedProperties(); }
    internal static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    { var go = new GameObject(name, typeof(RectTransform)); go.layer = 5; go.transform.SetParent(parent, false); var rect = (RectTransform)go.transform; Stretch(rect, min, max); return rect; }
    internal static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    internal static TMP_Text Text(string name, Transform parent, string value, TMP_FontAsset font, float size, Vector2 min, Vector2 max)
    { var text = Rect(name, parent, min, max).gameObject.AddComponent<TextMeshProUGUI>(); text.font = font; text.fontSize = size; text.text = value; text.color = Color.white; text.alignment = TextAlignmentOptions.MidlineLeft; text.raycastTarget = false; return text; }
    private static UnityEngine.UI.Button Button(string name, Transform parent, string label, TMP_FontAsset font)
    { var existing = parent.Find(name); return existing != null ? existing.GetComponent<UnityEngine.UI.Button>() : PrototypeUIAuthoring.CreateButton(name, parent, label, font, 23); }
}
