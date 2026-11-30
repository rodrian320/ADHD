using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.ProviderImplementation;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using ClassroomPrototype;

public class PrototypeTestHandProvider : XRHandSubsystemProvider {
 public static Pose[][] poses;public static bool[] tracked=new[]{true,true};
 public override void Start(){} public override void Stop(){} public override void Destroy(){}
 public override void GetHandLayout(NativeArray<bool> layout){for(int i=0;i<layout.Length;i++)layout[i]=true;}
 public override XRHandSubsystem.UpdateSuccessFlags TryUpdateHands(XRHandSubsystem.UpdateType type,ref Pose left,NativeArray<XRHandJoint> lj,ref Pose right,NativeArray<XRHandJoint> rj){
  left=poses[0][XRHandJointID.Wrist.ToIndex()];right=poses[1][XRHandJointID.Wrist.ToIndex()];
  for(int i=0;i<lj.Length;i++){var id=XRHandJointIDUtility.FromIndex(i);lj[i]=XRHandProviderUtility.CreateJoint(Handedness.Left,tracked[0]?XRHandJointTrackingState.Pose:XRHandJointTrackingState.None,id,poses[0][i]);rj[i]=XRHandProviderUtility.CreateJoint(Handedness.Right,tracked[1]?XRHandJointTrackingState.Pose:XRHandJointTrackingState.None,id,poses[1][i]);}
  return (tracked[0]?XRHandSubsystem.UpdateSuccessFlags.LeftHandRootPose|XRHandSubsystem.UpdateSuccessFlags.LeftHandJoints:0)|(tracked[1]?XRHandSubsystem.UpdateSuccessFlags.RightHandRootPose|XRHandSubsystem.UpdateSuccessFlags.RightHandJoints:0);
 }
}
[DefaultExecutionOrder(-200)] public class PrototypeHandTick:MonoBehaviour{public XRHandSubsystem subsystem;private void OnEnable()=>Application.onBeforeRender+=BeforeRender;private void OnDisable()=>Application.onBeforeRender-=BeforeRender;private void BeforeRender(){if(subsystem!=null&&subsystem.running)subsystem.TryUpdateHands(XRHandSubsystem.UpdateType.BeforeRender);}private void Update(){if(subsystem!=null&&subsystem.running)subsystem.TryUpdateHands(XRHandSubsystem.UpdateType.Dynamic);}}
public class PrototypeHandHead:ClassroomViewController{public override Camera ViewCamera=>GetComponent<Camera>();public override bool IsHeadTracked=>true;public override string InputHint=>"Hand subsystem verification";public override void Recenter()=>NotifyRecentered();public override void SetSeatAnchor(Transform anchor){transform.SetPositionAndRotation(anchor.position,anchor.rotation);NotifyRecentered();}}
[DefaultExecutionOrder(-109)] public class PrototypeAimOverride : MonoBehaviour {
 public TrackedHandInteraction hand; public Transform space; public bool runtimeClosed;
 static readonly MethodInfo apply=typeof(TrackedHandInteraction).GetMethod("ApplySample",BindingFlags.NonPublic|BindingFlags.Instance);
 void Update(){if(hand==null||!hand.IsTracked)return;var t=hand.GrabInteractor.transform;var pose=new Pose(space.InverseTransformPoint(t.position),Quaternion.Inverse(space.rotation)*t.rotation);apply.Invoke(hand,new object[]{pose,hand.PinchDistance,pose,true,(bool?)runtimeClosed});}
}
public static class VerifyTrackedHands {
 const string Output="Builds/Verification/TrackedHands/";
 static T Find<T>()where T:UnityEngine.Object=>UnityEngine.Object.FindFirstObjectByType<T>();
 static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
 static void Set(object o,string name,object v)=>o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,v);
 static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);}
 static async Task Until(Func<bool> ok,string reason){float end=Time.realtimeSinceStartup+12;while(!ok()&&Time.realtimeSinceStartup<end)await Task.Delay(20);Check(ok(),reason);}
 static async Task Switch(ExperienceModeController mode,ClassroomViewController view,bool vr){mode.enabled=false;Set(mode,"requestedMode",vr?ExperienceModeController.ExperienceMode.VR:ExperienceModeController.ExperienceMode.Desktop);Set(mode,"vrView",view);mode.enabled=true;await Until(()=>mode.IsReady,"Mode failed");await Task.Delay(150);}
 static void Diagnostic(TrackedHandInteraction hand,string expected){var debug=Find<HandGrabDebug>();if(debug==null)return;var report=debug.Report(hand,out _);Check(report.Contains(expected),"Unexpected diagnostic: "+report);}
 static Pose[][] basis;static Transform space;
 static void Place(int side,Vector3 worldPinch,Quaternion worldRotation,bool closed){
  var source=basis[side];var dst=PrototypeTestHandProvider.poses[side];
  var original=(source[XRHandJointID.IndexTip.ToIndex()].position+source[XRHandJointID.ThumbTip.ToIndex()].position)*.5f;
  var originalForward=source[XRHandJointID.IndexTip.ToIndex()].position-source[XRHandJointID.IndexProximal.ToIndex()].position;
  var rotation=Quaternion.Inverse(space.rotation)*worldRotation*Quaternion.Inverse(Quaternion.LookRotation(originalForward,Vector3.up));
  var center=space.InverseTransformPoint(worldPinch);
  for(int i=0;i<dst.Length;i++)dst[i]=new Pose(center+rotation*(source[i].position-original),rotation*source[i].rotation);
  var forward=Quaternion.Inverse(space.rotation)*worldRotation*Vector3.forward;var across=Quaternion.Inverse(space.rotation)*worldRotation*Vector3.right;
  dst[XRHandJointID.IndexTip.ToIndex()].position=center+across*(closed?.006f:.03f);
  dst[XRHandJointID.ThumbTip.ToIndex()].position=center-across*(closed?.006f:.03f);
  dst[XRHandJointID.IndexProximal.ToIndex()].position=dst[XRHandJointID.IndexTip.ToIndex()].position-forward*.06f;
 }
 static void Capture(Camera camera,string name){var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1200,900,24);var image=new Texture2D(1200,900,TextureFormat.RGB24,false);try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1200,900),0,0);image.Apply();File.WriteAllBytes(Output+name+".png",image.EncodeToPNG());}finally{camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(image);}}
 public static async Task<object> Run(){
  Check(Application.isPlaying,"Enter Play first");var mode=Find<ExperienceModeController>();var original=Field<ClassroomViewController>(mode,"vrView");var session=Find<PrototypeSession>();var flow=Find<ExperienceFlowController>();var activity=Find<DeskWritingInteraction>();
  var head=new GameObject("Hand test head",typeof(Camera),typeof(AudioListener));var probe=head.AddComponent<PrototypeHandHead>();XRHandSubsystem subsystem=null;PrototypeHandTick tick=null;
  var hands=UnityEngine.Object.FindObjectsByType<TrackedHandInteraction>(FindObjectsSortMode.None).OrderBy(h=>h.IsLeftHand?0:1).ToArray();Check(hands.Length==2,"Missing tracked hands");space=Field<Transform>(hands[0],"trackingSpace");
  try{
   basis=new Pose[2][];PrototypeTestHandProvider.poses=new Pose[2][];PrototypeTestHandProvider.tracked=new[]{true,true};
   for(int side=0;side<2;side++){basis[side]=new Pose[XRHandJointID.EndMarker.ToIndex()];PrototypeTestHandProvider.poses[side]=new Pose[basis[side].Length];var skeleton=hands[side].GetComponentInChildren<XRHandSkeletonDriver>();Check(skeleton.jointTransformReferences.Count>=25,"Incomplete hand skeleton");foreach(var joint in skeleton.jointTransformReferences){basis[side][joint.xrHandJointID.ToIndex()]=new Pose(space.InverseTransformPoint(joint.jointTransform.position),Quaternion.Inverse(space.rotation)*joint.jointTransform.rotation);}}
   await Switch(mode,probe,true);
   for(int side=0;side<2;side++)Place(side,activity.PaperCenter+new Vector3(side==0?-.2f:.2f,.3f,0),Quaternion.identity,false);
   XRHandSubsystemDescriptor.Register(new XRHandSubsystemDescriptor.Cinfo{id="PrototypeTestHands",providerType=typeof(PrototypeTestHandProvider)});
   var descriptors=new List<XRHandSubsystemDescriptor>();SubsystemManager.GetSubsystemDescriptors(descriptors);subsystem=descriptors.Last(d=>d.id=="PrototypeTestHands").Create();subsystem.Start();tick=head.AddComponent<PrototypeHandTick>();tick.subsystem=subsystem;
   await Until(()=>hands.All(h=>h.IsTracked),"Hands did not consume subsystem joints");
   Check(hands.All(h=>h.GetComponentsInChildren<SkinnedMeshRenderer>().All(r=>r.enabled)),"Tracked mesh invisible");
   // Select Begin and the setup practice using the actual XR UI event path.
   var menu=Find<ExperienceMenuController>();
   Func<UnityEngine.UI.Button,Task> click=async button=>{
    var rect=(RectTransform)button.transform;var target=rect.TransformPoint(rect.rect.center);var origin=probe.transform.position+new Vector3(.2f,-.2f,.2f);var rotation=Quaternion.LookRotation(target-origin);
    Place(1,origin,rotation,false);await Task.Delay(250);var ray=Field<XRRayInteractor>(hands[1],"ray");Check(ray.TryGetCurrentUIRaycastResult(out var hit)&&hit.gameObject==button.gameObject,"Hand ray missed "+button.name);
    Place(1,origin,rotation,true);await Task.Delay(120);Place(1,origin,rotation,false);await Task.Delay(180);
   };
   await click(Field<UnityEngine.UI.Button>(session,"primaryButton"));Check(menu.IsSetup,"Hand pinch did not open setup");Check(!Field<UnityEngine.UI.Button>(menu,"resetButton").gameObject.activeSelf,"Setup reset returned");
   await click(Field<UnityEngine.UI.Button>(menu,"practiceButton"));Check(menu.HasPracticed,"Hand pinch practice failed");menu.Close();
   flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Classroom);await Until(()=>activity.Available,"Classroom unavailable");await Task.Delay(200);
   Check(Vector3.Distance(activity.GrabInteractable.attachTransform.position,activity.Tip)<.055f,"Pen grip remains too far from tip");
   // Phone and backpack share real XRI selection and the seated pinch input path.
   var props=UnityEngine.Object.FindObjectsByType<ClassroomPickupProp>(FindObjectsSortMode.None);
   Check(props.Length==2,"Missing phone/backpack");
   Check(!Find<HandGrabDebug>().PanelVisible,"Debug panel still enabled");
   Check(!UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Any(c=>c.name.Contains("Hand debug")),"Debug canvas still created");
   foreach(var prop in props) for(int side=0;side<2;side++){
    var item=prop.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
    var initial=prop.transform.position;
    Place(1-side,activity.PaperCenter+Vector3.up*1.2f,Quaternion.identity,false);
    var point=side==0 ? item.colliders[0].bounds.center :
     prop.name=="Phone" ? new Vector3(.354f,1.000f,-.581f) : new Vector3(-.315f,.808f,-1.062f);
    Place(side,point,Quaternion.identity,false);await Task.Delay(250);
    Place(side,point,Quaternion.identity,true);await Task.Delay(250);
    Check(hands[side].GrabInteractor.IsSelecting(item),"Cannot pick up "+prop.name+" side="+side);
    Place(side,point+Vector3.up*.20f,Quaternion.identity,true);await Task.Delay(300);
    Check(Vector3.Distance(prop.transform.position,initial)>.10f,"Animation overrode pickup "+prop.name);
    Place(1-side,prop.transform.position,Quaternion.identity,false);await Task.Delay(100);
    Place(1-side,prop.transform.position,Quaternion.identity,true);await Task.Delay(150);
    Check(hands[side].GrabInteractor.IsSelecting(item),"Other hand stole "+prop.name);
    Place(1-side,activity.PaperCenter+Vector3.up*1.2f,Quaternion.identity,false);
    Place(side,point+Vector3.up*.20f,Quaternion.identity,false);await Task.Delay(250);
    Check(!item.isSelected&&!prop.GetComponent<Rigidbody>().isKinematic,"Release did not enable physics "+prop.name);
    Check(prop.Manipulated,"Dropped prop unexpectedly reset "+prop.name);
    prop.PutBack();await Task.Delay(100);
    Check(Vector3.Distance(prop.transform.position,initial)<.005f,"Prop reset failed "+prop.name);
    Place(side,activity.PaperCenter+Vector3.up*1.2f,Quaternion.identity,false);
   }
   activity.PutBack();await Task.Delay(150);
   // Replay real-device disagreement and exercise reach hysteresis through XRI.
   var aimOverride=head.AddComponent<PrototypeAimOverride>();aimOverride.hand=hands[1];aimOverride.space=space;
   try {
    Place(1,activity.Pencil.position+Vector3.up*.33f,Quaternion.identity,true);await Task.Delay(250);
    Check(!activity.IsHeld,"Fresh 33 cm approach bypassed 30 cm entry");
    Place(1,activity.Pencil.position+Vector3.up*.25f,Quaternion.identity,false);await Task.Delay(250);
    Place(1,activity.Pencil.position+Vector3.up*.33f,Quaternion.identity,true);await Task.Delay(250);
    Check(activity.IsHeld&&hands[1].RuntimePinch==false,"Meta OPEN vetoed geometric pinch inside retained reach");
    Place(0,activity.Pencil.position,Quaternion.identity,false);await Task.Delay(150);
    Place(0,activity.Pencil.position,Quaternion.identity,true);await Task.Delay(250);
    Check(hands[1].GrabInteractor.IsSelecting(activity.GrabInteractable)&&!hands[0].GrabInteractor.hasSelection,"Other hand stole selected pen");
    Place(0,activity.PaperCenter+Vector3.up*.6f,Quaternion.identity,false);await Task.Delay(100);
    aimOverride.runtimeClosed=true;
    Place(1,activity.PaperCenter+Vector3.up*.2f,Quaternion.identity,false);await Task.Delay(250);
    Check(!activity.IsHeld,"Stale Meta CLOSED prevented open-hand release");
    aimOverride.runtimeClosed=false;activity.PutBack();await Task.Delay(100);
    Place(1,activity.Pencil.position+Vector3.up*.25f,Quaternion.identity,false);await Task.Delay(250);
    Place(1,activity.Pencil.position+Vector3.up*.38f,Quaternion.identity,false);await Task.Delay(250);
    Place(1,activity.Pencil.position+Vector3.up*.33f,Quaternion.identity,true);await Task.Delay(250);
    Check(!activity.IsHeld,"Leaving 35 cm did not reset reach latch");
   } finally { aimOverride.enabled=false;UnityEngine.Object.Destroy(aimOverride);Place(1,activity.PaperCenter+Vector3.up*.6f,Quaternion.identity,false);activity.PutBack(); }
   for(int side=0;side<2;side++){
    // Regression: users often pinch before entering the pen's overlap volume.
    Place(side,activity.Pencil.position+Vector3.up*.45f,Quaternion.identity,false);await Task.Delay(250);
    Place(side,activity.Pencil.position+Vector3.up*.45f,Quaternion.identity,true);await Task.Delay(200);
    Check(!activity.IsHeld,"Pinch grabbed outside reach");Diagnostic(hands[side],"Move pinch closer");
    Place(side,activity.Pencil.position+Vector3.up*.25f,Quaternion.identity,true);await Task.Delay(200);
    Check(activity.IsHeld&&Field<XRDirectInteractor>(hands[side],"grab").hasSelection,"Held pinch did not grab on approach for hand "+side);Diagnostic(hands[side],"HELD");
    Place(side,activity.PaperCenter+Vector3.up*.2f,Quaternion.identity,false);await Task.Delay(150);
    Check(!activity.IsHeld,"Approach grab did not release");activity.PutBack();await Task.Delay(100);
    Place(side,activity.Pencil.position,Quaternion.identity,false);await Task.Delay(250);Place(side,activity.Pencil.position,Quaternion.identity,true);await Task.Delay(200);
    Check(activity.IsHeld&&Field<XRDirectInteractor>(hands[side],"grab").hasSelection,"Pinch did not grab pen for hand "+side);
    var down=Quaternion.LookRotation(Vector3.down,Vector3.forward);
    int before=activity.InkSegments;
    for(int i=0;i<25;i++){var tip=activity.PaperCenter+new Vector3(-.09f+i*.007f,.001f,(side==0?-.05f:.05f)+.025f*Mathf.Sin(i*.3f));Place(side,tip-down*(new Vector3(0,0,.114f)-activity.GrabInteractable.attachTransform.localPosition),down,true);await Task.Delay(30);}
    Check(activity.InkSegments>before+5,"Pinched pen did not write");
    var skeleton=hands[side].GetComponentInChildren<XRHandSkeletonDriver>();
    var indexBone=skeleton.jointTransformReferences.First(j=>j.xrHandJointID==XRHandJointID.IndexTip).jointTransform;
    Check(Vector3.Distance(indexBone.position,space.TransformPoint(PrototypeTestHandProvider.poses[side][XRHandJointID.IndexTip.ToIndex()].position))<.005f,"Rendered fingertip does not match tracked joint");
    if(side==1){probe.transform.rotation=Quaternion.LookRotation(activity.PaperCenter-probe.transform.position);await Task.Delay(100);Capture(probe.ViewCamera,"Hands-Writing");}
    Place(side,activity.PaperCenter+Vector3.up*.15f,down,false);await Task.Delay(150);Check(!activity.IsHeld,"Open hand did not release");activity.PutBack();await Task.Delay(100);
   }
   Place(1,activity.Pencil.position,Quaternion.identity,false);await Task.Delay(200);Place(1,activity.Pencil.position,Quaternion.identity,true);await Task.Delay(150);Check(activity.IsHeld,"Regrab failed");
   PrototypeTestHandProvider.tracked[1]=false;await Task.Delay(150);Check(!hands[1].IsTracked&&!activity.IsHeld,"Tracking loss retained hand or grab");Diagnostic(hands[1],"Hand not tracked");Check(hands[1].GetComponentsInChildren<SkinnedMeshRenderer>().All(r=>!r.enabled),"Lost hand mesh remains visible");
   PrototypeTestHandProvider.tracked[1]=true;await Task.Delay(200);Check(!activity.IsHeld,"Recovery regrabbed with old pinch");Diagnostic(hands[1],"Open thumb/index to arm");
   int ink=activity.InkSegments;session.PauseSession();await Task.Delay(150);Check(activity.InkSegments==ink&&!activity.IsHeld,"Pause changed ink or retained grab");
   var debug=Find<HandGrabDebug>();if(debug!=null){var oldPath=debug.LogPath;debug.enabled=false;debug.enabled=true;Check(debug.LogPath!=oldPath,"Log session was not renewed");debug.Snapshot();using(var reader=new StreamReader(new FileStream(debug.LogPath,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)))Check(reader.ReadToEnd().Contains("SNAPSHOT"),"Diagnostic log missing");}
   var note="PASS: near-tip pen grip; logged seated hand positions pick phone/backpack; phone/backpack both-hand pickup, movement, release physics, no stealing and reset; no debug canvas; Meta OPEN geometric pinch and stale CLOSED release; 30/35 cm reach hysteresis; logger disable/re-enable snapshot; injected XRHandSubsystem joints drive both skinned hand models; hand ray pinches select Begin and practice; both hands grab from 25 cm on held-pinch approach (45 cm rejected) and pinch-grab/write/release via XRI; no grab outside reach; tracking loss hides/releases; recovery requires fresh pinch; pause preserves ink. Real Quest tracking not verified.";File.WriteAllText(Output+"Result.txt",note);return note;
  }finally{if(tick!=null)tick.subsystem=null;if(subsystem!=null){subsystem.Stop();subsystem.Destroy();}flow.RestartExperience();await Switch(mode,original,false);UnityEngine.Object.Destroy(head);}
 }
}
