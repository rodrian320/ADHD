using System;
using System.IO;
using System.Linq;
using ClassroomPrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Stage = ClassroomPrototype.ExperienceFlowController.FlowStage;

// TEMPORARY prototype authoring and one-time migration to the supplied UX document.
public static class ExperienceDesignSetup
{
    [Serializable] private sealed class CaptionFile { public StimulusSubtitle[] lines; }
    [MenuItem("Prototype/27 Apply document flow and lecture subtitles")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play first.");
        AssetDatabase.Refresh();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var director = flow.GetComponent<ClassroomExperienceDirector>();
        var canvas = session.GetComponent<Canvas>();
        var font = canvas.GetComponentInChildren<TMP_Text>(true).font;
        const string captionPath = "Assets/Resources/TeacherLectureSubtitles.asset";
        var content = AssetDatabase.LoadAssetAtPath<LectureSubtitleContent>(captionPath);
        if (content == null)
        {
            content = ScriptableObject.CreateInstance<LectureSubtitleContent>();
            content.clip = ExperienceComfortSetup.Ref<AudioSource>(director, "teacherInstruction").clip;
            content.lines = JsonUtility.FromJson<CaptionFile>(File.ReadAllText("Tools/PrototypeAudio/teacher-lecture-subtitles.json")).lines;
            content.schemaVersion = 1;
            AssetDatabase.CreateAsset(content, captionPath);
        }
        if (content.schemaVersion < 1)
        {
            content.lines = JsonUtility.FromJson<CaptionFile>(File.ReadAllText("Tools/PrototypeAudio/teacher-lecture-subtitles.json")).lines;
            content.schemaVersion = 1; EditorUtility.SetDirty(content);
        }
        if (!content.Validate(out string reason)) throw new InvalidOperationException(reason);
        var presenter = flow.GetComponent<LectureSubtitlePresenter>();
        if (presenter == null) presenter = Undo.AddComponent<LectureSubtitlePresenter>(flow.gameObject);
        var original = ExperienceComfortSetup.Ref<GameObject>(director, "dialoguePanel");
        var panel = original.transform.parent.Find("TeacherLectureSubtitle");
        if (panel == null) { panel = UnityEngine.Object.Instantiate(original, original.transform.parent).transform; panel.name = "TeacherLectureSubtitle"; }
        var teacherText = panel.Find("Dialogue").GetComponent<TMP_Text>();
        var speakerText = panel.Find("Speaker").GetComponent<TMP_Text>();
        teacherText.text = speakerText.text = string.Empty;
        teacherText.fontSize = 30; speakerText.fontSize = 20;
        ExperienceComfortSetup.Stretch(teacherText.rectTransform, new Vector2(.04f, .07f), new Vector2(.96f, .77f));
        ExperienceComfortSetup.Set(presenter, "session", session); ExperienceComfortSetup.Set(presenter, "lecture", ExperienceComfortSetup.Ref<AudioSource>(director, "teacherInstruction"));
        ExperienceComfortSetup.Set(presenter, "content", content); ExperienceComfortSetup.Set(presenter, "panel", panel.gameObject);
        ExperienceComfortSetup.Set(presenter, "speaker", speakerText); ExperienceComfortSetup.Set(presenter, "text", teacherText);
        var comfort = flow.GetComponent<ExperienceComfortController>();
        var comfortData = new SerializedObject(comfort); var subtitles = comfortData.FindProperty("subtitles");
        foreach (var text in new[] { teacherText, speakerText })
        {
            bool found = false;
            for (int i = 0; i < subtitles.arraySize; i++) found |= subtitles.GetArrayElementAtIndex(i).objectReferenceValue == text;
            if (!found) { subtitles.arraySize++; subtitles.GetArrayElementAtIndex(subtitles.arraySize - 1).objectReferenceValue = text; }
        }
        comfortData.ApplyModifiedProperties();
        var vr = flow.GetComponent<VRClassroomUI>(); var vrData = new SerializedObject(vr);
        var rectangles = vrData.FindProperty("rectLayouts"); int teacherIndex = -1;
        for (int i = 0; i < rectangles.arraySize; i++)
        {
            var item = rectangles.GetArrayElementAtIndex(i);
            if (item.FindPropertyRelative("target").objectReferenceValue == panel) teacherIndex = i;
            if (item.FindPropertyRelative("target").objectReferenceValue == original.transform) item.FindPropertyRelative("position").vector2Value = new Vector2(0, 5);
        }
        if (teacherIndex < 0) { teacherIndex = rectangles.arraySize; rectangles.arraySize++; }
        var teacherLayout = rectangles.GetArrayElementAtIndex(teacherIndex);
        teacherLayout.FindPropertyRelative("target").objectReferenceValue = panel;
        teacherLayout.FindPropertyRelative("size").vector2Value = new Vector2(1000, 180);
        teacherLayout.FindPropertyRelative("position").vector2Value = new Vector2(0, 205);
        var fonts = vrData.FindProperty("textLayouts");
        foreach (var text in new[] { teacherText, speakerText })
        {
            bool found = false;
            for (int i = 0; i < fonts.arraySize; i++) found |= fonts.GetArrayElementAtIndex(i).FindPropertyRelative("target").objectReferenceValue == text;
            if (!found)
            {
                fonts.arraySize++; var item = fonts.GetArrayElementAtIndex(fonts.arraySize - 1);
                item.FindPropertyRelative("target").objectReferenceValue = text; item.FindPropertyRelative("fontSize").floatValue = text == teacherText ? 30 : 20;
            }
        }
        vrData.ApplyModifiedProperties();
        // Separate simultaneous dialogue on Desktop too, preserving the thought panel below.
        ExperienceComfortSetup.Stretch((RectTransform)panel, new Vector2(.2f, .74f), new Vector2(.8f, .985f));
        ExperienceComfortSetup.Stretch((RectTransform)original.transform, new Vector2(.2f, .56f), new Vector2(.8f, .73f));
        panel.gameObject.SetActive(false);
        var caption = canvas.transform.Find("StoryCaption");
        if (caption == null)
        {
            caption = ExperienceComfortSetup.Rect("StoryCaption", canvas.transform, new Vector2(.16f, .34f), new Vector2(.84f, .64f));
            caption.gameObject.AddComponent<CanvasGroup>();
            caption.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(.025f, .045f, .06f, .88f);
            var label = ExperienceComfortSetup.Text("Text", caption, "", font, 32, new Vector2(.04f, .06f), new Vector2(.96f, .94f));
            label.alignment = TextAlignmentOptions.Center;
        }
        ExperienceComfortSetup.Set(flow, "captionPanel", caption.gameObject); ExperienceComfortSetup.Set(flow, "captionGroup", caption.GetComponent<CanvasGroup>());
        ExperienceComfortSetup.Set(flow, "captionText", caption.GetComponentInChildren<TMP_Text>(true));
        caption.gameObject.SetActive(false);
        var definition = flow.Definition;
        if (definition.designRevision < 1)
        {
            var context = definition.Get(Stage.OpeningContext);
            if (context == null)
            {
                context = new ExperienceFlowStep { stage = Stage.OpeningContext, next = Stage.OpeningMeeting, kind = FlowStepKind.Card };
                definition.steps = definition.steps.Concat(new[] { context }).ToArray();
            }
            context.heading = "Missing assignment"; context.body = "Aaron hasn't handed in his assignment.\nAgain.";
            context.autoAdvanceSeconds = 5; context.captionFadeSeconds = .8f; context.meetingContext = true;
            definition.openingStage = Stage.OpeningContext;
            var memory = definition.Get(Stage.ClassroomMemory);
            memory.heading = "Aaron's classroom"; memory.body = "Earlier, in Aaron's classroom\n\nListen to the teacher.";
            memory.autoAdvanceSeconds = 2.5f; memory.captionFadeSeconds = .6f; memory.startLectureUnderCover = true;
            var returned = definition.Get(Stage.ReturnToMeeting);
            returned.body = "Same moment. A different understanding."; returned.autoAdvanceSeconds = 4; returned.captionFadeSeconds = .8f;
            if (!definition.labels.Any(l => l.stage == Stage.OpeningContext)) definition.labels = definition.labels.Concat(new[] { new FlowStageLabel { stage = Stage.OpeningContext, text = "Missing assignment" } }).ToArray();
            var data = new SerializedObject(director); data.FindProperty("lecturePreviewStartSeconds").floatValue = Mathf.Max(0, content.lines[0].startSeconds - .1f);
            var events = data.FindProperty("distractions"); var final = events.GetArrayElementAtIndex(events.arraySize - 1);
            final.FindPropertyRelative("name").stringValue = "Begin essay";
            var line = final.FindPropertyRelative("afterDialogue").GetArrayElementAtIndex(0);
            line.FindPropertyRelative("text").stringValue = "I hope the instructions are clear. You can begin working on your essay now.";
            line.FindPropertyRelative("clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Prototype/TemporaryNarrative/TeacherEssayClosing_TEMP.wav");
            if (line.FindPropertyRelative("clip").objectReferenceValue == null) throw new InvalidOperationException("Missing temporary essay closing voice.");
            data.ApplyModifiedProperties(); definition.designRevision = 1; EditorUtility.SetDirty(definition);
        }
        if (definition.designRevision < 2)
        {
            ExperienceComfortSetup.Stretch((RectTransform)caption, new Vector2(.18f, .18f), new Vector2(.82f, .35f));
            definition.Get(Stage.ClassroomMemory).body = "Earlier, in Aaron's classroom\nListen to the teacher.";
            definition.designRevision = 2; EditorUtility.SetDirty(definition);
        }
        if (!definition.Validate(out reason)) throw new InvalidOperationException(reason);
        PrototypeConfigurationSetup.ValidateSceneReferences(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(session.gameObject.scene); EditorSceneManager.SaveScene(session.gameObject.scene);
    }
}
