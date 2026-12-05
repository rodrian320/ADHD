using System;
using System.Linq;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// TEMP placeholder styling and one-time UI migration. Runtime content remains in authored resources.
public static class ReadablePresentationSetup
{
    [MenuItem("Prototype/34 Separate information and subtitle presentation")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play first.");
        var cc = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var vr = UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
        var profile = ExperienceComfortSetup.Ref<ConversationPresentationProfile>(cc, "panelLayout");
        var root = ExperienceComfortSetup.Ref<GameObject>(cc, "panel").transform;
        var sub = Surface(root, "SubtitleSurface", new Color(.025f, .035f, .045f, .8f), false);
        var info = Surface(root, "InformationSurface", new Color(.035f, .065f, .08f, .97f), true);
        var heading = ExperienceComfortSetup.Ref<TMP_Text>(cc, "heading");
        var message = ExperienceComfortSetup.Ref<TMP_Text>(cc, "message");
        var font = message.font;
        var infoHeading = Label(info, "Title", font, 30);
        var infoMessage = Label(info, "Body", font, 34);
        ExperienceComfortSetup.Set(cc, "subtitlePanel", sub.gameObject); ExperienceComfortSetup.Set(cc, "informationPanel", info.gameObject);
        ExperienceComfortSetup.Set(cc, "informationHeading", infoHeading); ExperienceComfortSetup.Set(cc, "informationMessage", infoMessage);
        if (profile.readableRevision < 1)
        {
            profile.dialogueMin = new Vector2(.1f, .025f); profile.dialogueMax = new Vector2(.9f, .30f);
            profile.informationMin = new Vector2(.05f, .065f); profile.informationMax = new Vector2(.95f, .935f);
            Stretch(root, Vector2.zero, Vector2.one);
            var background = root.GetComponent<UnityEngine.UI.Image>(); background.color = Color.clear; background.raycastTarget = false;
            heading.transform.SetParent(sub, false); message.transform.SetParent(sub, false);
            Stretch(sub, profile.dialogueMin, profile.dialogueMax); Stretch(info, profile.informationMin, profile.informationMax);
            Stretch(heading.transform, new Vector2(.035f, .79f), new Vector2(.965f, .97f));
            Stretch(message.transform, new Vector2(.035f, .045f), new Vector2(.965f, .79f));
            heading.fontSize = 22; message.fontSize = 36; message.alignment = TextAlignmentOptions.Midline;
            heading.alignment = TextAlignmentOptions.Center;
            Stretch(infoHeading.transform, new Vector2(.05f, .84f), new Vector2(.95f, .96f));
            Stretch(infoMessage.transform, new Vector2(.05f, .26f), new Vector2(.95f, .82f));
            infoHeading.alignment = TextAlignmentOptions.MidlineLeft; infoMessage.alignment = TextAlignmentOptions.TopLeft;
            var choices = ExperienceComfortSetup.Ref<GameObject>(cc, "choices").transform;
            choices.SetParent(info, false); Stretch(choices, new Vector2(.05f, .16f), new Vector2(.95f, .79f));
            foreach (var text in choices.GetComponentsInChildren<TMP_Text>(true)) text.fontSize = 32;
            var difficulty = ExperienceComfortSetup.Ref<TMP_Text>(cc, "difficulty");
            difficulty.transform.SetParent(info, false); difficulty.fontSize = 25;
            Stretch(difficulty.transform, new Vector2(.05f, .16f), new Vector2(.95f, .25f));
            var actions = Surface(info, "Actions", Color.clear, false);
            Stretch(actions, new Vector2(.32f, .035f), new Vector2(.68f, .13f));
            var next = ExperienceComfortSetup.Ref<UnityEngine.UI.Button>(cc, "nextButton");
            next.transform.SetParent(actions, false); Stretch(next.transform, Vector2.zero, Vector2.one);
            next.GetComponentInChildren<TMP_Text>(true).fontSize = 30;
            foreach (var field in new[] { "conversationPause", "conversationRecenter", "pauseButton", "recenterButton" })
                ExperienceComfortSetup.Ref<UnityEngine.UI.Button>(session, field).gameObject.SetActive(false);
            ExperienceComfortSetup.Ref<TMP_Text>(session, "inputHint").transform.parent.gameObject.SetActive(false);
            var arrival = ExperienceComfortSetup.Ref<CanvasGroup>(session, "arrivalHint"); if (arrival != null) arrival.gameObject.SetActive(false);
            var oldActions = root.Find("Buttons"); if (oldActions != null) oldActions.gameObject.SetActive(false);
            ConfigureReadingPanels(cc, session, vr);
            // Remove the previous conversation's absolute VR layout; the two new surfaces use normalized profile bounds.
            var data = new SerializedObject(vr); var rectangles = data.FindProperty("rectLayouts");
            for (int i = rectangles.arraySize - 1; i >= 0; i--)
            {
                var target = rectangles.GetArrayElementAtIndex(i).FindPropertyRelative("target").objectReferenceValue as Transform;
                if (target != null && (target == root || target.IsChildOf(root))) rectangles.DeleteArrayElementAtIndex(i);
            }
            var fonts = data.FindProperty("textLayouts");
            for (int i = 0; i < fonts.arraySize; i++)
            {
                var target = fonts.GetArrayElementAtIndex(i).FindPropertyRelative("target").objectReferenceValue as TMP_Text;
                if (target != null) fonts.GetArrayElementAtIndex(i).FindPropertyRelative("fontSize").floatValue = target.fontSize;
            }
            data.ApplyModifiedProperties();
            profile.readableRevision = 1; EditorUtility.SetDirty(profile);
        }
        if (profile.readableRevision < 2)
        {
            var choices = ExperienceComfortSetup.Ref<GameObject>(cc, "choices").transform;
            var horizontal = choices.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>(); if (horizontal != null) UnityEngine.Object.DestroyImmediate(horizontal);
            var vertical = choices.GetComponent<UnityEngine.UI.VerticalLayoutGroup>(); if (vertical == null) vertical = choices.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vertical.spacing = 18; vertical.childControlWidth = vertical.childControlHeight = vertical.childForceExpandWidth = vertical.childForceExpandHeight = true;
            profile.readableRevision = 2; EditorUtility.SetDirty(profile);
        }
        if (profile.readableRevision < 3)
        {
            infoHeading.textWrappingMode = infoMessage.textWrappingMode = TextWrappingModes.Normal;
            foreach (var panel in new[] { cc.GetComponent<LearningQuizController>().Panel, cc.GetComponent<ExperienceEndingController>().Panel })
            {
                var card = panel.transform.Find("Card");
                Stretch(card, new Vector2(.04f, .035f), new Vector2(.96f, .965f));
                Stretch(card.Find("Progress"), new Vector2(.05f, .935f), new Vector2(.95f, .99f));
                card.Find("Progress").GetComponent<TMP_Text>().fontSize = 23;
                Stretch(card.Find("Question"), new Vector2(.05f, .77f), new Vector2(.95f, .93f));
                card.Find("Question").GetComponent<TMP_Text>().fontSize = 32;
                Stretch(card.Find("Answers"), new Vector2(.05f, .13f), new Vector2(.95f, .76f));
                var feedback = card.Find("Feedback"); if (feedback != null) Stretch(feedback, new Vector2(.05f, .13f), new Vector2(.95f, .76f));
                Stretch(card.Find("Buttons"), new Vector2(.05f, .025f), new Vector2(.95f, .115f));
            }
            var data = new SerializedObject(vr); var fonts = data.FindProperty("textLayouts");
            for (int i = 0; i < fonts.arraySize; i++)
            {
                var text = fonts.GetArrayElementAtIndex(i).FindPropertyRelative("target").objectReferenceValue as TMP_Text;
                if (text != null) fonts.GetArrayElementAtIndex(i).FindPropertyRelative("fontSize").floatValue = text.fontSize;
            }
            data.ApplyModifiedProperties(); profile.readableRevision = 3; EditorUtility.SetDirty(profile);
        }
        if (profile.readableRevision < 4)
        {
            var thought = ExperienceComfortSetup.Ref<GameObject>(cc.GetComponent<ClassroomExperienceDirector>(), "innerThoughtPanel");
            var min = new Vector2(.1f, .50f); var max = new Vector2(.9f, .70f);
            Stretch(thought.transform, min, max); SetVRRect(vr, thought.transform, min, max);
            profile.readableRevision = 4; EditorUtility.SetDirty(profile);
        }
        if (profile.readableRevision < 5)
        {
            foreach (var controller in new UnityEngine.Object[] { cc.GetComponent<LearningQuizController>(), cc.GetComponent<ExperienceEndingController>() })
                foreach (var field in new[] { "pauseButton", "recenterButton" }) ExperienceComfortSetup.Ref<UnityEngine.UI.Button>(controller, field).gameObject.SetActive(false);
            profile.readableRevision = 5; EditorUtility.SetDirty(profile);
        }
        if (profile.readableRevision < 6)
        {
            var ending = cc.GetComponent<ExperienceEndingController>();
            var content = ExperienceComfortSetup.Ref<ExperienceEndingContent>(ending, "ending");
            content.endLabel = "Finish"; content.reviewLabel = "Review ideas"; content.restartLabel = "Restart";
            content.backLabel = content.finishReviewLabel = "Back"; content.nextLabel = "Next"; EditorUtility.SetDirty(content);
            var reflection = cc.GetComponent<ExperienceFlowController>().Definition.Get(ExperienceFlowController.FlowStage.Reflection).reflection;
            reflection.finishLabel = "Finish"; reflection.skipLabel = "Skip"; EditorUtility.SetDirty(reflection);
            profile.readableRevision = 6; EditorUtility.SetDirty(profile);
        }
        if (profile.readableRevision < 7)
        {
            // The text was hidden previously, but its cream-colored background remained visible.
            ExperienceComfortSetup.Ref<TMP_Text>(session, "inputHint").transform.parent.gameObject.SetActive(false);
            profile.readableRevision = 7; EditorUtility.SetDirty(profile);
        }
        if (profile.readableRevision < 8)
        {
            ConfigureThoughtReading(cc, vr);
            profile.readableRevision = 8; EditorUtility.SetDirty(profile);
        }
        if (profile.readableRevision < 9)
        {
            ConfigureReflectionReading(cc, vr);
            profile.readableRevision = 9; EditorUtility.SetDirty(profile);
        }
        if (profile.readableRevision < 10)
        {
            foreach (var name in new[] { "ClassroomConversationOne", "ClassroomConversationTwo" })
            {
                var content = Resources.Load<ClassroomConversation>(name);
                foreach (var response in content.responses)
                {
                    if (!string.IsNullOrWhiteSpace(response.primaryDifficultyLabel)) continue;
                    var full = string.IsNullOrWhiteSpace(response.difficultyLabel) ? content.difficultyLabel : response.difficultyLabel;
                    response.primaryDifficultyLabel = full.Split('/')[0].Trim();
                }
                EditorUtility.SetDirty(content);
            }
            profile.readableRevision = 10; EditorUtility.SetDirty(profile);
        }
        if (profile.readableRevision < 11)
        {
            profile.choiceMin = new Vector2(.05f, .02f);
            profile.choiceMax = new Vector2(.95f, .29f);
            var choices = ExperienceComfortSetup.Ref<GameObject>(cc, "choices").transform;
            var vertical = choices.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            if (vertical != null) UnityEngine.Object.DestroyImmediate(vertical);
            var horizontal = choices.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            if (horizontal == null) horizontal = choices.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            horizontal.spacing = 22;
            horizontal.childControlWidth = horizontal.childControlHeight = true;
            horizontal.childForceExpandWidth = horizontal.childForceExpandHeight = true;
            Stretch(choices, new Vector2(.015f, .08f), new Vector2(.985f, .92f));
            profile.readableRevision = 11;
            EditorUtility.SetDirty(profile);
        }
        if (profile.readableRevision < 12)
        {
            ConfigureAccessibleSubtitleLayout(cc);
            profile.readableRevision = 12; EditorUtility.SetDirty(profile);
        }
        AddComfortText(cc, infoMessage); AddComfortText(cc, infoHeading);
        sub.gameObject.SetActive(false); info.gameObject.SetActive(false);
        PrototypeConfigurationSetup.ValidateSceneReferences(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(session.gameObject.scene); EditorSceneManager.SaveScene(session.gameObject.scene);
    }
    // TEMP prototype layout migration: reserve room for the actual Large subtitle size.
    // These RectTransforms remain editable; runtime never shrinks the selected font to fit.
    public static void ConfigureAccessibleSubtitleLayout(ClassroomConversationController cc)
    {
        var lecture = ExperienceComfortSetup.Ref<GameObject>(cc.GetComponent<LectureSubtitlePresenter>(), "panel");
        var nearby = ExperienceComfortSetup.Ref<GameObject>(cc.GetComponent<ClassroomExperienceDirector>(), "dialoguePanel");
        foreach (var panel in new[] { lecture, nearby })
        {
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = new Vector2(.04f, rect.anchorMin.y);
            rect.anchorMax = new Vector2(.96f, panel == nearby ? .675f : .22f);
            var speaker = panel.transform.Find("Speaker").GetComponent<RectTransform>();
            if (panel == lecture)
                Stretch(speaker, new Vector2(.04f, .8f), new Vector2(.96f, 1));
            else
            {
                speaker.pivot = new Vector2(.5f, 1);
                speaker.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 30);
                speaker.anchoredPosition = new Vector2(speaker.anchoredPosition.x, -12);
                var body = panel.transform.Find("Dialogue").GetComponent<RectTransform>();
                body.offsetMax = new Vector2(body.offsetMax.x, -46);
            }
        }
        var data = new SerializedObject(cc.GetComponent<VRClassroomUI>());
        var rectangles = data.FindProperty("rectLayouts");
        for (int i = 0; i < rectangles.arraySize; i++)
        {
            var rectangle = rectangles.GetArrayElementAtIndex(i);
            if (rectangle.FindPropertyRelative("target").objectReferenceValue != lecture.transform) continue;
            var size = rectangle.FindPropertyRelative("size");
            size.vector2Value = new Vector2(size.vector2Value.x, Mathf.Max(208, size.vector2Value.y));
        }
        data.ApplyModifiedProperties();
    }
    private static void ConfigureReflectionReading(ClassroomConversationController cc, VRClassroomUI vr)
    {
        var card = cc.GetComponent<ExperienceEndingController>().Panel.transform.Find("Card");
        var layout = card.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
        if (layout == null) layout = card.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(24, 24, 24, 24); layout.spacing = 12;
        layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        int order = 0;
        foreach (var name in new[] { "Progress", "Question", "Instruction", "Answers", "Buttons" })
        {
            var child = card.Find(name); child.SetSiblingIndex(order++);
            var element = child.GetComponent<UnityEngine.UI.LayoutElement>();
            if (element == null) element = child.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            element.flexibleHeight = name == "Answers" ? 1 : 0;
            // The text rows use TMP's preferred height, so wrapping cannot collide with the choices.
            element.preferredHeight = name == "Buttons" ? 64 : name == "Answers" ? 0 : -1;
            element.minHeight = 0;
        }
        var instruction = card.Find("Instruction").GetComponent<TMP_Text>();
        instruction.fontSize = 24; instruction.enableAutoSizing = false;
        foreach (var button in card.Find("Answers").GetComponentsInChildren<UnityEngine.UI.Button>(true))
        {
            var text = button.GetComponentInChildren<TMP_Text>(true);
            text.fontSize = 32; text.enableAutoSizing = false;
            text.rectTransform.offsetMin = new Vector2(14, 4);
            text.rectTransform.offsetMax = new Vector2(-14, -4);
        }
        // The layout group owns these children in both modes; remove the older absolute VR overrides.
        var data = new SerializedObject(vr); var rectangles = data.FindProperty("rectLayouts");
        for (int i = rectangles.arraySize - 1; i >= 0; i--)
        {
            var target = rectangles.GetArrayElementAtIndex(i).FindPropertyRelative("target").objectReferenceValue as Transform;
            if (target != null && target != card && target.IsChildOf(card)) rectangles.DeleteArrayElementAtIndex(i);
        }
        var fonts = data.FindProperty("textLayouts");
        for (int i = 0; i < fonts.arraySize; i++)
        {
            var item = fonts.GetArrayElementAtIndex(i); var text = item.FindPropertyRelative("target").objectReferenceValue as TMP_Text;
            if (text != null && text.transform.IsChildOf(card)) item.FindPropertyRelative("fontSize").floatValue = text.fontSize;
        }
        data.ApplyModifiedProperties();
    }
    private static void ConfigureThoughtReading(ClassroomConversationController cc, VRClassroomUI vr)
    {
        var director = cc.GetComponent<ClassroomExperienceDirector>();
        var thought = ExperienceComfortSetup.Ref<GameObject>(director, "innerThoughtPanel");
        var body = ExperienceComfortSetup.Ref<TMP_Text>(director, "innerThoughtText");
        var label = thought.transform.Find("SourceLabel").GetComponent<TMP_Text>();
        label.text = "AARON'S THOUGHTS";
        body.enableAutoSizing = label.enableAutoSizing = false;
        body.overflowMode = TextOverflowModes.Overflow;
        body.textWrappingMode = TextWrappingModes.Normal;
        // Desktop uses a lower-middle reading lane. VR has its own authored geometry below.
        Stretch(thought.transform, new Vector2(.1f, .23f), new Vector2(.9f, .43f));
        var lecture = ExperienceComfortSetup.Ref<GameObject>(cc.GetComponent<LectureSubtitlePresenter>(), "panel");
        var nearby = ExperienceComfortSetup.Ref<GameObject>(director, "dialoguePanel");
        Stretch(lecture.transform, new Vector2(.1f, .015f), new Vector2(.9f, .205f));
        Stretch(nearby.transform, new Vector2(.1f, .455f), new Vector2(.9f, .655f));

        var layout = ExperienceComfortSetup.Ref<VRInterfaceLayout>(vr, "layout");
        float depth = new SerializedObject(vr).FindProperty("subtitleDistance").floatValue;
        // At the configured depth/scale, the thought card's centre is 12 degrees below gaze.
        SetVRReadingRect(vr, thought.transform, new Vector2(1024, 160),
            new Vector2(0, -Mathf.Tan(12 * Mathf.Deg2Rad) * depth / layout.subtitleScale));
        SetVRReadingRect(vr, lecture.transform, new Vector2(1024, 200), new Vector2(0, -445));
        SetVRReadingRect(vr, nearby.transform, new Vector2(1024, 160), new Vector2(0, -32));
        var data = new SerializedObject(vr); data.FindProperty("subtitleFollowAngle").floatValue = 2;
        data.ApplyModifiedProperties();
        layout.subtitleFollowSpeed = 1.8f; layout.subtitleSettleAngle = .5f;
        layout.subtitlePitchRange = new Vector2(-70, 70); EditorUtility.SetDirty(layout);
        var thoughtData = new SerializedObject(ExperienceComfortSetup.Ref<InnerThoughtPresentation>(director, "innerThoughtPresentation"));
        thoughtData.FindProperty("holdAfterSpeech").floatValue = .35f; thoughtData.ApplyModifiedProperties();
    }
    private static void SetVRReadingRect(VRClassroomUI vr, Transform target, Vector2 size, Vector2 position)
    {
        var data = new SerializedObject(vr); var rectangles = data.FindProperty("rectLayouts");
        for (int i = 0; i < rectangles.arraySize; i++)
        {
            var item = rectangles.GetArrayElementAtIndex(i);
            if (item.FindPropertyRelative("target").objectReferenceValue != target) continue;
            item.FindPropertyRelative("size").vector2Value = size;
            item.FindPropertyRelative("position").vector2Value = position;
            data.ApplyModifiedProperties(); return;
        }
        throw new InvalidOperationException("Missing VR reading layout: " + target.name);
    }
    private static void ConfigureReadingPanels(ClassroomConversationController cc, PrototypeSession session, VRClassroomUI vr)
    {
        var content = ExperienceComfortSetup.Ref<ExperienceUIContent>(session, "presentation");
        content.desktopIntroduction = "Drag to look. Esc: pause. R: recenter.";
        content.vrIntroduction = "Look around. Trigger: select. B / Y: pause.";
        content.pausedMessage = "Take your time."; content.canPauseMessage = string.Empty;
        content.replayPrompt = "Try another response."; content.replayAction = "Try again";
        content.chooseResponse = "How would you respond?";
        content.answerFeedbackFormat = "{1}"; content.questionProgressFormat = "{0}  ·  {1}/{2}";
        EditorUtility.SetDirty(content);
        var sessionData = new SerializedObject(session);
        sessionData.FindProperty("introductionText").stringValue = "You are Aaron's teacher.\nHe hasn't handed in his assignment.";
        sessionData.ApplyModifiedProperties();
        var flow = cc.GetComponent<ExperienceFlowController>(); var memory = flow.Definition.Get(ExperienceFlowController.FlowStage.ClassroomMemory);
        memory.body = "Earlier that day"; memory.autoAdvanceSeconds = 1.5f; memory.captionFadeSeconds = .45f;
        EditorUtility.SetDirty(flow.Definition);
        var caption = ExperienceComfortSetup.Ref<TMP_Text>(flow, "captionText"); caption.fontSize = 40;
        var quiz = cc.GetComponent<LearningQuizController>();
        var ending = cc.GetComponent<ExperienceEndingController>();
        foreach (var panel in new[] { quiz.Panel, ending.Panel, ending.CompletionPanel })
        {
            foreach (var text in panel.GetComponentsInChildren<TMP_Text>(true))
            {
                text.enableAutoSizing = false;
                text.fontSize = text.GetComponentInParent<UnityEngine.UI.Button>() != null ? 29 : 34;
            }
        }
        // Explanations and question prompts keep their authored content; remove repeated chrome only.
        var reflection = flow.Definition.Get(ExperienceFlowController.FlowStage.Reflection).reflection;
        reflection.progressFormat = "{0}  ·  {1}/{2}"; reflection.singleChoiceHint = "Optional · Choose one"; reflection.multipleChoiceHint = "Optional · Choose any that fit";
        EditorUtility.SetDirty(reflection);
        var director = cc.GetComponent<ClassroomExperienceDirector>();
        var lecture = cc.GetComponent<LectureSubtitlePresenter>();
        var lecturePanel = ExperienceComfortSetup.Ref<GameObject>(lecture, "panel");
        var nearbyPanel = ExperienceComfortSetup.Ref<GameObject>(director, "dialoguePanel");
        foreach (var pair in new[] { (panel: lecturePanel, min: new Vector2(.1f, .035f), max: new Vector2(.9f, .26f)),
            (panel: nearbyPanel, min: new Vector2(.1f, .27f), max: new Vector2(.9f, .49f)) })
        {
            Stretch(pair.panel.transform, pair.min, pair.max);
            foreach (var text in pair.panel.GetComponentsInChildren<TMP_Text>(true)) text.fontSize = text.name == "Speaker" ? 22 : 36;
            SetVRRect(vr, pair.panel.transform, pair.min, pair.max);
        }
        var thought = ExperienceComfortSetup.Ref<TMP_Text>(director, "innerThoughtText"); thought.fontSize = 32;
        var comfort = cc.GetComponent<ExperienceComfortController>();
        var comfortProfile = comfort.Profile; comfortProfile.instructions = "Adjust your comfort settings.";
        comfortProfile.practicePrompt = "Point and select to practice."; comfortProfile.practiceComplete = "Ready when you are.";
        EditorUtility.SetDirty(comfortProfile);
    }
    private static void SetVRRect(VRClassroomUI vr, Transform target, Vector2 min, Vector2 max)
    {
        var data = new SerializedObject(vr); var array = data.FindProperty("rectLayouts");
        var layout = ExperienceComfortSetup.Ref<VRInterfaceLayout>(vr, "layout");
        for (int i = 0; i < array.arraySize; i++)
        {
            var item = array.GetArrayElementAtIndex(i);
            if (item.FindPropertyRelative("target").objectReferenceValue != target) continue;
            item.FindPropertyRelative("size").vector2Value = Vector2.Scale(max - min, layout.canvasSize);
            item.FindPropertyRelative("position").vector2Value = Vector2.Scale((min + max) * .5f - Vector2.one * .5f, layout.canvasSize);
        }
        data.ApplyModifiedProperties();
    }
    private static void AddComfortText(ClassroomConversationController cc, TMP_Text text)
    {
        var data = new SerializedObject(cc.GetComponent<ExperienceComfortController>()); var array = data.FindProperty("subtitles");
        for (int i = 0; i < array.arraySize; i++) if (array.GetArrayElementAtIndex(i).objectReferenceValue == text) return;
        array.arraySize++; array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = text; data.ApplyModifiedProperties();
    }
    private static RectTransform Surface(Transform root, string name, Color color, bool raycast)
    {
        var child = root.Find(name) as RectTransform;
        if (child != null) return child;
        child = ExperienceComfortSetup.Rect(name, root, Vector2.zero, Vector2.one);
        var image = child.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = color; image.raycastTarget = raycast;
        return child;
    }
    private static TMP_Text Label(Transform root, string name, TMP_FontAsset font, float size)
    {
        var child = root.Find(name); if (child != null) return child.GetComponent<TMP_Text>();
        return ExperienceComfortSetup.Text(name, root, string.Empty, font, size, Vector2.zero, Vector2.one);
    }
    private static void Stretch(Transform target, Vector2 min, Vector2 max) => ExperienceComfortSetup.Stretch((RectTransform)target, min, max);
}
