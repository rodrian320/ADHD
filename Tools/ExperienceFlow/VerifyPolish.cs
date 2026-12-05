using System;using System.Linq;using System.Reflection;using System.Threading.Tasks;using UnityEngine;using UnityEditor;using ClassroomPrototype;
public static class VerifyPolish {
 static T Find<T>()where T:UnityEngine.Object=>UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static void Field(object o,string n,object v)=>o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(o,v);
 static void Call(object o,string n,params object[] args)=>o.GetType().GetMethod(n,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,args);
 static void Capture(Camera cam,string name){var rt=RenderTexture.GetTemporary(1000,800,24);var texture=new Texture2D(1000,800,TextureFormat.RGB24,false);var previous=RenderTexture.active;try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1000,800),0,0);texture.Apply();System.IO.Directory.CreateDirectory("Builds/Verification/Polish");System.IO.File.WriteAllBytes("Builds/Verification/Polish/"+name+".png",texture.EncodeToPNG());}finally{cam.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(texture);}}
 public static async Task<object> Run(){
 var flow=Find<ExperienceFlowController>();var perspective=Find<ClassroomPerspectiveController>();var board=UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(t=>t.name=="BoardText");
 var writing=Find<DeskWritingInteraction>();var phone=(GameObject)new SerializedObject(writing).FindProperty("phone").objectReferenceValue;
 Check(flow.DeveloperGoTo(ExperienceFlowController.FlowStage.OpeningMeeting),"Cannot enter opening");await Task.Delay(5000);Check(perspective.IsMeetingView&&!board.gameObject.activeInHierarchy,"Blackboard visible during opening");Check(!writing.Pencil.gameObject.activeInHierarchy&&!phone.activeInHierarchy,"Desk props visible during opening");
 Check(flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Classroom),"Cannot enter classroom");await Task.Delay(5000);Check(board.gameObject.activeInHierarchy,"Blackboard did not restore");Check(Find<PrototypeSession>().IsRunning,"Classroom not running");Check(writing.Pencil.gameObject.activeInHierarchy&&phone.activeInHierarchy,"Desk props hidden in classroom");
 var teacher=GameObject.Find("PlaceholderArt/People/Teacher/TeacherVisual");Check(teacher.GetComponentsInChildren<SkinnedMeshRenderer>(true).All(r=>r.sharedMaterials.All(m=>m!=null&&m.shader.name=="Universal Render Pipeline/Lit"&&!ShaderUtil.ShaderHasError(m.shader))),"Teacher shader error");
 var pen=Find<DeskWritingInteraction>().Pencil;Check(pen.position.x>.15f&&pen.position.z<-.3f,"Pen not near right edge");
 var go=new GameObject("Polish Preview",typeof(Camera));var cam=go.GetComponent<Camera>();cam.stereoTargetEye=StereoTargetEyeMask.None;cam.fieldOfView=48;
 var guidance=Find<AttentionCueController>();var visuals=UnityEngine.Object.FindObjectsByType<AttentionTargetVisual>(FindObjectsInactive.Include,FindObjectsSortMode.None);
 Check(!ShaderUtil.ShaderHasError(Shader.Find("Classroom/Attention Outline")),"Outline shader error");
 try{
 var target=visuals.First(v=>v.name=="TeacherTarget");Field(guidance,"target",target.transform);Field(guidance,"elapsed",5f);Field(guidance,"<LocalVisualStrength>k__BackingField",.8f);Call(target,"LateUpdate");Check(target.AppliedStrength>0,"Outline failed to activate");Check(teacher.GetComponentsInChildren<Renderer>().Any(r=>r.name=="Attention Outline"&&r.enabled),"Outline not bound to teacher");
 cam.transform.position=new Vector3(1.4f,1.65f,1.4f);cam.transform.LookAt(new Vector3(0,1.25f,4.45f));
 var swarm=Find<AttentionSwarmHint>();Call(swarm,"CreateSwarm");Field(swarm,"target",target.transform);Field(swarm,"center",target.transform.position+Vector3.back*.3f);Field(swarm,"alpha",.8f);Field(swarm,"elapsed",5f);Call(swarm,"DrawSwarm",cam);var swarmRenderer=(MeshRenderer)swarm.GetType().GetField("meshRenderer",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(swarm);swarmRenderer.enabled=true;Capture(cam,"TeacherCue");
  var talking=visuals.First(v=>v.name=="TalkingTarget");Field(guidance,"target",talking.transform);Call(target,"LateUpdate");Call(talking,"LateUpdate");swarmRenderer.enabled=false;
 cam.transform.position=new Vector3(-.2f,1.35f,-.7f);cam.transform.LookAt(new Vector3(-2,1.05f,.7f));cam.fieldOfView=56;Capture(cam,"TalkingHalo-Seated");
 cam.transform.position=new Vector3(-2,1.5f,2.8f);cam.transform.LookAt(new Vector3(-2,1.0f,.7f));Capture(cam,"TalkingHalo-Front");
 Field(guidance,"target",target.transform);Call(talking,"LateUpdate");Call(target,"LateUpdate");
Find<PrototypeSession>().PauseSession();Call(target,"LateUpdate");Check(target.AppliedStrength==0&&!teacher.GetComponentsInChildren<Renderer>().Any(r=>r.name=="Attention Outline"&&r.enabled),"Outline persists during pause");
 cam.transform.position=new Vector3(.05f,1.35f,-.95f);cam.transform.LookAt(new Vector3(.03f,.76f,-.27f));Capture(cam,"PenPosition");
 foreach(var stage in new[]{ExperienceFlowController.FlowStage.ReturnToMeeting,ExperienceFlowController.FlowStage.QuizOne}){Check(flow.DeveloperGoTo(stage),"Stage unavailable: "+stage);await Task.Delay(3500);Check(!writing.Pencil.gameObject.activeInHierarchy&&!phone.activeInHierarchy,"Desk props visible in "+stage);}
 return new{passed=true,propsHiddenOutsideClassroom=true,boardHiddenAndRestored=true,teacherMaterials=true,outlinePause=true,pen=pen.position.ToString(),preview="Builds/Verification/Polish/TeacherCue.png"};
 }finally{UnityEngine.Object.Destroy(go);flow.RestartExperience();}
 }
}



