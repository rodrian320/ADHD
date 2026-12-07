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
        public string speaker;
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
        public string name;
        public Transform target;
        public Transform followUpTarget;
        public Transform endFocusTarget;
        [Min(0)] public float endFocusSeconds;
        [Min(1)] public int followUpThoughtSentence = 1;
        public AudioSource sound;
        [Min(0)] public float maximumSoundSeconds;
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
        public bool returnToTeacher = true;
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
        public enum ExperiencePhase
        {
            Idle, Waiting, Cue, Pull, Linger, Recovery, BeforeDialogue, AfterDialogue, Listening, ReturningToTeacher, ClosingBeat
        }
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ClassroomViewController look;
        [SerializeField] private AttentionPullController pull;
        [SerializeField] private AttentionCloseupWindow closeupWindow;
        [SerializeField] private AttentionDirectionHint directionHint;
        [SerializeField] private AttentionSwarmHint swarmHint;
        [SerializeField] private DistractionCueGraphic cue;
        [SerializeField] private AttentionCueController attentionCues;
        [SerializeField] private AudioSource teacherInstruction;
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
        [SerializeField] private ExperienceUIContent presentation;
        [Header("Text and audio timing")]
        [SerializeField, Min(0)] private float minimumCueWaitSeconds = 3, minimumTextSeconds = 2;
        [SerializeField, Min(1)] private float textCharactersPerSecond = 12;
        [SerializeField, Min(0)] private float dialogueReadingHoldSeconds = .25f, thoughtReadingHoldSeconds = 1.2f;
        [SerializeField, Min(0)] private float hummingDelaySeconds = .2f, hummingReadingHoldSeconds = .7f;
        [SerializeField, Min(0)] private float idleCueBottomClearance = 120, thoughtCueBottomClearance = 330;
        [SerializeField] private SubtitleTypewriter subtitleTypewriter = new SubtitleTypewriter();
        private readonly HashSet<AudioSource> activeSounds = new HashSet<AudioSource>();
        private readonly List<AudioSource> pausedSounds = new List<AudioSource>();
        private int dialogueIndex;
        private int stimulusSubtitleIndex = -1;
        private bool lectureSuspended, guidanceCancelled, humming, followUpStarted;
        private bool lecturePreview;
        [SerializeField, Min(0)] private float lecturePreviewStartSeconds;
        private float lessonVolume, contentDuration, thoughtDuration;
        private float stimulusElapsed;
        private AudioSource dialogueSource;
        public ExperiencePhase Phase
        {
            get; private set;
        }
        public float PhaseElapsed
        {
            get; private set;
        }
        public int DistractionIndex
        {
            get; private set;
        }
        public float LectureElapsed
        {
            get; private set;
        }
        public int EventCount => distractions != null ? distractions.Length : 0;
        public int PlaybackRevision
        {
            get; private set;
        }
        public string CurrentEventName => Current != null ? Current.name : "";
        public AudioSource CurrentStimulusSound => Current != null ? Current.sound : null;
        public bool IsStimulusSpeech => Current != null && Current.waitForStimulusSpeech;
        public bool IsThoughtPlaying => innerVoice != null && innerVoice.isPlaying;
        public bool IsTeacherLecture(AudioSource source) => source != null && source == teacherInstruction;
        public bool IsInnerVoice(AudioSource source) => source != null && source == innerVoice;
        public float ThoughtSoundGain => CurrentThoughtSoundVolume;
        public bool IsReturningToTeacher => Phase == ExperiencePhase.ReturningToTeacher;
        public bool IsBackgroundLecture(AudioSource source) => source == teacherInstruction &&
            ((innerVoice != null && innerVoice.isPlaying) || (IsStimulusSpeech && Current.sound != null && Current.sound.isPlaying));
        public Transform GuidanceTarget => IsReturningToTeacher ? attentionCues.TeacherTarget :
            Phase == ExperiencePhase.ClosingBeat && Current != null && !guidanceCancelled ? Current.endFocusTarget : !guidanceCancelled && Current != null &&
            (Phase == ExperiencePhase.Cue || Phase == ExperiencePhase.Pull || Phase == ExperiencePhase.Listening ||
             Phase == ExperiencePhase.Linger || Phase == ExperiencePhase.AfterDialogue)
            ? (followUpStarted && Current.followUpTarget != null ? Current.followUpTarget : Current.target) : null;
        public bool UsesDesktopAttention => look != null && !look.IsHeadTracked && look.AllowsScriptedRotation
            && look.ViewCamera != null && look.ViewCamera.GetComponent<DesktopLookController>() != null;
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
            lessonVolume = teacherInstruction != null ? teacherInstruction.volume : 0;
            session.SessionStarted += StartExperience;
            session.ClassroomPreviewStarted += PreviewLecture;
            session.SessionPaused += PauseExperience;
            session.SessionResumed += ResumeExperience;
            session.SessionEnded += StopExperience;
            session.ClassroomExited += StopExperience;
            look.Recentered += CancelCurrentDistraction;
        }

        private void OnValidate()
        {
            if (innerThoughtPresentation == null || distractions == null)
                return;
            foreach (var item in distractions)
                if (item != null && !innerThoughtPresentation.ValidateText(item.innerThought, out string reason))
                    Debug.LogWarning(item.name + ": " + reason, this);
        }

        private void OnDisable()
        {
            if (session != null)
            {
                session.SessionStarted -= StartExperience;
                session.ClassroomPreviewStarted -= PreviewLecture;
                session.SessionPaused -= PauseExperience;
                session.SessionResumed -= ResumeExperience;
                session.SessionEnded -= StopExperience;
                session.ClassroomExited -= StopExperience;
            }
            if (look != null)
                look.Recentered -= CancelCurrentDistraction;
            StopExperience();
        }

        private void Update()
        {
            if (!session.IsRunning)
                return;
            UpdateLectureClock();
            if (Current != null && Current.maximumSoundSeconds > 0 && Current.sound != null && Current.sound.isPlaying)
            {
                stimulusElapsed += Time.unscaledDeltaTime;
                if (stimulusElapsed >= Current.maximumSoundSeconds)
                    StopSound(Current.sound);
            }
#if UNITY_EDITOR
            if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
                TriggerCurrentDistraction();
#endif
            PhaseElapsed += Time.unscaledDeltaTime;
            switch (Phase)
            {
                case ExperiencePhase.Waiting:
                    if (Current == null)
                        Enter(ExperiencePhase.Recovery);
                    else if (PhaseElapsed >= Mathf.Max(minimumCueWaitSeconds, Current.delayBeforeCue) && LectureCueReady())
                        TriggerCurrentDistraction();
                    break;
                case ExperiencePhase.BeforeDialogue:
                case ExperiencePhase.AfterDialogue:
                    var line = Lines[dialogueIndex];
                    if (PhaseElapsed >= (line.clip != null ? line.clip.length : TextDuration(line.text)) + dialogueReadingHoldSeconds)
                    {
                        StopSound(dialogueSource);
                        dialogueIndex++;
                        if (dialogueIndex < Lines.Length)
                            PlayDialogueLine();
                        else
                        {
                            bool before = Phase == ExperiencePhase.BeforeDialogue;
                            HideDialogue();
                            if (before)
                            {
                                SuspendLecture(false);
                                BeginCue();
                            }
                            else
                                FinishDistraction();
                        }
                    }
                    break;
                case ExperiencePhase.Cue:
                    if (PhaseElapsed >= Current.cueSeconds)
                    {
                        if (UsesDesktopAttention && !guidanceCancelled)
                        {
                            pull.Begin(Current.target, Current.pullSeconds, Current.maximumDegreesPerSecond,
                                Current.maximumPullAngle, Current.guideVertically);
                            Enter(ExperiencePhase.Pull);
                        }
                        else
                            BeginContent();
                    }
                    break;
                case ExperiencePhase.Pull:
                    if (!pull.IsPulling)
                        BeginContent();
                    break;
                case ExperiencePhase.Listening:
                    if (Current.sound == null || !Current.sound.isPlaying)
                        BeginThought();
                    break;
                case ExperiencePhase.Linger:
                    UpdateFollowUpGuidance();
                    if (!humming && Current.hummingClip != null && PhaseElapsed >= thoughtDuration + hummingDelaySeconds)
                    {
                        humming = true;
                        PlaySound(innerVoice, Current.hummingClip);
                        innerThoughtPresentation.Show(presentation.humming, innerVoice, null, Current.hummingClip.length + hummingReadingHoldSeconds);
                    }
                    if (PhaseElapsed >= contentDuration)
                        FinishDistraction();
                    break;
                case ExperiencePhase.Recovery:
                    if (PhaseElapsed >= recoverySeconds)
                        session.CompleteClassroom();
                    break;
                case ExperiencePhase.ClosingBeat:
                    if (PhaseElapsed >= Current.endFocusSeconds)
                        AdvanceDistraction();
                    break;
                case ExperiencePhase.ReturningToTeacher:
                    if (PhaseElapsed >= attentionCues.Profile.maximumReturnSeconds ||
                        (PhaseElapsed >= attentionCues.Profile.minimumReturnSeconds && attentionCues.Acquired))
                        AdvanceDistraction();
                    break;
            }
            UpdateStimulusSubtitles();
            if ((Phase == ExperiencePhase.BeforeDialogue || Phase == ExperiencePhase.AfterDialogue) && dialogueIndex < Lines.Length)
            {
                var spoken = Lines[dialogueIndex];
                subtitleTypewriter.Apply(dialogueText, PhaseElapsed,
                    (spoken.clip != null ? spoken.clip.length : TextDuration(spoken.text)) + dialogueReadingHoldSeconds);
            }
            UpdateAmbientVolumes();
        }

        private void UpdateAmbientVolumes()
        {
            if (distractions == null)
                return;
            foreach (var item in distractions)
            {
                if (item == null || !item.continuousAmbient || item.sound == null)
                    continue;
                bool focused = item == Current && !guidanceCancelled && !IsReturningToTeacher &&
                    Phase != ExperiencePhase.Waiting && Phase != ExperiencePhase.Recovery && Phase != ExperiencePhase.Idle;
                float targetVolume = focused ? item.focusedVolume : item.ambientVolume;
                float speed = Mathf.Abs(item.focusedVolume - item.ambientVolume) / Mathf.Max(0.05f, item.soundFadeSeconds);
                item.sound.volume = Mathf.MoveTowards(item.sound.volume, targetVolume, speed * Time.unscaledDeltaTime);
            }
        }

        public bool TriggerCurrentDistraction()
        {
            if (!session.IsRunning || Phase != ExperiencePhase.Waiting || Current == null || !LectureCueReady())
                return false;
            guidanceCancelled = false;
            followUpStarted = false;
            if (Current.beforeDialogue != null && Current.beforeDialogue.Length > 0)
                BeginDialogue(true);
            else
                BeginCue();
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
                !activeSounds.Contains(teacherInstruction))
                return;
            // AudioSource.time resets at natural completion. Latch the length so the final cue can fire.
            LectureElapsed = teacherInstruction.isPlaying
                ? Mathf.Max(LectureElapsed, teacherInstruction.time)
                : teacherInstruction.clip.length;
        }

        private void BeginCue()
        {
            stimulusElapsed = 0;
            HideDialogue();
            if (UsesDesktopAttention && !guidanceCancelled && Current.target != null)
                cue.Show(Current.target);
            else
                cue.Hide();
            if (Current.movingCar != null)
                Current.movingCar.Play();
            if (!Current.continuousAmbient)
                PlaySound(Current.sound);
            Enter(ExperiencePhase.Cue);
        }

        private void BeginContent()
        {
            pull.Cancel();
            cue.Hide();
            if (Current.afterDialogue != null && Current.afterDialogue.Length > 0)
                BeginDialogue(false);
            else if (Current.waitForStimulusSpeech && Current.sound != null && Current.sound.isPlaying)
                Enter(ExperiencePhase.Listening);
            else
                BeginThought();
        }

        private void BeginThought()
        {
            HideDialogue();
            humming = false;
            followUpStarted = false;
            thoughtDuration = Current.innerVoice != null ? Current.innerVoice.length : TextDuration(Current.innerThought);
            contentDuration = Mathf.Max(Current.lingerSeconds, thoughtDuration + thoughtReadingHoldSeconds);
            if (Current.hummingClip != null)
                contentDuration = thoughtDuration + hummingDelaySeconds + Current.hummingClip.length + hummingReadingHoldSeconds;
            if (Current.innerVoice != null)
                PlaySound(innerVoice, Current.innerVoice);
            if (innerThoughtPresentation != null && !string.IsNullOrWhiteSpace(Current.innerThought))
                innerThoughtPresentation.Show(Current.innerThought, innerVoice, Current.innerThoughtSentenceStarts, thoughtDuration + thoughtReadingHoldSeconds);
            cue.BottomClearance = thoughtCueBottomClearance;
            Enter(ExperiencePhase.Linger);
        }

        private void UpdateFollowUpGuidance()
        {
            if (guidanceCancelled || Current.followUpTarget == null)
                return;
            // Follow the displayed sentence, which already tracks the narration's playback time.
            if (!followUpStarted && innerThoughtPresentation != null &&
                innerThoughtPresentation.SentenceIndex >= Current.followUpThoughtSentence)
            {
                followUpStarted = true;
                if (UsesDesktopAttention)
                {
                    cue.Show(Current.followUpTarget);
                    pull.Begin(Current.followUpTarget, Current.pullSeconds, Current.maximumDegreesPerSecond,
                        Current.maximumPullAngle, Current.guideVertically);
                }
                contentDuration = Mathf.Max(contentDuration, PhaseElapsed +
                    (UsesDesktopAttention ? pull.DurationFor(Current.pullSeconds) + .5f : Current.pullSeconds));
            }
            if (followUpStarted && !pull.IsPulling)
                cue.Hide();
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
            subtitleTypewriter.Apply(dialogueText, 0, (line.clip != null ? line.clip.length : TextDuration(line.text)) + dialogueReadingHoldSeconds);
            PhaseElapsed = 0;
        }

        private void ShowDialogue(string speaker, string text)
        {
            if (dialogueSpeaker != null)
            {
                dialogueSpeaker.text = speaker.ToUpperInvariant();
                dialogueSpeaker.color = new Color32(142, 232, 207, 255);
            }
            if (dialogueText != null)
                dialogueText.text = dialogueSpeaker != null ? text : speaker.ToUpperInvariant() + "\n" + text;
            if (dialoguePanel != null)
                dialoguePanel.SetActive(true);
        }

        private void UpdateStimulusSubtitles()
        {
            if (Current == null || Current.sound == null || Current.stimulusSubtitles == null ||
                (Phase != ExperiencePhase.Cue && Phase != ExperiencePhase.Pull && Phase != ExperiencePhase.Listening))
                return;
            int index = -1;
            if (Current.sound.isPlaying)
                for (int i = 0; i < Current.stimulusSubtitles.Length; i++)
                {
                    var line = Current.stimulusSubtitles[i];
                    if (Current.sound.time >= line.startSeconds && Current.sound.time < line.endSeconds)
                    {
                        index = i;
                        break;
                    }
                }
            if (index != stimulusSubtitleIndex)
            {
                if (index < 0)
                    HideDialogue();
                else
                    ShowDialogue(Current.stimulusSubtitles[index].speaker, Current.stimulusSubtitles[index].text);
                stimulusSubtitleIndex = index;
            }
            if (index >= 0)
            {
                var line = Current.stimulusSubtitles[index];
                subtitleTypewriter.Apply(dialogueText, Current.sound.time - line.startSeconds, line.endSeconds - line.startSeconds);
            }
        }

        private void HideDialogue()
        {
            if (dialoguePanel != null)
                dialoguePanel.SetActive(false);
            if (dialogueText != null)
                dialogueText.text = "";
            if (dialogueSpeaker != null)
                dialogueSpeaker.text = "";
            stimulusSubtitleIndex = -1;
            dialogueSource = null;
        }

        private void SuspendLecture(bool suspend)
        {
            if (teacherInstruction == null || lectureSuspended == suspend)
                return;
            lectureSuspended = suspend;
            if (suspend)
            {
                teacherInstruction.Pause();
                activeSounds.Remove(teacherInstruction);
            }
            else
            {
                teacherInstruction.UnPause();
                activeSounds.Add(teacherInstruction);
            }
        }

        private void StartExperience()
        {
            bool keepLecture = lecturePreview && teacherInstruction != null && teacherInstruction.isPlaying;
            ResetPlayback(keepLecture);
            PlaybackRevision++;
            DistractionIndex = 0;
            if (!keepLecture)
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

        private void PreviewLecture()
        {
            StopExperience();
            lecturePreview = true;
            PlaySound(teacherInstruction);
            if (teacherInstruction != null && teacherInstruction.clip != null)
                teacherInstruction.time = Mathf.Min(lecturePreviewStartSeconds, teacherInstruction.clip.length);
        }

        public string EventNameAt(int index) => distractions != null && index >= 0 && index < distractions.Length
            ? distractions[index].name : "";

        // Developer navigation deliberately bypasses waiting and lecture gates.
        // It restarts playback first so dialogue, ducking and moving props cannot leak.
        public bool DeveloperJumpToEvent(int index)
        {
            if ((!Application.isEditor && !Debug.isDebugBuild) || !session.IsRunning || index < 0 || index >= EventCount)
                return false;
            StartExperience();
            DistractionIndex = index;
            if (teacherInstruction != null && teacherInstruction.clip != null)
            {
                float time = Mathf.Min(Current.minimumLectureSeconds, teacherInstruction.clip.length);
                teacherInstruction.time = Mathf.Min(time, Mathf.Max(0, teacherInstruction.clip.length - .05f));
                LectureElapsed = time;
            }
            return TriggerCurrentDistraction();
        }

        public bool DeveloperSkipEvent()
        {
            if ((!Application.isEditor && !Debug.isDebugBuild) || !session.IsRunning)
                return false;
            if (DistractionIndex + 1 >= EventCount || Phase == ExperiencePhase.Recovery)
                session.CompleteClassroom();
            else
                return DeveloperJumpToEvent(DistractionIndex + 1);
            return true;
        }

        private void PauseExperience()
        {
            pausedSounds.Clear();
            // Track logical playback: the OS may already have suspended all audio.
            foreach (var source in activeSounds)
                if (source != null && source.isActiveAndEnabled)
                {
                    source.Pause();
                    pausedSounds.Add(source);
                }
            if (Current != null && Current.movingCar != null)
                Current.movingCar.Pause();
            cue.SetPaused(true);
        }

        private void ResumeExperience()
        {
            foreach (var source in pausedSounds)
                if (source != null && source.isActiveAndEnabled)
                    source.UnPause();
            pausedSounds.Clear();
            if (Current != null && Current.movingCar != null)
                Current.movingCar.Resume();
            cue.SetPaused(false);
        }

        private void StopExperience() => ResetPlayback(false);
        private void ResetPlayback(bool keepLecture)
        {
            foreach (var source in activeSounds)
                if (source != null && !(keepLecture && source == teacherInstruction))
                    source.Stop();
            activeSounds.Clear();
            if (keepLecture)
                activeSounds.Add(teacherInstruction);
            pausedSounds.Clear();
            if (teacherInstruction != null)
            {
                if (!keepLecture)
                    teacherInstruction.Stop();
                teacherInstruction.volume = lessonVolume;
            }
            if (innerVoice != null)
                innerVoice.Stop();
            if (distractions != null)
                foreach (var item in distractions)
                    if (item != null)
                    {
                        if (item.sound != null)
                        {
                            item.sound.Stop();
                            if (item.continuousAmbient)
                                item.sound.volume = item.ambientVolume;
                        }
                        if (item.movingCar != null)
                            item.movingCar.Stop();
                    }
            lectureSuspended = guidanceCancelled = humming = followUpStarted = false;
            stimulusElapsed = 0;
            lecturePreview = false;
            LectureElapsed = keepLecture ? teacherInstruction.time : 0;
            if (pull != null)
                pull.Cancel();
            if (cue != null)
                cue.Hide();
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
            if (Phase == ExperiencePhase.Pull)
                BeginContent();
        }

        private void FinishDistraction()
        {
            pull.Cancel();
            cue.Hide();
            HideThought();
            HideDialogue();
            StopSound(innerVoice);
            if (!Current.continuousAmbient)
                StopSound(Current.sound);
            if (Current.movingCar != null)
                Current.movingCar.Stop();
            if (teacherInstruction != null)
                teacherInstruction.volume = lessonVolume;
            SuspendLecture(false);
            if (Current.endFocusTarget != null && Current.endFocusSeconds > 0)
            {
                Enter(ExperiencePhase.ClosingBeat);
                return;
            }
            // Authored teacher-return events already provide this beat; avoid inserting it twice.
            var next = DistractionIndex + 1 < distractions.Length ? distractions[DistractionIndex + 1] : null;
            if (attentionCues != null && attentionCues.Profile.returnAfterDistraction && Current.returnToTeacher &&
                attentionCues.TeacherTarget != null && Current.target != attentionCues.TeacherTarget &&
                (next == null || next.target != attentionCues.TeacherTarget))
            {
                Enter(ExperiencePhase.ReturningToTeacher);
                return;
            }
            AdvanceDistraction();
        }

        private void AdvanceDistraction()
        {
            DistractionIndex++;
            if (Current != null)
                SuspendLecture(false);
            else
                StopSound(teacherInstruction);
            Enter(Current == null ? ExperiencePhase.Recovery : ExperiencePhase.Waiting);
        }

        private void HideThought()
        {
            if (innerThoughtPresentation != null)
                innerThoughtPresentation.Hide();
            else if (innerThoughtPanel != null)
                innerThoughtPanel.SetActive(false);
            if (cue != null)
                cue.BottomClearance = idleCueBottomClearance;
        }

        private void PlaySound(AudioSource source, AudioClip clip = null)
        {
            if (source == null)
                return;
            if (clip != null)
                source.clip = clip;
            if (source.clip == null)
                return;
            source.Play();
            activeSounds.Add(source);
        }

        private void StopSound(AudioSource source)
        {
            if (source == null)
                return;
            source.Stop();
            activeSounds.Remove(source);
        }

        private void Enter(ExperiencePhase phase)
        {
            Phase = phase;
            PhaseElapsed = 0;
        }
        private float TextDuration(string text) => Mathf.Max(minimumTextSeconds, (text?.Length ?? 0) / textCharactersPerSecond);
    }
}
