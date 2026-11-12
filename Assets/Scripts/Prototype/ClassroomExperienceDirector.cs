using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace ClassroomPrototype
{
    [Serializable]
    public sealed class ClassroomDialogue
    {
        public string speaker = "Teacher";
        [TextArea] public string text;
        public AudioSource source;
        public AudioClip clip;
    }

    [Serializable]
    public sealed class StimulusSubtitle
    {
        public string speaker;
        [TextArea] public string text;
        [Min(0)] public float startSeconds;
        [Min(0)] public float endSeconds;
    }

    [Serializable]
    public sealed class AttentionDistraction
    {
        public string name = "Classmates talking";
        public Transform target;
        public Transform followUpTarget;
        [Min(1)] public int followUpThoughtSentence = 1;
        public AudioSource sound;
        public bool continuousAmbient;
        [Range(0, 1)] public float ambientVolume = 0.01f;
        [Range(0, 1)] public float focusedVolume = 0.8f;
        [Min(0.05f)] public float soundFadeSeconds = 0.8f;
        [TextArea(2, 3)] public string innerThought;
        public AudioClip innerVoice;
        public AudioClip hummingClip;
        public float[] innerThoughtSentenceStarts = Array.Empty<float>();
        public ClassroomDialogue[] beforeDialogue = Array.Empty<ClassroomDialogue>();
        public ClassroomDialogue[] afterDialogue = Array.Empty<ClassroomDialogue>();
        public StimulusSubtitle[] stimulusSubtitles = Array.Empty<StimulusSubtitle>();
        public bool waitForStimulusSpeech;
        public bool overrideThoughtSoundVolume;
        [Range(0, 1)] public float thoughtSoundVolume = 0.35f;
        public bool guideVertically;
        public PassingCarStimulus movingCar;
        [Min(3)] public float delayBeforeCue = 5;
        [Tooltip("Earliest cue time in the background lecture; pauses do not advance this clock.")]
        [Min(0)] public float minimumLectureSeconds;
        [Min(0)] public float cueSeconds = 1;
        [Min(0.1f)] public float pullSeconds = 4;
        [Min(0)] public float lingerSeconds = 2;
        [Range(1, 180)] public float maximumDegreesPerSecond = 120;
        [Range(0, 180)] public float maximumPullAngle = 180;
    }

    [DisallowMultipleComponent]
    public sealed class ClassroomExperienceDirector : MonoBehaviour
    {
        public enum ExperiencePhase { Idle, Waiting, Cue, Pull, Linger, Recovery, BeforeDialogue, AfterDialogue, Listening }
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ClassroomViewController look;
        [SerializeField] private AttentionPullController pull;
        [SerializeField] private AttentionCloseupWindow closeupWindow;
        [SerializeField] private AttentionDirectionHint directionHint;
        [SerializeField] private AttentionSwarmHint swarmHint;
        [SerializeField] private DistractionCueGraphic cue;
        [SerializeField] private AudioSource teacherInstruction;
        [SerializeField, Range(0, 1)] private float lectureVolumeDuringThoughts = 0.45f;
        [SerializeField, Range(0, 1)] private float lectureVolumeDuringConversation = 0.55f;
        [SerializeField, Range(0, 1)] private float lectureVolumeDuringStimulus = 0.45f;
        [SerializeField, Range(0, 1)] private float stimulusVolumeDuringThoughts = 0.35f;
        [SerializeField] private AudioSource innerVoice;
        [SerializeField] private GameObject dialoguePanel;
        [SerializeField] private TMP_Text dialogueText;
        [SerializeField] private TMP_Text dialogueSpeaker;
        [SerializeField] private GameObject innerThoughtPanel;
        [SerializeField] private TMP_Text innerThoughtText;
        [SerializeField] private InnerThoughtPresentation innerThoughtPresentation;
        [SerializeField] private AttentionDistraction[] distractions;
        [SerializeField, Min(0)] private float recoverySeconds = 2;
        private readonly HashSet<AudioSource> activeSounds = new HashSet<AudioSource>();
        private readonly List<AudioSource> pausedSounds = new List<AudioSource>();
        private int dialogueIndex;
        private int stimulusSubtitleIndex = -1;
        private bool lectureSuspended, guidanceCancelled, humming, followUpStarted;
        private float lessonVolume, contentDuration, thoughtDuration;
        private AudioSource dialogueSource;
        private AudioSource duckedStimulus;
        private float stimulusVolume;
        public ExperiencePhase Phase { get; private set; }
        public float PhaseElapsed { get; private set; }
        public int DistractionIndex { get; private set; }
        public float LectureElapsed { get; private set; }
        public int EventCount => distractions != null ? distractions.Length : 0;
        public string CurrentEventName => Current != null ? Current.name : "";
        public Transform GuidanceTarget => !guidanceCancelled && Current != null &&
            (Phase == ExperiencePhase.Cue || Phase == ExperiencePhase.Pull || Phase == ExperiencePhase.Listening ||
             Phase == ExperiencePhase.Linger || Phase == ExperiencePhase.AfterDialogue)
            ? (followUpStarted && Current.followUpTarget != null ? Current.followUpTarget : Current.target) : null;
        private bool UsesCloseup => closeupWindow != null && closeupWindow.isActiveAndEnabled;
        private bool UsesVisualGuidance => UsesCloseup || (directionHint != null && directionHint.isActiveAndEnabled)
            || (swarmHint != null && swarmHint.isActiveAndEnabled);
        private AttentionDistraction Current => distractions != null && DistractionIndex >= 0 && DistractionIndex < distractions.Length
            ? distractions[DistractionIndex] : null;
        private ClassroomDialogue[] Lines => Phase == ExperiencePhase.BeforeDialogue ? Current.beforeDialogue : Current.afterDialogue;
        private float CurrentThoughtSoundVolume => Current != null && Current.overrideThoughtSoundVolume
            ? Current.thoughtSoundVolume : stimulusVolumeDuringThoughts;

        private void OnEnable()
        {
            if (session == null || look == null || pull == null || cue == null)
            {
                Debug.LogError("The classroom experience is missing its scene references.", this);
                enabled = false;
                return;
            }
            lessonVolume = teacherInstruction != null ? teacherInstruction.volume : 0.7f;
            session.SessionStarted += StartExperience;
            session.SessionPaused += PauseExperience;
            session.SessionResumed += ResumeExperience;
            session.SessionEnded += StopExperience;
            look.Recentered += CancelCurrentDistraction;
        }

        private void OnDisable()
        {
            if (session != null)
            {
                session.SessionStarted -= StartExperience;
                session.SessionPaused -= PauseExperience;
                session.SessionResumed -= ResumeExperience;
                session.SessionEnded -= StopExperience;
            }
            if (look != null) look.Recentered -= CancelCurrentDistraction;
            StopExperience();
        }

        private void Update()
        {
            if (!session.IsRunning) return;
            UpdateLectureClock();
#if UNITY_EDITOR
            if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
                TriggerCurrentDistraction();
#endif
            PhaseElapsed += Time.unscaledDeltaTime;
            switch (Phase)
            {
                case ExperiencePhase.Waiting:
                    if (Current == null) Enter(ExperiencePhase.Recovery);
                    else if (PhaseElapsed >= Mathf.Max(3, Current.delayBeforeCue) && LectureCueReady()) TriggerCurrentDistraction();
                    break;
                case ExperiencePhase.BeforeDialogue:
                case ExperiencePhase.AfterDialogue:
                    var line = Lines[dialogueIndex];
                    if (PhaseElapsed >= (line.clip != null ? line.clip.length : Mathf.Max(2, line.text.Length / 12f)) + 0.25f)
                    {
                        StopSound(dialogueSource);
                        dialogueIndex++;
                        if (dialogueIndex < Lines.Length) PlayDialogueLine();
                        else
                        {
                            bool before = Phase == ExperiencePhase.BeforeDialogue;
                            HideDialogue();
                            if (before) { SuspendLecture(false); BeginCue(); }
                            else FinishDistraction();
                        }
                    }
                    break;
                case ExperiencePhase.Cue:
                    if (PhaseElapsed >= Current.cueSeconds)
                    {
                        if (guidanceCancelled || UsesVisualGuidance) BeginContent();
                        else
                        {
                            pull.Begin(Current.target, Current.pullSeconds, Current.maximumDegreesPerSecond,
                                Current.maximumPullAngle, Current.guideVertically);
                            Enter(ExperiencePhase.Pull);
                        }
                    }
                    break;
                case ExperiencePhase.Pull:
                    if (!pull.IsPulling) BeginContent();
                    break;
                case ExperiencePhase.Listening:
                    if (Current.sound == null || !Current.sound.isPlaying) BeginThought();
                    break;
                case ExperiencePhase.Linger:
                    UpdateFollowUpGuidance();
                    if (!humming && Current.hummingClip != null && PhaseElapsed >= thoughtDuration + 0.2f)
                    {
                        humming = true;
                        PlaySound(innerVoice, Current.hummingClip);
                        innerThoughtPresentation.Show("Humming…", innerVoice, null, Current.hummingClip.length + 0.7f);
                    }
                    if (PhaseElapsed >= contentDuration) FinishDistraction();
                    break;
                case ExperiencePhase.Recovery:
                    if (PhaseElapsed >= recoverySeconds) session.EndSession();
                    break;
            }
            UpdateStimulusSubtitles();
            UpdateAmbientVolumes();
        }

        private void UpdateAmbientVolumes()
        {
            if (distractions == null) return;
            foreach (var item in distractions)
            {
                if (item == null || !item.continuousAmbient || item.sound == null) continue;
                bool focused = item == Current && !guidanceCancelled &&
                    Phase != ExperiencePhase.Waiting && Phase != ExperiencePhase.Recovery && Phase != ExperiencePhase.Idle;
                float targetVolume = focused ? item.focusedVolume : item.ambientVolume;
                if (focused && Phase == ExperiencePhase.Linger) targetVolume *= CurrentThoughtSoundVolume;
                float speed = Mathf.Abs(item.focusedVolume - item.ambientVolume) / Mathf.Max(0.05f, item.soundFadeSeconds);
                item.sound.volume = Mathf.MoveTowards(item.sound.volume, targetVolume, speed * Time.unscaledDeltaTime);
            }
        }

        public bool TriggerCurrentDistraction()
        {
            if (!session.IsRunning || Phase != ExperiencePhase.Waiting || Current == null || !LectureCueReady()) return false;
            guidanceCancelled = false;
            followUpStarted = false;
            if (Current.beforeDialogue != null && Current.beforeDialogue.Length > 0) BeginDialogue(true);
            else BeginCue();
            return true;
        }

        private bool LectureCueReady()
        {
            return teacherInstruction == null || teacherInstruction.clip == null ||
                LectureElapsed >= Mathf.Min(Current.minimumLectureSeconds, teacherInstruction.clip.length);
        }

        private void UpdateLectureClock()
        {
            if (teacherInstruction == null || teacherInstruction.clip == null || lectureSuspended ||
                !activeSounds.Contains(teacherInstruction)) return;
            // AudioSource.time resets at natural completion. Latch the length so the final cue can fire.
            LectureElapsed = teacherInstruction.isPlaying
                ? Mathf.Max(LectureElapsed, teacherInstruction.time)
                : teacherInstruction.clip.length;
        }

        private void BeginCue()
        {
            HideDialogue();
            if (!guidanceCancelled && !UsesVisualGuidance && Current.target != null) cue.Show(Current.target);
            if (Current.movingCar != null) Current.movingCar.Play();
            if (!Current.continuousAmbient) PlaySound(Current.sound);
            if (teacherInstruction != null)
                teacherInstruction.volume = lessonVolume * (Current.waitForStimulusSpeech ? lectureVolumeDuringConversation
                    : Current.sound != null ? lectureVolumeDuringStimulus : 1);
            Enter(ExperiencePhase.Cue);
        }

        private void BeginContent()
        {
            pull.Cancel();
            cue.Hide();
            if (Current.afterDialogue != null && Current.afterDialogue.Length > 0) BeginDialogue(false);
            else if (Current.waitForStimulusSpeech && Current.sound != null && Current.sound.isPlaying) Enter(ExperiencePhase.Listening);
            else BeginThought();
        }

        private void BeginThought()
        {
            HideDialogue();
            humming = false;
            followUpStarted = false;
            thoughtDuration = Current.innerVoice != null ? Current.innerVoice.length : Mathf.Max(2, Current.innerThought.Length / 12f);
            contentDuration = Mathf.Max(Current.lingerSeconds, thoughtDuration + 1.2f);
            if (Current.hummingClip != null) contentDuration = thoughtDuration + 0.2f + Current.hummingClip.length + 0.7f;
            if (Current.sound != null)
            {
                if (Current.continuousAmbient)
                    Current.sound.volume = Mathf.Min(Current.sound.volume, Current.focusedVolume * CurrentThoughtSoundVolume);
                else
                {
                    duckedStimulus = Current.sound;
                    stimulusVolume = duckedStimulus.volume;
                    duckedStimulus.volume = stimulusVolume * CurrentThoughtSoundVolume;
                }
            }
            if (Current.innerVoice != null) PlaySound(innerVoice, Current.innerVoice);
            if (teacherInstruction != null) teacherInstruction.volume = lessonVolume * lectureVolumeDuringThoughts;
            if (innerThoughtPresentation != null && !string.IsNullOrWhiteSpace(Current.innerThought))
                innerThoughtPresentation.Show(Current.innerThought, innerVoice, Current.innerThoughtSentenceStarts, thoughtDuration + 1.2f);
            cue.BottomClearance = 330;
            Enter(ExperiencePhase.Linger);
        }

        private void UpdateFollowUpGuidance()
        {
            if (guidanceCancelled || Current.followUpTarget == null) return;
            // Follow the displayed sentence, which already tracks the narration's playback time.
            if (!followUpStarted && innerThoughtPresentation != null &&
                innerThoughtPresentation.SentenceIndex >= Current.followUpThoughtSentence)
            {
                followUpStarted = true;
                if (!UsesVisualGuidance) cue.Show(Current.followUpTarget);
                if (!UsesVisualGuidance)
                    pull.Begin(Current.followUpTarget, Current.pullSeconds, Current.maximumDegreesPerSecond,
                        Current.maximumPullAngle, Current.guideVertically);
                contentDuration = Mathf.Max(contentDuration, PhaseElapsed +
                    (UsesVisualGuidance ? Current.pullSeconds : pull.DurationFor(Current.pullSeconds)) + 0.5f);
            }
            if (followUpStarted && !pull.IsPulling) cue.Hide();
        }

        private void BeginDialogue(bool before)
        {
            SuspendLecture(true);
            dialogueIndex = 0;
            Enter(before ? ExperiencePhase.BeforeDialogue : ExperiencePhase.AfterDialogue);
            PlayDialogueLine();
        }

        private void PlayDialogueLine()
        {
            var line = Lines[dialogueIndex];
            dialogueSource = line.source;
            PlaySound(line.source, line.clip);
            ShowDialogue(line.speaker, line.text);
            PhaseElapsed = 0;
        }

        private void ShowDialogue(string speaker, string text)
        {
            if (dialogueSpeaker != null) dialogueSpeaker.text = speaker.ToUpperInvariant();
            if (dialogueText != null) dialogueText.text = dialogueSpeaker != null ? text : speaker.ToUpperInvariant() + "\n" + text;
            if (dialoguePanel != null) dialoguePanel.SetActive(true);
        }

        private void UpdateStimulusSubtitles()
        {
            if (Current == null || Current.sound == null || Current.stimulusSubtitles == null ||
                (Phase != ExperiencePhase.Cue && Phase != ExperiencePhase.Pull && Phase != ExperiencePhase.Listening)) return;
            int index = -1;
            if (Current.sound.isPlaying)
                for (int i = 0; i < Current.stimulusSubtitles.Length; i++)
                {
                    var line = Current.stimulusSubtitles[i];
                    if (Current.sound.time >= line.startSeconds && Current.sound.time < line.endSeconds)
                    { index = i; break; }
                }
            if (index == stimulusSubtitleIndex) return;
            if (index < 0) HideDialogue();
            else ShowDialogue(Current.stimulusSubtitles[index].speaker, Current.stimulusSubtitles[index].text);
            stimulusSubtitleIndex = index;
        }

        private void HideDialogue()
        {
            if (dialoguePanel != null) dialoguePanel.SetActive(false);
            if (dialogueText != null) dialogueText.text = "";
            if (dialogueSpeaker != null) dialogueSpeaker.text = "";
            stimulusSubtitleIndex = -1;
            dialogueSource = null;
        }

        private void SuspendLecture(bool suspend)
        {
            if (teacherInstruction == null || lectureSuspended == suspend) return;
            lectureSuspended = suspend;
            if (suspend) { teacherInstruction.Pause(); activeSounds.Remove(teacherInstruction); }
            else { teacherInstruction.UnPause(); activeSounds.Add(teacherInstruction); }
        }

        private void StartExperience()
        {
            StopExperience();
            DistractionIndex = 0;
            PlaySound(teacherInstruction);
            if (distractions != null)
                foreach (var item in distractions)
                    if (item != null && item.continuousAmbient && item.sound != null)
                    {
                        item.sound.loop = true;
                        item.sound.volume = item.ambientVolume;
                        PlaySound(item.sound);
                    }
            Enter(ExperiencePhase.Waiting);
        }

        private void PauseExperience()
        {
            pausedSounds.Clear();
            // Track logical playback: the OS may already have suspended all audio.
            foreach (var source in activeSounds)
                if (source != null && source.isActiveAndEnabled) { source.Pause(); pausedSounds.Add(source); }
            if (Current != null && Current.movingCar != null) Current.movingCar.Pause();
            cue.SetPaused(true);
        }

        private void ResumeExperience()
        {
            foreach (var source in pausedSounds)
                if (source != null && source.isActiveAndEnabled) source.UnPause();
            pausedSounds.Clear();
            if (Current != null && Current.movingCar != null) Current.movingCar.Resume();
            cue.SetPaused(false);
        }

        private void StopExperience()
        {
            RestoreStimulusVolume();
            foreach (var source in activeSounds) if (source != null) source.Stop();
            activeSounds.Clear();
            pausedSounds.Clear();
            if (teacherInstruction != null) { teacherInstruction.Stop(); teacherInstruction.volume = lessonVolume; }
            if (innerVoice != null) innerVoice.Stop();
            if (distractions != null)
                foreach (var item in distractions)
                    if (item != null)
                    {
                        if (item.sound != null)
                        {
                            item.sound.Stop();
                            if (item.continuousAmbient) item.sound.volume = item.ambientVolume;
                        }
                        if (item.movingCar != null) item.movingCar.Stop();
                    }
            lectureSuspended = guidanceCancelled = humming = followUpStarted = false;
            LectureElapsed = 0;
            if (pull != null) pull.Cancel();
            if (cue != null) cue.Hide();
            HideThought();
            HideDialogue();
            Enter(ExperiencePhase.Idle);
        }

        private void CancelCurrentDistraction()
        {
            // Facing the teacher cancels guidance, not the story or its dialogue.
            guidanceCancelled = true;
            pull.Cancel();
            cue.Hide();
            if (Phase == ExperiencePhase.Pull) BeginContent();
        }

        private void FinishDistraction()
        {
            RestoreStimulusVolume();
            pull.Cancel();
            cue.Hide();
            HideThought();
            HideDialogue();
            StopSound(innerVoice);
            if (!Current.continuousAmbient) StopSound(Current.sound);
            if (Current.movingCar != null) Current.movingCar.Stop();
            if (teacherInstruction != null) teacherInstruction.volume = lessonVolume;
            DistractionIndex++;
            if (Current != null) SuspendLecture(false);
            else StopSound(teacherInstruction);
            Enter(Current == null ? ExperiencePhase.Recovery : ExperiencePhase.Waiting);
        }

        private void HideThought()
        {
            if (innerThoughtPresentation != null) innerThoughtPresentation.Hide();
            else if (innerThoughtPanel != null) innerThoughtPanel.SetActive(false);
            if (cue != null) cue.BottomClearance = 120;
        }

        private void RestoreStimulusVolume()
        {
            if (duckedStimulus != null) duckedStimulus.volume = stimulusVolume;
            duckedStimulus = null;
        }

        private void PlaySound(AudioSource source, AudioClip clip = null)
        {
            if (source == null) return;
            if (clip != null) source.clip = clip;
            if (source.clip == null) return;
            source.Play();
            activeSounds.Add(source);
        }

        private void StopSound(AudioSource source)
        {
            if (source == null) return;
            source.Stop();
            activeSounds.Remove(source);
        }

        private void Enter(ExperiencePhase phase) { Phase = phase; PhaseElapsed = 0; }
    }
}
