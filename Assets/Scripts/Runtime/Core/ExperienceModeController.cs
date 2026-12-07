using System;
using System.Collections;
using UnityEngine;

namespace ClassroomPrototype
{
    [DefaultExecutionOrder(-1000), DisallowMultipleComponent]
    public sealed class ExperienceModeController : ClassroomViewController
    {
        public enum ExperienceMode
        {
            Desktop, VR
        }
        [Tooltip("Select before entering Play mode. VR falls back to Desktop when its provider is unavailable.")]
        [SerializeField] private ExperienceMode requestedMode = ExperienceMode.Desktop;
        [SerializeField] private DesktopLookController desktopView;
        [Tooltip("Headset provider. XR starts only when VR is selected before Play.")]
        [SerializeField] private ClassroomViewController vrView;
        private ClassroomViewController activeView;
        private int previousFrameRate;

        public ExperienceMode RequestedMode => requestedMode;
        public ExperienceMode ActiveMode
        {
            get; private set;
        }
        public string FallbackReason
        {
            get; private set;
        }
        public bool IsReady
        {
            get; private set;
        }
        public event Action Ready;
        public Transform SeatAnchor
        {
            get; private set;
        }
        public override Camera ViewCamera => activeView != null ? activeView.ViewCamera : desktopView != null ? desktopView.ViewCamera : null;
        public override bool IsAvailable => activeView != null && activeView.IsAvailable;
        public override bool IsHeadTracked => activeView != null && activeView.IsHeadTracked;
        public override bool AllowsScriptedRotation => activeView != null && activeView.AllowsScriptedRotation;
        public override string InputHint => !IsReady ? presentation != null ? presentation.connectingHint : string.Empty : activeView != null ? activeView.InputHint : string.Empty;
        public override string IntroductionInstructions => activeView != null ? activeView.IntroductionInstructions : base.IntroductionInstructions;
        public override string EndInstructions => activeView != null ? activeView.EndInstructions : base.EndInstructions;

        private void OnEnable()
        {
            previousFrameRate = Application.targetFrameRate;
            IsReady = false;
            if (requestedMode == ExperienceMode.VR && vrView != null && vrView != this && !(vrView is ExperienceModeController))
                StartCoroutine(InitializeVR());
            else
                SelectView();
        }

        private IEnumerator InitializeVR()
        {
            // XR initialization must happen after graphics initialization, not in Awake.
            yield return null;
            yield return vrView.InitializeView();
            SelectView();
        }

        private void SelectView()
        {
            bool vrReady = vrView != null && vrView != this && !(vrView is ExperienceModeController) &&
                vrView.IsHeadTracked && vrView.IsAvailable &&
                (desktopView == null || vrView.ViewCamera != desktopView.ViewCamera);
            ActiveMode = requestedMode == ExperienceMode.VR && vrReady ? ExperienceMode.VR : ExperienceMode.Desktop;
            FallbackReason = requestedMode == ExperienceMode.VR && !vrReady
                ? "Running Desktop preview. " + (vrView != null ? vrView.UnavailableReason : "No VR view is configured.") : "";
            activeView = ActiveMode == ExperienceMode.VR ? vrView : desktopView;
            if (vrView != null && vrView != this && vrView != activeView && !(vrView is ExperienceModeController))
                SetViewActive(vrView, false);
            if (desktopView != null && desktopView != activeView)
                SetViewActive(desktopView, false);
            if (activeView != null)
            {
                SetViewActive(activeView, true);
                activeView.Recentered += NotifyRecentered;
                activeView.SetSessionInputEnabled(SessionInputEnabled);
                if (SeatAnchor != null)
                    activeView.SetSeatAnchor(SeatAnchor);
            }
            else
                Debug.LogError("Desktop preview is missing its view controller.", this);
            Application.targetFrameRate = IsHeadTracked ? -1 : 60;
            if (ActiveMode != ExperienceMode.VR && vrView != null && vrView != this && !(vrView is ExperienceModeController))
                vrView.ShutdownView();
            IsReady = true;
            if (!string.IsNullOrEmpty(FallbackReason))
                Debug.LogWarning(FallbackReason, this);
            Ready?.Invoke();
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (activeView != null)
                activeView.Recentered -= NotifyRecentered;
            if (vrView != null && vrView != this && !(vrView is ExperienceModeController))
                vrView.ShutdownView();
            IsReady = false;
            Application.targetFrameRate = previousFrameRate;
        }

        private static void SetViewActive(ClassroomViewController view, bool value)
        {
            view.enabled = value;
            Camera camera = view.ViewCamera;
            if (camera == null)
                return;
            camera.enabled = value;
            var listener = camera.GetComponent<AudioListener>();
            if (listener != null)
                listener.enabled = value;
        }

        protected override void OnSessionInputChanged(bool enabled)
        {
            // Never toggle a camera, rig, or tracking component when the story pauses.
            if (activeView != null)
                activeView.SetSessionInputEnabled(enabled);
        }

        public override void Recenter()
        {
            if (activeView != null)
                activeView.Recenter();
        }
        public override void SetSeatAnchor(Transform anchor)
        {
            SeatAnchor = anchor;
            if (activeView != null)
                activeView.SetSeatAnchor(anchor);
        }
        public override void SetTransitionPose(Vector3 position, Quaternion rotation)
        {
            if (!IsHeadTracked && activeView != null)
                activeView.SetTransitionPose(position, rotation);
        }
        protected override void ApplyOpeningPitch(float degrees) => activeView.SetOpeningPitch(degrees);
    }
}
