using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public sealed class DeskHeadProbe : ClassroomViewController {
 public override Camera ViewCamera=>GetComponent<Camera>(); public override bool IsHeadTracked=>true;
 public override string InputHint=>"Desk input verification";
 public override void Recenter()=>NotifyRecentered();
 public override void SetSeatAnchor(Transform anchor){transform.SetPositionAndRotation(anchor.position,anchor.rotation);NotifyRecentered();}
}
public static class VerifyDeskWriting {
 const string Output="Builds/Verification/DeskWriting/";
 static T Find<T>() where T:UnityEngine.Object=>UnityEngine.Object.FindFirstObjectByType<T>();
 static T Field<T>(object o,string n)=>(T)o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);
 static void Set(object o,string n,object value)=>o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(o,value);
 static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);}
 static async Task Until(Func<bool> ok,string reason){float end=Time.realtimeSinceStartup+12;while(!ok()&&Time.realtimeSinceStartup<end)await Task.Delay(20);Check(ok(),reason);}
 static void Capture(Camera camera,string name){var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1200,900,24);var image=new Texture2D(1200,900,TextureFormat.RGB24,false);try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1200,900),0,0);image.Apply();File.WriteAllBytes(Output+name+".png",image.EncodeToPNG());}finally{camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(image);}}
 static async Task Enter(){var flow=Find<ExperienceFlowController>();flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Classroom);await Until(()=>Find<DeskWritingInteraction>().Available,"Classroom unavailable");await Task.Delay(250);}
 public static async Task<object> Desktop(){
  Check(Application.isPlaying,"Enter Play first");var activity=Find<DeskWritingInteraction>();var mode=Find<ExperienceModeController>();var session=Find<PrototypeSession>();
  var oldSettings=InputSystem.settings;var clone=UnityEngine.Object.Instantiate(oldSettings);clone.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;clone.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings=clone;
  var mouse=InputSystem.AddDevice<Mouse>();var camera=mode.ViewCamera;var oldRotation=camera.transform.localRotation;
  try{
   await Enter();camera.transform.rotation=Quaternion.LookRotation(activity.PaperCenter-camera.transform.position);
   // Stop only the preview camera's drag update while injecting screen-space mouse events.
   var look=camera.GetComponent<DesktopLookController>();look.enabled=false;
   try{
    var screen=(Vector2)camera.WorldToScreenPoint(activity.Pencil.position);
    InputSystem.QueueStateEvent(mouse,new MouseState{position=screen});await Task.Delay(80);
    InputSystem.QueueStateEvent(mouse,new MouseState{position=screen}.WithButton(MouseButton.Right));await Task.Delay(120);
    Check(activity.IsHeld,"Desktop right-button pickup failed");
    for(int i=0;i<40;i++){var point=activity.PaperCenter+new Vector3(-.1f+i*.005f,0,.06f*Mathf.Sin(i*.3f));screen=camera.WorldToScreenPoint(point);InputSystem.QueueStateEvent(mouse,new MouseState{position=screen}.WithButton(MouseButton.Right));await Task.Delay(20);}
    int strokes=activity.InkSegments;Check(strokes>15,"Desktop paper has no ink");
    InputSystem.QueueStateEvent(mouse,new MouseState{position=screen});await Task.Delay(100);Check(!activity.IsHeld,"Desktop release failed");
    session.PauseSession();await Task.Delay(100);int paused=activity.InkSegments;
    InputSystem.QueueStateEvent(mouse,new MouseState{position=screen}.WithButton(MouseButton.Right));await Task.Delay(150);Check(!activity.IsHeld&&activity.InkSegments==paused,"Pause permitted writing");
    InputSystem.QueueStateEvent(mouse,new MouseState{position=screen});session.BeginOrResume();await Task.Delay(150);Check(activity.InkSegments==strokes,"Resume lost paper");
    activity.Pencil.position+=Vector3.down*2;await Task.Delay(100);Check(activity.Pencil.position.y>.7f,"Dropped pen did not return");
    Find<ExperienceFlowController>().DeveloperGoTo(ExperienceFlowController.FlowStage.ReturnToMeeting);await Task.Delay(200);Check(!activity.Available&&!activity.IsHeld,"Transition retained pen interaction");
    await Enter();Check(activity.InkSegments==0,"Classroom restart retained ink");
    string result="PASS: real mouse input pickup, drawing, release; paused input blocked; resume retains ink; dropped pen returns; transition releases; classroom restart clears ink.";File.WriteAllText(Output+"Desktop.txt",result);return result;
   }finally{look.enabled=true;camera.transform.localRotation=oldRotation;}
  }finally{InputSystem.RemoveDevice(mouse);InputSystem.settings=oldSettings;UnityEngine.Object.Destroy(clone);Find<ExperienceFlowController>().RestartExperience();}
 }
 static async Task Switch(ExperienceModeController mode,ClassroomViewController view,bool vr){mode.enabled=false;Set(mode,"requestedMode",vr?ExperienceModeController.ExperienceMode.VR:ExperienceModeController.ExperienceMode.Desktop);Set(mode,"vrView",view);mode.enabled=true;await Until(()=>mode.IsReady,"Mode initialization");await Task.Delay(150);}
 static void Pose(InputDevice device,Transform parent,Vector3 position,Quaternion rotation){InputSystem.QueueDeltaStateEvent(device.GetChildControl<Vector3Control>("pointerPosition"),parent.InverseTransformPoint(position));InputSystem.QueueDeltaStateEvent(device.GetChildControl<QuaternionControl>("pointerRotation"),Quaternion.Inverse(parent.rotation)*rotation);}
 static void Grip(InputDevice device,bool value){InputSystem.QueueDeltaStateEvent(device.GetChildControl<ButtonControl>("gripPressed"),value?1f:0f);InputSystem.QueueDeltaStateEvent(device.GetChildControl<AxisControl>("grip"),value?1f:0f);}
 public static async Task<object> VR(){
  var activity=Find<DeskWritingInteraction>();var mode=Find<ExperienceModeController>();var original=Field<ClassroomViewController>(mode,"vrView");var session=Find<PrototypeSession>();var oldSettings=InputSystem.settings;var clone=UnityEngine.Object.Instantiate(oldSettings);
  var head=new GameObject("Desk test head",typeof(Camera),typeof(AudioListener));var probe=head.AddComponent<DeskHeadProbe>();InputDevice left=null,right=null;
  try{
   clone.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;clone.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings=clone;
   await Switch(mode,probe,true);
   InputSystem.RegisterLayout(@"{""name"":""DeskTestController"",""extend"":""XRController"",""controls"":[{""name"":""isTracked"",""layout"":""Button"",""format"":""FLT""},{""name"":""trackingState"",""layout"":""Integer"",""format"":""INT""},{""name"":""pointerPosition"",""layout"":""Vector3""},{""name"":""pointerRotation"",""layout"":""Quaternion""},{""name"":""gripPressed"",""layout"":""Button"",""format"":""FLT""},{""name"":""grip"",""layout"":""Axis""}]}");
   left=InputSystem.AddDevice("DeskTestController");right=InputSystem.AddDevice("DeskTestController");InputSystem.SetDeviceUsage(left,UnityEngine.InputSystem.CommonUsages.LeftHand);InputSystem.SetDeviceUsage(right,UnityEngine.InputSystem.CommonUsages.RightHand);
   foreach(var device in new[]{left,right}){InputSystem.QueueDeltaStateEvent(device.GetChildControl<ButtonControl>("isTracked"),1f);InputSystem.QueueDeltaStateEvent(device.GetChildControl<IntegerControl>("trackingState"),3);}
   await Enter();
   foreach(var pair in new[]{(left,"LeftHand"),(right,"RightHand")}){
    var hand=UnityEngine.Object.FindObjectsByType<DeskWritingHand>(FindObjectsSortMode.None).First(h=>h.name.StartsWith(pair.Item2));var direct=hand.GetComponent<XRDirectInteractor>();
    Pose(pair.Item1,hand.transform.parent,activity.Pencil.position,Quaternion.identity);await Task.Delay(250);
    Grip(pair.Item1,true);await Task.Delay(250);Check(activity.IsHeld&&direct.hasSelection,pair.Item2+" grip did not grab pen; hover="+direct.hasHover);
    var rotation=Quaternion.LookRotation(Vector3.down,Vector3.forward);
    for(int i=0;i<40;i++){var tip=activity.PaperCenter+new Vector3(-.09f+i*.004f,.001f,.045f*Mathf.Sin(i*.25f));Pose(pair.Item1,hand.transform.parent,tip-rotation*new Vector3(0,0,.114f-activity.GrabInteractable.attachTransform.localPosition.z),rotation);await Task.Delay(25);}
    Check(activity.InkSegments>10,pair.Item2+" has no ink");
    Grip(pair.Item1,false);await Task.Delay(150);Check(!activity.IsHeld,"Grip release failed");
    activity.PutBack();await Task.Delay(100);
   }
   int ink=activity.InkSegments;Check(ink>30,"Both hands writing failed");
   var rightHand=UnityEngine.Object.FindObjectsByType<DeskWritingHand>(FindObjectsSortMode.None).First(h=>h.name.StartsWith("RightHand"));
   Pose(right,rightHand.transform.parent,activity.Pencil.position,Quaternion.identity);await Task.Delay(150);Grip(right,true);await Task.Delay(150);Check(activity.IsHeld,"Regrab failed");
   InputSystem.QueueDeltaStateEvent(right.GetChildControl<ButtonControl>("isTracked"),0f);await Task.Delay(150);Check(!activity.IsHeld,"Tracking loss retained selection");Grip(right,false);
   ink=activity.InkSegments;session.PauseSession();await Task.Delay(100);Check(!activity.IsHeld&&activity.InkSegments==ink,"Pause failed");session.BeginOrResume();await Task.Delay(100);
   Check(!UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsSortMode.None).Any(p=>p.GetComponent<LineRenderer>().enabled),"Desk interaction exposed menu rays");
   string result="PASS: both simulated tracked controllers grab through XRI grip input, write, release; tracking loss releases; pause retains ink; classroom UI rays stay hidden. Physical Quest reach and handwriting feel require wearer testing.";File.WriteAllText(Output+"VR.txt",result);return result;
  }finally{if(left!=null)InputSystem.RemoveDevice(left);if(right!=null)InputSystem.RemoveDevice(right);InputSystem.settings=oldSettings;UnityEngine.Object.Destroy(clone);Find<ExperienceFlowController>().RestartExperience();await Switch(mode,original,false);UnityEngine.Object.Destroy(head);}
 }
}



