using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
#if UNITY_ANDROID || UNITY_EDITOR
using UnityEngine.InputSystem.Android;
#endif

namespace ClassroomPrototype
{
    [DisallowMultipleComponent]
    // Retained for historical phone scenes; the current scene uses DesktopLookController.
    public sealed class PhoneLookController : ClassroomViewController
    {
        [SerializeField] private Transform attentionOffset;
        [SerializeField, Range(1f, 40f)] private float responsiveness = 20f;
        [SerializeField, Range(10f, 85f)] private float pitchLimit = 75f;
        [SerializeField, Range(0.02f, 0.5f)] private float dragDegreesPerPixel = 0.12f;

        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private AttitudeSensor sensor;
        private bool ownsSensor;
        private bool hasSample;
        private bool lookingEnabled;
        private bool calibrateNextSample = true;
        private bool preserveViewOnCalibration;
        private bool dragging;
        private bool pointerHeld;
        private Vector2 previousPointer;
        private double sensorEnabledAt;
        private float referenceYaw;
        private float referencePitch;
        private float viewYaw;
        private float viewPitch;
        private float guidedPitch;

        public bool UsingMotion => sensor != null && sensor.added && sensor.enabled && hasSample;
        public bool LookingEnabled => lookingEnabled;
        public override Camera ViewCamera => GetComponent<Camera>();
        public override string InputHint => UsingMotion
            ? "Turn your phone to look around."
            : Application.isMobilePlatform
                ? "Motion input unavailable or starting. Drag to look around."
                : "Drag to look around. Press R to face the teacher.";

        private void OnEnable()
        {
            InputSystem.onDeviceChange += OnDeviceChange;
            BindSensor();
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            ReleaseSensor();
            dragging = false;
            pointerHeld = false;
        }

        public void SetAttentionOffset(Transform offset) => attentionOffset = offset;

        public void SetLookingEnabled(bool value)
        {
            if (value && !lookingEnabled)
            {
                calibrateNextSample = true;
                preserveViewOnCalibration = true;
            }
            lookingEnabled = value;
            dragging = false;
            pointerHeld = false;
        }

        protected override void OnSessionInputChanged(bool enabled) => SetLookingEnabled(enabled);

        public override void Recenter()
        {
            calibrateNextSample = true;
            preserveViewOnCalibration = false;
            viewYaw = viewPitch = guidedPitch = 0f;
            transform.localRotation = Quaternion.identity;
            if (attentionOffset != null)
                attentionOffset.localRotation = Quaternion.identity;
            NotifyRecentered();
        }

        protected override void ApplyGuidedPitch(float degrees)
        {
            float current = Mathf.DeltaAngle(0, transform.localEulerAngles.x);
            float next = Mathf.Clamp(current + degrees, -pitchLimit, pitchLimit);
            guidedPitch = Mathf.Clamp(guidedPitch + next - current, -pitchLimit, pitchLimit);
            transform.localRotation = Quaternion.Euler(next, transform.localEulerAngles.y, 0);
        }

        protected override void ApplyGuidedYaw(float degrees)
        {
            if (attentionOffset != null)
                attentionOffset.localRotation = Quaternion.AngleAxis(degrees, Vector3.up) * attentionOffset.localRotation;
        }

        protected override void ApplyOpeningPitch(float degrees) => transform.localRotation = Quaternion.Euler(degrees, 0, 0);

        private void LateUpdate()
        {
            bool sampleAvailable = TryReadAngles(out float yaw, out float pitch);
            if (!lookingEnabled)
                return;

            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                Recenter();

            if (sampleAvailable)
            {
                if (calibrateNextSample)
                {
                    referenceYaw = yaw - (preserveViewOnCalibration ? viewYaw : 0f);
                    referencePitch = pitch - (preserveViewOnCalibration ? viewPitch : 0f);
                    calibrateNextSample = false;
                }
                viewYaw = Mathf.DeltaAngle(referenceYaw, yaw);
                viewPitch = Mathf.Clamp(pitch - referencePitch, -pitchLimit, pitchLimit);
            }
            else
            {
                ReadDrag();
            }

            // Keep the horizon level; the parent is reserved for attention pulls.
            Quaternion target = Quaternion.Euler(Mathf.Clamp(viewPitch + guidedPitch, -pitchLimit, pitchLimit), viewYaw, 0f);
            float blend = 1f - Mathf.Exp(-responsiveness * Time.unscaledDeltaTime);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, target, blend);
        }

        private bool TryReadAngles(out float yaw, out float pitch)
        {
            yaw = pitch = 0f;
            if (sensor == null || !sensor.added || !sensor.enabled || sensor.lastUpdateTime <= sensorEnabledAt)
                return false;

            Quaternion attitude = sensor.attitude.ReadValue();
            float magnitude = Quaternion.Dot(attitude, attitude);
            if (float.IsNaN(magnitude) || float.IsInfinity(magnitude) || magnitude < 0.5f)
                return false;

            // Input System handles screen orientation. Convert right-handed sensor
            // coordinates, then align its vertical reference with Unity's Y-up world.
            Quaternion rotation = Quaternion.Euler(90f, 0f, 0f) *
                new Quaternion(attitude.x, attitude.y, -attitude.z, -attitude.w).normalized;
            Vector3 forward = rotation * Vector3.forward;
            yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            hasSample = true;
            return true;
        }

        private void BindSensor()
        {
            ReleaseSensor();
#if UNITY_ANDROID || UNITY_EDITOR
            // A game rotation vector avoids magnetic heading corrections indoors.
            sensor = InputSystem.GetDevice<AndroidGameRotationVector>();
            if (sensor == null)
                sensor = InputSystem.GetDevice<AndroidRotationVector>();
#endif
            if (sensor == null)
                sensor = AttitudeSensor.current;
            if (sensor == null)
                return;

            sensorEnabledAt = sensor.lastUpdateTime;
            ownsSensor = !sensor.enabled;
            if (ownsSensor)
                InputSystem.EnableDevice(sensor);
            sensor.samplingFrequency = 60f;
            hasSample = false;
            calibrateNextSample = true;
            preserveViewOnCalibration = true;
        }

        private void ReleaseSensor()
        {
            if (sensor != null && sensor.added && ownsSensor && sensor.enabled)
                InputSystem.DisableDevice(sensor);
            sensor = null;
            hasSample = false;
            ownsSensor = false;
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (!(device is AttitudeSensor))
                return;
            if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected)
                BindSensor();
            else if (device == sensor && (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected))
                BindSensor();
        }

        private void OnApplicationPause(bool paused)
        {
            dragging = false;
            if (!paused)
                BindSensor();
        }

        private void ReadDrag()
        {
            Vector2 position;
            bool pressed;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                position = Touchscreen.current.primaryTouch.position.ReadValue();
                pressed = true;
            }
            else if (Mouse.current != null)
            {
                position = Mouse.current.position.ReadValue();
                pressed = Mouse.current.leftButton.isPressed;
            }
            else
            {
                dragging = false;
                return;
            }

            if (!pressed)
            {
                dragging = false;
                pointerHeld = false;
                return;
            }
            if (!pointerHeld)
            {
                pointerHeld = true;
                if (PointerHitsUI(position))
                    return;
                previousPointer = position;
                dragging = true;
                return;
            }
            if (!dragging)
                return;

            Vector2 delta = position - previousPointer;
            previousPointer = position;
            viewYaw += delta.x * dragDegreesPerPixel;
            viewPitch = Mathf.Clamp(viewPitch - delta.y * dragDegreesPerPixel, -pitchLimit, pitchLimit);
        }

        private bool PointerHitsUI(Vector2 position)
        {
            if (EventSystem.current == null)
                return false;
            var pointer = new PointerEventData(EventSystem.current) { position = position };
            uiHits.Clear();
            EventSystem.current.RaycastAll(pointer, uiHits);
            return uiHits.Count > 0;
        }
    }
}
