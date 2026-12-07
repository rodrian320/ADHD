using System;
using UnityEngine;

namespace ClassroomPrototype
{
    [DisallowMultipleComponent]
    public sealed class ClassroomOpeningSequence : MonoBehaviour
    {
        public enum OpeningPhase
        {
            Idle, Greeting, Cover, Reveal, BlackHold, LookUp
        }

        [SerializeField] private AudioSource teacherGreeting;
        [SerializeField] private CanvasGroup curtain;
        [SerializeField] private ClassroomViewController look;
        [SerializeField] private bool directFadeToLesson = true;
        [SerializeField, Min(0.05f)] private float coverSeconds = 0.35f;
        [SerializeField, Min(0.05f)] private float revealSeconds = 0.8f;
        [SerializeField, Min(0)] private float blackHoldSeconds = 0.3f;
        [SerializeField, Min(0.05f)] private float lookUpSeconds = 0.6f;
        [SerializeField, Range(0, 15)] private float initialDownwardPitch = 8f;

        private Action covered;
        private Action completed;
        private float elapsed;
        private bool ownsView;
        public bool IsPlaying
        {
            get; private set;
        }
        public bool IsPaused
        {
            get; private set;
        }
        public bool ViewRevealed
        {
            get; private set;
        }
        public OpeningPhase Phase
        {
            get; private set;
        }

        public float CardOpacity => Phase == OpeningPhase.Cover
            ? 1 - Mathf.SmoothStep(0, 1, elapsed / Mathf.Max(0.05f, coverSeconds))
            : Phase == OpeningPhase.BlackHold ? 0 : 1;

        public void PrepareIntroduction()
        {
            Cancel();
            // The full-screen curtain also hides the classroom outside the safe area.
            SetOpacity(1);
        }

        public void Play(Action onCovered, Action onCompleted)
        {
            Cancel();
            covered = onCovered;
            completed = onCompleted;
            IsPlaying = true;
            Phase = directFadeToLesson ? OpeningPhase.Cover : OpeningPhase.Greeting;
            if (look != null)
            {
                look.ResetForSession();
                ownsView = look.AllowsScriptedRotation;
            }
            SetOpacity(1);
            if (!directFadeToLesson && teacherGreeting != null)
                teacherGreeting.Play();
        }

        public void Pause()
        {
            if (!IsPlaying)
                return;
            IsPaused = true;
            if (teacherGreeting != null)
                teacherGreeting.Pause();
        }

        public void Resume()
        {
            if (!IsPlaying)
                return;
            IsPaused = false;
            if (teacherGreeting != null)
                teacherGreeting.UnPause();
        }

        public void Cancel()
        {
            if (ownsView)
                SetPitch(0);
            ownsView = false;
            IsPlaying = IsPaused = ViewRevealed = false;
            elapsed = 0;
            Phase = OpeningPhase.Idle;
            covered = completed = null;
            if (teacherGreeting != null)
                teacherGreeting.Stop();
            SetOpacity(0);
        }

        private void Update()
        {
            if (!IsPlaying || IsPaused)
                return;
            // Avoid a large camera jump if the Editor or device stalls for a frame.
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            switch (Phase)
            {
                case OpeningPhase.Greeting:
                    float length = teacherGreeting != null && teacherGreeting.clip != null ? teacherGreeting.clip.length : 0;
                    if (elapsed >= length)
                        Enter(OpeningPhase.Cover);
                    break;
                case OpeningPhase.Cover:
                    if (directFadeToLesson)
                        SetOpacity(CardOpacity);
                    if (elapsed >= coverSeconds)
                    {
                        if (directFadeToLesson)
                        {
                            SetOpacity(0);
                            ViewRevealed = true;
                            ownsView = false;
                            IsPlaying = false;
                            Phase = OpeningPhase.Idle;
                            Action revealCallback = covered;
                            Action startCallback = completed;
                            covered = completed = null;
                            revealCallback?.Invoke();
                            startCallback?.Invoke();
                        }
                        else
                            Enter(OpeningPhase.BlackHold);
                    }
                    break;
                case OpeningPhase.BlackHold:
                    if (elapsed >= blackHoldSeconds)
                    {
                        ViewRevealed = true;
                        covered?.Invoke();
                        SetPitch(initialDownwardPitch);
                        Enter(OpeningPhase.Reveal);
                    }
                    break;
                case OpeningPhase.Reveal:
                    SetOpacity(1 - Mathf.SmoothStep(0, 1, elapsed / Mathf.Max(0.05f, revealSeconds)));
                    if (elapsed >= revealSeconds)
                    {
                        SetOpacity(0);
                        Enter(OpeningPhase.LookUp);
                    }
                    break;
                case OpeningPhase.LookUp:
                    SetPitch(Mathf.Lerp(initialDownwardPitch, 0,
                        Mathf.SmoothStep(0, 1, elapsed / Mathf.Max(0.05f, lookUpSeconds))));
                    if (elapsed >= lookUpSeconds)
                    {
                        SetPitch(0);
                        ownsView = false;
                        IsPlaying = false;
                        Phase = OpeningPhase.Idle;
                        Action callback = completed;
                        covered = completed = null;
                        callback?.Invoke();
                    }
                    break;
            }
        }

        private void Enter(OpeningPhase phase)
        {
            Phase = phase;
            elapsed = 0;
        }

        private void SetOpacity(float opacity)
        {
            if (curtain != null)
                curtain.alpha = Mathf.Clamp01(opacity);
        }

        private void SetPitch(float pitch)
        {
            if (look != null)
                look.SetOpeningPitch(pitch);
        }

        private void OnDisable() => Cancel();
    }
}
