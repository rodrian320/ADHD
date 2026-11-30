using System;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.Timeline;using ClassroomPrototype;
public static class AlignAaronDialogue {
 struct Beat { public float time;public Quaternion rotation;public Beat(float t,Quaternion q){time=t;rotation=q;} }
 public static object Apply(){
 if(EditorApplication.isPlaying)throw new Exception("Stop play first");var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();var seq=AssetDatabase.LoadAssetAtPath<ConversationSequence>("Assets/Sequences/OpeningMeeting/OpeningMeetingSequence.asset");var lines=seq.Lines;if(lines.Length!=5)throw new Exception("Review changed dialogue before authoring motion");
 var folder="Library/AaronReplacementBackup/Dialogue_"+DateTime.Now.ToString("yyyyMMdd_HHmmss");System.IO.Directory.CreateDirectory(folder);System.IO.File.Copy(AssetDatabase.GetAssetPath(seq.timeline),folder+"/Before.playable");EditorSceneManager.SaveScene(scene,folder+"/Before.unity",true);
 var perspective=UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();var actor=perspective.Aaron.transform.Find("AaronVisual").GetComponentInChildren<Animator>(true).gameObject;
 var original=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Art/Models/AaronRuntime/AaronIdle.anim");
 // Work on a disposable copy so authoring cannot alter the scene's rest pose.
 var preview=EditorSceneManager.NewPreviewScene();var clone=UnityEngine.Object.Instantiate(actor);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(clone,preview);clone.transform.position=actor.transform.position;clone.transform.rotation=actor.transform.rotation;clone.transform.localScale=actor.transform.lossyScale;
 try {
 original.SampleAnimation(clone,0);var bones=clone.GetComponentsInChildren<Transform>(true);var neck=bones.First(t=>t.name=="mixamorig:Neck");var head=bones.First(t=>t.name=="mixamorig:Head");var neutral=neck.localRotation;
 var teacherRotation=Quaternion.LookRotation(perspective.TeacherSeat.position-head.position,Vector3.up);
 var teacherLocal=Quaternion.Inverse(neck.parent.rotation)*teacherRotation*Quaternion.Inverse(head.rotation)*neck.rotation;
 Func<float,float,Quaternion> gaze=(yaw,down)=>teacherLocal*Quaternion.Euler(down,yaw,0);
 float t1=(float)lines[1].start,t2=(float)lines[2].start,t3=(float)lines[3].start,t4=(float)lines[4].start,end=(float)seq.timeline.duration;
 var beats=new List<Beat>{
 new Beat(0,neutral),new Beat(.60f,gaze(0,0)),
 new Beat(t1-.45f,gaze(0,0)),new Beat(t1+.45f,gaze(-4,13)),
 new Beat(t1+1.20f,gaze(-4,13)),new Beat(t1+1.95f,gaze(0,3)),
 new Beat(t1+2.35f,gaze(0,6)),new Beat(t1+2.85f,gaze(0,3)),
 new Beat(t2+.6f,gaze(0,3)),new Beat(t2+2.3f,gaze(-18,16)),
 new Beat(t3+.18f,gaze(-18,16)),new Beat(t3+.8f,gaze(-13,13)),
 new Beat(t4+.15f,gaze(-13,13)),new Beat(t4+.75f,gaze(-10,10)),
 new Beat(end-.15f,gaze(-17,16)),new Beat(end,gaze(-17,16))};
 var clip=UnityEngine.Object.Instantiate(original);clip.name="AaronOpeningDialogue";clip.frameRate=60;
 foreach(var b in AnimationUtility.GetCurveBindings(clip)){var curve=AnimationUtility.GetEditorCurve(clip,b);var keys=curve.keys.Where(k=>k.time>0&&k.time<end).ToList();keys.Insert(0,new Keyframe(0,curve.Evaluate(0)));keys.Add(new Keyframe(end,curve.Evaluate(end)));AnimationUtility.SetEditorCurve(clip,b,new AnimationCurve(keys.ToArray()));}
 string path=AnimationUtility.CalculateTransformPath(neck,clone.transform);var curves=new[]{new AnimationCurve(),new AnimationCurve(),new AnimationCurve(),new AnimationCurve()};Quaternion previous=beats[0].rotation;
 int count=Mathf.CeilToInt(end*60);for(int i=0;i<=count;i++){float t=Mathf.Min(end,i/60f);int k=0;while(k<beats.Count-2&&t>beats[k+1].time)k++;float u=Mathf.Clamp01((t-beats[k].time)/(beats[k+1].time-beats[k].time));u=u*u*(3-2*u);var q=Quaternion.Slerp(beats[k].rotation,beats[k+1].rotation,u);if(Quaternion.Dot(previous,q)<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);for(int axis=0;axis<4;axis++)curves[axis].AddKey(t,q[axis]);previous=q;}
 for(int i=0;i<4;i++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),"m_LocalRotation."+"xyzw"[i]),curves[i]);
 clip.EnsureQuaternionContinuity();var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=false;settings.stopTime=end;AnimationUtility.SetAnimationClipSettings(clip,settings);
 var output="Assets/Art/Models/AaronRuntime/AaronOpeningDialogue.anim";var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(output);if(existing!=null){System.IO.File.Copy(output,folder+"/Before.anim",true);Undo.RecordObject(existing,"Refine dialogue timing");EditorUtility.CopySerialized(clip,existing);UnityEngine.Object.DestroyImmediate(clip);clip=existing;EditorUtility.SetDirty(clip);}else AssetDatabase.CreateAsset(clip,output);
 foreach(var timelineClip in seq.actorAnimation.GetClips()){var data=(AnimationPlayableAsset)timelineClip.asset;Undo.RecordObject(data,"Synchronize Aaron dialogue performance");data.clip=clip;timelineClip.clipIn=0;timelineClip.timeScale=1;timelineClip.displayName="Aaron - dialogue-timed listening and withdrawal";EditorUtility.SetDirty(data);}
 EditorUtility.SetDirty(seq.actorAnimation);EditorUtility.SetDirty(seq.timeline);AssetDatabase.SaveAssets();
 return new{output,duration=clip.length,beats=beats.Select(b=>b.time).ToArray(),backup=folder};
 }finally{UnityEngine.Object.DestroyImmediate(clone);EditorSceneManager.ClosePreviewScene(preview);}
 }
}

