using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClassroomPrototype;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Timeline;

// TEMP import for the two supplied ElevenLabs recordings. Run through script run
// in Edit mode after splitting and reviewing the manifest's 21 replacement clips.
public static class InstallNarrativeRecordings
{
    private const string Manifest = "Tools/PrototypeAudio/NarrativeVoiceMapping.json";
    private const string ReportFolder = "Builds/Verification/NarrativeRecordings";

    private sealed class Replacement
    {
        public JObject Entry;
        public ClassroomConversation Content;
        public ConversationLine Line;
        public ConversationResponse Response;
        public AudioClip Clip;
    }

    private static string ClipPath(AudioClip clip) => clip == null ? null : AssetDatabase.GetAssetPath(clip);
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
    private static void Backup(string path)
    {
        string destination = ReportFolder + "/BeforeAssets/" + path;
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        if (!File.Exists(destination)) File.Copy(path, destination);
    }
    private static TimelineClip AudioForLine(ConversationSequence sequence, TimelineClip line, ConversationSpeaker role)
    {
        var track = role == ConversationSpeaker.Teacher ? sequence.teacherAudio : sequence.aaronAudio;
        return track.GetClips().Single(clip => Math.Abs(clip.start - line.start) < .001);
    }

    public static object Run()
    {
        Check(!Application.isPlaying, "Stop Play before importing recordings.");
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        Check(director != null && director.gameObject.scene.path == "Assets/Scenes/ClassroomPrototype.unity",
            "Open the classroom scene first.");
        var entries = (JArray)JObject.Parse(File.ReadAllText(Manifest))["clips"];
        Check(entries.Count == 21, "Expected the 21 reviewed replacement clips.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var sceneData = new SerializedObject(director);
        var replacements = new List<Replacement>();
        bool alreadyInstalled = true;
        foreach (JObject entry in entries)
        {
            var replacement = new Replacement { Entry = entry };
            string resource = (string)entry["resource"], target = (string)entry["target"];
            replacement.Clip = AssetDatabase.LoadAssetAtPath<AudioClip>((string)entry["asset"]);
            Check(replacement.Clip != null && Math.Abs(replacement.Clip.length - (double)entry["seconds"]) < .02,
                "Missing or incorrect split clip: " + entry["id"]);
            AudioClip current;
            string currentText;
            if (target == "afterDialogue")
            {
                var line = sceneData.FindProperty("distractions").GetArrayElementAtIndex((int)entry["eventIndex"])
                    .FindPropertyRelative("afterDialogue").GetArrayElementAtIndex((int)entry["lineIndex"]);
                current = line.FindPropertyRelative("clip").objectReferenceValue as AudioClip;
                currentText = line.FindPropertyRelative("text").stringValue;
            }
            else
            {
                replacement.Content = Resources.Load<ClassroomConversation>(resource);
                Check(replacement.Content != null, "Missing conversation " + resource);
                if (target == "introduction")
                {
                    int index = (int)entry["lineIndex"];
                    replacement.Line = replacement.Content.introduction[index];
                    current = replacement.Content.introductionSequence == null ? replacement.Line.voice :
                        ((AudioPlayableAsset)AudioForLine(replacement.Content.introductionSequence,
                            replacement.Content.introductionSequence.Lines[index], replacement.Line.role).asset).clip;
                    Check(replacement.Line.voice == null || replacement.Line.voice == current || replacement.Line.voice == replacement.Clip,
                        "Fallback audio changed since the inventory: " + entry["id"]);
                }
                else
                {
                    replacement.Response = replacement.Content.responses.Single(response => response.id == (string)entry["responseId"]);
                    if (target == "consequence") replacement.Line = replacement.Response.consequence[(int)entry["lineIndex"]];
                    current = replacement.Line != null ? replacement.Line.voice : replacement.Response.teacherVoice;
                }
                currentText = replacement.Line != null ? replacement.Line.text : replacement.Response.text;
            }
            Check(currentText == (string)entry["text"], "Dialogue text changed since splitting: " + entry["id"]);
            string currentPath = ClipPath(current), previousPath = (string)entry["original"];
            Check(currentPath == (string)entry["asset"] || (currentPath == previousPath &&
                (current == null || currentPath.Contains("/TemporaryNarrative/"))),
                "Preserving a recording changed since the inventory: " + entry["id"]);
            alreadyInstalled &= current == replacement.Clip;
            replacements.Add(replacement);
        }
        // Existing human audio is excluded by the reviewed manifest and the current-reference checks above.
        foreach (var replacement in replacements)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath((string)replacement.Entry["asset"]);
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
            importer.loadInBackground = false;
            importer.SaveAndReimport();
            replacement.Clip = AssetDatabase.LoadAssetAtPath<AudioClip>((string)replacement.Entry["asset"]);
        }
        var opening = Resources.Load<ClassroomConversation>("ClassroomOpeningMeeting");
        var sequence = opening.introductionSequence;
        var profile = Resources.Load<MemoryTransitionProfile>("MemoryTransition");
        foreach (var asset in replacements.Where(item => item.Content != null).Select(item => (UnityEngine.Object)item.Content)
            .Concat(new UnityEngine.Object[] { sequence.timeline, profile })
            .Concat(sequence.actorAnimation.GetClips().Select(clip => (UnityEngine.Object)((AnimationPlayableAsset)clip.asset).clip)).Distinct())
            Backup(AssetDatabase.GetAssetPath(asset));
        Backup(director.gameObject.scene.path);
        if (alreadyInstalled) return new { status = "Already installed", clips = entries.Count };

        Undo.IncrementCurrentGroup(); int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Install supplied narrative recordings");
        try
        {
            foreach (var content in replacements.Where(item => item.Content != null).Select(item => item.Content).Distinct())
                Undo.RecordObject(content, "Connect narrative dialogue");
            foreach (var replacement in replacements)
            {
                if (replacement.Line != null) replacement.Line.voice = replacement.Clip;
                else if (replacement.Response != null) replacement.Response.teacherVoice = replacement.Clip;
                else
                {
                    var line = sceneData.FindProperty("distractions").GetArrayElementAtIndex((int)replacement.Entry["eventIndex"])
                        .FindPropertyRelative("afterDialogue").GetArrayElementAtIndex((int)replacement.Entry["lineIndex"]);
                    line.FindPropertyRelative("clip").objectReferenceValue = replacement.Clip;
                }
                if (replacement.Content != null) EditorUtility.SetDirty(replacement.Content);
            }
            sceneData.ApplyModifiedProperties();
            RetimeOpening(opening, profile);
            Check(sequence.Validate(opening, out string reason), reason);
            foreach (var content in replacements.Where(item => item.Content != null).Select(item => item.Content).Distinct())
                Check(content.Validate(out reason), reason);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(director.gameObject.scene);
            Check(EditorSceneManager.SaveScene(director.gameObject.scene), "Unable to save connected classroom dialogue.");
            Undo.CollapseUndoOperations(undoGroup);
        }
        catch
        {
            Undo.RevertAllDownToGroup(undoGroup);
            throw;
        }
        var result = new { status = "Installed", clips = replacements.Count,
            teacher = replacements.Count(item => (string)item.Entry["speaker"] == "Teacher"),
            aaron = replacements.Count(item => (string)item.Entry["speaker"] == "Aaron"),
            openingSeconds = sequence.timeline.duration, memoryFadeSeconds = profile.fadeOutSeconds };
        File.WriteAllText(ReportFolder + "/Installed.json", Newtonsoft.Json.JsonConvert.SerializeObject(result, Newtonsoft.Json.Formatting.Indented));
        return result;
    }

    private static void RetimeOpening(ClassroomConversation content, MemoryTransitionProfile profile)
    {
        var sequence = content.introductionSequence;
        var lines = sequence.Lines;
        var audio = lines.Select((line, index) => AudioForLine(sequence, line, content.introduction[index].role)).ToArray();
        double oldDuration = sequence.timeline.duration;
        var oldStarts = lines.Select(line => line.start).Concat(new[] { oldDuration }).ToArray();
        var oldEnds = lines.Select(line => line.end).ToArray();
        var newStarts = new double[oldStarts.Length];
        var newDurations = new double[lines.Length];
        double cursor = 0;
        for (int i = 0; i < lines.Length; i++)
        {
            double gap = i == 0 ? oldStarts[0] : oldStarts[i] - oldEnds[i - 1];
            double padding = Math.Max(0, lines[i].duration - ((AudioPlayableAsset)audio[i].asset).clip.length);
            newStarts[i] = cursor + gap;
            newDurations[i] = content.introduction[i].voice.length + padding;
            cursor = newStarts[i] + newDurations[i];
        }
        newStarts[lines.Length] = cursor + oldDuration - oldEnds.Last();
        double Map(double time)
        {
            for (int i = 1; i < oldStarts.Length; i++)
                if (time <= oldStarts[i])
                    return newStarts[i - 1] + (time - oldStarts[i - 1]) *
                        (newStarts[i] - newStarts[i - 1]) / (oldStarts[i] - oldStarts[i - 1]);
            return newStarts.Last() + time - oldStarts.Last();
        }
        Undo.RegisterCompleteObjectUndo(sequence.timeline, "Retime opening dialogue");
        foreach (var track in sequence.timeline.GetOutputTracks()) Undo.RegisterCompleteObjectUndo(track, "Retime opening tracks");
        for (int i = 0; i < lines.Length; i++)
        {
            var playable = (AudioPlayableAsset)audio[i].asset;
            Undo.RecordObject(playable, "Replace opening voice");
            playable.clip = content.introduction[i].voice;
            playable.loop = false;
            audio[i].start = newStarts[i]; audio[i].duration = playable.clip.length;
            audio[i].clipIn = 0; audio[i].timeScale = 1;
            lines[i].start = newStarts[i]; lines[i].duration = newDurations[i];
            EditorUtility.SetDirty(playable);
        }
        foreach (var clip in sequence.actorAnimation.GetClips())
        {
            var animation = ((AnimationPlayableAsset)clip.asset).clip;
            Check(clip.start == 0 && clip.clipIn == 0 && clip.timeScale == 1, "Expected the current opening animation's untrimmed timing.");
            Undo.RecordObject(animation, "Match actor animation to new voice timing");
            foreach (var binding in AnimationUtility.GetCurveBindings(animation))
            {
                var curve = AnimationUtility.GetEditorCurve(animation, binding);
                var keys = curve.keys;
                for (int i = 0; i < keys.Length; i++)
                {
                    float time = keys[i].time;
                    double slopeLeft = (Map(time) - Map(time - .0001)) / .0001;
                    double slopeRight = (Map(time + .0001) - Map(time)) / .0001;
                    keys[i].time = (float)Map(time);
                    keys[i].inTangent /= (float)slopeLeft; keys[i].outTangent /= (float)slopeRight;
                }
                curve.keys = keys; AnimationUtility.SetEditorCurve(animation, binding, curve);
            }
            clip.duration = Map(clip.end) - clip.start;
            EditorUtility.SetDirty(animation);
        }
        foreach (var clip in sequence.actorVisibility.GetClips())
        {
            double end = Map(clip.end); clip.start = Map(clip.start); clip.duration = end - clip.start;
        }
        foreach (var marker in sequence.timeline.GetOutputTracks().SelectMany(track => track.GetMarkers()))
        {
            if (marker is UnityEngine.Object asset) Undo.RecordObject(asset, "Retime opening signal");
            double oldTime = marker.time;
            marker.time = Map(oldTime);
            if (marker is SignalEmitter signal && signal.asset != null && AssetDatabase.GetAssetPath(signal.asset).EndsWith("/EnterMemory.signal"))
            {
                Undo.RecordObject(profile, "Match memory fade to new dialogue timing");
                profile.fadeOutSeconds *= (float)((newStarts.Last() - marker.time) / (oldDuration - oldTime));
                EditorUtility.SetDirty(profile);
            }
            if (marker is UnityEngine.Object dirty) EditorUtility.SetDirty(dirty);
        }
        sequence.timeline.fixedDuration = newStarts.Last();
        foreach (var track in sequence.timeline.GetOutputTracks()) EditorUtility.SetDirty(track);
        EditorUtility.SetDirty(sequence.timeline);
    }
}
