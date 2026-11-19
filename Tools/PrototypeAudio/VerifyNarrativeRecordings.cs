using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEngine;

public sealed class NarrativeVoiceMeter : MonoBehaviour
{
    public volatile float Peak;
    private void OnAudioFilterRead(float[] samples, int channels)
    {
        foreach (float sample in samples) Peak = Mathf.Max(Peak, Mathf.Abs(sample));
    }
}

// Covers the new clip references through normal conversation playback, including
// both response branches and the classroom closing line.
public static class VerifyNarrativeRecordings
{
    private static T Field<T>(object target, string name) => (T)target.GetType()
        .GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
    private static async Task Until(Func<bool> condition, string message, float seconds = 15)
    {
        float deadline = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < deadline) await Task.Delay(20);
        Check(condition(), message);
    }

    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first.");
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var conversation = UnityEngine.Object.FindFirstObjectByType<ClassroomConversationController>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var teacher = Field<AudioSource>(conversation, "teacherVoice");
        var aaron = Field<AudioSource>(conversation, "aaronVoice");
        var teacherMeter = teacher.gameObject.AddComponent<NarrativeVoiceMeter>();
        var aaronMeter = aaron.gameObject.AddComponent<NarrativeVoiceMeter>();
        var checkedClips = new HashSet<string>();
        bool pauseChecked = false;

        async Task Observe(ConversationLine line)
        {
            var source = line.role == ConversationSpeaker.Teacher ? teacher : aaron;
            var meter = line.role == ConversationSpeaker.Teacher ? teacherMeter : aaronMeter;
            await Until(() => source.isPlaying && source.clip == line.voice && conversation.SubtitleText.text == line.text,
                "Missing spoken line: " + line.text);
            Check(line.voice != null && source.GetComponent<ComfortAudioOutput>().Kind == ExperienceAudioKind.Dialogue,
                "New voice bypassed dialogue audio routing.");
            meter.Peak = 0;
            float started = Time.realtimeSinceStartup - source.time;
            var playingPhase = conversation.Phase;
            var playingLine = Field<ConversationLine>(conversation, "currentLine");
            await Until(() => meter.Peak > .00001f, "No audio signal for " + line.text, 1);
            if (!pauseChecked && conversation.Phase == ClassroomConversationController.ConversationPhase.SelectedResponse)
            {
                await Task.Delay(350);
                conversation.Advance();
                Check(source.isPlaying && conversation.SubtitleText.text == line.text, "Advance cut off an active voice.");
                session.PauseSession();
                float position = source.time;
                await Task.Delay(220);
                Check(!source.isPlaying && Math.Abs(source.time - position) < .05f, "Dialogue audio continued while paused.");
                session.BeginOrResume(); pauseChecked = true;
                await Until(() => source.isPlaying, "Dialogue audio did not resume.");
            }
            await Until(() => conversation.Phase != playingPhase ||
                !ReferenceEquals(Field<ConversationLine>(conversation, "currentLine"), playingLine),
                "Line did not advance after voice completion: " + line.text, line.voice.length + 4);
            Check(Time.realtimeSinceStartup - started >= line.voice.length - .12f,
                "Dialogue advanced before the recorded line ended.");
            checkedClips.Add(line.voice.name);
        }

        try
        {
            foreach (var stage in new[] { ExperienceFlowController.FlowStage.DialogueOne, ExperienceFlowController.FlowStage.DialogueTwo })
            {
                flow.DeveloperGoTo(stage);
                await Until(() => conversation.IsActive && !session.IsTransitioning &&
                    conversation.Phase == ClassroomConversationController.ConversationPhase.Introduction, "Conversation did not begin.");
                var content = conversation.Content;
                foreach (var line in content.introduction) await Observe(line);
                for (int branch = 0; branch < content.responses.Length; branch++)
                {
                    await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Choosing, "No response choices.");
                    conversation.Choose(branch);
                    var response = content.responses[branch];
                    await Observe(new ConversationLine { role = ConversationSpeaker.Teacher, text = response.text, voice = response.teacherVoice });
                    foreach (var line in response.consequence) await Observe(line);
                    await Until(() => conversation.Phase == ClassroomConversationController.ConversationPhase.Explanation, "Missing explanation after voice.");
                    if (branch + 1 < content.responses.Length)
                    {
                        conversation.Advance();
                        Check(conversation.Phase == ClassroomConversationController.ConversationPhase.ReplayPrompt, "Missing retry prompt.");
                        conversation.Advance();
                    }
                }
            }
            Check(checkedClips.Count == 15 && pauseChecked, "Not every new branching dialogue played.");
            flow.DeveloperGoTo(ExperienceFlowController.FlowStage.Classroom);
            await Until(() => session.IsRunning && !session.IsTransitioning, "Classroom did not start.");
            Check(director.DeveloperJumpToEvent(9), "Closing event navigation failed.");
            var closing = Field<AttentionDistraction[]>(director, "distractions")[9].afterDialogue[0];
            await Until(() => director.Phase == ClassroomExperienceDirector.ExperiencePhase.AfterDialogue && closing.source.isPlaying,
                "Closing voice did not start.");
            Check(closing.source.clip == closing.clip && closing.clip.name == "Event10_afterDialogue_01" &&
                closing.source.GetComponent<ComfortAudioOutput>().Kind == ExperienceAudioKind.Dialogue, "Incorrect closing voice routing.");
            float closingStart = Time.realtimeSinceStartup - closing.source.time;
            await Until(() => director.Phase != ClassroomExperienceDirector.ExperiencePhase.AfterDialogue,
                "Closing voice did not finish.", closing.clip.length + 3);
            Check(Time.realtimeSinceStartup - closingStart >= closing.clip.length - .12f, "Closing voice was cut off.");
            checkedClips.Add(closing.clip.name);
            var result = new { status = "PASS", naturallyPlayedClips = checkedClips.Count,
                bothBranches = true, actualAudioSignal = true, synchronizedSubtitles = true,
                advanceWaitsForAudio = true, pauseResume = pauseChecked, closingVoice = true };
            File.WriteAllText("Builds/Verification/NarrativeRecordings/Playback.json",
                Newtonsoft.Json.JsonConvert.SerializeObject(result, Newtonsoft.Json.Formatting.Indented));
            return result;
        }
        finally
        {
            if (session.IsPaused) session.BeginOrResume();
            flow.RestartExperience();
            UnityEngine.Object.Destroy(teacherMeter); UnityEngine.Object.Destroy(aaronMeter);
            await Until(() => !session.IsTransitioning, "Unable to restore start screen.");
        }
    }
}
