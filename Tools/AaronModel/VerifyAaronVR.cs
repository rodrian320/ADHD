using System;using System.Linq;using System.Threading.Tasks;using UnityEngine;using UnityEditor;using ClassroomPrototype;
public static class VerifyAaronVR {
 static T Find<T>()where T:UnityEngine.Object=>UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
 static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
 public static async Task<object> Run(){
 var flow=Find<ExperienceFlowController>();Check(flow.DeveloperGoTo(ExperienceFlowController.FlowStage.OpeningMeeting),"Opening stage unavailable");float deadline=Time.realtimeSinceStartup+12;while((!Find<AaronConversationPose>().gameObject.activeInHierarchy||!Find<ConversationSequencePlayer>().IsPlaying)&&Time.realtimeSinceStartup<deadline)await Task.Delay(100);Check(Find<AaronConversationPose>().gameObject.activeInHierarchy&&Find<ConversationSequencePlayer>().IsPlaying,"Opening did not start");await Task.Delay(500);
 var actor=Find<AaronConversationPose>();var view=Find<ExperienceModeController>();var player=Find<ConversationSequencePlayer>();var so=new SerializedObject(player);var director=(UnityEngine.Playables.PlayableDirector)so.FindProperty("director").objectReferenceValue;
 director.Pause();var session=Find<PrototypeSession>();session.PauseSession();await Task.Delay(100);
 var hips=actor.GetComponentsInChildren<Transform>(true).First(t=>t.name=="mixamorig:Hips");var rootPosition=actor.transform.position;var rootRotation=actor.transform.rotation;var hipPosition=hips.position;
 var camera=view.ViewCamera;var original=camera.transform.rotation;var look=camera.GetComponent<DesktopLookController>();bool wasLook=look!=null&&look.enabled;if(look!=null)look.enabled=false;
 try {
 foreach(var yaw in new[]{-60f,60f,120f}){camera.transform.rotation=original*Quaternion.Euler(0,yaw,0);await Task.Delay(100);Check(Vector3.Distance(actor.transform.position,rootPosition)<.001f&&Quaternion.Angle(actor.transform.rotation,rootRotation)<.01f,"Aaron root follows camera");Check(Vector3.Distance(hips.position,hipPosition)<.002f,"Aaron skeleton follows camera");}
 camera.transform.rotation=original;
 var renderers=actor.transform.Find("AaronVisual").GetComponentsInChildren<SkinnedMeshRenderer>(true);Check(renderers.All(r=>r.sharedMaterials.All(m=>m!=null&&m.shader.name=="Universal Render Pipeline/Lit"&&!ShaderUtil.ShaderHasError(m.shader))),"Broken Aaron material");
 Check(Mathf.Abs(hips.position.x)<.2f&&Mathf.Abs(hips.position.z+.65f)<.25f&&hips.position.y>.35f&&hips.position.y<.85f,"Aaron not on seat: "+hips.position);
 // Inspect seating from a fixed world camera, independent of the player's head.
 var preview=new GameObject("Aaron seating verification",typeof(Camera));var cam=preview.GetComponent<Camera>();cam.transform.position=new Vector3(1.5f,1.6f,1.25f);cam.transform.LookAt(hips.position+Vector3.up*.15f);cam.fieldOfView=45;cam.stereoTargetEye=StereoTargetEyeMask.None;
 var rt=RenderTexture.GetTemporary(900,900,24);var texture=new Texture2D(900,900,TextureFormat.RGB24,false);var previous=RenderTexture.active;
 try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,900,900),0,0);texture.Apply();System.IO.Directory.CreateDirectory("Builds/Verification/AaronVR");System.IO.File.WriteAllBytes("Builds/Verification/AaronVR/Seated.png",texture.EncodeToPNG());}finally{cam.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(texture);UnityEngine.Object.Destroy(preview);}
 return new {passed=true,hip=hips.position.ToString(),actorParent=actor.transform.parent.name,renderers=renderers.Length,cameraIndependent=true,openingTime=director.time};
 }finally{camera.transform.rotation=original;if(look!=null)look.enabled=wasLook;flow.RestartExperience();}
 }
}
