using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using TMPro;
using ClassroomPrototype;

public class SubtitleTestHead : ClassroomViewController
{
    public override Camera ViewCamera=>GetComponent<Camera>();
    public override bool IsHeadTracked=>true;
    public override string InputHint=>"Subtitle layout verification";
    public override void Recenter()=>NotifyRecentered();
    public override void SetSeatAnchor(Transform anchor){transform.SetPositionAndRotation(anchor.position,anchor.rotation);NotifyRecentered();}
}
public static class VerifySubtitleStack
{
    static T Find<T>()where T:UnityEngine.Object=>UnityEngine.Object.FindFirstObjectByType<T>();
    static T Field<T>(object o,string name)=>(T)o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    static void Set(object o,string name,object value)=>o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,value);
    static void Check(bool condition,string reason){if(!condition)throw new Exception(reason);}
    static Rect Bounds(RectTransform panel,RectTransform area)
    {
        var corners=new Vector3[4];panel.GetWorldCorners(corners);var pts=corners.Select(p=>(Vector2)area.InverseTransformPoint(p)).ToArray();
        return Rect.MinMaxRect(pts.Min(p=>p.x),pts.Min(p=>p.y),pts.Max(p=>p.x),pts.Max(p=>p.y));
    }
    static void Verify(RectTransform hud,GameObject[] panels)
    {
        Canvas.ForceUpdateCanvases();var active=panels.Where(p=>p.activeInHierarchy).ToArray();
        foreach(var p in active)
        {
            Rect bounds=Bounds((RectTransform)p.transform,hud);
            Check(bounds.xMin>=hud.rect.xMin+19&&bounds.xMax<=hud.rect.xMax-19&&bounds.yMin>=hud.rect.yMin+19&&bounds.yMax<=hud.rect.yMax-19,"Caption outside safe area: "+p.name);
            foreach(var text in p.GetComponentsInChildren<TMP_Text>()){text.ForceMeshUpdate();Check(!text.isTextOverflowing,"Overflow: "+p.name+" / "+text.text);}
        }
        for(int i=0;i<active.Length;i++)for(int j=i+1;j<active.Length;j++)
            Check(!Bounds((RectTransform)active[i].transform,hud).Overlaps(Bounds((RectTransform)active[j].transform,hud)),"Caption overlap");
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying,"Enter Play mode");int first=Time.frameCount;await Task.Delay(100);Check(Time.frameCount>first,"Player loop frozen");
        var mode=Find<ExperienceModeController>();var ui=Find<VRClassroomUI>();var flow=Find<ExperienceFlowController>();var comfort=Find<ExperienceComfortController>();
        var director=Find<ClassroomExperienceDirector>();var lecture=Find<LectureSubtitlePresenter>();var thoughts=Find<InnerThoughtPresentation>();
        var hud=Field<RectTransform>(ui,"hud");
        var panels=new[]{Field<GameObject>(lecture,"panel"),Field<GameObject>(director,"innerThoughtPanel"),Field<GameObject>(director,"dialoguePanel")};
        var bodies=new[]{Field<TMP_Text>(lecture,"text"),Field<TMP_Text>(director,"innerThoughtText"),Field<TMP_Text>(director,"dialogueText")};
        var events=Field<AttentionDistraction[]>(director,"distractions");
        var longText=new[]{lecture.Content.lines.OrderByDescending(l=>l.text.Length).First().text,
            events.SelectMany(e=>(e.innerThought??"").Split(new[]{'\n','.','!','?'},StringSplitOptions.RemoveEmptyEntries)).OrderByDescending(t=>t.Length).First(),
            events.SelectMany(e=>e.beforeDialogue.Concat(e.afterDialogue).Select(l=>l.text).Concat(e.stimulusSubtitles.Select(l=>l.text))).OrderByDescending(t=>t.Length).First()};
        var originalView=Field<ClassroomViewController>(mode,"vrView");var originalMode=mode.RequestedMode;int originalSize=comfort.SubtitleSize;
        var head=new GameObject("Subtitle test head",typeof(Camera),typeof(SubtitleTestHead));head.GetComponent<Camera>().fieldOfView=60;
        int checks=0;string output=Path.GetFullPath("Temp/UIReview/SubtitleStack");Directory.CreateDirectory(output);
        try
        {
            foreach(bool vr in new[]{false,true})
            {
                mode.enabled=false;Set(mode,"vrView",head.GetComponent<SubtitleTestHead>());Set(mode,"requestedMode",vr?ExperienceModeController.ExperienceMode.VR:ExperienceModeController.ExperienceMode.Desktop);mode.enabled=true;
                for(int i=0;i<80&&!mode.IsReady;i++)await Task.Delay(50);
                Check(ui.IsVRLayout==vr,"Requested canvas mode not applied");
                director.enabled=true;lecture.enabled=true;thoughts.enabled=true;
                flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Classroom);await Task.Delay(250);
                director.enabled=false;lecture.enabled=false;thoughts.enabled=false;hud.gameObject.SetActive(true);
                var thoughtGroup=panels[1].GetComponent<CanvasGroup>();thoughtGroup.alpha=1;
                Field<TMP_Text>(lecture,"speaker").text="TEACHER";Field<TMP_Text>(director,"dialogueSpeaker").text="STUDENT 1";
                foreach(var dimensions in new[]{new Vector2(1280,720),new Vector2(1280,800),new Vector2(960,540)})
                {
                    hud.anchorMin=hud.anchorMax=hud.pivot=Vector2.one*.5f;hud.sizeDelta=dimensions;hud.anchoredPosition=Vector2.zero;
                    for(int size=0;size<comfort.Profile.subtitleSizeScales.Length;size++)
                    {
                        comfort.ChangeSubtitleSize(size-comfort.SubtitleSize);
                        for(int mask=1;mask<8;mask++)
                        {
                            for(int i=0;i<3;i++){panels[i].SetActive((mask&(1<<i))!=0);bodies[i].text=longText[i];bodies[i].maxVisibleCharacters=int.MaxValue;}
                            await Task.Delay(40);Verify(hud,panels);checks++;
                        }
                    }
                }
                hud.anchorMin=Vector2.zero;hud.anchorMax=Vector2.one;hud.offsetMin=hud.offsetMax=Vector2.zero;
                comfort.ChangeSubtitleSize(-comfort.SubtitleSize);
                panels[0].SetActive(true);panels[1].SetActive(true);panels[2].SetActive(false);
                bodies[0].text="You can use pencil for your rough draft if you want,";bodies[1].text="I should maybe sign up for that!";
                await Task.Delay(180);Verify(hud,panels);
                ScreenCapture.CaptureScreenshot(Path.Combine(output,vr?"VR.png":"PC.png"));await Task.Delay(200);
                if(vr)
                {
                    foreach(float pitch in new[]{-55f,0,55f})foreach(float yaw in new[]{-60f,0,60f})
                    {head.transform.rotation=Quaternion.Euler(pitch,yaw,0);await Task.Delay(50);Verify(hud,panels);checks++;}
                }
            }
            return new{passed=true,checks,desktop=true,simulatedVR=true,allFontSizes=true,allVisibilityCombinations=true,headMotion=true,captures=output};
        }
        finally
        {
            Find<ClassroomPerspectiveController>().CancelTransition();
            comfort.ChangeSubtitleSize(originalSize-comfort.SubtitleSize);
            mode.enabled=false;Set(mode,"vrView",originalView);Set(mode,"requestedMode",originalMode);mode.enabled=true;
            // XR initialization is asynchronous. Keep the temporary camera (and
            // its fade canvas) alive until the real view has finished reparenting.
            for(int i=0;i<200&&!mode.IsReady;i++)await Task.Delay(50);
            Check(mode.IsReady,"Original view did not finish restoring");
            director.enabled=true;lecture.enabled=true;thoughts.enabled=true;flow.RestartExperience();
            await Task.Delay(100);
            UnityEngine.Object.Destroy(head);
        }
    }
}
