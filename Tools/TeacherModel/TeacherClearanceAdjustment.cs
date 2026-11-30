using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class TeacherClearanceAdjustment {
 public static object Apply() {
 var parent=GameObject.Find("PlaceholderArt/People/Teacher").transform;
 var visual=parent.Find("TeacherVisual").gameObject;
 var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Art/Models/TeacherRuntime/TeacherIdle.anim");
 var preview=EditorSceneManager.NewPreviewScene();var clone=UnityEngine.Object.Instantiate(visual);SceneManager.MoveGameObjectToScene(clone,preview);
 clone.transform.position=visual.transform.position;clone.transform.rotation=visual.transform.rotation;clone.transform.localScale=visual.transform.lossyScale;
 float minimumX=float.PositiveInfinity;int samples=41; var points=new System.Collections.Generic.List<Vector3>();
 try {
 var actor=clone.GetComponentInChildren<Animator>().gameObject;
 for(int i=0;i<samples;i++) {
 clip.SampleAnimation(actor,clip.length*i/(samples-1));
 foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>()) {
 var mesh=new Mesh();try{skin.BakeMesh(mesh,true);foreach(var vertex in mesh.vertices){var p=skin.transform.TransformPoint(vertex);if(p.y>=.68f&&p.y<=.88f){points.Add(p);if(p.z>=4.1f&&p.z<=5.10f)minimumX=Mathf.Min(minimumX,p.x);}}}finally{UnityEngine.Object.DestroyImmediate(mesh);}
 }
 }
 }finally{UnityEngine.Object.DestroyImmediate(clone);EditorSceneManager.ClosePreviewScene(preview);}
 var offset=Vector3.zero;float best=float.PositiveInfinity;for(int x=0;x<=12;x++)for(int z=0;z<=8;z++){var d=new Vector3(x*.05f,0,z*.05f);if(d.sqrMagnitude>=best)continue;if(points.Any(p=>p.x+d.x<.81f&&p.x+d.x>-.81f&&p.z+d.z<5.08f&&p.z+d.z>4.12f))continue;best=d.sqrMagnitude;offset=d;}
 if(float.IsPositiveInfinity(best))throw new InvalidOperationException("Required clearance is unexpectedly large: "+offset);
 Undo.RecordObject(parent,"Move teacher clear of lectern");parent.position+=offset;
 var target=GameObject.Find("DistractionTargets/TeacherTarget");
 if(target!=null){Undo.RecordObject(target.transform,"Align teacher attention and audio target");target.transform.position+=offset;}
 EditorSceneManager.MarkSceneDirty(parent.gameObject.scene);EditorSceneManager.SaveScene(parent.gameObject.scene);
 return new{samples,minimumX,offset,sampledTableIntrusions=points.Count(p=>p.x+offset.x<.81f&&p.x+offset.x>-.81f&&p.z+offset.z<5.08f&&p.z+offset.z>4.12f),teacherPosition=parent.position.ToString(),targetMoved=target!=null};
 }
}

