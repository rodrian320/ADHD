using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using ClassroomPrototype;
public static class FixAaronVRMaterials {
 public static object Apply(){
 if(EditorApplication.isPlaying)throw new Exception("Stop Play before applying materials.");
 var actor=UnityEngine.Object.FindFirstObjectByType<AaronConversationPose>(FindObjectsInactive.Include);
 var scene=actor.gameObject.scene;
 System.IO.Directory.CreateDirectory("Library/AaronVRFixBackup");
 EditorSceneManager.SaveScene(scene,"Library/AaronVRFixBackup/Before.unity",true);
 var shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)throw new Exception("URP Lit missing");
 const string folder="Assets/Art/Models/AaronRuntime";
 var converted=new System.Collections.Generic.Dictionary<Material,Material>();int count=0;
 foreach(var renderer in actor.transform.Find("AaronVisual").GetComponentsInChildren<SkinnedMeshRenderer>(true)){
 var materials=renderer.sharedMaterials;bool changed=false;
 for(int i=0;i<materials.Length;i++){
 var source=materials[i];if(source==null||source.shader.name!="Shader Graphs/ArnoldStandardSurface")continue;
 if(!converted.TryGetValue(source,out var target)){
 string path=folder+"/AaronVRLit.mat";target=AssetDatabase.LoadAssetAtPath<Material>(path);
 if(target==null){target=new Material(shader);AssetDatabase.CreateAsset(target,path);}else Undo.RecordObject(target,"Repair Aaron VR material");
 target.shader=shader;target.SetColor("_BaseColor",source.HasProperty("_BASE_COLOR")?source.GetColor("_BASE_COLOR"):Color.white);
 if(source.HasProperty("_BASE_COLOR_MAP")){target.SetTexture("_BaseMap",source.GetTexture("_BASE_COLOR_MAP"));target.SetTextureScale("_BaseMap",source.GetTextureScale("_BASE_COLOR_MAP"));target.SetTextureOffset("_BaseMap",source.GetTextureOffset("_BASE_COLOR_MAP"));}
 target.SetFloat("_Metallic",0);target.SetFloat("_Smoothness",.25f);target.enableInstancing=true;EditorUtility.SetDirty(target);converted.Add(source,target);
 }
 materials[i]=target;changed=true;
 }
 if(changed){Undo.RecordObject(renderer,"Repair Aaron VR material");renderer.sharedMaterials=materials;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);EditorUtility.SetDirty(renderer);count++;}
 }
 var content=AssetDatabase.LoadAssetAtPath<ExperienceUIContent>("Assets/Resources/ExperienceUI.asset");
 Undo.RecordObject(content,"Use controllers for menus");
 content.vrHint="Point at a button and press the trigger to select.";
 content.vrIntroduction="Point at a button and press the trigger to select.";
 EditorUtility.SetDirty(content);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 return new{renderersUpdated=count,materialCount=converted.Count,scene=scene.path};
 }
}
