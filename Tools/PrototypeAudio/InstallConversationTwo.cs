using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ClassroomPrototype;
using Newtonsoft.Json.Linq;

public static class InstallConversationTwo
{
    private static AudioClip Clip(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer == null) throw new Exception("Missing audio importer: " + path);
        importer.forceToMono = true;
        var settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = .8f;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null || clip.length <= 0) throw new Exception("Invalid clip: " + path);
        return clip;
    }

    public static object Run()
    {
        if (Application.isPlaying) throw new Exception("Stop Play before updating dialogue.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        const string path = "Assets/Resources/ClassroomConversationTwo.asset";
        var content = AssetDatabase.LoadAssetAtPath<ClassroomConversation>(path);
        if (content == null) throw new Exception("Conversation Two is missing.");
        var json = File.ReadAllText("Tools/PrototypeAudio/ConversationTwo/content.json");
        var references = JObject.Parse(json);
        var candidate = UnityEngine.Object.Instantiate(content);
        try
        {
            JsonUtility.FromJsonOverwrite(json, candidate);
            candidate.introductionSequence = null;
            // Pauses are already retained in the supplied audio, so do not add a hold per cut.
            candidate.audioReadingHoldSeconds = 0;
            for (int i = 0; i < candidate.introduction.Length; i++)
                candidate.introduction[i].voice = Clip((string)references["introduction"][i]["voicePath"]);
            for (int i = 0; i < candidate.responses.Length; i++)
            {
                var response = candidate.responses[i];
                response.teacherVoice = Clip((string)references["responses"][i]["teacherVoicePath"]);
                for (int j = 0; j < response.consequence.Length; j++)
                    response.consequence[j].voice = Clip((string)references["responses"][i]["consequence"][j]["voicePath"]);
            }
            if (!candidate.Validate(out var reason)) throw new Exception(reason);
            Undo.RecordObject(content, "Update Conversation 2 recordings and script");
            EditorUtility.CopySerialized(candidate, content);
            content.name = "ClassroomConversationTwo";
            EditorUtility.SetDirty(content);
            AssetDatabase.SaveAssetIfDirty(content);
            return new { introduction = content.introduction.Length, branches = content.responses.Length,
                clips = content.introduction.Length + content.responses.Sum(r => 1 + r.consequence.Length),
                supportive = content.responses.Count(r => r.allowsProgress), validated = true };
        }
        finally { UnityEngine.Object.DestroyImmediate(candidate); }
    }
}
