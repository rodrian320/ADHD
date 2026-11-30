using System;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ClassroomPrototype;
public sealed class AttentionTrackedProbe : ClassroomViewController {
 public override Camera ViewCamera=>GetComponent<Camera>(); public override bool IsHeadTracked=>true;
 public override string InputHint=>"test"; public override void Recenter(){}
}
public static class VerifyDesktopAttention {
 static T Find<T>() where T:UnityEngine.Object=>UnityEngine.Object.FindFirstObjectByType<T>();
 static object Get(object o,string n)=>o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);
 static void Set(object o,string n,object v)=>o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(o,v);
 static void Call(object o,string n)=>o.GetType().GetMethod(n,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,null);
 static void Check(bool b,string s){if(!b)throw new Exception(s);}
 static async Task Until(Func<bool> f,string s){float t=Time.realtimeSinceStartup+12;while(!f()&&Time.realtimeSinceStartup<t)await Task.Delay(25);Check(f(),s);}
 public static async Task<object> Main(){
 var mode=Find<ExperienceModeController>();mode.enabled=false;Set(mode,"requestedMode",ExperienceModeController.ExperienceMode.Desktop);mode.enabled=true;
 await Until(()=>mode.IsReady,"Mode ready");
 var session=Find<PrototypeSession>();session.StartClassroomImmediately();await Until(()=>session.IsRunning,"Session start");
 var director=Find<ClassroomExperienceDirector>();var pull=Find<AttentionPullController>();var cue=(DistractionCueGraphic)Get(director,"cue");var cues=Find<AttentionCueController>();
 var events=(AttentionDistraction[])Get(director,"distractions");int i=Array.FindIndex(events,e=>e.target!=null&&(e.beforeDialogue==null||e.beforeDialogue.Length==0));
 Check(i>=0,"Event exists");Check(director.DeveloperJumpToEvent(i),"Jump");await Task.Delay(100);
 System.IO.Directory.CreateDirectory("Builds/Verification/DesktopAttention");
 UnityEngine.ScreenCapture.CaptureScreenshot("Builds/Verification/DesktopAttention/YellowIndicator.png");
 Check(cue.IsShowing && cue.enabled,"Yellow indicator shows");Check(cue.color.r>.8f&&cue.color.g>.5f&&cue.color.b<.7f,"Yellow color");
 await Until(()=>pull.IsPulling,"Event starts pull");var q=mode.ViewCamera.transform.rotation;await Task.Delay(650);
 Check(Quaternion.Angle(q,mode.ViewCamera.transform.rotation)>1,"Camera turns");Check(cues.LocalVisualStrength==0,"Desktop highlights disabled");
 session.PauseSession();q=mode.ViewCamera.transform.rotation;float elapsed=pull.Elapsed;await Task.Delay(250);Check(Quaternion.Angle(q,mode.ViewCamera.transform.rotation)<.01f&&pull.Elapsed==elapsed,"Pause freezes pull");session.BeginOrResume();
 await Task.Delay(200);mode.Recenter();Check(!pull.IsPulling&&!cue.IsShowing,"Recenter cancels");
 director.enabled=false;
 var target=new GameObject("Attention test target");target.transform.position=mode.ViewCamera.transform.position+mode.ViewCamera.transform.forward*3+Vector3.up*3;
 var oldLook=Get(pull,"look");
 try{
 pull.Begin(target.transform,2,120,180,true);q=mode.ViewCamera.transform.rotation;await Task.Delay(600);Check(Quaternion.Angle(q,mode.ViewCamera.transform.rotation)>5,"Vertical pull works");pull.Cancel();
 var probe=mode.ViewCamera.gameObject.AddComponent<AttentionTrackedProbe>();
 try{Set(pull,"look",probe);q=mode.ViewCamera.transform.rotation;pull.Begin(target.transform,2,120,180,true);Check(!pull.IsPulling,"Tracked view rejects Begin");await Task.Delay(150);Check(Quaternion.Angle(q,mode.ViewCamera.transform.rotation)<.2f,"Tracked view unchanged");}
 finally{Set(pull,"look",oldLook);UnityEngine.Object.Destroy(probe);}
 }finally{pull.Cancel();UnityEngine.Object.Destroy(target);director.enabled=true;}
 director.DeveloperJumpToEvent(i);
 return "PASS: yellow indicator, event-triggered camera pull, desktop visual isolation, pause/resume, recenter cancellation, vertical pull, tracked-view rejection. Ready for capture.";
 }
 public static async Task<object> Interaction(){
 var mode=Find<ExperienceModeController>();var session=Find<PrototypeSession>();var director=Find<ClassroomExperienceDirector>();var pull=Find<AttentionPullController>();
 var look=mode.ViewCamera.GetComponent<DesktopLookController>();session.StartClassroomImmediately();await Until(()=>session.IsRunning,"Session");director.enabled=false;mode.Recenter();
 var target=new GameObject("Drag test");target.transform.position=mode.ViewCamera.transform.position+mode.ViewCamera.transform.right*3+mode.ViewCamera.transform.forward*3;
 var settings=UnityEngine.InputSystem.InputSystem.settings;var clone=UnityEngine.Object.Instantiate(settings);clone.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;clone.editorInputBehaviorInPlayMode=UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;UnityEngine.InputSystem.InputSystem.settings=clone;
 var mouse=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>();
 try{
 var point=new Vector2(Screen.width*.5f,Screen.height*.22f);
 UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new UnityEngine.InputSystem.LowLevel.MouseState{position=point}.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));await Task.Delay(100);
 float yaw=(float)Get(look,"viewYaw");pull.Begin(target.transform,3,60,180);await Task.Delay(200);
 for(int n=0;n<8;n++){point.x-=15;UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new UnityEngine.InputSystem.LowLevel.MouseState{position=point}.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));await Task.Delay(25);}
 Check((float)Get(look,"viewYaw")<yaw-5 && pull.IsPulling,"Counter-drag works during active pull");
 }finally{pull.Cancel();UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);UnityEngine.InputSystem.InputSystem.settings=settings;UnityEngine.Object.Destroy(clone);UnityEngine.Object.Destroy(target);director.enabled=true;}
 var events=(AttentionDistraction[])Get(director,"distractions");int index=Array.FindIndex(events,e=>e.followUpTarget!=null);Check(index>=0,"Follow-up exists");director.DeveloperJumpToEvent(index);Call(director,"BeginThought");
 int sentence=events[index].followUpThoughtSentence;try{events[index].followUpThoughtSentence=0;Call(director,"UpdateFollowUpGuidance");Check(pull.IsPulling && director.GuidanceTarget==events[index].followUpTarget,"Follow-up pulls toward second target");}finally{events[index].followUpThoughtSentence=sentence;}
 session.EndSession();Check(!pull.IsPulling,"Exit cancels pull");
 return "PASS: opposite mouse drag remains available during pull; follow-up target starts pull; leaving classroom cancels pull.";
 }

}
