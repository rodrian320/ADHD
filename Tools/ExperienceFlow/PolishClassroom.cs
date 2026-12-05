using System;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using ClassroomPrototype;
public static class PolishClassroom {
 static void Set(UnityEngine.Object o,string p,UnityEngine.Object v){var s=new SerializedObject(o);s.FindProperty(p).objectReferenceValue=v;s.ApplyModifiedProperties();}
 public static object Apply(){
 if(EditorApplication.isPlaying)throw new Exception("Stop Play first");
 var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
 var teacher=GameObject.Find("PlaceholderArt/People/Teacher/TeacherVisual");
 string folder="Assets/Art/Models/TeacherRuntime";if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/Art/Models","TeacherRuntime");
 var converted=new System.Collections.Generic.Dictionary<Material,Material>();
 foreach(var r in teacher.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
 var mats=r.sharedMaterials;
 for(int i=0;i<mats.Length;i++){var source=mats[i];if(source==null||!source.shader.name.Contains("Arnold"))continue;
 if(!converted.TryGetValue(source,out var m)){
 string path=folder+"/"+source.name+"VRLit.mat";m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
 m.SetColor("_BaseColor",source.HasProperty("_BASE_COLOR")?source.GetColor("_BASE_COLOR"):Color.white);
 if(source.HasProperty("_BASE_COLOR_MAP")){m.SetTexture("_BaseMap",source.GetTexture("_BASE_COLOR_MAP"));m.SetTextureScale("_BaseMap",source.GetTextureScale("_BASE_COLOR_MAP"));m.SetTextureOffset("_BaseMap",source.GetTextureOffset("_BASE_COLOR_MAP"));}
 m.SetFloat("_Smoothness",.25f);m.SetFloat("_Metallic",0);m.enableInstancing=true;EditorUtility.SetDirty(m);converted.Add(source,m);}
 mats[i]=m;}
 Undo.RecordObject(r,"Repair teacher materials");r.sharedMaterials=mats;PrefabUtility.RecordPrefabInstancePropertyModifications(r);EditorUtility.SetDirty(r);
 }
 var pen=GameObject.Find("PlaceholderArt/Furniture/Desk_0_1/Pencil").transform;Undo.RecordObject(pen,"Move pen within right hand reach");pen.position=new Vector3(.225f,.77f,-.46f);pen.rotation=Quaternion.Euler(0,90,0);
 var board=UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(t=>t.name=="BoardText");
 var perspective=UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();var data=new SerializedObject(perspective);var hidden=data.FindProperty("meetingHiddenObjects");
 if(!Enumerable.Range(0,hidden.arraySize).Any(i=>hidden.GetArrayElementAtIndex(i).objectReferenceValue==board.gameObject)){hidden.InsertArrayElementAtIndex(hidden.arraySize);hidden.GetArrayElementAtIndex(hidden.arraySize-1).objectReferenceValue=board.gameObject;}data.ApplyModifiedProperties();
 Undo.RecordObject(board.fontSharedMaterial,"Depth test blackboard text");board.fontSharedMaterial.SetFloat("_ZTestMode",4);EditorUtility.SetDirty(board.fontSharedMaterial);
 const string matPath="Assets/Art/Prototype/AttentionOutline.mat";var outline=AssetDatabase.LoadAssetAtPath<Material>(matPath);if(outline==null){outline=new Material(Shader.Find("Classroom/Attention Outline"));AssetDatabase.CreateAsset(outline,matPath);}outline.enableInstancing=true;
 int count=0;foreach(var visual in UnityEngine.Object.FindObjectsByType<AttentionTargetVisual>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
 Set(visual,"outlineMaterial",outline);
 string[] names=visual.name=="TeacherTarget"?new[]{"Teacher"}:visual.name=="TalkingTarget"?new[]{"TalkingStudent","TalkingFriend"}:visual.name=="FocusedTarget"?new[]{"FocusedStudent"}:visual.name=="SneezeTarget"?new[]{"SneezingStudent"}:null;
 if(names!=null){var renderers=names.SelectMany(n=>GameObject.Find("PlaceholderArt/People/"+n).GetComponentsInChildren<SkinnedMeshRenderer>(true)).Cast<Renderer>().ToArray();if(renderers.Length==0)throw new Exception("No final model: "+visual.name);var s=new SerializedObject(visual);var array=s.FindProperty("renderers");array.arraySize=renderers.Length;for(int i=0;i<renderers.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=renderers[i];s.ApplyModifiedProperties();}count++;
 }
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 return new{materials=converted.Select(k=>new{name=k.Value.name,texture=k.Value.GetTexture("_BaseMap")?.name}).ToArray(),pen=pen.position.ToString(),outlineTargets=count,boardDepth=board.fontSharedMaterial.GetFloat("_ZTestMode")};
 }
}

