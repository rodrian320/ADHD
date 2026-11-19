using System;
using System.Linq;
using ClassroomPrototype;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Timeline;

// TEMP authoring seed for the memory sound bridge. All timings and visual strengths are assets.
public static class MemoryTransitionSetup
{
    [MenuItem("Prototype/35 Prepare memory sound bridge and veil")]
    public static void Install()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play first.");
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var perspective = UnityEngine.Object.FindFirstObjectByType<ClassroomPerspectiveController>();
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var sequence = flow.Definition.Get(ExperienceFlowController.FlowStage.OpeningMeeting).conversation.introductionSequence;
        var director = ExperienceComfortSetup.Ref<PlayableDirector>(flow.GetComponent<ConversationSequencePlayer>(), "director");
        const string profilePath = "Assets/Resources/MemoryTransition.asset";
        var profile = AssetDatabase.LoadAssetAtPath<MemoryTransitionProfile>(profilePath);
        if (profile == null) { profile = ScriptableObject.CreateInstance<MemoryTransitionProfile>(); AssetDatabase.CreateAsset(profile, profilePath); }
        var memory = flow.GetComponent<ClassroomMemoryTransition>();
        if (memory == null) memory = Undo.AddComponent<ClassroomMemoryTransition>(flow.gameObject);
        var pose = ExperienceComfortSetup.Ref<AaronConversationPose>(flow.GetComponent<ClassroomConversationController>(), "aaronPose");
        foreach (var pair in new (string name, UnityEngine.Object value)[] {
            ("session", session), ("view", UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>()), ("perspective", perspective),
            ("comfort", flow.GetComponent<ExperienceComfortController>()), ("profile", profile),
            ("focusTarget", ExperienceComfortSetup.Ref<Transform>(pose, "head")),
            ("overlayMaterial", ExperienceComfortSetup.Ref<Material>(perspective, "fadeMaterial")) })
            ExperienceComfortSetup.Set(memory, pair.name, pair.value);
        ExperienceComfortSetup.Set(flow, "memory", memory);
        ExperienceComfortSetup.Set(flow.GetComponent<ClassroomConversationController>(), "memory", memory);
        var lecture = ExperienceComfortSetup.Ref<AudioSource>(flow.GetComponent<ClassroomExperienceDirector>(), "teacherInstruction");
        ExperienceComfortSetup.Set(lecture.GetComponent<ComfortAudioOutput>(), "memoryBridge", memory);
        const string signalPath = "Assets/Sequences/OpeningMeeting/EnterMemory.signal";
        var signal = AssetDatabase.LoadAssetAtPath<SignalAsset>(signalPath);
        if (signal == null) { signal = ScriptableObject.CreateInstance<SignalAsset>(); AssetDatabase.CreateAsset(signal, signalPath); }
        var receiver = director.GetComponent<SignalReceiver>(); if (receiver == null) receiver = Undo.AddComponent<SignalReceiver>(director.gameObject);
        if (!receiver.GetRegisteredSignals().Contains(signal))
        {
            var reaction = new UnityEvent(); UnityEventTools.AddPersistentListener(reaction, memory.BeginLeadIn); receiver.AddReaction(signal, reaction);
        }
        var track = sequence.timeline.GetOutputTracks().OfType<SignalTrack>().FirstOrDefault(t => t.GetMarkers().OfType<SignalEmitter>().Any(m => m.asset == signal));
        if (track == null)
        {
            track = sequence.timeline.CreateTrack<SignalTrack>(null, "Enter Aaron's memory");
            double start = sequence.Lines[Math.Max(0, sequence.Lines.Length - 2)].start;
            var marker = track.CreateMarker<SignalEmitter>(start); marker.asset = signal; marker.emitOnce = true; marker.retroactive = true;
            if (profile.authoringRevision < 1) profile.fadeOutSeconds = (float)(sequence.timeline.duration - start) * .93f;
            EditorUtility.SetDirty(sequence.timeline);
        }
        profile.authoringRevision = 1; EditorUtility.SetDirty(profile);
        director.SetGenericBinding(track, receiver); EditorUtility.SetDirty(director); EditorUtility.SetDirty(receiver);
        PrototypeConfigurationSetup.ValidateSceneReferences(); AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(session.gameObject.scene); EditorSceneManager.SaveScene(session.gameObject.scene);
    }
}
