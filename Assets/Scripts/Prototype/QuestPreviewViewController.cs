using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using CommonUsages = UnityEngine.XR.CommonUsages;

namespace ClassroomPrototype
{
    public sealed class QuestPreviewViewController : ClassroomViewController
    {
        [SerializeField] private XROrigin origin;
        [SerializeField] private Camera headsetCamera;
        [SerializeField] private Transform seatAnchor;
        [SerializeField] private PrototypeSession session;
        [SerializeField, Min(1)] private float connectionTimeout = 12;
        [SerializeField] private bool allowForcedAttentionRotation;
        private readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();
        private XRManagerSettings manager;
        private bool ownsLoader, ready;
        private float trackingLostSeconds;
        private string status = "Connect Quest Link before selecting VR and pressing Play.";

        public override Camera ViewCamera => headsetCamera;
        public override bool IsHeadTracked => true;
        public override bool AllowsScriptedRotation => allowForcedAttentionRotation && ready;
        public override bool IsAvailable => ready && headsetCamera != null;
        public override string UnavailableReason => status;
        public override string InputHint => "Point and press trigger to select. B / Y: pause. R: calibrate seat.";
        public override string IntroductionInstructions => "Sit comfortably and look around by moving your head.\nPoint either controller at Begin and press the trigger.\nPress B or Y to pause.";

        public override IEnumerator InitializeView()
        {
            ready = false;
            manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (manager == null) { status = "Windows OpenXR settings are missing."; yield break; }
            // This project initializes XR manually. Adopt an existing session as well,
            // so a previous Editor run cannot leave an unowned loader behind.
            ownsLoader = true;
            if (manager.activeLoader == null)
            {
                yield return manager.InitializeLoader();
            }
            if (manager.activeLoader == null)
            {
                status = "OpenXR could not start. Enter Quest Link in the headset, then stop and restart Play.";
                yield break;
            }
            manager.StartSubsystems();
            float deadline = Time.realtimeSinceStartup + connectionTimeout;
            while (Time.realtimeSinceStartup < deadline)
            {
                displays.Clear();
                SubsystemManager.GetSubsystems(displays);
                bool displayRunning = displays.Exists(display => display.running);
                var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
                if (displayRunning && head.isValid && head.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked)
                {
                    // Wait for the Tracked Pose Driver to consume the first valid pose.
                    yield return null;
                    ready = true;
                    CalibrateSeat();
                    status = "Connected: " + head.name;
                    Debug.Log("Quest VR preview ready: " + head.name, this);
                    yield break;
                }
                yield return null;
            }
            status = "No tracked headset arrived. Put on Quest, enter Quest Link, then stop and restart Play.";
        }

        public override void ShutdownView()
        {
            ready = false;
            if (ownsLoader && manager != null && manager.isInitializationComplete)
            {
                manager.StopSubsystems();
                manager.DeinitializeLoader();
            }
            ownsLoader = false;
        }

        // The provider can be disabled/destroyed before the mode controller on exit.
        // Its own lifecycle must release the manually initialized XR session.
        private void OnDisable() => ShutdownView();
        private void OnApplicationQuit() => ShutdownView();

        public override void Recenter()
        {
            if (!ready) return;
            CalibrateSeat();
            NotifyRecentered();
        }

        private void CalibrateSeat()
        {
            if (origin == null || seatAnchor == null) return;
            // Align the rig once; never overwrite the head camera's tracked transform.
            origin.MatchOriginUpCameraForward(Vector3.up, seatAnchor.forward);
            origin.MoveCameraToWorldLocation(seatAnchor.position);
        }

        protected override void ApplyGuidedYaw(float degrees)
        {
            if (origin != null && headsetCamera != null)
                origin.transform.RotateAround(headsetCamera.transform.position, Vector3.up, degrees);
        }

        protected override void ApplyGuidedPitch(float degrees)
        {
            if (origin != null && headsetCamera != null)
                origin.transform.RotateAround(headsetCamera.transform.position, headsetCamera.transform.right, degrees);
        }

        private void Update()
        {
            if (!ready) return;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.rKey.wasPressedThisFrame) Recenter();
                if (Keyboard.current.spaceKey.wasPressedThisFrame && session != null) session.BeginOrResume();
            }
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            bool tracked = head.isValid && head.TryGetFeatureValue(CommonUsages.isTracked, out bool isTracked) && isTracked;
            if (head.TryGetFeatureValue(CommonUsages.userPresence, out bool present) && !present) tracked = false;
            trackingLostSeconds = tracked ? 0 : trackingLostSeconds + Time.unscaledDeltaTime;
            if (trackingLostSeconds > .5f && session != null) session.PauseSession();
        }
    }
}
