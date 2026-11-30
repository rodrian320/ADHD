using System;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.Playables;using UnityEngine.Timeline;using ClassroomPrototype;
public static class FixAaronOpening {
 public static object Apply(){
 var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(EditorApplication.isPlaying)throw new Exception("Stop play first");
 var seq=AssetDatabase.LoadAssetAtPath<ConversationSequence>("Assets/Sequences/OpeningMeeting/OpeningMeetingSequence.asset");
 var backup="Library/AaronReplacementBackup/OpeningFix";System.IO.Directory.CreateDirectory(backup);
 EditorSceneManager.SaveScene(scene,backup+"/Before.unity",true);System.IO.File.Copy(AssetDatabase.GetAssetPath(seq.timeline),backup+"/Before.playable",true);
 var player=UnityEngine.Object.FindFirstObjectByType<ConversationSequencePlayer>();var so=new SerializedObject(player);var actor=(AaronConversationPose)so.FindProperty("actorPose").objectReferenceValue;var animator=actor.transform.Find("AaronVisual").GetComponentInChildren<Animator>(true);var director=(PlayableDirector)so.FindProperty("director").objectReferenceValue;
 Undo.RecordObject(player,"Bind opening to Aaron model");so.FindProperty("actorAnimator").objectReferenceValue=animator;so.ApplyModifiedProperties();
 Undo.RecordObject(director,"Bind opening to Aaron model");director.SetGenericBinding(seq.actorAnimation,animator);EditorUtility.SetDirty(director);
 Undo.RecordObject(seq.actorAnimation,"Replace placeholder opening performance");seq.actorAnimation.name="Aaron model performance";
 var source=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Art/Models/AaronRuntime/AaronIdle.anim");
 foreach(var clip in seq.actorAnimation.GetClips()) {var data=(AnimationPlayableAsset)clip.asset;Undo.RecordObject(data,"Use imported Aaron animation");data.clip=source;data.removeStartOffset=false;data.applyFootIK=false;clip.clipIn=6;clip.timeScale=1;clip.displayName="Aaron - listen and look aside";EditorUtility.SetDirty(data);}
 EditorUtility.SetDirty(seq.actorAnimation);EditorUtility.SetDirty(seq.timeline);EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
 return new{boundAnimator=animator.gameObject.name,clipIn=6,rate=1,duration=seq.timeline.duration};
 }
}
