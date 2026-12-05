using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ClassroomPrototype;

public static class VerifyPreQuizPreview
{
    static void Check(bool value,string reason){if(!value)throw new Exception(reason);}
    static T Find<T>()where T:UnityEngine.Object=>UnityEngine.Object.FindFirstObjectByType<T>();
    static object Field(object value,string name)=>value.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(value);
    static async Task Until(Func<bool> condition,string reason){for(int i=0;i<100&&!condition();i++)await Task.Delay(50);Check(condition(),reason);}
    public static async Task<object> Run()
    {
        Check(Application.isPlaying,"Run in Play mode");int frame=Time.frameCount;await Task.Delay(150);Check(Time.frameCount>frame,"Player loop frozen");
        var flow=Find<ExperienceFlowController>();var conversation=Find<ClassroomConversationController>();var ending=Find<ExperienceEndingController>();var quiz=Find<LearningQuizController>();
        var original=flow.Definition;var copy=UnityEngine.Object.Instantiate(original);
        typeof(ExperienceFlowController).GetField("definition",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(flow,copy);
        var observed=new List<ExperienceFlowController.FlowStage>();Action<ExperienceFlowController.FlowStage> onStage=stage=>observed.Add(stage);flow.StageChanged+=onStage;
        var reactions=new List<float>();
        try
        {
            Check(copy.endBeforeQuiz,"Preview not enabled");
            for(int branch=0;branch<4;branch++)
            {
                observed.Clear();Check(flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueTwo),"Cannot open conversation");
                await Until(()=>conversation.Phase==ClassroomConversationController.ConversationPhase.Introduction,"Introduction did not start");
                while(conversation.DeveloperNextLine()){}
                conversation.Choose(branch);
                while(conversation.DeveloperNextLine()){}
                Check(conversation.Phase==ClassroomConversationController.ConversationPhase.Reaction,"No reaction");
                float start=Time.realtimeSinceStartup;
                await Until(()=>conversation.Phase==ClassroomConversationController.ConversationPhase.Explanation,"Reaction did not finish");
                float elapsed=Time.realtimeSinceStartup-start;reactions.Add(elapsed);
                Check(elapsed<1.95f,"Reaction still too long");
                bool supportive=conversation.Content.responses[branch].allowsProgress;
                conversation.Advance();
                if(supportive)
                {
                    Check(flow.Stage==ExperienceFlowController.FlowStage.Completed&&ending.CompletionReached&&ending.CompletionPanel.activeInHierarchy,"Ending not shown");
                    Check(!quiz.Panel.activeInHierarchy&&!ending.Panel.activeInHierarchy,"Later panels leaked");
                    Check(!((UnityEngine.UI.Button)Field(ending,"reviewButton")).gameObject.activeSelf,"Review exposed");
                    ending.OpenReview();Check(ending.Phase==ExperienceEndingController.EndingPhase.Completion,"Review guard failed");
                    Check(!observed.Contains(ExperienceFlowController.FlowStage.QuizTwo)&&!observed.Contains(ExperienceFlowController.FlowStage.Reflection),"Quiz stage briefly activated");
                    ((UnityEngine.UI.Button)Field(ending,"restartButton")).onClick.Invoke();Check(flow.Stage==ExperienceFlowController.FlowStage.Ready,"Restart failed");
                }
                else
                {
                    Check(conversation.Phase==ClassroomConversationController.ConversationPhase.ReplayPrompt,"Replay lost");
                    conversation.Advance();Check(conversation.Phase==ClassroomConversationController.ConversationPhase.Choosing,"Cannot choose again");
                }
            }
            copy.endBeforeQuiz=false;
            Check(flow.DeveloperGoTo(ExperienceFlowController.FlowStage.QuizTwo),"Full quiz route missing");
            await Until(()=>quiz.Phase==LearningQuizController.QuizPhase.Question,"Full quiz not restored");
            Check(quiz.Panel.activeInHierarchy,"Full quiz hidden");
            Check(flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Reflection),"Full reflection missing");
            await Until(()=>ending.Phase==ExperienceEndingController.EndingPhase.Reflection,"Full reflection not restored");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Completed);
            Check(((UnityEngine.UI.Button)Field(ending,"reviewButton")).gameObject.activeSelf,"Full review not restored");
            ending.OpenReview();Check(ending.Phase==ExperienceEndingController.EndingPhase.Review,"Full review cannot open");
            return new{passed=true,branches=4,reactionSeconds=reactions.ToArray(),endingBeforeQuiz=true,noQuizFlash=true,restart=true,fullModeRestored=true};
        }
        finally
        {
            flow.StageChanged-=onStage;
            typeof(ExperienceFlowController).GetField("definition",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(flow,original);
            flow.RestartExperience();UnityEngine.Object.Destroy(copy);
        }
    }
}
