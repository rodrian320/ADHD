using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ClassroomPrototype;
using UnityEditor;
using Newtonsoft.Json.Linq;

public static class VerifyConversationTwo
{
    public static object Assets()
    {
        var content = AssetDatabase.LoadAssetAtPath<ClassroomConversation>("Assets/Resources/ClassroomConversationTwo.asset");
        Check(content.Validate(out _), "Invalid saved content");
        var json = JObject.Parse(System.IO.File.ReadAllText("Tools/PrototypeAudio/ConversationTwo/content.json"));
        int checkedClips = 0;
        Action<AudioClip, JToken> check = (clip, item) =>
        {
            Check(clip != null && AssetDatabase.GetAssetPath(clip) == (string)item["voicePath"], "Wrong clip reference");
            Check(Math.Abs(clip.length - ((double)item["end"] - (double)item["start"])) < .03, "Audio duration differs from cut");
            checkedClips++;
        };
        for (int i=0; i<content.introduction.Length; i++) check(content.introduction[i].voice, json["introduction"][i]);
        for (int i=0; i<4; i++)
        {
            var r=content.responses[i];
            Check(AssetDatabase.GetAssetPath(r.teacherVoice)==(string)json["responses"][i]["teacherVoicePath"], "Wrong response recording");
            checkedClips++;
            for (int j=0; j<r.consequence.Length; j++) check(r.consequence[j].voice, json["responses"][i]["consequence"][j]);
        }
        Check(checkedClips == 40, "Missing clips");
        return new { passed=true, checkedClips, validated=true };
    }
    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
    static object Field(object obj, string name) => obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);
    static void Check(bool valid, string message) { if (!valid) throw new Exception(message); }
    static void CheckLine(ClassroomConversationController controller, ConversationLine line)
    {
        Check(controller.SubtitleText.text == line.text, "Subtitle differs: " + line.text);
        var voice = (AudioSource)Field(controller, "activeVoice");
        Check(voice != null && voice.clip == line.voice && voice.isPlaying, "Audio not playing: " + line.text);
        Check(voice == (AudioSource)Field(controller, line.role == ConversationSpeaker.Teacher ? "teacherVoice" : "aaronVoice"), "Wrong speaker routing");
        Check(((AaronConversationPose)Field(controller, "aaronPose")).TargetPose == line.pose, "Wrong line pose");
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Run in Play Mode");
        int frame = Time.frameCount;
        await Task.Delay(200);
        Check(Time.frameCount > frame, "Player loop is frozen");
        var flow = Find<ExperienceFlowController>();
        var controller = Find<ClassroomConversationController>();
        var session = Find<PrototypeSession>();
        int linesChecked = 0;
        for (int branch = 0; branch < 4; branch++)
        {
            Check(flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueTwo), "Cannot open DialogueTwo");
            for (int wait = 0; wait < 80 && controller.Phase != ClassroomConversationController.ConversationPhase.Introduction; wait++) await Task.Delay(100);
            Check(controller.Phase == ClassroomConversationController.ConversationPhase.Introduction, "Dialogue did not start");
            var content = controller.Content;
            Check(content.conversationId == "missing_assignment" && content.Validate(out _), "Wrong/invalid content");
            for (int i = 0; i < content.introduction.Length; i++)
            {
                CheckLine(controller, content.introduction[i]);
                if (branch == 0) linesChecked++;
                if (branch == 0 && i == 0)
                {
                    await Task.Delay(250);
                    var voice = (AudioSource)Field(controller, "activeVoice");
                    float elapsed = controller.PhaseElapsed;
                    session.PauseSession();
                    await Task.Delay(200);
                    Check(session.IsPaused && !voice.isPlaying && Mathf.Abs(controller.PhaseElapsed - elapsed) < .05f, "Pause did not freeze dialogue");
                    session.BeginOrResume();
                    await Task.Delay(150);
                    Check(voice.isPlaying && controller.PhaseElapsed > elapsed, "Voice did not resume");
                }
                Check(controller.DeveloperNextLine(), "Cannot advance introduction");
            }
            Check(controller.Phase == ClassroomConversationController.ConversationPhase.Choosing, "Choices did not open");
            controller.Choose(branch);
            var response = content.responses[branch];
            Check(controller.Phase == ClassroomConversationController.ConversationPhase.SelectedResponse, "Choice failed");
            CheckLine(controller, new ConversationLine { text=response.text, voice=response.teacherVoice, role=ConversationSpeaker.Teacher, pose=ConversationPose.Hesitant });
            linesChecked++;
            Check(controller.DeveloperNextLine(), "Cannot enter consequence");
            foreach (var line in response.consequence)
            {
                CheckLine(controller, line); linesChecked++;
                Check(controller.DeveloperNextLine(), "Cannot advance consequence");
            }
            var pose = (AaronConversationPose)Field(controller, "aaronPose");
            Check((ConversationAction)Field(pose, "action") == response.endAction, "Wrong reaction action");
            if (response.endAction == ConversationAction.Nod)
            {
                await Task.Delay(400);
                Check((float)Field(pose, "actionElapsed") > 0, "Nod did not animate");
                Check(pose.TargetPose == ConversationPose.Withdrawn, "Reassurance should remain withdrawn");
            }
            for (int wait = 0; wait < 50 && controller.Phase != ClassroomConversationController.ConversationPhase.Explanation; wait++) await Task.Delay(100);
            Check(controller.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Reaction did not finish");
            controller.Advance();
            if (response.allowsProgress)
                Check(flow.Stage == flow.Definition.ResolveStage(ExperienceFlowController.FlowStage.QuizTwo), "Supportive branch did not continue");
            else
            {
                Check(controller.Phase == ClassroomConversationController.ConversationPhase.ReplayPrompt, "Unsupported branch missing replay");
                controller.Advance();
                Check(controller.Phase == ClassroomConversationController.ConversationPhase.Choosing, "Replay did not reopen choices");
            }
        }
        flow.RestartExperience();
        return new { passed=true, linesChecked, branches=4, speakerRouting=true, pauseResume=true, reactions=true, continueAndReplay=true };
    }
}
