using TMPro;
using UnityEngine;

namespace ClassroomPrototype
{
    [DefaultExecutionOrder(200), DisallowMultipleComponent]
    public sealed class HomeworkLessonPlayer : MonoBehaviour
    {
        [SerializeField] private HomeworkScenarioController scenario;
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ExperienceFlowController flow;
        [SerializeField] private ExperienceComfortController comfort;
        [SerializeField] private ExperienceModeController view;
        [SerializeField] private HomeworkLessonDefinition content;
        [SerializeField] private TMP_Text board, notes, phone, clock;
        [SerializeField] private TMP_Text lessonSubtitle, foregroundSubtitle, foregroundSpeaker;
        [SerializeField] private GameObject lessonCaption, foregroundCaption;
        [SerializeField] private AudioSource courseAudio, foregroundAudio, effectAudio;
        [SerializeField] private Transform[] targets;
        [SerializeField] private LineRenderer cueRing;
        [SerializeField] private AttentionPullController attentionPull;
        [SerializeField] private DistractionCueGraphic desktopCue;
        [SerializeField] private Transform lessonTarget;
        [SerializeField] private float cueSeconds = .8f, pullSeconds = 2.5f, pullSpeed = 120, pullAngle = 180;
        private bool pullStarted;
        private float returnStarted = -1;
        public bool IsLessonActive => scenario.IsSelected && scenario.IsInBedroom && flow.Stage == ExperienceFlowController.FlowStage.HomeworkRoom;
        public bool IsPresenting => IsLessonActive && session.CanInteractWithFlow;
        public Transform GuidanceTarget => currentEvent != null ? Target(currentEvent.target) : returnStarted >= 0 ? lessonTarget : null;
        public int GuidanceEvent => eventIndex * 2 + (returnStarted >= 0 ? 1 : 0);
        public int GuidanceRevision
        {
            get; private set;
        }
        [SerializeField] private UnityEngine.UI.Button previewReturn;
        [SerializeField] private SubtitleTypewriter courseTypewriter = new SubtitleTypewriter();
        [SerializeField] private SubtitleTypewriter foregroundTypewriter = new SubtitleTypewriter();
        private bool running, audioPaused;
        private bool foregroundStarted;
        private HomeworkLessonScreen lessonScreen;
        private float clockAnchorSeconds;
        private float developerSeek = -1;
        public int EventIndex => eventIndex;
        public bool DeveloperJumpToEvent(int index)
        {
            if (!DeveloperFlowPanel.IsAvailable || !scenario.IsSelected || !session.IsViewReady || session.IsTransitioning || index < 0 || index >= content.events.Length)
                return false;
            if (!flow.DeveloperGoTo(ExperienceFlowController.FlowStage.HomeworkRoom))
                return false;
            developerSeek = content.events[index].at;
            return true;
        }
        private int courseIndex = -1, eventIndex = -1;
        private HomeworkStoryCue currentEvent;
        public float Elapsed
        {
            get; private set;
        }
        public bool Finished
        {
            get; private set;
        }
        public string CurrentCourseId => courseIndex >= 0 ? content.course[courseIndex].id : null;
        public string CurrentEventId => currentEvent != null ? currentEvent.id : null;
        public float CourseGain => courseAudio.volume;
        public HomeworkLessonDefinition Content => content;

        private void OnEnable()
        {
            if (lessonScreen == null && board != null)
                lessonScreen = new HomeworkLessonScreen(board);
            session.FlowStepExited += Stop;
            session.SessionEnded += Stop;
            flow.StageChanged += OnStageChanged;
            previewReturn.gameObject.SetActive(false);
            ResetPresentation();
        }
        private void OnDisable()
        {
            if (session != null)
            {
                session.FlowStepExited -= Stop;
                session.SessionEnded -= Stop;
            }
            if (flow != null)
                flow.StageChanged -= OnStageChanged;
            Stop();
        }
        private void Update()
        {
            bool eligible = scenario.IsSelected && scenario.IsInBedroom && flow.Stage == ExperienceFlowController.FlowStage.HomeworkRoom;
            if (!eligible)
            {
                if (running)
                    Stop();
                return;
            }
            if (!running)
            {
                if (!content.Validate(out string error))
                {
                    Debug.LogError(error, this);
                    enabled = false;
                    return;
                }
                ResetPresentation();
                running = true;
            }
            bool paused = !session.CanInteractWithFlow;
            PauseAudio(paused);
            if (desktopCue != null)
                desktopCue.SetPaused(paused || view.IsHeadTracked);
            if (paused)
            {
                UpdateLessonScreen(true);
                return;
            }
            if (developerSeek >= 0)
            {
                Elapsed = developerSeek;
                developerSeek = -1;
            }
            Elapsed += Time.unscaledDeltaTime;
            UpdateClock();
            foregroundAudio.volume = comfort.AudioGain(ExperienceAudioKind.Dialogue);
            effectAudio.volume = comfort.AudioGain(ExperienceAudioKind.Effect) * .65f;
            while (courseIndex + 1 < content.course.Length && Elapsed >= content.course[courseIndex + 1].at)
            {
                var cue = content.course[++courseIndex];
                board.text = cue.board;
                if (!string.IsNullOrEmpty(cue.notes))
                    notes.text = cue.notes;
                lessonSubtitle.text = cue.text;
                lessonCaption.SetActive(true);
                Play(courseAudio, cue.voice, Elapsed - cue.at);
            }
            while (eventIndex + 1 < content.events.Length && Elapsed >= content.events[eventIndex + 1].at)
                BeginEvent(content.events[++eventIndex]);
            if (currentEvent != null && Elapsed >= currentEvent.at + currentEvent.duration)
            {
                bool returning = Target(currentEvent.target) != null;
                currentEvent = null;
                foregroundCaption.SetActive(false);
                cueRing.enabled = false;
                BeginGuidance(returning ? lessonTarget : null);
                returnStarted = returning ? Elapsed : -1;
            }
            if (courseIndex >= 0)
            {
                var cue = content.course[courseIndex];
                courseTypewriter.Apply(lessonSubtitle, Elapsed - cue.at, cue.duration);
                lessonCaption.SetActive(Elapsed < cue.at + cue.duration);
            }
            UpdateLessonScreen(false);
            if (currentEvent != null)
            {
                float age = Elapsed - currentEvent.at - currentEvent.voiceDelay;
                if (!foregroundStarted && age >= 0)
                {
                    foregroundStarted = true;
                    Play(foregroundAudio, currentEvent.voice, age);
                    foregroundCaption.SetActive(true);
                }
                foregroundTypewriter.Apply(foregroundSubtitle, Mathf.Max(0, age), currentEvent.duration - currentEvent.voiceDelay);
            }
            UpdateGuidance();
            float speechGain = comfort.AudioGain(ExperienceAudioKind.Dialogue);
            courseAudio.volume = Mathf.MoveTowards(courseAudio.volume, speechGain * (currentEvent == null ? .85f : .14f), Time.unscaledDeltaTime * 4);
            foregroundAudio.volume = speechGain;
            effectAudio.volume = comfort.AudioGain(ExperienceAudioKind.Effect) * .65f;
            if (Elapsed >= content.duration)
            {
                Finished = true;
                flow.Advance();
            }
        }
        private void BeginEvent(HomeworkStoryCue cue)
        {
            currentEvent = cue;
            returnStarted = -1;
            BeginGuidance(Target(cue.target));
            foregroundSpeaker.text = cue.speaker;
            foregroundSubtitle.text = cue.text;
            foregroundSubtitle.fontStyle = cue.thought ? FontStyles.Italic : FontStyles.Normal;
            foregroundStarted = false;
            foregroundCaption.SetActive(false);
            if (cue.action == HomeworkCueAction.PhoneMessage)
                phone.text = "GROUP CHAT\n\nNew message";
            else if (cue.action == HomeworkCueAction.PhoneIdle)
                phone.text = "8:00\n\nMessages";
            var target = Target(cue.target);
            foregroundAudio.spatialBlend = cue.target == HomeworkCueTarget.Door && !cue.thought && cue.speaker == "MOM" ? 1 : 0;
            if (target != null)
            {
                foregroundAudio.transform.position = target.position;
                effectAudio.transform.position = target.position;
            }
            foregroundAudio.Stop();
            Play(effectAudio, cue.effect, Elapsed - cue.at);
        }
        private Transform Target(HomeworkCueTarget target)
        {
            int index = (int)target - 1;
            return index >= 0 && index < targets.Length ? targets[index] : null;
        }
        private void UpdateClock()
        {
            // Compress forty story minutes continuously, then keep ticking while
            // Aaron notices 8:40. Never assign a new time at the cue boundary.
            float seconds = 2400f * Mathf.Min(Elapsed / clockAnchorSeconds, 1f) + Mathf.Max(0, Elapsed - clockAnchorSeconds);
            int minute = 20 * 60 + Mathf.FloorToInt(seconds / 60f);
            int hour = (minute / 60) % 12;
            clock.text = $"{(hour == 0 ? 12 : hour)}:{minute % 60:00} PM";
        }
        private void OnStageChanged(ExperienceFlowController.FlowStage stage)
        {
            if (scenario.IsSelected && stage == ExperienceFlowController.FlowStage.ClassroomMemory)
                ResetPresentation();
        }
        private void BeginGuidance(Transform target)
        {
            attentionPull.Cancel();
            pullStarted = false;
            desktopCue.Hide();
            cueRing.enabled = false;
            if (target != null && !view.IsHeadTracked)
                desktopCue.Show(target);
        }
        private void UpdateGuidance()
        {
            float age = currentEvent != null ? Elapsed - currentEvent.at : returnStarted >= 0 ? Elapsed - returnStarted : 0;
            if (GuidanceTarget != null && !view.IsHeadTracked && !pullStarted && age >= cueSeconds)
            {
                attentionPull.Begin(GuidanceTarget, pullSeconds, pullSpeed, pullAngle, true);
                pullStarted = true;
            }
            if (view.IsHeadTracked || (pullStarted && !attentionPull.IsPulling))
                desktopCue.Hide();
            if (returnStarted >= 0 && age >= cueSeconds + attentionPull.DurationFor(pullSeconds) + .5f)
            {
                returnStarted = -1;
                attentionPull.Cancel();
                desktopCue.Hide();
            }
        }
        private static void Play(AudioSource source, AudioClip clip, float offset)
        {
            source.Stop();
            source.clip = clip;
            if (clip == null || offset >= clip.length)
                return;
            source.time = Mathf.Max(0, offset);
            source.Play();
        }
        private void UpdateLessonScreen(bool paused)
        {
            if (lessonScreen == null || content.course.Length == 0)
                return;
            var first = content.course[0];
            var last = content.course[content.course.Length - 1];
            lessonScreen.Present(courseIndex >= 0 ? content.course[courseIndex] : null,
                courseIndex >= 0 ? Elapsed - content.course[courseIndex].at : 0,
                Elapsed - first.at, last.at + last.duration - first.at, paused);
        }
        private void PauseAudio(bool pause)
        {
            if (pause == audioPaused)
                return;
            audioPaused = pause;
            foreach (var source in new[] { courseAudio, foregroundAudio, effectAudio })
                if (pause)
                    source.Pause();
                else
                    source.UnPause();
        }
        private void ResetPresentation()
        {
            Elapsed = 0;
            Finished = false;
            courseIndex = eventIndex = -1;
            currentEvent = null;
            clockAnchorSeconds = content.duration;
            foreach (var cue in content.events)
                if (cue.action == HomeworkCueAction.ClockJump)
                {
                    clockAnchorSeconds = Mathf.Max(.01f, cue.at);
                    break;
                }
            GuidanceRevision++;
            returnStarted = -1;
            pullStarted = false;
            board.text = "ALGEBRA\n\nTwo-step equations";
            UpdateLessonScreen(false);
            notes.text = "MATH NOTES\n\n____________\n\n____________";
            phone.text = "8:00\n\nMessages";
            clock.text = "8:00 PM";
            lessonCaption.SetActive(false);
            foregroundCaption.SetActive(false);
            cueRing.enabled = false;
        }
        private void Stop()
        {
            developerSeek = -1;
            if (running)
            {
                if (attentionPull != null)
                    attentionPull.Cancel();
                if (desktopCue != null)
                    desktopCue.Hide();
            }
            returnStarted = -1;
            currentEvent = null;
            running = audioPaused = false;
            foreach (var source in new[] { courseAudio, foregroundAudio, effectAudio })
                if (source != null)
                    source.Stop();
            if (lessonCaption != null)
                lessonCaption.SetActive(false);
            if (foregroundCaption != null)
                foregroundCaption.SetActive(false);
            if (cueRing != null)
                cueRing.enabled = false;
        }
    }
}
