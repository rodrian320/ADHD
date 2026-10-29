using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEditor;
using UnityEngine;
public static class VerifyCarMusic
{
 static T F<T>(object o,string n)=>(T)o.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
 static void Check(bool ok,string text){if(!ok)throw new Exception(text);}
 public static async Task<object> Run()
 {
  var s=UnityEngine.Object.FindFirstObjectByType<PrototypeSession>(); var d=UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
  var events=F<AttentionDistraction[]>(d,"distractions"); var car=events[8].sound; var inner=F<AudioSource>(d,"innerVoice"); var teacher=F<AudioSource>(d,"teacherInstruction");
  float peak=0,carTime=0,humTime=0; bool duck=false,paused=false; float[] samples=new float[1024];
  EditorApplication.CallbackFunction meter=()=>{for(int c=0;c<2;c++){AudioListener.GetOutputData(samples,c);foreach(float v in samples)peak=Mathf.Max(peak,Mathf.Abs(v));}
   if(car.isPlaying)carTime=Mathf.Max(carTime,car.time); if(inner.isPlaying&&inner.clip==events[8].hummingClip)humTime=Mathf.Max(humTime,inner.time);};
  EditorApplication.update+=meter;
  try
  {
   s.BeginOrResume(); await Task.Delay(700);
   typeof(ClassroomExperienceDirector).GetProperty("DistractionIndex").SetValue(d,8);
   teacher.time=175.2f; await Task.Delay(100); Check(d.TriggerCurrentDistraction(),"Cannot trigger car event.");
   double deadline=EditorApplication.timeSinceStartup+30;
   while(s.IsRunning && d.DistractionIndex==8 && EditorApplication.timeSinceStartup<deadline)
   {
    if(d.Phase==ClassroomExperienceDirector.ExperiencePhase.Linger)
    {
     Check(Mathf.Abs(car.volume-.85f)<.001f,"Car still uses the global 35% duck."); duck=true;
     if(!paused){float position=car.time;s.PauseSession();await Task.Delay(300);Check(!car.isPlaying&&Mathf.Abs(car.time-position)<.08f,"Pause failed.");s.BeginOrResume();paused=true;}
    }
    await Task.Delay(20);
   }
   Check(d.DistractionIndex==9&&duck&&paused,"Car event incomplete.");
   Check(carTime>car.clip.length-.15f&&humTime>events[8].hummingClip.length-.15f,"Music or humming cut short.");
   Check(peak>.001f&&peak<.98f,"Audio silent or clipping: "+peak);
   Check(Mathf.Abs(car.volume-1)<.001f,"Music base volume was not restored.");
   var result=new {passed=true,peak,carTime,carLength=car.clip.length,humTime,humLength=events[8].hummingClip.length,carVolume=car.volume,
      globalThoughtSoundMultiplier=F<float>(d,"stimulusVolumeDuringThoughts"),innerVolume=inner.volume};
   System.IO.File.WriteAllText("Builds/Android/CarMusic-Verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));
   return result;
  }
  finally{EditorApplication.update-=meter;if(EditorApplication.isPlaying&&s!=null)s.EndSession();}
 }
}
