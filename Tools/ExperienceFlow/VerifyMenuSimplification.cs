using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEngine;
using UnityEditor;
public static class VerifyMenuSimplification {
 const string Output="Builds/Verification/MenuSimplification/";
 static T Find<T>() where T:UnityEngine.Object=>UnityEngine.Object.FindFirstObjectByType<T>();
 static T Field<T>(object target,string name)=>(T)target.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(target);
 static void Check(bool value,string reason){if(!value)throw new Exception(reason);}
 public static object Prepare(){
  Check(!Application.isPlaying,"Exit Play first");Directory.CreateDirectory(Output);
  var menu=Find<ExperienceMenuController>();Field<UnityEngine.UI.Button>(menu,"settingsButton").gameObject.SetActive(false);Field<UnityEngine.UI.Button>(menu,"resetButton").gameObject.SetActive(false);
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
  var so=new SerializedObject(Find<ExperienceModeController>());File.WriteAllText(Output+"OriginalMode.txt",so.FindProperty("requestedMode").intValue.ToString());so.FindProperty("requestedMode").intValue=0;so.ApplyModifiedPropertiesWithoutUndo();return "Prepared";
 }
 public static object Restore(){var so=new SerializedObject(Find<ExperienceModeController>());so.FindProperty("requestedMode").intValue=int.Parse(File.ReadAllText(Output+"OriginalMode.txt"));so.ApplyModifiedPropertiesWithoutUndo();UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();return "Restored";}
 static void Capture(string name){Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot(Output+name+".png");}
 public static async Task<object> Run(){
  var flow=Find<ExperienceFlowController>();var menu=Find<ExperienceMenuController>();var session=Find<PrototypeSession>();flow.RestartExperience();await Task.Delay(700);
  Check(!Field<UnityEngine.UI.Button>(menu,"settingsButton").gameObject.activeInHierarchy,"Start Settings visible");
  Check(Field<UnityEngine.UI.Button>(session,"primaryButton").gameObject.activeInHierarchy&&Field<UnityEngine.UI.Button>(menu,"exitButton").gameObject.activeInHierarchy,"Start actions absent");Capture("Start");await Task.Delay(100);
  session.BeginOrResume();await Task.Delay(150);Check(menu.IsSetup,"Begin no longer opens accessibility setup");Check(!Field<UnityEngine.UI.Button>(menu,"resetButton").gameObject.activeInHierarchy,"Setup reset visible");Capture("Accessibility");await Task.Delay(100);
  Field<UnityEngine.UI.Button>(menu,"practiceButton").onClick.Invoke();Check(menu.HasPracticed,"Practice broken");menu.Close();flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Classroom);await Task.Delay(1200);session.PauseSession();await Task.Delay(150);
  Check(Field<UnityEngine.UI.Button>(menu,"settingsButton").gameObject.activeInHierarchy,"Pause Settings missing");Check(Field<UnityEngine.UI.Button>(menu,"resetViewButton").gameObject.activeInHierarchy,"Pause Reset missing");
  menu.OpenSettings();await Task.Delay(100);Check(!Field<UnityEngine.UI.Button>(menu,"resetButton").gameObject.activeInHierarchy,"Settings reset visible");menu.Close();flow.RestartExperience();
  const string result="PASS: start has Begin/Exit; Begin opens accessibility setup without Reset View; practice works; pause retains Settings/Reset View; accessibility settings have no Reset View.";File.WriteAllText(Output+"Result.txt",result);return result;
 }
}
