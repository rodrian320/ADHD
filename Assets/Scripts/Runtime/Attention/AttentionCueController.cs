using UnityEngine;

namespace ClassroomPrototype
{
    [DefaultExecutionOrder(150), DisallowMultipleComponent]
    public sealed class AttentionCueController : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ClassroomViewController view;
        [SerializeField] private ClassroomExperienceDirector director;
        [SerializeField] private HomeworkLessonPlayer homework;
        public bool IsPresenting => session.IsRunning || (homework != null && homework.IsPresenting);
        public Transform SourceTarget => homework != null && homework.IsLessonActive ? homework.GuidanceTarget : director.GuidanceTarget;
        public int SourceEvent => homework != null && homework.IsLessonActive ? homework.GuidanceEvent : director.DistractionIndex;
        public int SourceRevision => homework != null && homework.IsLessonActive ? homework.GuidanceRevision : director.PlaybackRevision;
        [SerializeField] private AttentionCueProfile profile;
        [SerializeField] private Transform teacherTarget;
        [SerializeField] private GameObject returnPrompt;
        [SerializeField] private TMPro.TMP_Text returnPromptText;
        private Transform target;
        private int revision = -1, eventIndex = -1;
        private float elapsed, dwell;
        public bool Acquired
        {
            get; private set;
        }
        public float VisualStrength
        {
            get; private set;
        }
        public int Level
        {
            get; private set;
        }
        public float Elapsed => elapsed;
        public AttentionCueProfile Profile => profile;
        public Transform Target => target;
        public Transform TeacherTarget => teacherTarget;
        public float LocalVisualStrength
        {
            get; private set;
        }
        public float PeripheralStrength => profile.peripheralCuesEnabled && Level == 3
            ? LocalVisualStrength * profile.peripheralStrengthScale : 0;
        private void Update()
        {
            if (!IsPresenting)
            {
                returnPrompt.SetActive(false);
                VisualStrength = 0;
                if (!session.IsPaused)
                {
                    target = null;
                    elapsed = dwell = 0;
                    Level = 0;
                    Acquired = false;
                    LocalVisualStrength = 0;
                }
                return;
            }
            var next = SourceTarget;
            if (next != target || revision != SourceRevision || eventIndex != SourceEvent)
            {
                target = next;
                revision = SourceRevision;
                eventIndex = SourceEvent;
                elapsed = dwell = 0;
                Acquired = false;
                LocalVisualStrength = 0;
            }
            if (target == null)
            {
                Level = 0;
                VisualStrength = LocalVisualStrength = 0;
                returnPrompt.SetActive(false);
                return;
            }
            float delta = Mathf.Min(Time.unscaledDeltaTime, .05f);
            elapsed += delta;
            float angle = Vector3.Angle(view.ViewCamera.transform.forward, target.position - view.ViewCamera.transform.position);
            dwell = angle <= profile.acquiredAngle ? dwell + delta : 0;
            Acquired |= dwell >= profile.acquiredSeconds;
            Level = Acquired ? 0 : elapsed >= profile.strongerDelay ? 3 : elapsed >= profile.visualDelay ? 2 : 1;
            if (director.Phase == ClassroomExperienceDirector.ExperiencePhase.ClosingBeat)
                Level = Mathf.Min(Level, 2);
            VisualStrength = Level == 3 ? profile.strongVisualStrength : Level == 2 ? profile.subtleVisualStrength : 0;
            if (director.UsesDesktopAttention)
                VisualStrength = LocalVisualStrength = 0;
            LocalVisualStrength = Mathf.MoveTowards(LocalVisualStrength, VisualStrength, delta / Mathf.Max(.05f, profile.fadeSeconds));
            bool returning = target == teacherTarget && !Acquired && elapsed >= profile.returnPromptDelay;
            returnPromptText.text = profile.returnPrompt;
            returnPrompt.SetActive(returning);
        }
        public float GainFor(AudioSource source, bool reducedAudio = false)
        {
            if (director.IsTeacherLecture(source))
            {
                float gain = director.IsThoughtPlaying ? profile.teacherGainWithThought
                    : target != null ? profile.teacherGainWithDistraction : 1;
                if (reducedAudio && director.IsBackgroundLecture(source))
                    gain *= profile.reducedBackgroundSpeechGain;
                return Mathf.Clamp01(Mathf.Max(profile.minimumTeacherGain, gain));
            }
            if (director.IsInnerVoice(source))
                return profile.thoughtVoiceGain;
            if (!session.IsRunning || source != director.CurrentStimulusSound || target == null)
                return 1;
            float cueGain = Acquired ? (director.IsStimulusSpeech ? profile.noticedSpeechAudioGain : profile.noticedAudioGain)
                : Level == 3 ? profile.strongerAudioGain : profile.naturalAudioGain;
            // Before acquisition, narration must not undo the cue's gradual escalation.
            if (Acquired && director.IsThoughtPlaying && !director.IsStimulusSpeech)
                cueGain *= director.ThoughtSoundGain;
            if (reducedAudio && director.IsStimulusSpeech)
                cueGain *= profile.reducedBackgroundSpeechGain;
            return Mathf.Clamp01(cueGain) * profile.maximumStimulusGain;
        }
        public float SpeechCutoffFor(AudioSource source)
        {
            bool attending = source != director.CurrentStimulusSound || !director.IsStimulusSpeech || Acquired;
            return attending ? profile.attendedSpeechCutoff : profile.unattendedSpeechCutoff;
        }
        private void OnDisable()
        {
            target = null;
            elapsed = dwell = 0;
            Level = 0;
            Acquired = false;
            VisualStrength = LocalVisualStrength = 0;
            if (returnPrompt != null)
                returnPrompt.SetActive(false);
        }
    }
}
