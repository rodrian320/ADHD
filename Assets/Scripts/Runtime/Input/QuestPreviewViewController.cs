using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.Hands.OpenXR;
using UnityEngine.XR.OpenXR;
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
        private readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();
        private readonly List<InputAction> preparedInputs = new List<InputAction>();
        private XRManagerSettings manager;
        private OpenXRHandSubsystemManager handTrackingManager;
        private float nextHandTrackingCheck;
        private bool ownsLoader, ready;
        private bool seatCalibrated;
        private float trackingLostSeconds;
        private string status = "Connect Quest Link before selecting VR and pressing Play.";

        public override Camera ViewCamera => headsetCamera;
        public override bool IsHeadTracked => true;
        public override bool AllowsScriptedRotation => false;
        public override bool IsAvailable => ready && headsetCamera != null;
        public override string UnavailableReason => status;
        public override string InputHint => presentation != null ? presentation.vrHint : string.Empty;

        public override IEnumerator InitializeView()
        {
            ready = false;
            nextHandTrackingCheck = 0;
            manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (manager == null)
            {
                status = "Windows OpenXR settings are missing.";
                yield break;
            }
            PrepareControllerInput();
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
                    EnsureHandTracking();
                    foreach (var display in displays)
                    {
                        display.displayFocusChanged -= OnDisplayFocusChanged;
                        display.displayFocusChanged += OnDisplayFocusChanged;
                    }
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
            if (handTrackingManager != null)
                handTrackingManager.enabled = false;
            foreach (var display in displays)
                display.displayFocusChanged -= OnDisplayFocusChanged;
            displays.Clear();
            seatCalibrated = false;
            if (ownsLoader && manager != null && manager.isInitializationComplete)
            {
                manager.StopSubsystems();
                manager.DeinitializeLoader();
            }
            ownsLoader = false;
            foreach (var action in preparedInputs)
                action.Disable();
            preparedInputs.Clear();
        }

        // OpenXR attaches action bindings when its session starts. UI pointers are
        // initially inactive and only become visible after the headset is ready;
        // waiting for their OnEnable leaves inline pose/trigger actions unattached.
        public void PrepareControllerInput()
        {
            if (origin == null)
                return;
            foreach (var driver in origin.GetComponentsInChildren<UnityEngine.InputSystem.XR.TrackedPoseDriver>(true))
            {
                if (driver.GetComponent<QuestUIPointer>() != null || driver.GetComponent<DeskWritingHand>() != null)
                    ControllerPoseBindings.Ensure(driver);
                Prepare(driver.positionInput.action);
                Prepare(driver.rotationInput.action);
                Prepare(driver.trackingStateInput.action);
            }
            foreach (var pointer in origin.GetComponentsInChildren<QuestUIPointer>(true))
            {
                Prepare(pointer.TrackingInput);
                var ray = pointer.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor>();
                if (ray == null)
                    continue;
                Prepare(ray.uiPressInput.inputActionPerformed);
                Prepare(ray.uiPressInput.inputActionValue);
            }
            foreach (var hand in origin.GetComponentsInChildren<DeskWritingHand>(true))
            {
                Prepare(hand.TrackingInput);
                var direct = hand.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.XRDirectInteractor>();
                if (direct == null)
                    continue;
                Prepare(direct.selectInput.inputActionPerformed);
                Prepare(direct.selectInput.inputActionValue);
            }
        }

        private void Prepare(InputAction action)
        {
            if (action == null || action.enabled)
                return;
            action.Enable();
            if (!preparedInputs.Contains(action))
                preparedInputs.Add(action);
        }

        // System overlays can take XR focus while the headset remains tracked.
        // Focus returning never resumes the story without the participant's choice.
        private void OnDisplayFocusChanged(bool focused)
        {
            if (!focused && ready && session != null)
                session.PauseSession();
        }

        // The provider can be disabled/destroyed before the mode controller on exit.
        // Its own lifecycle must release the manually initialized XR session.
        private void OnDisable() => ShutdownView();
        private void OnApplicationQuit() => ShutdownView();

        public override void Recenter()
        {
            if (!ready)
                return;
            CalibrateSeat();
            NotifyRecentered();
        }

        public override void SetSeatAnchor(Transform anchor)
        {
            if (anchor == null)
                return;
            if (seatAnchor == anchor && seatCalibrated)
                return;
            seatAnchor = anchor;
            if (!ready)
                return;
            // Initial placement and covered story seat changes share the same facing.
            // Rotate the rig to face the destination, never the tracked head transform.
            // The same-anchor guard above preserves free looking within a chapter.
            CalibrateSeat();
            NotifyRecentered();
        }

        private void CalibrateSeat()
        {
            if (origin == null || seatAnchor == null || headsetCamera == null)
                return;
            // Align the rig's horizontal heading; preserve tracked head pitch and roll.
            origin.MatchOriginUpCameraForward(Vector3.up, seatAnchor.forward);
            origin.MoveCameraToWorldLocation(seatAnchor.position);
            seatCalibrated = true;
        }

        private void EnsureHandTracking()
        {
            // Hand creation can arrive after the manually started OpenXR loader.
            // Recover both the subsystem and its joint updater through the XR Hands owner.
            if (manager == null || manager.activeLoader == null || !ready ||
                !OpenXRRuntime.IsExtensionEnabled(HandTracking.extensionString))
                return;
            var feature = OpenXRSettings.Instance.GetFeature<HandTracking>();
            if (feature == null || !feature.enabled)
                return;
            if (HandTracking.subsystem != null && HandTracking.subsystem.running)
                return;
            HandTracking.EnsureSubsystemInitialized();
            if (HandTracking.subsystem == null)
                return;
            if (handTrackingManager == null)
                handTrackingManager = gameObject.AddComponent<OpenXRHandSubsystemManager>();
            if (!HandTracking.subsystem.running)
            {
                handTrackingManager.enabled = false;
                handTrackingManager.enabled = true;
            }
        }

        private void Update()
        {
            if (!ready)
                return;
            if (Time.unscaledTime >= nextHandTrackingCheck)
            {
                nextHandTrackingCheck = Time.unscaledTime + 1;
                EnsureHandTracking();
            }
            if (Keyboard.current != null)
            {
                if (Keyboard.current.rKey.wasPressedThisFrame)
                    Recenter();
                if (Keyboard.current.spaceKey.wasPressedThisFrame && session != null)
                    session.BeginOrResume();
            }
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            bool tracked = head.isValid && head.TryGetFeatureValue(CommonUsages.isTracked, out bool isTracked) && isTracked;
            if (head.TryGetFeatureValue(CommonUsages.userPresence, out bool present) && !present)
                tracked = false;
            trackingLostSeconds = tracked ? 0 : trackingLostSeconds + Time.unscaledDeltaTime;
            if (trackingLostSeconds > .5f && session != null)
                session.PauseSession();
        }
    }
}
