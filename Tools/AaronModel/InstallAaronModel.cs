using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using ClassroomPrototype;
public static class InstallAaronModel {
 const string Source="Assets/Art/aaron animation/aaron animation/aaron_animation.fbx";
 const string Folder="Assets/Art/Models/AaronRuntime";
 public static Bounds BoundsOf(GameObject root) {
 bool first=true;Bounds bounds=default;
 foreach(var s in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {var mesh=new Mesh();try{s.BakeMesh(mesh,true);foreach(var v in mesh.vertices){var p=s.transform.TransformPoint(v);if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);}}finally{UnityEngine.Object.DestroyImmediate(mesh);}}
 if(first)throw new Exception("No skin vertices");return bounds;
 }
 public static object Install() {
 var scene=SceneManager.GetActiveScene();if(EditorApplication.isPlaying||scene.path!="Assets/Scenes/ClassroomPrototype.unity")throw new Exception("Open classroom in edit mode");
 var aaron=UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>().Aaron;
 var old=aaron.transform.Find("PlaceholderVisual");
 if(aaron.transform.Find("AaronVisual")!=null||AssetDatabase.IsValidFolder(Folder))throw new Exception("Replacement already exists");
 var rs=old.GetComponentsInChildren<Renderer>(true).Where(r=>r is MeshRenderer && r.GetComponent<TMPro.TMP_Text>()==null).ToArray();var target=rs[0].bounds;foreach(var r in rs)target.Encapsulate(r.bounds);
 var backup="Library/AaronReplacementBackup/"+DateTime.Now.ToString("yyyyMMdd_HHmmss");System.IO.Directory.CreateDirectory(backup);System.IO.File.Copy(scene.path,backup+"/ClassroomPrototype.disk.unity");if(!EditorSceneManager.SaveScene(scene,backup+"/ClassroomPrototype.before.unity",true))throw new Exception("Backup failed");
 Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Replace Aaron model");
 AssetDatabase.CreateFolder("Assets/Art/Models","AaronRuntime");
 var clip=UnityEngine.Object.Instantiate(AssetDatabase.LoadAllAssetsAtPath(Source).OfType<AnimationClip>().Single(c=>!c.name.StartsWith("__preview__")));clip.name="AaronIdle";var cs=AnimationUtility.GetAnimationClipSettings(clip);cs.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,cs);AssetDatabase.CreateAsset(clip,Folder+"/AaronIdle.anim");
 var controller=AnimatorController.CreateAnimatorControllerAtPath(Folder+"/Aaron.controller");var state=controller.layers[0].stateMachine.AddState("Idle");state.motion=clip;controller.layers[0].stateMachine.defaultState=state;
 var visual=new GameObject("AaronVisual");Undo.RegisterCreatedObjectUndo(visual,"Create Aaron visual");visual.transform.SetParent(aaron.transform,false);
 var actor=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Source),scene);Undo.RegisterCreatedObjectUndo(actor,"Create Aaron model");actor.transform.SetParent(visual.transform,false);actor.transform.localRotation=Quaternion.Euler(0,180,0);
 var animator=actor.GetComponent<Animator>();if(animator==null)animator=Undo.AddComponent<Animator>(actor);
 var avatar=AvatarBuilder.BuildGenericAvatar(actor,"");if(!avatar.isValid)throw new Exception("Invalid avatar");avatar.name="AaronGeneric";AssetDatabase.CreateAsset(avatar,Folder+"/AaronGeneric.asset");animator.avatar=avatar;animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
 clip.SampleAnimation(actor,0);var b=BoundsOf(actor);visual.transform.localScale=Vector3.one*(target.size.y/b.size.y);b=BoundsOf(actor);
 visual.transform.position+=new Vector3(target.center.x-b.center.x,target.min.y-b.min.y,target.center.z-b.center.z);b=BoundsOf(actor);
 foreach(var t in actor.GetComponentsInChildren<Transform>(true))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
 foreach(var r in actor.GetComponentsInChildren<Renderer>(true))if(r.name=="default1"){r.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
 foreach(var r in rs){Undo.RecordObject(r,"Hide old Aaron mesh");r.enabled=false;}
 // Keep the old pivots and audio child active: dialogue/Timeline still use these objects.
 PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
 EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);Undo.CollapseUndoOperations(group);Selection.activeGameObject=visual;
 return new{backup,originalHeight=target.size.y,newHeight=b.size.y,oldSole=target.min.y,newSole=b.min.y,scale=visual.transform.localScale.x,clip.length,aaronActive=aaron.activeSelf,bounds=b.ToString()};
 }
}
