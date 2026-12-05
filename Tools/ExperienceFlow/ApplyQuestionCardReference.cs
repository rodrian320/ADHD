using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using ClassroomPrototype;

public static class ApplyQuestionCardReference
{
    static T Ref<T>(UnityEngine.Object obj, string field) where T: UnityEngine.Object => (T)new SerializedObject(obj).FindProperty(field).objectReferenceValue;
    static void Wire(SerializedObject data, string field, UnityEngine.Object value) => data.FindProperty(field).objectReferenceValue = value;
    static Sprite rounded;
    static Color Ink = new Color32(31, 54, 50, 255), Cream = new Color32(250, 246, 235, 255);
    static void Stretch(RectTransform rect, Vector2 min, Vector2 max) { rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=min;rect.offsetMax=max; }
    static AnswerOptionView Option(UnityEngine.UI.Button button)
    {
        var label = button.transform.Find("Label").GetComponent<TMP_Text>();
        label.fontSize=32;label.enableAutoSizing=false;label.fontStyle=FontStyles.Normal;
        label.color=Ink;label.alignment=TextAlignmentOptions.MidlineLeft;label.margin=Vector4.zero;label.raycastTarget=false;
        label.textWrappingMode=TextWrappingModes.Normal;
        var background=button.GetComponent<UnityEngine.UI.Image>();background.sprite=rounded;background.type=UnityEngine.UI.Image.Type.Sliced;background.color=Cream;
        var shadow=button.GetComponent<UnityEngine.UI.Outline>();if(shadow!=null)shadow.enabled=false;
        var colors=button.colors;colors.normalColor=colors.highlightedColor=colors.selectedColor=Color.white;colors.pressedColor=new Color(.91f,.96f,.94f);button.colors=colors;
        var surface=button.transform.Find("OptionSurface")?.GetComponent<UnityEngine.UI.Image>();
        if(surface==null){surface=new GameObject("OptionSurface",typeof(RectTransform),typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();surface.transform.SetParent(button.transform,false);}
        surface.transform.SetAsFirstSibling();surface.sprite=rounded;surface.type=UnityEngine.UI.Image.Type.Sliced;surface.color=Cream;surface.raycastTarget=false;
        Stretch(surface.rectTransform,new Vector2(5,5),new Vector2(-5,-32));
        var selected=button.transform.Find("SelectionLabel")?.GetComponent<TextMeshProUGUI>();
        if(selected==null){selected=new GameObject("SelectionLabel",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();selected.transform.SetParent(button.transform,false);}
        selected.text="Selected";selected.font=label.font;selected.fontSize=22;selected.fontStyle=FontStyles.Normal;selected.color=Ink;selected.alignment=TextAlignmentOptions.MidlineLeft;selected.raycastTarget=false;
        var r=selected.rectTransform;r.anchorMin=new Vector2(0,1);r.anchorMax=Vector2.one;r.pivot=new Vector2(.5f,1);r.sizeDelta=new Vector2(-12,32);r.anchoredPosition=Vector2.zero;
        var option=button.GetComponent<AnswerOptionView>()??button.gameObject.AddComponent<AnswerOptionView>();var data=new SerializedObject(option);
        Wire(data,"label",label);Wire(data,"selectionLabel",selected);Wire(data,"surface",surface);Wire(data,"background",background);data.ApplyModifiedProperties();option.SetSelected(false);
        return option;
    }
    static void Configure(UnityEngine.Object controller, GameObject root, bool reflection)
    {
        var card=(RectTransform)root.transform.Find("Card");
        card.GetComponent<UnityEngine.UI.Image>().color=Color.white;
        var buttonsProperty=new SerializedObject(controller).FindProperty("answerButtons");
        var buttons=Enumerable.Range(0,buttonsProperty.arraySize).Select(i=>(UnityEngine.UI.Button)buttonsProperty.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        if(buttons.Any(b=>b==null||b.transform.Find("Label")==null))throw new Exception("Missing answer label");
        var answers=(RectTransform)buttons[0].transform.parent;
        foreach(var group in card.GetComponents<UnityEngine.UI.LayoutGroup>())group.enabled=false;
        foreach(var group in answers.GetComponents<UnityEngine.UI.LayoutGroup>())group.enabled=false;
        var options=buttons.Select(Option).ToArray();
        var progress=Ref<TMP_Text>(controller,"progress");var question=Ref<TMP_Text>(controller,"question");
        progress.fontSize=22;progress.color=new Color32(66,103,115,255);question.fontSize=32;question.color=Ink;
        foreach(var text in new[]{progress,question}){text.enableAutoSizing=false;text.alignment=TextAlignmentOptions.TopLeft;text.margin=Vector4.zero;}
        var actions=(RectTransform)Ref<UnityEngine.UI.Button>(controller,"nextButton").transform.parent;
        var actionGroup=actions.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();if(actionGroup!=null){actionGroup.childControlHeight=true;actionGroup.childForceExpandHeight=true;}
        var layout=card.GetComponent<QuestionCardLayout>()??card.gameObject.AddComponent<QuestionCardLayout>();var data=new SerializedObject(layout);
        Wire(data,"progress",progress);Wire(data,"question",question);Wire(data,"answers",answers);Wire(data,"actions",actions);
        if(reflection){var hint=Ref<TMP_Text>(controller,"instruction");hint.fontSize=22;hint.fontStyle=FontStyles.Normal;hint.color=new Color32(66,103,115,255);hint.alignment=TextAlignmentOptions.TopLeft;hint.margin=Vector4.zero;Wire(data,"instruction",hint);}
        else{Wire(data,"feedback",Ref<GameObject>(controller,"feedback").transform);Wire(data,"feedbackHeading",Ref<TMP_Text>(controller,"feedbackHeading"));Wire(data,"feedbackText",Ref<TMP_Text>(controller,"feedbackText"));}
        var array=data.FindProperty("options");array.arraySize=options.Length;for(int i=0;i<options.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=options[i];data.ApplyModifiedProperties();
        // Keep this card's measured layout in charge in both desktop and headset modes.
        var vr=new SerializedObject(UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>());
        foreach(var field in new[]{"rectLayouts","textLayouts"}){var entries=vr.FindProperty(field);for(int i=entries.arraySize-1;i>=0;i--){var target=entries.GetArrayElementAtIndex(i).FindPropertyRelative("target").objectReferenceValue as Component;if(target!=null&&target.transform.IsChildOf(card))entries.DeleteArrayElementAtIndex(i);}}vr.ApplyModifiedProperties();
    }
    public static object Run()
    {
        if(Application.isPlaying)throw new Exception("Stop Play before editing UI.");
        var scene=EditorSceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/ClassroomPrototype.unity")throw new Exception("Unexpected active scene.");
        Directory.CreateDirectory("Temp/restore/QuestionCardReference");
        EditorSceneManager.SaveScene(scene,"Temp/restore/QuestionCardReference/ClassroomPrototype.unity",true);
        rounded=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Interface/RoundedPanel.png");if(rounded==null)throw new Exception("Missing rounded sprite.");
        var ending=UnityEngine.Object.FindFirstObjectByType<ExperienceEndingController>();var quiz=UnityEngine.Object.FindFirstObjectByType<LearningQuizController>();
        Configure(ending,ending.Panel,true);Configure(quiz,quiz.Panel,false);
        var reflection=AssetDatabase.LoadAssetAtPath<ReflectionContent>("Assets/Resources/ClassroomReflection.asset");
        reflection.questions[0].options[0].text="I noticed there could be difficulties I couldn’t see.";
        reflection.questions[0].options[1].text="I still think he mainly needed to try harder.";
        EditorUtility.SetDirty(reflection);AssetDatabase.SaveAssetIfDirty(reflection);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return new {saved=true,referenceText=true,separateSelectionLabel=true};
    }
}
