using System;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
public static class ConfigureFixedMenu
{
 public static object Run()
 {
  if(EditorApplication.isPlaying)throw new Exception("Stop Play before saving settings.");
  var ui=UnityEngine.Object.FindFirstObjectByType<VRClassroomUI>();
  var anchor=GameObject.Find("VRSeatAnchor");
  if(!anchor)throw new Exception("Missing VR seat anchor.");
  var data=new SerializedObject(ui);
  data.FindProperty("menuSeatAnchor").objectReferenceValue=anchor.transform;
  data.ApplyModifiedPropertiesWithoutUndo();
  foreach(var pointer in UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
  {var line=pointer.GetComponent<XRInteractorLineVisual>();line.smoothMovement=false;EditorUtility.SetDirty(line);}
  EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
  EditorSceneManager.SaveScene(ui.gameObject.scene);
  return new {anchor=anchor.transform.position.ToString(),forward=anchor.transform.forward.ToString()};
 }
}
