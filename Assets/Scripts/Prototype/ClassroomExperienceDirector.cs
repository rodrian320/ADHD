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
    public sealed class AttentionDistraction
    {
        public string name = "Classmates talking";
        public Transform target;
        public AudioSource sound;
        [TextArea(2, 3)] public string innerThought;
        [Tooltip("Optional sentence start times in seconds from voice playback. Start at 0, in increasing order, one value per sentence. Leave empty for estimated timings.")]
        public float[] innerThoughtSentenceStarts = Array.Empty<float>();
        public PassingCarStimulus movingCar;
        [Min(0)] public float delayBeforeCue = 8f;
        [Min(0)] public float cueSeconds = 1.2f;
        [Min(0.1f)] public float pullSeconds = 4f;
        [Min(0)] public float lingerSeconds = 3.2f;
        [Range(1, 45)] public float maximumDegreesPerSecond = 24f;
        [Range(0, 90)] public float maximumPullAngle = 55f;
    }

    [DisallowMultipleComponent]
    public sealed class ClassroomExperienceDirector : MonoBehaviour
    {
        public enum ExperiencePhase { Idle, Waiting, Cue, Pull, Linger, Recovery }

        [SerializeField] private PrototypeSession session;
        [SerializeField] private PhoneLookController look;
        [SerializeField] private AttentionPullController pull;
        [SerializeField] private DistractionCueGraphic cue;
        [SerializeField] private AudioSource teacherInstruction;
        [SerializeField] private GameObject innerThoughtPanel;
        [SerializeField] private TMP_Text innerThoughtText;
        [SerializeField] private InnerThoughtPresentation innerThoughtPresentation;
        [SerializeField] private AttentionDistraction[] distractions;
        [SerializeField, Min(0)] private float recoverySeconds = 10f;
        private readonly List<AudioSource> pausedSounds = new List<AudioSource>();

        public ExperiencePhase Phase { get; private set; }
        public float PhaseElapsed { get; private set; }
        public int DistractionIndex { get; private set; }

        private AttentionDistraction Current => distractions != null && DistractionIndex < distractions.Length
            ? distractions[DistractionIndex] : null;

        private void OnEnable()
        {
            if (session == null || look == null || pull == null || cue == null)
            {
                Debug.LogError("The classroom experience is missing its scene references.", this);
                enabled = false;
                return;
            }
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
            if (look != null)
                look.Recentered -= CancelCurrentDistraction;
            StopExperience();
        }

        private void Update()
        {
            if (!session.IsRunning)
                return;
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
                    else if (PhaseElapsed >= Current.delayBeforeCue)
                        TriggerCurrentDistraction();
                    break;
                case ExperiencePhase.Cue:
                    if (PhaseElapsed >= Current.cueSeconds)
                    {
                        pull.Begin(Current.target, Current.pullSeconds, Current.maximumDegreesPerSecond, Current.maximumPullAngle);
                        Enter(ExperiencePhase.Pull);
                    }
                    break;
                case ExperiencePhase.Pull:
                    if (!pull.IsPulling)
                        Enter(ExperiencePhase.Linger);
                    break;
                case ExperiencePhase.Linger:
                    if (PhaseElapsed >= Current.lingerSeconds)
                        FinishDistraction();
                    break;
                case ExperiencePhase.Recovery:
                    if (PhaseElapsed >= recoverySeconds)
                        session.EndSession();
                    break;
            }
        }

        public bool TriggerCurrentDistraction()
        {
            if (!session.IsRunning || Phase != ExperiencePhase.Waiting || Current == null)
                return false;
            if (Current.target == null)
            {
                FinishDistraction();
                return false;
            }
            cue.Show(Current.target);
            if (Current.movingCar != null)
                Current.movingCar.Play();
            if (Current.sound != null)
                Current.sound.Play();
            ShowInnerThought(Current);
            Enter(ExperiencePhase.Cue);
            return true;
        }

        private void StartExperience()
        {
            StopExperience();
            DistractionIndex = 0;
            if (teacherInstruction != null)
                teacherInstruction.Play();
            Enter(ExperiencePhase.Waiting);
        }

        private void PauseExperience()
        {
            pausedSounds.Clear();
            PauseSound(teacherInstruction);
            if (distractions != null)
                foreach (AttentionDistraction distraction in distractions)
                {
                    if (distraction == null)
                        continue;
                    PauseSound(distraction.sound);
                    if (distraction.movingCar != null)
                        distraction.movingCar.Pause();
                }
            cue.SetPaused(true);
        }

        private void ResumeExperience()
        {
            foreach (AudioSource source in pausedSounds)
                if (source != null && source.isActiveAndEnabled)
                    source.UnPause();
            pausedSounds.Clear();
            if (distractions != null)
                foreach (AttentionDistraction distraction in distractions)
                    if (distraction != null && distraction.movingCar != null)
                        distraction.movingCar.Resume();
            cue.SetPaused(false);
        }

        private void StopExperience()
        {
            pausedSounds.Clear();
            if (teacherInstruction != null)
                teacherInstruction.Stop();
            if (distractions != null)
                foreach (AttentionDistraction distraction in distractions)
                {
                    if (distraction == null)
                        continue;
                    if (distraction.sound != null)
                        distraction.sound.Stop();
                    if (distraction.movingCar != null)
                        distraction.movingCar.Stop();
                }
            if (pull != null)
                pull.Cancel();
            if (cue != null)
                cue.Hide();
            ShowInnerThought(null);
            Enter(ExperiencePhase.Idle);
        }

        private void CancelCurrentDistraction()
        {
            if (Phase == ExperiencePhase.Cue || Phase == ExperiencePhase.Pull || Phase == ExperiencePhase.Linger)
                FinishDistraction();
        }

        private void FinishDistraction()
        {
            pull.Cancel();
            cue.Hide();
            ShowInnerThought(null);
            if (Current != null && Current.sound != null)
                Current.sound.Stop();
            if (Current != null && Current.movingCar != null)
                Current.movingCar.Stop();
            DistractionIndex++;
            Enter(Current == null ? ExperiencePhase.Recovery : ExperiencePhase.Waiting);
        }

        private void Enter(ExperiencePhase phase)
        {
            Phase = phase;
            PhaseElapsed = 0;
        }

        private void PauseSound(AudioSource source)
        {
            if (source == null || !source.isActiveAndEnabled || pausedSounds.Contains(source))
                return;
            // Pause active sources even if the OS has already suspended the audio device.
            source.Pause();
            pausedSounds.Add(source);
        }

        private void ShowInnerThought(AttentionDistraction distraction)
        {
            string thought = distraction != null ? distraction.innerThought : null;
            bool visible = !string.IsNullOrWhiteSpace(thought) && innerThoughtPanel != null && innerThoughtText != null;
            if (innerThoughtPresentation != null)
            {
                if (visible)
                    innerThoughtPresentation.Show(thought, distraction.sound, distraction.innerThoughtSentenceStarts,
                        distraction.cueSeconds + distraction.pullSeconds + distraction.lingerSeconds);
                else
                    innerThoughtPresentation.Hide();
            }
            else
            {
                if (innerThoughtText != null)
                    innerThoughtText.text = thought ?? string.Empty;
                if (innerThoughtPanel != null)
                    innerThoughtPanel.SetActive(visible);
            }
            if (cue != null)
                cue.BottomClearance = visible ? (innerThoughtPresentation != null ? 330f : 290f) : 120f;
        }
    }
}
