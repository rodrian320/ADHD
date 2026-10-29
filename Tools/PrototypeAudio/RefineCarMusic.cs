using System;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class RefineCarMusic
{
 public static object Run()
 {
  if(EditorApplication.isPlaying) throw new Exception("Use Edit mode.");
  var d=UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
  var data=new SerializedObject(d); var car=data.FindProperty("distractions").GetArrayElementAtIndex(8);
  var source=(AudioSource)car.FindPropertyRelative("sound").objectReferenceValue;
  var before=new {source.volume,source.minDistance,source.maxDistance,source.spatialBlend};
  Undo.RecordObject(source,"Make passing car music audible");
  source.volume=1f; source.minDistance=10f; source.maxDistance=28f;
  car.FindPropertyRelative("overrideThoughtSoundVolume").boolValue=true;
  car.FindPropertyRelative("thoughtSoundVolume").floatValue=.85f;
  data.ApplyModifiedProperties();
  EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
  EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); AssetDatabase.SaveAssets();
  return new {before,after=new {source.volume,source.minDistance,source.maxDistance,source.spatialBlend},thoughtMultiplier=.85f};
 }
}
