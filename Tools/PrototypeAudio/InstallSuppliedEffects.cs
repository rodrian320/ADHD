using System;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class InstallSuppliedEffects
{
 const string Folder="Assets/Audio/SuppliedEffects/";
 public static object Run()
 {
  if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!="Assets/Scenes/ClassroomPrototype.unity")
   throw new InvalidOperationException("Open ClassroomPrototype in Edit mode.");
  EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),"Builds/Checkpoints/Classroom-BeforeSuppliedEffects.unity",true);
  AssetDatabase.Refresh();
  foreach(string name in new[]{"InnerHumming","CarMusic","Sneeze"})
  {
   var importer=(AudioImporter)AssetImporter.GetAtPath(Folder+name+".wav");
   var settings=importer.defaultSampleSettings;
   settings.loadType=AudioClipLoadType.DecompressOnLoad;
   settings.compressionFormat=AudioCompressionFormat.Vorbis;
   settings.quality=.85f;
   importer.defaultSampleSettings=settings; importer.forceToMono=true; importer.SaveAndReimport();
  }
  var d=UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
  var data=new SerializedObject(d); var events=data.FindProperty("distractions");
  var car=events.GetArrayElementAtIndex(8); var sneeze=events.GetArrayElementAtIndex(5);
  car.FindPropertyRelative("hummingClip").objectReferenceValue=Clip("InnerHumming");
  var carAudio=(AudioSource)car.FindPropertyRelative("sound").objectReferenceValue;
  var sneezeAudio=(AudioSource)sneeze.FindPropertyRelative("sound").objectReferenceValue;
  Undo.RecordObject(carAudio,"Replace car music");
  carAudio.clip=Clip("CarMusic"); carAudio.loop=false; carAudio.playOnAwake=false;
  carAudio.volume=1; carAudio.minDistance=10; carAudio.maxDistance=28;
  car.FindPropertyRelative("overrideThoughtSoundVolume").boolValue=true;
  car.FindPropertyRelative("thoughtSoundVolume").floatValue=.85f;
  Undo.RecordObject(sneezeAudio,"Replace sneeze");
  sneezeAudio.clip=Clip("Sneeze"); sneezeAudio.loop=false; sneezeAudio.playOnAwake=false;
  var motion=new SerializedObject(car.FindPropertyRelative("movingCar").objectReferenceValue);
  motion.FindProperty("travelSeconds").floatValue=carAudio.clip.length;
  motion.ApplyModifiedProperties(); data.ApplyModifiedProperties();
  PlayerSettings.Android.bundleVersionCode=Mathf.Max(13,PlayerSettings.Android.bundleVersionCode);
  EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
  EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); AssetDatabase.SaveAssets();
  return new { humming=Clip("InnerHumming").length,carMusic=carAudio.clip.length,sneeze=sneezeAudio.clip.length,travelSeconds=carAudio.clip.length };
 }
 static AudioClip Clip(string name)=>AssetDatabase.LoadAssetAtPath<AudioClip>(Folder+name+".wav")??throw new Exception("Missing "+name);
}
