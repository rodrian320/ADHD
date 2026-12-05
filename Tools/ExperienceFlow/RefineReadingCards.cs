using System;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using ClassroomPrototype;using TMPro;
public static class RefineReadingCards {
 static T Ref<T>(UnityEngine.Object o,string key)where T:UnityEngine.Object=>new SerializedObject(o).FindProperty(key).objectReferenceValue as T;
 static void Wire(SerializedObject o,string key,UnityEngine.Object value){o.FindProperty(key).objectReferenceValue=value;}
 static void Card(GameObject root,TMP_Text title,TMP_Text body,TMP_Text section,RectTransform actions,RectTransform secondary=null){
  var card=(RectTransform)root.transform.Find("Card");var content=card.Find("Content") as RectTransform;
  if(content==null){content=(RectTransform)new GameObject("Content",typeof(RectTransform)).transform;content.SetParent(card,false);foreach(Transform t in card.Cast<Transform>().Where(t=>t!=content).ToArray())t.SetParent(content,false);}
  foreach(var layout in content.GetComponents<UnityEngine.UI.LayoutGroup>())layout.enabled=false;
  foreach(var fitter in content.GetComponents<UnityEngine.UI.ContentSizeFitter>())fitter.enabled=false;
  if(section==null){section=content.Find("Eyebrow").GetComponent<TMP_Text>();}
  var banner=content.Find("ThemeHeader");var gradient=new SerializedObject(banner.GetComponent<UIHeaderGradient>());Wire(gradient,"follow",null);gradient.ApplyModifiedProperties();
  section.color=new Color32(66,103,115,255);section.fontSize=20;section.fontStyle=FontStyles.Normal;
  title.fontSize=40;title.fontStyle=FontStyles.Bold;body.fontSize=26;
  foreach(var t in new[]{title,body,section}){t.alignment=TextAlignmentOptions.TopLeft;t.margin=Vector4.zero;t.enableAutoSizing=false;}
  foreach(var row in new[]{actions,secondary})if(row!=null){var group=row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();if(group!=null)group.enabled=false;foreach(var b in row.GetComponentsInChildren<UnityEngine.UI.Button>(true)){var w=b.GetComponent<UIActionWidth>();if(w!=null)w.enabled=false;var label=b.GetComponentInChildren<TMP_Text>(true);label.fontSize=24;label.fontStyle=FontStyles.Bold;label.alignment=TextAlignmentOptions.Center;}}
  var c=card.GetComponent<ReadingCardLayout>()??card.gameObject.AddComponent<ReadingCardLayout>();var data=new SerializedObject(c);
  Wire(data,"content",content);Wire(data,"banner",banner);Wire(data,"actions",actions);Wire(data,"secondaryActions",secondary);Wire(data,"section",section);Wire(data,"title",title);Wire(data,"body",body);data.ApplyModifiedProperties();
  var vr=new SerializedObject(UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>());var layouts=vr.FindProperty("rectLayouts");for(int i=layouts.arraySize-1;i>=0;i--){var t=layouts.GetArrayElementAtIndex(i).FindPropertyRelative("target").objectReferenceValue as Transform;if(t!=null&&t.IsChildOf(content))layouts.DeleteArrayElementAtIndex(i);}vr.ApplyModifiedProperties();
 }
 public static void Run(){
  if(Application.isPlaying)throw new Exception("Stop Play");var scene=EditorSceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/ClassroomPrototype.unity")throw new Exception("Wrong scene");EditorSceneManager.SaveScene(scene,"Temp/restore/CardDetails/ClassroomPrototype.unity",true);
  var session=UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();var menus=UnityEngine.Object.FindFirstObjectByType<ExperienceMenuController>();var ending=UnityEngine.Object.FindFirstObjectByType<ExperienceEndingController>();
  Card(Ref<GameObject>(session,"sessionPanel"),Ref<TMP_Text>(session,"title"),Ref<TMP_Text>(session,"message"),null,(RectTransform)Ref<UnityEngine.UI.Button>(session,"primaryButton").transform.parent,(RectTransform)Ref<GameObject>(menus,"pauseActions").transform);
  Card(ending.CompletionPanel,Ref<TMP_Text>(ending,"completionTitle"),Ref<TMP_Text>(ending,"completionMessage"),Ref<TMP_Text>(ending,"completionProgress"),(RectTransform)Ref<UnityEngine.UI.Button>(ending,"endButton").transform.parent);
  var s=new SerializedObject(session);s.FindProperty("introductionText").stringValue="You are Aaron's teacher. He hasn't handed in his assignment.";s.ApplyModifiedProperties();
  var content=Ref<ExperienceEndingContent>(ending,"ending");EditorUtility.SetDirty(content);
  content.completedMessage="Aaron represents one possible experience with ADHD. Other students may have different kinds of difficulties and need other supports.";
  content.facilitatorPrompt="What could you ask before assuming that a student did not try?";
  string[] lead={"Ask which part", "A smaller starting", "A specific starting", "Responding privately", "Their answer", "Agree on a check-in", "Keep the student"};
  for(int i=0;i<content.ideas.Length;i++){var text=content.ideas[i].explanation;if(text.Contains("What you can try"))continue;int at=text.IndexOf(lead[i],StringComparison.Ordinal);if(at>0)content.ideas[i].explanation=text.Substring(0,at).TrimEnd()+"\n\n<size=75%><b><color=#426773>What you can try</color></b></size>\n\n"+text.Substring(at);}
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 }
}
