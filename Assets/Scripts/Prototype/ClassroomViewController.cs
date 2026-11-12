using System;
using System.Collections;
using UnityEngine;

namespace ClassroomPrototype
{
    // The story controls interaction, never the lifetime of headset tracking.
    public abstract class ClassroomViewController : MonoBehaviour
    {
        public abstract Camera ViewCamera { get; }
        public abstract string InputHint { get; }
        public virtual bool IsHeadTracked => false;
        public virtual bool IsAvailable => ViewCamera != null;
        public virtual bool AllowsScriptedRotation => !IsHeadTracked;
        public virtual string UnavailableReason => "View is unavailable.";
        public virtual IEnumerator InitializeView() { yield break; }
        public virtual void ShutdownView() { }
        public bool SessionInputEnabled { get; private set; }
        public event Action Recentered;

        public virtual string IntroductionInstructions => IsHeadTracked
            ? "Look around by moving your head. Use your controller to select Begin."
            : "Hold the left mouse button and drag to look around.\nPress Esc to pause.";
        public virtual string EndInstructions => IsHeadTracked
            ? "Thank you.\nYou can take off your headset now."
            : "Thank you.\nYou can restart or close the experience.";

        public void SetSessionInputEnabled(bool value)
        {
            SessionInputEnabled = value;
            OnSessionInputChanged(value);
        }

        // Starting/retrying must not silently reorient a tracked headset.
        public void ResetForSession()
        {
            if (!IsHeadTracked) Recenter();
        }

        public abstract void Recenter();
        protected void NotifyRecentered() => Recentered?.Invoke();
        protected virtual void OnSessionInputChanged(bool enabled) { }

        public void AddGuidedYaw(float degrees)
        {
            if (AllowsScriptedRotation) ApplyGuidedYaw(degrees);
        }

        public void AddGuidedPitch(float degrees)
        {
            if (AllowsScriptedRotation) ApplyGuidedPitch(degrees);
        }

        public void SetOpeningPitch(float degrees)
        {
            if (AllowsScriptedRotation) ApplyOpeningPitch(degrees);
        }

        protected virtual void ApplyGuidedYaw(float degrees) { }
        protected virtual void ApplyGuidedPitch(float degrees) { }
        protected virtual void ApplyOpeningPitch(float degrees) { }
    }
}
