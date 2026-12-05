using System;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using ClassroomPrototype;using TMPro;
public static class FixUIInsets {
 static T Ref<T>(UnityEngine.Object obj,string name)where T:UnityEngine.Object=>new SerializedObject(obj).FindProperty(name).objectReferenceValue as T;
 static void Caption(GameObject root,TMP_Text speaker,TMP_Text body){var c=root.GetComponent<CaptionLayout>()??root.AddComponent<CaptionLayout>();var data=new SerializedObject(c);data.FindProperty("speaker").objectReferenceValue=speaker;data.FindProperty("body").objectReferenceValue=body;data.ApplyModifiedProperties();}
 public static void Run(){
  if(Application.isPlaying)throw new Exception("Stop Play first");var scene=EditorSceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/ClassroomPrototype.unity")throw new Exception("Wrong scene");
  System.IO.Directory.CreateDirectory("Temp/restore/Insets");EditorSceneManager.SaveScene(scene,"Temp/restore/Insets/ClassroomPrototype.unity",true);
  var menu=UnityEngine.Object.FindFirstObjectByType<ExperienceMenuController>();var card=Ref<GameObject>(menu,"panel").transform.Find("Card");
  var inner=card.Find("Content") as RectTransform;
  if(inner==null){inner=(RectTransform)new GameObject("Content",typeof(RectTransform)).transform;inner.SetParent(card,false);foreach(var child in card.Cast<Transform>().Where(t=>t!=inner).ToArray())child.SetParent(inner,false);}
  inner.anchorMin=Vector2.zero;inner.anchorMax=Vector2.one;inner.offsetMin=new Vector2(40,36);inner.offsetMax=new Vector2(-40,-36);
  var actions=inner.Find("Actions");
  Ref<UnityEngine.UI.Button>(menu,"doneButton").transform.SetParent(actions,false);Ref<UnityEngine.UI.Button>(menu,"doneButton").transform.SetAsFirstSibling();
  var row=(RectTransform)actions;row.anchorMin=new Vector2(0,0);row.anchorMax=new Vector2(1,0);row.pivot=new Vector2(.5f,0);row.sizeDelta=new Vector2(0,64);row.anchoredPosition=Vector2.zero;
  var group=actions.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();group.childAlignment=TextAnchor.MiddleLeft;group.childForceExpandWidth=false;group.childControlWidth=group.childControlHeight=group.childForceExpandHeight=true;
  foreach(var b in inner.GetComponentsInChildren<UnityEngine.UI.Button>(true)){var label=b.GetComponentInChildren<TMP_Text>(true);label.rectTransform.offsetMin=new Vector2(14,2);label.rectTransform.offsetMax=new Vector2(-14,-2);}
  var title=Ref<TMP_Text>(menu,"title");title.alignment=TextAlignmentOptions.MidlineLeft;
  var values=new SerializedObject(menu).FindProperty("values");for(int i=0;i<values.arraySize;i++)((TMP_Text)values.GetArrayElementAtIndex(i).objectReferenceValue).alignment=TextAlignmentOptions.Center;
  var lecture=UnityEngine.Object.FindFirstObjectByType<LectureSubtitlePresenter>();var director=UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();var cc=UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
  Caption(Ref<GameObject>(lecture,"panel"),Ref<TMP_Text>(lecture,"speaker"),Ref<TMP_Text>(lecture,"text"));
  Caption(Ref<GameObject>(director,"dialoguePanel"),Ref<TMP_Text>(director,"dialogueSpeaker"),Ref<TMP_Text>(director,"dialogueText"));
  Caption(cc.SubtitlePanel,Ref<TMP_Text>(cc,"heading"),Ref<TMP_Text>(cc,"message"));
  var vr=UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();var v=new SerializedObject(vr);var layouts=v.FindProperty("rectLayouts");
  var managed=new[]{Ref<TMP_Text>(lecture,"speaker").transform,Ref<TMP_Text>(lecture,"text").transform,Ref<TMP_Text>(director,"dialogueSpeaker").transform,Ref<TMP_Text>(director,"dialogueText").transform};
  for(int i=layouts.arraySize-1;i>=0;i--){var target=layouts.GetArrayElementAtIndex(i).FindPropertyRelative("target").objectReferenceValue as Transform;if(target!=null&&(target.IsChildOf(inner)||managed.Contains(target)))layouts.DeleteArrayElementAtIndex(i);}v.ApplyModifiedProperties();
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 }
}
