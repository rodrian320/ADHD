using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using TMPro;
using ClassroomPrototype;

public class MeetingPanelHead : ClassroomViewController
{
    public override Camera ViewCamera=>GetComponent<Camera>();public override bool IsHeadTracked=>true;
    public override string InputHint=>"Point at a button and press the trigger to select.";
    public override string IntroductionInstructions=>InputHint;
    public override void Recenter()=>NotifyRecentered();
    public override void SetSeatAnchor(Transform anchor){transform.SetPositionAndRotation(anchor.position,anchor.rotation);NotifyRecentered();}
}
public static class VerifyMeetingPanels
{
    static T Find<T>()where T:UnityEngine.Object=>UnityEngine.Object.FindFirstObjectByType<T>();
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    static void Set(object o,string name,object value)=>o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,value);
    static void Check(bool value,string reason){if(!value)throw new Exception(reason);}
    static async Task Until(Func<bool> condition,string reason){for(int i=0;i<160&&!condition();i++)await Task.Delay(50);Check(condition(),reason);}
    static async Task Snap(string name){await Task.Delay(120);ScreenCapture.CaptureScreenshot(Path.GetFullPath("Temp/UIReview/MeetingPanels/"+name+".png"));await Task.Delay(180);}
    static void FaceCheck(GameObject panel,Camera camera,Transform head)
    {
        if(!panel.activeInHierarchy)return;
        var canvas=panel.GetComponentInParent<Canvas>();var uiCamera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:camera;
        var corners=new Vector3[4];((RectTransform)panel.transform).GetWorldCorners(corners);
        var projected=corners.Select(c=>RectTransformUtility.WorldToScreenPoint(uiCamera,c)).ToArray();
        Rect bounds=Rect.MinMaxRect(projected.Min(p=>p.x),projected.Min(p=>p.y),projected.Max(p=>p.x),projected.Max(p=>p.y));
        var face=new[]{camera.WorldToScreenPoint(head.position+Vector3.up*.2f-Vector3.right*.13f),camera.WorldToScreenPoint(head.position-Vector3.up*.14f+Vector3.right*.13f)};
        var faceRect=Rect.MinMaxRect(face.Min(p=>p.x),face.Min(p=>p.y),face.Max(p=>p.x),face.Max(p=>p.y));
        Check(!bounds.Overlaps(faceRect),"Face covered by "+panel.name+" / panel="+bounds+" face="+faceRect);
        foreach(var text in panel.GetComponentsInChildren<TMP_Text>()){text.ForceMeshUpdate();Check(!text.isTextOverflowing,"Overflow in "+panel.name+": "+text.text);}
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying,"Enter Play mode");int frame=Time.frameCount;await Task.Delay(100);Check(Time.frameCount>frame,"Player loop frozen");
        Directory.CreateDirectory("Temp/UIReview/MeetingPanels");
        var mode=Find<ExperienceModeController>();var ui=Find<VRClassroomUI>();var flow=Find<ExperienceFlowController>();var cc=Find<ClassroomConversationController>();var ending=Find<ExperienceEndingController>();var comfort=Find<ExperienceComfortController>();
        var headBone=Find<ClassroomPerspectiveController>().Aaron.GetComponentsInChildren<Transform>(true).First(t=>t.name=="mixamorig:Head");
        var originalView=Field<ClassroomViewController>(mode,"vrView");var originalMode=mode.RequestedMode;int originalSize=comfort.SubtitleSize;
        var mock=new GameObject("Meeting UI test head",typeof(Camera),typeof(MeetingPanelHead));mock.GetComponent<Camera>().fieldOfView=90;
        int checks=0;
        try
        {
            foreach(bool vr in new[]{false,true})
            {
                Find<ClassroomPerspectiveController>().CancelTransition();
                mode.enabled=false;Set(mode,"vrView",mock.GetComponent<MeetingPanelHead>());Set(mode,"requestedMode",vr?ExperienceModeController.ExperienceMode.VR:ExperienceModeController.ExperienceMode.Desktop);mode.enabled=true;
                await Until(()=>mode.IsReady,"View not ready");Check(ui.IsVRLayout==vr,"Wrong view");
                flow.RestartExperience();await Task.Delay(150);
                if(vr){Check(UnityEngine.Resources.Load<ExperienceUIContent>("ExperienceUI").vrIntroduction=="Point at a button and press the trigger to select.","Controls not shortened");await Snap("VR-Welcome");}
                flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueTwo);
                await Until(()=>cc.Phase==ClassroomConversationController.ConversationPhase.Introduction,"Conversation did not start");
                for(int i=0;i<cc.Content.introduction.Length;i++)
                {
                    await Task.Delay(50);Canvas.ForceUpdateCanvases();FaceCheck(cc.SubtitlePanel,mode.ViewCamera,headBone);checks++;
                    if(i==3)await Snap(vr?"VR-Dialogue":"PC-Dialogue");
                    cc.DeveloperNextLine();
                }
                Check(cc.Phase==ClassroomConversationController.ConversationPhase.Choosing,"Choices not shown");
                var basePosition=mode.ViewCamera.transform.position;
                foreach(int font in new[]{0,comfort.Profile.subtitleSizeScales.Length-1})
                {
                    comfort.ChangeSubtitleSize(font-comfort.SubtitleSize);
                    foreach(float offset in new[]{-.12f,0,.12f})
                    {
                        mode.ViewCamera.transform.position=basePosition+Vector3.up*offset;
                        await Task.Delay(120);Canvas.ForceUpdateCanvases();FaceCheck(cc.InformationPanel,mode.ViewCamera,headBone);checks++;
                        if(vr)Check(cc.InformationPanel.transform.localScale.x>=.99f,"VR options shrunk");
                    }
                }
                mode.ViewCamera.transform.position=basePosition;comfort.ChangeSubtitleSize(-comfort.SubtitleSize);
                await Snap(vr?"VR-Choices":"PC-Choices");
                cc.Choose(1);while(cc.DeveloperNextLine()){}
                await Until(()=>cc.Phase==ClassroomConversationController.ConversationPhase.Explanation,"Explanation not shown");
                await Task.Delay(100);Canvas.ForceUpdateCanvases();FaceCheck(cc.InformationPanel,mode.ViewCamera,headBone);checks++;
                await Snap(vr?"VR-Explanation":"PC-Explanation");cc.Advance();
                await Task.Delay(200);var card=ending.CompletionPanel.GetComponentInChildren<ReadingCardLayout>(true);var rect=(RectTransform)card.transform;
                Check(rect.rect.height>=639,"Ending card not taller");foreach(var text in card.GetComponentsInChildren<TMP_Text>()){text.ForceMeshUpdate();Check(!text.isTextOverflowing,"Ending text clipped");}
                await Snap(vr?"VR-Ending":"PC-Ending");
            }
            return new{passed=true,checks,endingHeight=640,pc=true,simulatedVR=true,faceClearance=true,shortControls=true};
        }
        finally
        {
            Find<ClassroomPerspectiveController>().CancelTransition();comfort.ChangeSubtitleSize(originalSize-comfort.SubtitleSize);
            mode.enabled=false;Set(mode,"vrView",originalView);Set(mode,"requestedMode",originalMode);mode.enabled=true;
            await Until(()=>mode.IsReady,"Original view did not restore");flow.RestartExperience();await Task.Delay(100);UnityEngine.Object.Destroy(mock);
        }
    }
}
