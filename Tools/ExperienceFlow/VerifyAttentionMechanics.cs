using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClassroomPrototype;
using UnityEngine;

public static class VerifyAttentionMechanics
{
    private const string Output = "Builds/Verification/AttentionMechanics";
    private static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);
    private static void Set(object obj, string name, object value) => obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(obj, value);
    private static void Check(bool value, string reason) { if (!value) throw new Exception(reason); }
    private static async Task Until(Func<bool> condition, string reason, float seconds = 25)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) await Task.Delay(25);
        Check(condition(), reason);
    }
    private static void Look(DesktopLookController desktop, Vector3 direction)
    {
        var local = desktop.transform.parent.InverseTransformDirection(direction.normalized);
        Set(desktop, "viewYaw", Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg);
        Set(desktop, "viewPitch", -Mathf.Asin(Mathf.Clamp(local.y, -1, 1)) * Mathf.Rad2Deg);
    }
    public static object Bindings()
    {
        var visuals = UnityEngine.Object.FindObjectsByType<AttentionTargetVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var bindings = visuals.Select(visual => new { target = visual.name,
            renderers = Field<Renderer[]>(visual, "renderers").Select(renderer => renderer != null ? renderer.transform.parent.name + "/" + renderer.name : "MISSING").ToArray() }).ToArray();
        foreach (var visual in visuals)
            Check(Field<Renderer[]>(visual, "renderers").Length > 0 && Field<Renderer[]>(visual, "renderers").All(renderer => renderer != null), "Missing target renderers: " + visual.name);
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var teacherVisual = Field<GameObject>(director.GetComponent<ClassroomPerspectiveController>(), "teacherVisual");
        var teacherCue = director.GetComponent<AttentionCueController>().TeacherTarget.GetComponent<AttentionTargetVisual>();
        Check(Field<Renderer[]>(teacherCue, "renderers").All(renderer => renderer.transform.IsChildOf(teacherVisual.transform)), "Teacher cue lights another character.");
        var shared = visuals.SelectMany(visual => Field<Renderer[]>(visual, "renderers").Select(renderer => new { renderer, visual }))
            .GroupBy(item => item.renderer).Where(group => group.Count() > 1).ToArray();
        Directory.CreateDirectory(Output);
        string json = Newtonsoft.Json.JsonConvert.SerializeObject(bindings, Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText(Output + "/Bindings.json", json);
        Check(shared.Length == 0, "Different targets write the same renderer: " + string.Join(", ", shared.Select(group =>
            string.Join("/", group.Select(item => item.visual.name))).Distinct()));
        return json;
    }
    public static async Task<object> Run()
    {
        Check(Application.isPlaying, "Enter Play first."); Directory.CreateDirectory(Output);
        var session = UnityEngine.Object.FindFirstObjectByType<PrototypeSession>();
        var director = UnityEngine.Object.FindFirstObjectByType<ClassroomExperienceDirector>();
        var flow = UnityEngine.Object.FindFirstObjectByType<ExperienceFlowController>();
        var mode = UnityEngine.Object.FindFirstObjectByType<ExperienceModeController>();
        var desktop = Field<ClassroomViewController>(mode, "activeView") as DesktopLookController;
        Check(desktop != null, "Run the attention test in Desktop mode.");
        var cues = director.GetComponent<AttentionCueController>(); var profile = cues.Profile;
        var comfort = director.GetComponent<ExperienceComfortController>();
        var swarm = director.GetComponent<AttentionSwarmHint>(); var pull = director.GetComponent<AttentionPullController>();
        var events = Field<AttentionDistraction[]>(director, "distractions");
        var visuals = UnityEngine.Object.FindObjectsByType<AttentionTargetVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var phoneMotion = UnityEngine.Object.FindObjectsByType<ClassroomPropMotion>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .First(p => Field<Renderer>(p, "notificationScreen") != null);
        var screen = Field<Renderer>(phoneMotion, "notificationScreen");
        int phoneIndex = Array.FindIndex(events, item => item.sound == Field<AudioSource>(phoneMotion, "sound"));
        int returnEvent = Enumerable.Range(0, events.Length - 1).First(i => events[i].target != cues.TeacherTarget && events[i + 1].target != cues.TeacherTarget &&
            events[i].beforeDialogue.Length == 0 && !events[i].waitForStimulusSpeech && !events[i].continuousAmbient);
        var teacher = Field<AudioSource>(director, "teacherInstruction");
        var phone = events[phoneIndex].sound; var phoneGain = phone.GetComponent<ComfortAudioOutput>();
        bool oldSwarm = swarm.enabled, oldPull = pull.enabled, oldAudio = comfort.ReducedAudio, oldVisual = comfort.ReducedVisuals;
        var visualEnabled = visuals.Select(visual => visual.enabled).ToArray();
        try
        {
            if (comfort.ReducedAudio) comfort.ToggleAudio(); if (comfort.ReducedVisuals) comfort.ToggleVisuals();
            session.StartClassroomImmediately(); await Until(() => session.IsRunning && !session.IsTransitioning, "Classroom start.");
            director.DeveloperJumpToEvent(phoneIndex);
            Look(desktop, mode.ViewCamera.transform.position - events[phoneIndex].target.position); await Task.Delay(650);
            Check(cues.Level == 1 && !screen.gameObject.activeInHierarchy && visuals.All(v => v.AppliedStrength == 0), "Added visual cue appeared during natural sound.");
            Check(phone.isPlaying, "Natural phone vibration sound missing.");
            float naturalGain = phone.volume * phoneGain.TargetGain;
            var initial = mode.ViewCamera.transform.rotation;
            pull.enabled = true; pull.Begin(events[phoneIndex].target, 3, 120, 180, true);
            mode.AddGuidedYaw(45); mode.AddGuidedPitch(30); await Task.Delay(300);
            Check(!pull.IsPulling && Quaternion.Angle(initial, mode.ViewCamera.transform.rotation) < .1f, "Legacy API still rotates the camera.");
            await Until(() => cues.Level == 2 && screen.gameObject.activeInHierarchy, "No second-level phone screen.");
            Check(cues.Elapsed >= profile.visualDelay && swarm.VisibleAlpha == 0, "Local cue timing or third-level-only particles.");
            Check(phone.volume * phoneGain.TargetGain >= naturalGain - .01f, "Thought narration cancelled cue escalation.");
            await Until(() => cues.Level == 3 && cues.LocalVisualStrength > .7f, "No stronger cue.");
            await Task.Delay(150);
            Check(phone.volume * phoneGain.TargetGain > naturalGain, "Stronger audio isn't stronger than natural audio.");
            Check(teacher.isPlaying && teacher.GetComponent<ComfortAudioOutput>().TargetGain >= profile.minimumTeacherGain * comfort.DialogueVolume - .01f,
                "Teacher fell below configured mix floor.");
            Check(visuals.Count(v => v.AppliedStrength > 0) == 1, "Multiple local attention targets active.");
            ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/Phone-Strong.png"));
            await Task.Delay(200);
            session.PauseSession(); float elapsed = cues.Elapsed;
            await Task.Delay(250); Check(cues.Elapsed == elapsed && !phone.isPlaying, "Pause didn't freeze cues/audio.");
            session.BeginOrResume(); comfort.ToggleAudio(); comfort.ToggleVisuals(); await Task.Delay(150);
            Check(teacher.GetComponent<ComfortAudioOutput>().TargetGain >= profile.minimumTeacherGain * comfort.DialogueVolume - .01f, "Reduced mode removed teacher floor.");
            Check(phoneGain.TargetGain <= profile.maximumStimulusGain * comfort.Profile.reducedEffectVolume + .01f, "Reduced audio cap failed.");
            Check(visuals.Max(v => v.AppliedStrength) <= cues.LocalVisualStrength * comfort.VisualScale + .01f, "Reduced visuals failed.");
            comfort.ToggleAudio(); comfort.ToggleVisuals();
            Look(desktop, events[phoneIndex].target.position - mode.ViewCamera.transform.position);
            await Until(() => cues.Acquired, "Gaze didn't acquire phone.");
            await Until(() => !screen.gameObject.activeInHierarchy && visuals.All(v => v.AppliedStrength == 0), "Phone visuals didn't fade after gaze.");
            Check(cues.GainFor(phone) < profile.naturalAudioGain * profile.maximumStimulusGain, "Phone sound didn't reduce after gaze.");

            swarm.enabled = false; foreach (var visual in visuals) visual.enabled = false;
            director.DeveloperJumpToEvent(phoneIndex); Look(desktop, mode.ViewCamera.transform.position - events[phoneIndex].target.position);
            await Task.Delay(650); initial = mode.ViewCamera.transform.rotation;
            pull.Begin(events[phoneIndex].target, 3, 120, 180, true); await Task.Delay(900);
            Check(!pull.IsPulling && Quaternion.Angle(initial, mode.ViewCamera.transform.rotation) < .1f, "Disabling visual cues re-enabled camera movement.");
            swarm.enabled = oldSwarm; for (int i = 0; i < visuals.Length; i++) visuals[i].enabled = visualEnabled[i];

            director.DeveloperJumpToEvent(returnEvent); Look(desktop, mode.ViewCamera.transform.position - cues.TeacherTarget.position);
            await Until(() => director.IsReturningToTeacher, "Missing reusable teacher-return stage.");
            await Task.Delay(100);
            Check(director.GuidanceTarget == cues.TeacherTarget && teacher.isPlaying, "Return didn't restore teacher source/target.");
            Check(!Field<GameObject>(director, "innerThoughtPanel").activeSelf && !Field<GameObject>(director, "dialoguePanel").activeSelf,
                "Previous distraction text leaked into return.");
            await Until(() => Field<GameObject>(cues, "returnPrompt").activeInHierarchy, "Delayed teacher prompt missing.");
            ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/Teacher-Return.png"));
            await Task.Delay(200);
            session.PauseSession(); float phaseElapsed = director.PhaseElapsed; await Task.Delay(250);
            Check(director.PhaseElapsed == phaseElapsed, "Return timeout advanced during pause."); session.BeginOrResume();
            await Until(() => director.DistractionIndex != returnEvent, "Not looking at teacher blocked progression.");
            Check(director.DistractionIndex == returnEvent + 1, "Return skipped an authored event.");
            // The next authored teacher beat is retained rather than getting another inserted return stage.
            director.DeveloperJumpToEvent(phoneIndex);
            await Until(() => director.DistractionIndex != phoneIndex || director.IsReturningToTeacher, "Phone didn't finish.");
            Check(!director.IsReturningToTeacher && events[director.DistractionIndex].target == cues.TeacherTarget, "Duplicate teacher return inserted.");

            director.DeveloperJumpToEvent(returnEvent); Look(desktop, mode.ViewCamera.transform.position - cues.TeacherTarget.position);
            await Until(() => director.IsReturningToTeacher, "Second teacher return missing.");
            Look(desktop, cues.TeacherTarget.position - mode.ViewCamera.transform.position);
            await Until(() => director.DistractionIndex != returnEvent, "Looking at teacher didn't finish return.");
            Check(!Field<GameObject>(cues, "returnPrompt").activeSelf, "Teacher prompt remained after acquisition.");
            director.DeveloperJumpToEvent(returnEvent); await Until(() => director.IsReturningToTeacher, "Cancellation setup.");
            director.DeveloperJumpToEvent(phoneIndex); await Task.Delay(100);
            Check(!director.IsReturningToTeacher && !Field<GameObject>(cues, "returnPrompt").activeSelf, "Jump retained old return.");
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Restart cleanup."); await Task.Delay(100);
            Check(visuals.All(v => v.AppliedStrength == 0) && !screen.gameObject.activeSelf && !Field<GameObject>(cues, "returnPrompt").activeSelf,
                "Local visuals or prompt leaked into restart.");
            const string report = "PASS: natural sound without added visuals; local second-level screen/highlight; third-level capped audio and optional particles; narration doesn't reverse escalation; teacher floor in both comfort modes; gaze fades phone; one local target; pause; legacy APIs and disabled visuals cannot rotate camera; reusable teacher return, timeout without gaze, gaze completion, no duplicate authored return, jump/restart cleanup.";
            File.WriteAllText(Output + "/Result.txt", report); return report;
        }
        finally
        {
            if (session.IsPaused) session.BeginOrResume();
            swarm.enabled = oldSwarm; pull.enabled = oldPull;
            for (int i = 0; i < visuals.Length; i++) visuals[i].enabled = visualEnabled[i];
            if (comfort.ReducedAudio != oldAudio) comfort.ToggleAudio(); if (comfort.ReducedVisuals != oldVisual) comfort.ToggleVisuals();
            flow.RestartExperience(); await Until(() => !session.IsTransitioning, "Final cleanup.");
        }
    }
}
