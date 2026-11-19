using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public static class VerifyOpeningSequence
{
    private const string Output = "Builds/Verification/OpeningSequence";
    private static T Field<T>(object value, string name) => (T)value.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(value);
    private static void Check(bool value, string reason) { if (!value) throw new Exception(reason); }
    private static async Task Until(Func<bool> condition, string reason, float seconds = 15)
    {
        float end = UnityEngine.Time.realtimeSinceStartup + seconds;
        while (!condition() && UnityEngine.Time.realtimeSinceStartup < end) await Task.Delay(25);
        Check(condition(), reason);
    }
    private static async Task Capture(string name)
    {
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/" + name + ".png"));
        await Task.Delay(200); Check(File.Exists(Output + "/" + name + ".png"), "Missing screenshot.");
    }
    public static object Authoring()
    {
        Check(!Application.isPlaying, "Stop Play first."); Directory.CreateDirectory(Output);
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var content = flow.Definition.Get(ExperienceFlowController.FlowStage.OpeningMeeting).conversation;
        var sequence = content.introductionSequence;
        Check(sequence != null && sequence.Validate(content, out _), "Opening sequence is not configured.");
        var audio = sequence.teacherAudio.GetClips().Concat(sequence.aaronAudio.GetClips()).ToArray();
        Check(audio.Length == content.introduction.Length && audio.All(c => ((AudioPlayableAsset)c.asset).clip != null), "TEMP narration not on audio tracks.");
        var actor = (AnimationPlayableAsset)sequence.actorAnimation.GetClips().Single().asset;
        Check(AnimationUtility.GetCurveBindings(actor.clip).Length >= 6, "Placeholder animation has no curves.");
        var paths = new[] { AssetDatabase.GetAssetPath(content), AssetDatabase.GetAssetPath(sequence), AssetDatabase.GetAssetPath(sequence.timeline), AssetDatabase.GetAssetPath(actor.clip) };
        var before = paths.Select(File.ReadAllText).ToArray();
        OpeningSequenceSetup.Install();
        for (int i = 0; i < paths.Length; i++) Check(File.ReadAllText(paths[i]) == before[i], "Repeated install changed authored asset: " + paths[i]);
        OpeningSequenceSetup.OpenTimeline();
        const string result = "PASS: opening content links a valid Timeline with ordered subtitles, TEMP animation, activation and both routed native AudioTracks; all spoken lines have audio; repeat install preserves authored assets; bound Timeline window opens.";
        File.WriteAllText(Output + "/Authoring.txt", result); return result;
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first."); Directory.CreateDirectory(Output);
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var player = UnityEngine.Object.FindFirstObjectByType<ConversationSequencePlayer>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var gm = UnityEngine.Object.FindFirstObjectByType<DeveloperFlowPanel>();
        var comfort = UnityEngine.Object.FindFirstObjectByType<ExperienceComfortController>();
        var director = Field<PlayableDirector>(player, "director");
        var actor = Field<AaronConversationPose>(conversation, "aaronPose");
        var head = Field<Transform>(actor, "head");
        var teacher = Field<AudioSource>(conversation, "teacherVoice");
        var aaron = Field<AudioSource>(conversation, "aaronVoice");
        var lecture = Field<AudioSource>(UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>(), "teacherInstruction");
        var content = flow.Definition.Get(ExperienceFlowController.FlowStage.OpeningMeeting).conversation;
        var sequence = content.introductionSequence; string signature = JsonUtility.ToJson(content);
        float volume = comfort.DialogueVolume;
        try
        {
            gm.Close(); flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Reset seat.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.OpeningMeeting);
            await Until(() => conversation.IsSequencePlaying && director.time > .4, "Timeline didn't start.");
            Check(director.playableAsset == sequence.timeline && perspective.IsTeacherView && !lecture.isPlaying, "Opening context/audio changed.");
            Check(conversation.SubtitleText.text == content.introduction[0].text && !conversation.WantsPointer &&
                !Field<UnityEngine.UI.Button>(conversation, "nextButton").gameObject.activeSelf, "Sequence subtitle/interaction state.");
            Check(director.GetGenericBinding(sequence.teacherAudio) == teacher && director.GetGenericBinding(sequence.aaronAudio) == aaron &&
                teacher.spatialBlend == 0 && aaron.spatialBlend == 1, "Native audio track routing.");
            await Until(() => teacher.isPlaying, "Teacher audio track is silent.");
            await Capture("Teacher-Line");
            session.PauseSession(); double paused = director.time; var rotation = head.localRotation;
            await Task.Delay(300);
            Check(Math.Abs(director.time - paused) < .001 && Quaternion.Angle(rotation, head.localRotation) < .01f, "Timeline/actor did not pause together.");
            gm.Toggle(); gm.Close(); Check(session.IsPaused, "GM lost manual pause."); session.BeginOrResume();
            await Until(() => director.time > paused + .15, "Timeline didn't resume.");
            gm.Toggle(); double gmTime = director.time; await Task.Delay(180);
            Check(Math.Abs(gmTime - director.time) < .001, "GM didn't freeze Timeline."); gm.Close();
            Check(conversation.DeveloperNextLine(), "GM next failed.");
            Check(conversation.SubtitleText.text == content.introduction[1].text, "GM next didn't seek the next subtitle.");
            double aaronStart = sequence.Lines[1].start;
            Vector3 actorPosition = actor.transform.position;
            director.time = aaronStart + .7; director.Evaluate();
            await Task.Delay(150);
            Check(Quaternion.Angle(Quaternion.identity, head.localRotation) > 2, "Native AnimationTrack didn't move Aaron.");
            Check(Vector3.Distance(actor.transform.position, actorPosition) < .001f,
                "Animation moved the actor away from his seat.");
            await Until(() => aaron.isPlaying && !teacher.isPlaying, "Aaron native voice didn't take over.");
            await Capture("Aaron-Line");
            comfort.ChangeDialogueVolume(-20); await Task.Delay(100);
            Check(teacher.GetComponent<ComfortAudioOutput>().TargetGain == 0 && aaron.GetComponent<ComfortAudioOutput>().TargetGain == 0 && player.Time > aaronStart,
                "Timeline bypassed dialogue volume control.");
            while (comfort.DialogueVolume < volume - .001f) comfort.ChangeDialogueVolume(1);
            Check(conversation.DeveloperReplay() && director.time < .1 && conversation.AttemptNumber == 2 &&
                conversation.SubtitleText.text == content.introduction[0].text, "Replay didn't reset Timeline and subtitle state.");
            double remaining = director.duration;
            await Until(() => flow.Stage == ExperienceFlowController.FlowStage.ClassroomMemory, "Timeline did not complete naturally.", (float)remaining + 3);
            Check(!player.IsPlaying && !teacher.isPlaying && !aaron.isPlaying && session.IsTransitioning, "Sequence didn't release the stage/audio.");
            var result = conversation.Results[content.conversationId];
            Check(result.Completed && result.Attempts.Count == 0 && result.FirstChoiceId == null, "Linear sequence fabricated choice results.");
            await Until(() => session.IsRunning && !session.IsTransitioning, "Sequence didn't hand off to the classroom.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.OpeningMeeting);
            await Until(() => player.IsPlaying && director.time > .2, "Second opening.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.DialogueOne);
            await Until(() => !session.IsTransitioning, "Cancellation seat."); await Task.Delay(500);
            Check(!player.IsPlaying && !director.playableGraph.IsValid() && !aaron.isPlaying &&
                flow.Stage == ExperienceFlowController.FlowStage.DialogueOne && !conversation.IsSequencePlaying,
                "GM cancellation leaked the sequence.");
            Check(conversation.Content.introduction[0].voice == null ? !teacher.isPlaying :
                teacher.isPlaying && teacher.clip == conversation.Content.introduction[0].voice,
                "GM destination did not use its own introduction audio.");
            Check(conversation.DeveloperNextLine(), "Existing choice introduction broke after Timeline.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.OpeningMeeting);
            await Until(() => player.IsPlaying, "Opening before end."); session.EndSession(); await Task.Delay(150);
            Check(!player.IsPlaying && !teacher.isPlaying && !aaron.isPlaying && flow.Stage == ExperienceFlowController.FlowStage.Ended, "End leaked playback.");
            Check(JsonUtility.ToJson(content) == signature, "Playback mutated authored content.");
            const string report = "PASS: real Timeline clock/subtitles/native actor animation/native teacher and spatial Aaron AudioTracks; participant volume; pause/resume and GM freeze; GM next/replay; natural completion into memory and continuous classroom start; no choice records for linear opening; cancellation and end release graph/audio; existing choice dialogue still operates; source content unchanged.";
            File.WriteAllText(Output + "/Desktop.txt", report); return report;
        }
        finally
        {
            while (comfort.DialogueVolume < volume - .001f) comfort.ChangeDialogueVolume(1);
            gm.Close(); flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Cleanup seat.");
        }
    }
    public static async Task<object> Preview()
    {
        Check(!Application.isPlaying, "Stop Play first.");
        // A saved playhead position can already be previewing when this verification starts.
        var previous = TimelineEditor.GetWindow();
        if (previous != null) { previous.Close(); await Task.Delay(150); }
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var content = flow.Definition.Get(ExperienceFlowController.FlowStage.OpeningMeeting).conversation;
        var actor = Field<AaronConversationPose>(conversation, "aaronPose");
        var head = Field<Transform>(actor, "head");
        var rotation = head.localRotation; bool visible = actor.gameObject.activeSelf;
        string heading = conversation.SpeakerText.text, message = conversation.SubtitleText.text;
        OpeningSequenceSetup.OpenTimeline(); var window = TimelineEditor.GetOrCreateWindow();
        try
        {
            await Until(() => TimelineEditor.inspectedDirector != null, "Opening menu didn't bind the director after window initialization.", 3);
            window.Focus(); window.playbackControls.GoToFirstFrame(); window.playbackControls.Play();
            await Task.Delay(800); window.playbackControls.Pause();
            window.playbackControls.SetCurrentTime(content.introductionSequence.Lines[3].start + .7);
            var director = TimelineEditor.inspectedDirector;
            director.Evaluate(); window.Repaint(); EditorApplication.QueuePlayerLoopUpdate(); await Task.Delay(300);
            Check(actor.gameObject.activeSelf && Quaternion.Angle(head.localRotation, rotation) > 2,
                "Edit-mode Timeline preview didn't activate and animate the placeholder actor: active=" + actor.gameObject.activeSelf + ", head=" + head.localEulerAngles + ", clock=" + window.playbackControls.GetCurrentTime() + ", animationMode=" + AnimationMode.InAnimationMode() + ", inspected=" + (TimelineEditor.inspectedDirector != null));
            Check(conversation.SubtitleText.text == content.introduction[3].text, "Edit-mode preview subtitle didn't follow the playhead.");
        }
        finally { window.Close(); await Task.Delay(150); }
        Check(actor.gameObject.activeSelf == visible && Quaternion.Angle(head.localRotation, rotation) < .01f &&
            conversation.SpeakerText.text == heading && conversation.SubtitleText.text == message,
            "Closing Timeline preview did not restore authored visibility, pose or subtitle text.");
        const string report = "PASS: bound Timeline window plays and scrubs in Edit mode; native animation and activation plus referenced subtitle text follow the playhead; closing preview restores actor pose/visibility and original UI text.";
        File.WriteAllText(Output + "/Preview.txt", report); return report;
    }
    public static object SavedScene()
    {
        Check(!Application.isPlaying && !AnimationMode.InAnimationMode(), "Exit Play and Timeline preview first.");
        var actor = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var live = Field<AaronConversationPose>(actor, "aaronPose");
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
        try
        {
            var saved = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<AaronConversationPose>(true)).Single();
            foreach (var name in new[] { "body", "head", "leftArm", "rightArm" })
                Check(Quaternion.Angle(Field<Transform>(saved, name).localRotation, Field<Transform>(live, name).localRotation) < .01f, "Preview changed the authored pose: " + name);
            return new { liveHead = Field<Transform>(live, "head").localEulerAngles, savedHead = Field<Transform>(saved, "head").localEulerAngles,
                liveVisible = live.gameObject.activeSelf, savedVisible = saved.gameObject.activeSelf };
        }
        finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
    }
}
