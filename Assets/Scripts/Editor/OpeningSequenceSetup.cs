using System;
using System.IO;
using System.Linq;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

// TEMPORARY authoring seed. Runtime reads Timeline assets; repeated installs retain authored edits.
public static class OpeningSequenceSetup
{
    private const string Folder = "Assets/Sequences/OpeningMeeting";
    private const string AudioFolder = "Assets/Audio/Prototype/TemporaryNarrative/OpeningMeeting";
    private const string SequencePath = Folder + "/OpeningMeetingSequence.asset";
    [Serializable] private sealed class Narration { public NarrationLine[] lines; }
    [Serializable] private sealed class NarrationLine { public string file, role, text; }

    public static void ExportNarration()
    {
        var content = Content();
        var export = new Narration { lines = content.introduction.Select((line, i) => new NarrationLine {
            file = AudioName(i, line), role = line.role.ToString(), text = line.text
        }).ToArray() };
        Directory.CreateDirectory("Builds/Verification/OpeningSequence");
        File.WriteAllText("Builds/Verification/OpeningSequence/Narration.json", JsonUtility.ToJson(export, true));
    }
    private static ClassroomConversation Content() => UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>()
        .Definition.Get(ExperienceFlowController.FlowStage.OpeningMeeting).conversation;
    private static string AudioName(int index, ConversationLine line) => (index + 1).ToString("00") + "_" + line.role + "_TEMP.wav";

    [MenuItem("Prototype/31 Prepare opening meeting Timeline")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play before preparing the sequence.");
        var content = Content();
        if (content.mode != ConversationMode.Linear) throw new InvalidOperationException("The opening sequence requires a linear conversation.");
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var actor = ExperienceComfortSetup.Ref<AaronConversationPose>(conversation, "aaronPose");
        var modelVisual = actor.transform.Find("AaronVisual");
        var animator = modelVisual != null
            ? modelVisual.GetComponentInChildren<Animator>(true)
            : actor.GetComponent<Animator>();
        if (animator == null) animator = Undo.AddComponent<Animator>(actor.gameObject);
        animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var player = conversation.GetComponent<ConversationSequencePlayer>();
        if (player == null) player = Undo.AddComponent<ConversationSequencePlayer>(conversation.gameObject);
        var director = ExperienceComfortSetup.Ref<PlayableDirector>(player, "director");
        if (director == null)
        {
            var root = new GameObject("OpeningMeetingSequence"); root.transform.SetParent(conversation.transform, false);
            director = root.AddComponent<PlayableDirector>();
        }
        director.playOnAwake = false; director.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
        director.extrapolationMode = DirectorWrapMode.Hold;
        foreach (var binding in new (string name, UnityEngine.Object value)[] {
            ("session", session), ("director", director), ("conversation", conversation), ("actorPose", actor), ("actorAnimator", animator),
            ("teacherVoice", ExperienceComfortSetup.Ref<AudioSource>(conversation, "teacherVoice")),
            ("aaronVoice", ExperienceComfortSetup.Ref<AudioSource>(conversation, "aaronVoice")) })
            ExperienceComfortSetup.Set(player, binding.name, binding.value);
        ExperienceComfortSetup.Set(conversation, "sequencePlayer", player);
        var sequence = content.introductionSequence;
        if (sequence == null) sequence = AssetDatabase.LoadAssetAtPath<ConversationSequence>(SequencePath);
        if (sequence == null) sequence = Create(content, actor);
        if (!sequence.Validate(content, out string reason)) throw new InvalidOperationException(reason);
        content.introductionSequence = sequence; EditorUtility.SetDirty(content);
        director.playableAsset = sequence.timeline;
        director.SetGenericBinding(sequence.subtitles, conversation);
        director.SetGenericBinding(sequence.actorAnimation, animator);
        director.SetGenericBinding(sequence.actorVisibility, actor.gameObject);
        director.SetGenericBinding(sequence.teacherAudio, ExperienceComfortSetup.Ref<AudioSource>(conversation, "teacherVoice"));
        director.SetGenericBinding(sequence.aaronAudio, ExperienceComfortSetup.Ref<AudioSource>(conversation, "aaronVoice"));
        EditorUtility.SetDirty(director);
        PrototypeConfigurationSetup.ValidateSceneReferences(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(session.gameObject.scene); EditorSceneManager.SaveScene(session.gameObject.scene);
        Selection.activeGameObject = director.gameObject;
    }
    private static ConversationSequence Create(ClassroomConversation content, AaronConversationPose actor)
    {
        EnsureFolder("Assets/Sequences"); EnsureFolder(Folder);
        var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
        AssetDatabase.CreateAsset(timeline, Folder + "/OpeningMeeting_TEMP.playable");
        var sequence = ScriptableObject.CreateInstance<ConversationSequence>();
        sequence.timeline = timeline;
        sequence.subtitles = timeline.CreateTrack<ConversationLineTrack>(null, "Dialogue and subtitles");
        sequence.actorAnimation = timeline.CreateTrack<AnimationTrack>(null, "Aaron placeholder performance");
        sequence.actorAnimation.trackOffset = TrackOffset.ApplySceneOffsets;
        sequence.actorVisibility = timeline.CreateTrack<ActivationTrack>(null, "Aaron visible");
        sequence.actorVisibility.postPlaybackState = ActivationTrack.PostPlaybackState.Revert;
        sequence.teacherAudio = timeline.CreateTrack<AudioTrack>(null, "Teacher voice");
        sequence.aaronAudio = timeline.CreateTrack<AudioTrack>(null, "Aaron voice (spatial)");
        var audioData = new SerializedObject(sequence.aaronAudio);
        audioData.FindProperty("m_TrackProperties.spatialBlend").floatValue = 1; audioData.ApplyModifiedProperties();
        double cursor = 0;
        var starts = new double[content.introduction.Length]; var ends = new double[starts.Length];
        for (int i = 0; i < content.introduction.Length; i++)
        {
            var line = content.introduction[i];
            var voice = line.voice != null ? line.voice : AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + "/" + AudioName(i, line));
            double reading = voice != null ? voice.length + content.audioReadingHoldSeconds : line.seconds > 0 ? line.seconds :
                Mathf.Max(content.minimumTextSeconds, line.text.Length / Mathf.Max(1, content.charactersPerSecond));
            starts[i] = cursor;
            var clip = sequence.subtitles.CreateClip<ConversationLineClip>();
            clip.start = cursor + line.pauseBeforeSeconds; clip.duration = reading;
            clip.displayName = (i + 1).ToString("00") + " " + line.speaker + ": " + line.text;
            var data = (ConversationLineClip)clip.asset; data.conversation = content; data.lineIndex = i;
            if (voice != null)
            {
                var audio = (line.role == ConversationSpeaker.Teacher ? sequence.teacherAudio : sequence.aaronAudio).CreateClip(voice);
                audio.start = clip.start; audio.duration = voice.length; ((AudioPlayableAsset)audio.asset).loop = false;
            }
            cursor = clip.end + line.holdAfterSeconds; ends[i] = cursor;
        }
        var performance = CreatePerformance(content, actor, starts, ends);
        AssetDatabase.CreateAsset(performance, Folder + "/AaronOpeningPerformance_TEMP.anim");
        var animation = sequence.actorAnimation.CreateClip<AnimationPlayableAsset>();
        ((AnimationPlayableAsset)animation.asset).clip = performance; animation.start = 0; animation.duration = cursor;
        animation.displayName = "TEMP: listen, hesitate, look away";
        var visibility = sequence.actorVisibility.CreateDefaultClip(); visibility.start = 0; visibility.duration = cursor;
        timeline.durationMode = TimelineAsset.DurationMode.FixedLength; timeline.fixedDuration = cursor;
        AssetDatabase.CreateAsset(sequence, SequencePath);
        EditorUtility.SetDirty(timeline);
        return sequence;
    }
    private static AnimationClip CreatePerformance(ClassroomConversation content, AaronConversationPose actor, double[] starts, double[] ends)
    {
        var animation = new AnimationClip { name = "AaronOpeningPerformance_TEMP", frameRate = 30 };
        // TEMP primitive-pivot offsets; replacing this AnimationClip does not change playback code.
        string[] fields = { "body", "head", "leftArm", "rightArm" };
        for (int part = 0; part < fields.Length; part++)
        {
            var target = ExperienceComfortSetup.Ref<Transform>(actor, fields[part]);
            Vector3 rest = target.localEulerAngles;
            string path = AnimationUtility.CalculateTransformPath(target, actor.transform);
            for (int axis = 0; axis < 3; axis++)
            {
                var curve = new AnimationCurve(); float previous = rest[axis];
                for (int i = 0; i < starts.Length; i++)
                {
                    Vector3 offset = PoseOffset(content.introduction[i].pose, part);
                    Vector3 euler = (Quaternion.Euler(rest) * Quaternion.Euler(offset)).eulerAngles;
                    float value = rest[axis] + Mathf.DeltaAngle(rest[axis], euler[axis]);
                    AddKey(curve, (float)starts[i], previous);
                    AddKey(curve, (float)Math.Min(starts[i] + .55, ends[i]), value);
                    AddKey(curve, (float)ends[i], value); previous = value;
                }
                AnimationUtility.SetEditorCurve(animation, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw." + "xyz"[axis]), curve);
            }
        }
        return animation;
    }
    private static void AddKey(AnimationCurve curve, float time, float value)
    {
        int index = curve.AddKey(time, value);
        if (index < 0) return;
        AnimationUtility.SetKeyLeftTangentMode(curve, index, AnimationUtility.TangentMode.ClampedAuto);
        AnimationUtility.SetKeyRightTangentMode(curve, index, AnimationUtility.TangentMode.ClampedAuto);
    }
    private static Vector3 PoseOffset(ConversationPose pose, int part)
    {
        if (part == 1)
        {
            if (pose == ConversationPose.Hesitant) return new Vector3(-5, 10, 0);
            if (pose == ConversationPose.Withdrawn) return new Vector3(-20, 17, -3);
            if (pose == ConversationPose.Relieved) return new Vector3(2, -3, 0);
            if (pose == ConversationPose.Writing) return new Vector3(-21, 0, 0);
        }
        if (part == 0 && pose == ConversationPose.Withdrawn) return new Vector3(-6, -4, 0);
        if (part == 0 && pose == ConversationPose.Hesitant) return new Vector3(0, -3, 0);
        return Vector3.zero;
    }
    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
    }
    [MenuItem("Prototype/32 Open opening meeting Timeline")]
    public static void OpenTimeline()
    {
        var player = UnityEngine.Object.FindFirstObjectByType<ConversationSequencePlayer>();
        if (player == null) throw new InvalidOperationException("Prepare the opening Timeline first.");
        var director = ExperienceComfortSetup.Ref<PlayableDirector>(player, "director");
        Selection.activeGameObject = director.gameObject;
        var window = TimelineEditor.GetOrCreateWindow();
        window.Show(); window.SetTimeline(director);
        // A newly opened window restores its previous selection on its first GUI update.
        EditorApplication.delayCall += () =>
        {
            if (window != null && director != null && Selection.activeGameObject == director.gameObject) window.SetTimeline(director);
        };
    }
}
