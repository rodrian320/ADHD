using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using ClassroomPrototype;
using Newtonsoft.Json.Linq;

public static class EnablePreQuizPreview
{
    public static object Run()
    {
        if (Application.isPlaying) throw new Exception("Stop Play before editing flow assets.");
        var flow=AssetDatabase.LoadAssetAtPath<ExperienceFlowDefinition>("Assets/Resources/ExperienceFlow.asset");
        Undo.RecordObject(flow,"Enable pre-quiz ending");
        flow.endBeforeQuiz=true;
        if(!flow.Validate(out var reason))throw new Exception(reason);
        EditorUtility.SetDirty(flow);AssetDatabase.SaveAssetIfDirty(flow);
        foreach(var name in new[]{"ClassroomConversationOne","ClassroomConversationTwo"})
        {
            var conversation=AssetDatabase.LoadAssetAtPath<ClassroomConversation>("Assets/Resources/"+name+".asset");
            Undo.RecordObject(conversation,"Shorten post-dialogue reaction");
            foreach(var response in conversation.responses)
            {
                if(response.reactionSeconds<=0)continue;
                float target=response.endAction==ConversationAction.Nod?1.6f:response.endAction==ConversationAction.ReturnToPage?1.4f:1.3f;
                response.reactionSeconds=Mathf.Min(response.reactionSeconds,target);
            }
            EditorUtility.SetDirty(conversation);AssetDatabase.SaveAssetIfDirty(conversation);
        }
        // Keep the recording import manifest consistent with the saved conversation.
        const string manifest="Tools/PrototypeAudio/ConversationTwo/content.json";
        var json=JObject.Parse(File.ReadAllText(manifest));
        var updated=AssetDatabase.LoadAssetAtPath<ClassroomConversation>("Assets/Resources/ClassroomConversationTwo.asset");
        for(int i=0;i<updated.responses.Length;i++)json["responses"][i]["reactionSeconds"]=updated.responses[i].reactionSeconds;
        File.WriteAllText(manifest,json.ToString());
        return new{endBeforeQuiz=flow.endBeforeQuiz,originalChapterLinksPreserved=true};
    }
}
