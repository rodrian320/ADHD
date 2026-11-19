using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEngine;

public static class VerifyFiveRefinements
{
    const string Output="Builds/Verification/FiveRefinements/";
    static T Find<T>() where T:UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();
    static T Field<T>(object o,string n)=>(T)o.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    static async Task Until(Func<bool> ok,string why,float seconds=25){float end=Time.realtimeSinceStartup+seconds;while(!ok()&&Time.realtimeSinceStartup<end)await Task.Delay(15);Check(ok(),why);}
    static void Capture(Camera camera,string name)
    {
        var old=camera.targetTexture;var active=RenderTexture.active;
        var render=RenderTexture.GetTemporary(1440,1080,24);var image=new Texture2D(1440,1080,TextureFormat.RGB24,false);
        try{camera.targetTexture=render;camera.Render();RenderTexture.active=render;image.ReadPixels(new Rect(0,0,1440,1080),0,0);image.Apply();File.WriteAllBytes(Output+name+".png",image.EncodeToPNG());}
        finally{camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(render);UnityEngine.Object.Destroy(image);}
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying,"Enter Play first");Directory.CreateDirectory(Output);
        var session=Find<PrototypeSession>();var flow=Find<ExperienceFlowController>();var director=Find<ClassroomExperienceDirector>();var mode=Find<ExperienceModeController>();
        flow.RestartExperience();await Until(()=>!session.IsTransitioning,"Reset seat");
        flow.DeveloperGoTo(ExperienceFlowController.FlowStage.ClassroomMemory);
        await Until(()=>Field<bool>(flow,"captionReady"),"Memory caption ready");
        float captionStart=Time.realtimeSinceStartup;
        await Until(()=>flow.Stage==ExperienceFlowController.FlowStage.Classroom,"Caption did not finish");
        float captionDuration=Time.realtimeSinceStartup-captionStart;
        Check(captionDuration>=3.05f && captionDuration<3.5f,"Caption duration outside expected reading window");
        var desks=GameObject.Find("PlaceholderArt/Furniture").GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Desk_")).ToArray();
        var zs=desks.Select(t=>Mathf.Round(t.position.z*100)/100).Distinct().OrderBy(z=>z).ToArray();
        Check(desks.Length==12 && zs.Length==4,"Desk grid count");
        Check(zs.Skip(1).Select((z,i)=>Mathf.Abs(z-zs[i]-1.8f)).All(d=>d<.01f),"Uneven row spacing");
        foreach(float z in zs)Check(desks.Count(t=>Mathf.Abs(t.position.z-z)<.01f)==3,"Missing column");
        var targets=new[]{"TalkingTarget","FocusedTarget","SneezeTarget"}.Select(n=>GameObject.Find("DistractionTargets/"+n).transform);
        var seat=Find<ClassroomPerspectiveController>().StudentSeat;
        var angles=targets.Select(t=>new{name=t.name,angle=Vector3.Angle(seat.forward,t.position-seat.position)}).ToArray();
        Check(angles.All(a=>a.angle<60),"Target outside comfortable front area");
        Capture(mode.ViewCamera,"Classroom-Player");
        var top=new GameObject("Layout inspection camera",typeof(Camera));var ceiling=GameObject.Find("PlaceholderArt/Room/Ceiling").GetComponent<Renderer>();bool visible=ceiling.enabled;
        try{
            ceiling.enabled=false;var camera=top.GetComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=6.5f;camera.cullingMask=~(1<<5);
            top.transform.SetPositionAndRotation(new Vector3(0,3.45f,0),Quaternion.Euler(90,0,0));Capture(camera,"Classroom-Grid");
        }finally{ceiling.enabled=visible;UnityEngine.Object.Destroy(top);}
        var talking=new[]{"TalkingStudent","TalkingFriend"}.Select(n=>GameObject.Find("PlaceholderArt/People/"+n).transform).ToArray();
        director.DeveloperJumpToEvent(0);await Task.Delay(500);
        Check(talking.All(t=>Quaternion.Angle(t.localRotation,Quaternion.Euler(0,180,0))>25),"Students did not turn toward conversation");
        session.PauseSession();var frozen=talking.Select(t=>t.rotation).ToArray();await Task.Delay(250);
        Check(talking.Select((t,i)=>Quaternion.Angle(t.rotation,frozen[i])).All(a=>a<.1f),"Turning did not pause");session.BeginOrResume();
        var speech=Field<AttentionDistraction[]>(director,"distractions")[0].sound;
        await Until(()=>!speech.isPlaying,"Student dialogue never finished");float speechEnd=Time.realtimeSinceStartup;
        await Until(()=>talking.All(t=>Quaternion.Angle(t.localRotation,Quaternion.Euler(0,180,0))<.5f),"Students did not return to teacher",2);
        float turnBackSeconds=Time.realtimeSinceStartup-speechEnd;
        Capture(mode.ViewCamera,"Students-Returned");
        director.DeveloperJumpToEvent(0);await Task.Delay(450);session.StartClassroomImmediately();await Task.Delay(50);
        Check(talking.All(t=>Quaternion.Angle(t.localRotation,Quaternion.Euler(0,180,0))<.5f),"Restart did not reset facing");
        director.DeveloperJumpToEvent(9);await Until(()=>director.Phase==ClassroomExperienceDirector.ExperiencePhase.ClosingBeat,"Closing line did not complete");
        float endStart=Time.realtimeSinceStartup;
        await Until(()=>flow.Stage==ExperienceFlowController.FlowStage.ReturnToMeeting,"Classroom handoff failed");
        float closingDelay=Time.realtimeSinceStartup-endStart;Check(closingDelay<1.8f && closingDelay>1.35f,"Unexpected closing delay");
        var result=new{status="PASS",captionDuration,closingDelay,turnBackSeconds,deskCount=desks.Length,rows=zs,angles,pauseAndRestart=true};
        File.WriteAllText(Output+"Playback.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));
        flow.RestartExperience();return result;
    }
    public static async Task<object> CaptureLayout()
    {
        var session=Find<PrototypeSession>();var flow=Find<ExperienceFlowController>();
        session.StartClassroomImmediately();await Until(()=>session.IsRunning&&!session.IsTransitioning,"Classroom layout view");
        var top=new GameObject("Layout inspection camera",typeof(Camera));
        try
        {
            var camera=top.GetComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=6.5f;camera.cullingMask=~(1<<5);
            top.transform.SetPositionAndRotation(new Vector3(0,3.45f,0),Quaternion.Euler(90,0,0));
            await Task.Delay(100);Capture(camera,"Classroom-Grid");return "Saved classroom grid";
        }
        finally{UnityEngine.Object.Destroy(top);flow.RestartExperience();}
    }
}
