using System;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using ClassroomPrototype;
public static class PolishVRCard {
 static T Ref<T>(UnityEngine.Object o,string n)where T:UnityEngine.Object=>new SerializedObject(o).FindProperty(n).objectReferenceValue as T;
 static void Alpha(GameObject panel,float alpha){var image=panel.GetComponent<UnityEngine.UI.Image>();var color=image.color;color.a=alpha;image.color=color;}
 public static void Run(){if(Application.isPlaying)throw new Exception("Stop Play first");var scene=EditorSceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/ClassroomPrototype.unity")throw new Exception("Wrong scene");EditorSceneManager.SaveScene(scene,"Temp/restore/VRCardPolish/ClassroomPrototype.unity",true);
 var flow=UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();Alpha(Ref<GameObject>(flow,"captionPanel"),.93f);
 var cc=UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();Alpha(cc.SubtitlePanel,.93f);
 var lecture=UnityEngine.Object.FindFirstObjectByType<LectureSubtitlePresenter>();Alpha(Ref<GameObject>(lecture,"panel"),.93f);
 var director=UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();Alpha(Ref<GameObject>(director,"dialoguePanel"),.93f);
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}
 public static object MatchCaptionOpacity(){
  if(Application.isPlaying)throw new Exception("Stop Play first");
  var scene=EditorSceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/ClassroomPrototype.unity")throw new Exception("Wrong scene");
  System.IO.Directory.CreateDirectory("Temp/restore/CaptionOpacity");EditorSceneManager.SaveScene(scene,"Temp/restore/CaptionOpacity/ClassroomPrototype.unity",true);
  var flow=UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();var cc=UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
  var panel=Ref<GameObject>(flow,"captionPanel");float opacity=cc.SubtitlePanel.GetComponent<UnityEngine.UI.Image>().color.a;Alpha(panel,opacity);
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  return new {transitionOpacity=panel.GetComponent<UnityEngine.UI.Image>().color.a,dialogueOpacity=opacity,saved= !scene.isDirty};
 }
}
