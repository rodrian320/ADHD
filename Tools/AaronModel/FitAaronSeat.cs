using System;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using ClassroomPrototype;
public static class FitAaronSeat {
 public static object Apply(){
 if(EditorApplication.isPlaying)throw new Exception("Stop play first");
 var parent=UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>().Aaron.transform;
 var env=GameObject.Find("ClassroomEnvironment");var changed=new System.Collections.Generic.List<object>();
 foreach(var filter in env.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.transform.parent.name=="desks_chair")){
 var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);var vertices=mesh.vertices;var normals=mesh.normals;int count=0;
 for(int i=0;i<vertices.Length;i++){
 var p=filter.transform.TransformPoint(vertices[i]);
 if(Mathf.Abs(p.x)>.24f||p.z< -1.1f||p.z>-.4f||p.y>1.05f)continue;
 p.x*=1.30f;p.y*=1.25f;p.z=-.65f+(p.z+.65f)*1.15f;vertices[i]=filter.transform.InverseTransformPoint(p);
 if(normals.Length==vertices.Length){var n=filter.transform.TransformDirection(normals[i]);n=new Vector3(n.x/1.30f,n.y/1.25f,n.z/1.15f).normalized;normals[i]=filter.transform.InverseTransformDirection(n);}
 count++;
 }
 if(count==0){UnityEngine.Object.DestroyImmediate(mesh);continue;}
 mesh.name=filter.sharedMesh.name+"_AaronSeat";mesh.vertices=vertices;if(normals.Length==vertices.Length)mesh.normals=normals;mesh.RecalculateBounds();mesh.RecalculateTangents();
 var path=AssetDatabase.GenerateUniqueAssetPath("Assets/Art/Models/AaronRuntime/AaronSeat.asset");AssetDatabase.CreateAsset(mesh,path);Undo.RecordObject(filter,"Fit Aaron chair");filter.sharedMesh=mesh;PrefabUtility.RecordPrefabInstancePropertyModifications(filter);changed.Add(new{filter.name,count,path});
 }
 Undo.RecordObject(parent,"Align Aaron with chair");parent.position+=Vector3.forward*.38f;
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(parent.gameObject.scene);EditorSceneManager.SaveScene(parent.gameObject.scene);
 return new{changed,position=parent.position.ToString()};
 }
}
