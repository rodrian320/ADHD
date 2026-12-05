using System;using System.IO;using System.Linq;using System.Reflection;using System.Threading.Tasks;using UnityEngine;using TMPro;using ClassroomPrototype;
public static class VerifyVRPolish {
 static T Field<T>(object o,string n)=>(T)o.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
 static async Task Snap(string name){await Task.Delay(250);ScreenCapture.CaptureScreenshot(Path.GetFullPath("Builds/Verification/UIVRPolish/"+name+".png"));await Task.Delay(250);}
 public static async Task<object> Run(){
  Directory.CreateDirectory("Builds/Verification/UIVRPolish");var flow=UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();var mode=UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();var session=UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();var comfort=UnityEngine.Object.FindFirstObjectByType<ExperienceComfortController>();
  comfort.ChangeSubtitleSize(-10);flow.RestartExperience();await Snap("Welcome");
  var menu=UnityEngine.Object.FindFirstObjectByType<ExperienceMenuController>();menu.OpenSettings();await Snap("Settings");menu.Close();
  flow.DeveloperGoTo(ExperienceFlowController.FlowStage.OpeningContext); await Task.Delay(1600); await Snap("Transition"); flow.DeveloperGoTo(ExperienceFlowController.FlowStage.OpeningMeeting);float deadline=Time.realtimeSinceStartup+20;while(session.IsTransitioning&&Time.realtimeSinceStartup<deadline)await Task.Delay(100);
  if(session.IsTransitioning)throw new Exception("Transition timed out");
  if(!comfort.InstantSubtitles)comfort.ToggleInstantSubtitles();await Task.Delay(700);
  var cc=UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();var rect=(RectTransform)cc.SubtitlePanel.transform;
  if(Mathf.Abs(Field<TMP_Text>(cc,"heading").rectTransform.anchoredPosition.y+20)>1)throw new Exception("Caption must align to top inset"); if(Mathf.Abs(rect.GetComponent<UnityEngine.UI.Image>().color.a-.93f)>.01f)throw new Exception("Caption alpha"); if(rect.rect.height<179)throw new Exception("Caption is too short");
  foreach(var text in rect.GetComponentsInChildren<TMP_Text>()){text.ForceMeshUpdate();if(text.isTextOverflowing)throw new Exception("Caption overflow");}
  var aaron=Field<AaronConversationPose>(cc,"aaronPose");var head=aaron.GetComponentsInChildren<Transform>().First(t=>t.name=="mixamorig:Head");
  var canvas=rect.GetComponentInParent<Canvas>();var cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
  foreach(float x in new[]{-.16f,.16f})foreach(float y in new[]{-.12f,.24f}){var face=mode.ViewCamera.WorldToScreenPoint(head.position+new Vector3(x,y,0));if(face.z>0&&RectTransformUtility.RectangleContainsScreenPoint(rect,face,cam))throw new Exception("Caption overlaps Aaron's face");}
  await Snap("Dialogue");flow.RestartExperience();return "PASS: caption minimum height, text overflow and Aaron face clearance; native Game view captures saved.";
 }
}

