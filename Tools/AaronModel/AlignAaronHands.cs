using System;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using ClassroomPrototype;
public static class AlignAaronHands {
 public static object Apply(){
 var actor=UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>().Aaron.transform.Find("AaronVisual").GetComponentInChildren<Animator>(true).gameObject;
 var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Art/Models/AaronRuntime/AaronIdle.anim");clip.SampleAnimation(actor,0);var ts=actor.GetComponentsInChildren<Transform>(true);Undo.RecordObject(clip,"Align seated hands with desk");
 foreach(var side in new[]{"Left","Right"}){
 var upper=ts.First(t=>t.name=="mixamorig:"+side+"Arm");var lower=ts.First(t=>t.name=="mixamorig:"+side+"ForeArm");var hand=ts.First(t=>t.name=="mixamorig:"+side+"Hand");var wristRotation=hand.rotation;var target=hand.position;target.y=.80f;
 var a=upper.position;var b=lower.position;var c=hand.position;float l1=Vector3.Distance(a,b),l2=Vector3.Distance(b,c);var dir=(target-a).normalized;float d=Mathf.Clamp(Vector3.Distance(a,target),Mathf.Abs(l1-l2)+.001f,l1+l2-.001f);var bend=Vector3.ProjectOnPlane(b-a,dir).normalized;float along=(l1*l1-l2*l2+d*d)/(2*d);var elbow=a+dir*along+bend*Mathf.Sqrt(Mathf.Max(0,l1*l1-along*along));
 upper.rotation=Quaternion.FromToRotation(b-a,elbow-a)*upper.rotation;lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,target-lower.position)*lower.rotation;hand.rotation=wristRotation;
 foreach(var bone in new[]{upper,lower,hand}){var q=bone.localRotation;var path=AnimationUtility.CalculateTransformPath(bone,actor.transform);for(int i=0;i<4;i++){var curve=AnimationCurve.Constant(0,clip.length,q[i]);AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),"m_LocalRotation."+"xyzw"[i]),curve);}PrefabUtility.RecordPrefabInstancePropertyModifications(bone);}
 }
 clip.EnsureQuaternionContinuity();EditorUtility.SetDirty(clip);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(actor.scene);EditorSceneManager.SaveScene(actor.scene);
 return new{hands=ts.Where(t=>t.name.EndsWith("Hand")).Select(t=>new{t.name,pos=t.position.ToString()}).ToArray(),clip.length};
 }
}
