using System;
using System.Collections;
using UnityEngine;

namespace ClassroomPrototype
{
    // The story controls interaction, never the lifetime of headset tracking.
    public abstract class ClassroomViewController : MonoBehaviour
    {
        [SerializeField] protected ExperienceUIContent presentation;
        public abstract Camera ViewCamera
        {
            get;
        }
        public abstract string InputHint
        {
            get;
        }
        public virtual bool IsHeadTracked => false;
        public virtual bool IsAvailable => ViewCamera != null;
        public virtual bool AllowsScriptedRotation => !IsHeadTracked;
        public virtual string UnavailableReason => "View is unavailable.";
        public virtual IEnumerator InitializeView()
        {
            yield break;
        }
        public virtual void ShutdownView()
        {
        }
        public bool SessionInputEnabled
        {
            get; private set;
        }
        public event Action Recentered;

        public virtual string IntroductionInstructions => presentation == null ? string.Empty : IsHeadTracked
            ? presentation.vrIntroduction : presentation.desktopIntroduction;
        public virtual string EndInstructions => presentation == null ? string.Empty : IsHeadTracked
            ? presentation.vrEnd : presentation.desktopEnd;

        public void SetSessionInputEnabled(bool value)
        {
            SessionInputEnabled = value;
            OnSessionInputChanged(value);
        }

        // Starting/retrying must not silently reorient a tracked headset.
        public void ResetForSession()
        {
            if (!IsHeadTracked)
                Recenter();
        }

        public abstract void Recenter();
        // Move the seated rig between story locations; never assign a tracked head pose.
        public virtual void SetSeatAnchor(Transform anchor)
        {
        }
        // Desktop preview can show a camera move between story seats.
        public virtual void SetTransitionPose(Vector3 position, Quaternion rotation)
        {
        }
        protected void NotifyRecentered() => Recentered?.Invoke();
        protected virtual void OnSessionInputChanged(bool enabled)
        {
        }

        // Compatibility with old prototype tools. Attention may never rotate either view.
        public void AddGuidedYaw(float degrees)
        {
        }
        public void AddGuidedPitch(float degrees)
        {
        }

        public void SetOpeningPitch(float degrees)
        {
            if (AllowsScriptedRotation)
                ApplyOpeningPitch(degrees);
        }

        protected virtual void ApplyOpeningPitch(float degrees)
        {
        }
    }
}
