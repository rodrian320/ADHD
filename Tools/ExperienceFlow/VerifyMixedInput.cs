using UnityEngine.InputSystem;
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
public static class VerifyMixedInput {
 static T Find<T>() where T:UnityEngine.Object=>UnityEngine.Object.FindFirstObjectByType<T>();
 static T Field<T>(UnityEngine.Object obj,string field) where T:UnityEngine.Object=>(T)new UnityEditor.SerializedObject(obj).FindProperty(field).objectReferenceValue;
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static void Set(UnityEngine.Object obj,string name,UnityEngine.Object value){var data=new UnityEditor.SerializedObject(obj);data.FindProperty(name).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();}
 static void PoseController(UnityEngine.InputSystem.InputDevice d,Transform space,Vector3 position,Quaternion rotation,bool tracked=true){
 using(var buffer=UnityEngine.InputSystem.LowLevel.StateEvent.From(d,out var evt)){
 d.GetChildControl<UnityEngine.InputSystem.Controls.Vector3Control>("pointer/position").WriteValueIntoEvent(space.InverseTransformPoint(position),evt);
 d.GetChildControl<UnityEngine.InputSystem.Controls.QuaternionControl>("pointer/rotation").WriteValueIntoEvent(Quaternion.Inverse(space.rotation)*rotation,evt);
 d.GetChildControl<UnityEngine.InputSystem.Controls.ButtonControl>("pointer/isTracked").WriteValueIntoEvent(tracked?1f:0f,evt);
 d.GetChildControl<UnityEngine.InputSystem.Controls.IntegerControl>("pointer/trackingState").WriteValueIntoEvent(tracked?3:0,evt);
 d.GetChildControl<UnityEngine.InputSystem.Controls.ButtonControl>("isTracked").WriteValueIntoEvent(tracked?1f:0f,evt);
 d.GetChildControl<UnityEngine.InputSystem.Controls.IntegerControl>("trackingState").WriteValueIntoEvent(tracked?3:0,evt);
 UnityEngine.InputSystem.InputSystem.QueueEvent(evt);
 }
 }
 static void Trigger(UnityEngine.InputSystem.InputDevice d,bool down){using(var buffer=UnityEngine.InputSystem.LowLevel.StateEvent.From(d,out var evt)){d.GetChildControl<UnityEngine.InputSystem.Controls.ButtonControl>("triggerPressed").WriteValueIntoEvent(down?1f:0f,evt);d.GetChildControl<UnityEngine.InputSystem.Controls.AxisControl>("trigger").WriteValueIntoEvent(down?1f:0f,evt);UnityEngine.InputSystem.InputSystem.QueueEvent(evt);}}
 static void Joints(Transform space,Vector3 center,Quaternion rotation,bool closed){
 var local=space.InverseTransformPoint(center);var rot=Quaternion.Inverse(space.rotation)*rotation;var poses=PrototypeTestHandProvider.poses[1];
 for(int i=0;i<poses.Length;i++)poses[i]=new Pose(local,rot);
 poses[XRHandJointID.IndexTip.ToIndex()].position=local+rot*Vector3.right*(closed?.006f:.03f);
 poses[XRHandJointID.ThumbTip.ToIndex()].position=local-rot*Vector3.right*(closed?.006f:.03f);
 poses[XRHandJointID.IndexProximal.ToIndex()].position=local+rot*Vector3.forward*.02f;
 poses[XRHandJointID.Wrist.ToIndex()].position=local-rot*Vector3.forward*.06f;
 }
 public static async Task<object> Run(){
 Check(Application.isPlaying,"Enter Play first");int start=Time.frameCount;await Task.Delay(200);Check(Time.frameCount>start,"Player frames frozen");
 var mode=Find<ExperienceModeController>();var actualView=Find<QuestPreviewViewController>();var ui=Find<VRClassroomUI>();
 var pointers=UnityEngine.Object.FindObjectsByType<QuestUIPointer>(FindObjectsInactive.Include,FindObjectsSortMode.None).OrderBy(p=>p.name).ToArray();
 Check(pointers.Length==2,"Missing controller pointers");actualView.PrepareControllerInput();
 foreach(var p in pointers){var driver=p.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();var r=p.GetComponent<XRRayInteractor>();Check(driver.positionInput.action.enabled&&driver.rotationInput.action.enabled&&driver.trackingStateInput.action.enabled&&r.uiPressInput.inputActionPerformed.enabled&&p.TrackingInput.enabled,"Input not prepared before XR startup: "+p.name);}
 var head=new GameObject("Compatibility probe head",typeof(Camera));var mock=head.AddComponent<PrototypeHandHead>();
 var originalView=Field<ClassroomViewController>(mode,"vrView");var settings=UnityEngine.InputSystem.InputSystem.settings;var testSettings=UnityEngine.Object.Instantiate(settings);
 var originalAim=MetaAimHand.right; var devices=new List<UnityEngine.InputSystem.InputDevice>();XRHandSubsystem subsystem=null;GameObject targetObject=null;
 try {
 testSettings.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;testSettings.editorInputBehaviorInPlayMode=UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;UnityEngine.InputSystem.InputSystem.settings=testSettings;
 mode.enabled=false;Set(mode,"vrView",mock);var md=new UnityEditor.SerializedObject(mode);md.FindProperty("requestedMode").enumValueIndex=1;md.ApplyModifiedPropertiesWithoutUndo();mode.enabled=true;await Task.Delay(500);
 Check(ui.IsVRLayout&&ui.IsMenuVisible,"VR menu not ready");
 var canvas=Field<Canvas>(ui,"mainCanvas");targetObject=new GameObject("Compatibility button",typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(UnityEngine.UI.Button));targetObject.layer=5;targetObject.transform.SetParent(canvas.transform,false);
 var rect=(RectTransform)targetObject.transform;rect.sizeDelta=new Vector2(180,70);var button=targetObject.GetComponent<UnityEngine.UI.Button>();int clicks=0;button.onClick.AddListener(()=>clicks++);Canvas.ForceUpdateCanvases();var target=rect.TransformPoint(rect.rect.center);
 // Exact runtime-generated layout captured from the user's Quest Link session.
 UnityEngine.InputSystem.InputSystem.RegisterLayout(System.IO.File.ReadAllText("Tools/ExperienceFlow/Fixtures/QuestTouchPlusRuntimeLayout.json"),"CapturedTouchPlus");
 for(int i=0;i<2;i++){var d=UnityEngine.InputSystem.InputSystem.AddDevice("CapturedTouchPlus");Check(d.TryGetChildControl("pointerPosition")==null&&d.TryGetChildControl("pointerRotation")==null,"Fixture must reproduce missing legacy pose aliases");UnityEngine.InputSystem.InputSystem.SetDeviceUsage(d,i==0?UnityEngine.InputSystem.CommonUsages.LeftHand:UnityEngine.InputSystem.CommonUsages.RightHand);devices.Add(d);}
 var hand=UnityEngine.Object.FindObjectsByType<TrackedHandInteraction>(FindObjectsSortMode.None).First(h=>!h.IsLeftHand);var space=Field<Transform>(hand,"trackingSpace");var origin=mock.transform.position+new Vector3(.2f,-.2f,.2f);var aimRotation=Quaternion.LookRotation(target-origin);
 PrototypeTestHandProvider.poses=new[]{new Pose[XRHandJointID.EndMarker.ToIndex()],new Pose[XRHandJointID.EndMarker.ToIndex()]};PrototypeTestHandProvider.tracked=new[]{false,true};Joints(space,origin,aimRotation,false);
 var aim=UnityEngine.InputSystem.InputSystem.AddDevice<MetaAimHand>();devices.Add(aim);UnityEngine.InputSystem.InputSystem.SetDeviceUsage(aim,UnityEngine.InputSystem.CommonUsages.RightHand);aim.MakeCurrent();MetaAimHand.right=aim;
 using(var eventBuffer=UnityEngine.InputSystem.LowLevel.StateEvent.From(aim,out var aimEvent)){
 aim.isTracked.WriteValueIntoEvent(1f,aimEvent);aim.aimFlags.WriteValueIntoEvent((int)MetaAimFlags.Valid,aimEvent);
 aim.devicePosition.WriteValueIntoEvent(space.InverseTransformPoint(origin),aimEvent);aim.deviceRotation.WriteValueIntoEvent(Quaternion.Inverse(space.rotation)*aimRotation,aimEvent);aim.indexPressed.WriteValueIntoEvent(0f,aimEvent);
 UnityEngine.InputSystem.InputSystem.QueueEvent(aimEvent);
 }
 XRHandSubsystemDescriptor.Register(new XRHandSubsystemDescriptor.Cinfo{id="MixedInputProbe",providerType=typeof(PrototypeTestHandProvider)});var descriptors=new List<XRHandSubsystemDescriptor>();SubsystemManager.GetSubsystemDescriptors(descriptors);subsystem=descriptors.Last(d=>d.id=="MixedInputProbe").Create();subsystem.Start();head.AddComponent<PrototypeHandTick>().subsystem=subsystem;
 for(int i=0;i<2;i++)PoseController(devices[i],pointers[i].transform.parent,origin,aimRotation);
 await Task.Delay(500);Check(hand.IsTracked&&hand.RuntimePinch==false,"Expected tracked hand: status="+hand.TrackingStatus+" runtime="+hand.RuntimePinch+" right="+(MetaAimHand.right==aim)+" tracked="+aim.isTracked.ReadValue()+" flags="+aim.aimFlags.ReadValue());
 for(int i=0;i<2;i++){
 var p=pointers[i];var ray=p.GetComponent<XRRayInteractor>();Check(ray.enableUIInteraction&&p.GetComponent<LineRenderer>().enabled,"Hand tracking suppressed controller "+p.name);
 var moved=origin+Vector3.right*.08f;PoseController(devices[i],p.transform.parent,moved,Quaternion.LookRotation(target-moved));await Task.Delay(180);
 Check(Vector3.Distance(p.transform.position,moved)<.005f,"Controller position frozen: "+p.name);Check(Quaternion.Angle(p.transform.rotation,Quaternion.LookRotation(target-moved))<1,"Controller rotation frozen: "+p.name);
 Check(ray.TryGetCurrentUIRaycastResult(out var hit)&&hit.gameObject==targetObject,"Controller UI hover missed: "+p.name);
 int before=clicks;Trigger(devices[i],true);await Task.Delay(120);Trigger(devices[i],false);await Task.Delay(180);Check(clicks==before+1,"Controller trigger click failed or duplicated: "+p.name);
 }
 int handBefore=clicks;Joints(space,origin,aimRotation,true);await Task.Delay(150);Check(!hand.Pinching,"Menu pinch should be disabled");Joints(space,origin,aimRotation,false);await Task.Delay(180);Check(clicks==handBefore,"Hand pinch clicked controller-only UI");
 PoseController(devices[1],pointers[1].transform.parent,origin,aimRotation,false);await Task.Delay(150);Check(!pointers[1].GetComponent<XRRayInteractor>().enableUIInteraction,"Lost controller remained interactive");
 handBefore=clicks;Joints(space,origin,aimRotation,true);await Task.Delay(120);Joints(space,origin,aimRotation,false);await Task.Delay(160);Check(clicks==handBefore,"Hand UI became active after controller tracking loss");
 PoseController(devices[1],pointers[1].transform.parent,origin,aimRotation,true);await Task.Delay(160);Check(pointers[1].GetComponent<XRRayInteractor>().enableUIInteraction,"Controller did not recover beside tracked hand");
 PrototypeTestHandProvider.tracked[1]=false;await Task.Delay(150);int recovery=clicks;Trigger(devices[1],true);await Task.Delay(100);Trigger(devices[1],false);await Task.Delay(150);Check(clicks==recovery+1,"Controller click failed after hand loss");
 Find<ExperienceFlowController>().DeveloperGoTo(ExperienceFlowController.FlowStage.Classroom);PrototypeTestHandProvider.tracked[1]=true;float deadline=Time.realtimeSinceStartup+12;while(!Find<DeskWritingInteraction>().Available&&Time.realtimeSinceStartup<deadline)await Task.Delay(100);await Task.Delay(100);
 subsystem.Stop();await Task.Delay(200);Check(!hand.IsTracked,"Stopped hand subsystem retained interaction");
 subsystem.Start();await Task.Delay(250);Check(hand.IsTracked,"Hand did not recover after subsystem restart");
 var visualHand=hand.GetComponentInChildren<UnityEngine.XR.Hands.XRHandSkeletonDriver>(true);
 Check(visualHand!=null&&visualHand.GetComponentsInChildren<Renderer>(true).Any(r=>r.enabled&&r.gameObject.activeInHierarchy),"Hand mesh did not return after subsystem restart");
 Check(hand.IsTracked,"Hand lost before desk test");foreach(var h in UnityEngine.Object.FindObjectsByType<DeskWritingHand>(FindObjectsSortMode.None))Check(h.GetComponent<XRDirectInteractor>().enabled,"Controller grab: "+h.name+" available="+Find<DeskWritingInteraction>().AvailabilityStatus+" tracked="+h.TrackingInput.ReadValue<float>());
 Check(!Field<XRRayInteractor>(hand,"ray").enabled,"Hand menu ray still enabled"); var writing=Find<DeskWritingInteraction>(); Joints(space,writing.GrabInteractable.attachTransform.position,Quaternion.identity,false);await Task.Delay(200);Joints(space,writing.GrabInteractable.attachTransform.position,Quaternion.identity,true);await Task.Delay(250);Check(hand.GrabInteractor.IsSelecting(writing.GrabInteractable),"Hand cannot pinch-grab pen in classroom");        // Exercise actual tracked joints -> XRI selection -> paper texture, including hand tracking overshoot.
        var rotation=Quaternion.LookRotation(new Vector3(0,-.94f,.342f),Vector3.up);
        var tipFromGrip=writing.Pencil.InverseTransformPoint(writing.Tip)-writing.GrabInteractable.attachTransform.localPosition;
        Action<Vector3> moveTip=tip=>{
            Joints(space,tip-rotation*tipFromGrip,rotation,true);
            var joints=PrototypeTestHandProvider.poses[1];
            var localRotation=Quaternion.Inverse(space.rotation)*rotation;
            joints[XRHandJointID.IndexProximal.ToIndex()].position=joints[XRHandJointID.IndexTip.ToIndex()].position-localRotation*Vector3.forward*.035f;
        };
        for(int i=0;i<36;i++){moveTip(writing.PaperCenter+new Vector3(-.08f+i*.004f,-.015f,.04f*Mathf.Sin(i*.25f)));await Task.Delay(35);}
        Check(writing.IsWriting&&writing.InkSegments>15,"Tracked-hand writing failed: tip="+writing.Tip+" paper="+writing.PaperCenter+" held="+writing.IsHeld);
        var ink=(Texture2D)writing.transform.Find("Writable paper surface").GetComponent<Renderer>().sharedMaterial.GetTexture("_BaseMap");
        Check(ink.GetPixels32().Count(c=>c.r<100)>40,"Hand writing did not modify ink texture");
        for(int i=0;i<24;i++){moveTip(writing.PaperCenter+new Vector3(-.07f+i*.005f,.14f,-.06f));await Task.Delay(35);}
        Check(writing.IsAssistedWriting&&writing.InkSegments>35,"14 cm assisted writing failed");
        moveTip(writing.PaperCenter+Vector3.up*.23f);await Task.Delay(180);int inkCount=writing.InkSegments;Check(!writing.IsWriting,"Lift did not stop hand writing");
        moveTip(writing.PaperCenter+new Vector3(.04f,.23f,0));await Task.Delay(150);Check(writing.InkSegments==inkCount,"Air movement drew ink");
        var preview=new GameObject("Hand writing preview",typeof(Camera));var pc=preview.GetComponent<Camera>();pc.stereoTargetEye=StereoTargetEyeMask.None;pc.transform.position=new Vector3(.05f,1.35f,-.95f);pc.transform.LookAt(writing.PaperCenter);pc.fieldOfView=48;
        var rt=RenderTexture.GetTemporary(1000,800,24);var pixels=new Texture2D(1000,800,TextureFormat.RGB24,false);var oldRT=RenderTexture.active;
        try{pc.targetTexture=rt;pc.Render();RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,1000,800),0,0);pixels.Apply();System.IO.Directory.CreateDirectory("Builds/Verification/Polish");System.IO.File.WriteAllBytes("Builds/Verification/Polish/HandWriting.png",pixels.EncodeToPNG());}finally{pc.targetTexture=null;RenderTexture.active=oldRT;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(pixels);UnityEngine.Object.Destroy(preview);}

Joints(space,hand.GrabInteractor.transform.position,Quaternion.identity,false);await Task.Delay(150);Check(!writing.IsHeld,"Opening hand did not release pen"); return new {passed=true,clicks,frames=Time.frameCount-start,checks="hand subsystem stop/restart restores tracking and visible mesh; pre-start input registration; both controller poses and trigger clicks while hand tracked; hand UI disabled even with controllers lost; controller tracking recovery; tracked hand pen grab, tilted contact writing, 14 cm assisted writing, 23 cm cutoff, visible ink texture, lift-off and release in classroom"};
 } finally {
 MetaAimHand.right=originalAim;foreach(var d in devices)UnityEngine.InputSystem.InputSystem.RemoveDevice(d);
 if(subsystem!=null){head.GetComponent<PrototypeHandTick>().subsystem=null;subsystem.Stop();subsystem.Destroy();}
 UnityEngine.InputSystem.InputSystem.settings=settings;UnityEngine.Object.Destroy(testSettings);UnityEngine.Object.Destroy(targetObject);
 mode.enabled=false;Set(mode,"vrView",originalView);var md=new UnityEditor.SerializedObject(mode);md.FindProperty("requestedMode").enumValueIndex=0;md.ApplyModifiedPropertiesWithoutUndo();mode.enabled=true;
 UnityEngine.Object.Destroy(head);Find<ExperienceFlowController>().RestartExperience();
 }
 }
}



