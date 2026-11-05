using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ClassroomPrototype
{
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class DesktopLookController : ClassroomViewController
    {
        [SerializeField] private Transform attentionOffset;
        [SerializeField, Range(1, 40)] private float responsiveness = 20;
        [SerializeField, Range(10, 85)] private float pitchLimit = 75;
        [SerializeField, Range(0.02f, 0.5f)] private float dragDegreesPerPixel = 0.12f;
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private bool pointerHeld, dragging;
        private Vector2 previousPointer;
        private float viewYaw, viewPitch, guidedPitch;

        public override Camera ViewCamera => GetComponent<Camera>();
        public override string InputHint => "Drag to look around. R: face teacher. Esc: pause.";

        protected override void OnSessionInputChanged(bool enabled) => ResetPointer();
        private void OnDisable() => ResetPointer();
        private void OnApplicationFocus(bool focused) { if (!focused) ResetPointer(); }
        private void ResetPointer() { pointerHeld = dragging = false; }

        public override void Recenter()
        {
            viewYaw = viewPitch = guidedPitch = 0;
            transform.localRotation = Quaternion.identity;
            if (attentionOffset != null) attentionOffset.localRotation = Quaternion.identity;
            ResetPointer();
            NotifyRecentered();
        }

        protected override void ApplyGuidedYaw(float degrees)
        {
            if (attentionOffset != null)
                attentionOffset.localRotation = Quaternion.AngleAxis(degrees, Vector3.up) * attentionOffset.localRotation;
        }

        protected override void ApplyGuidedPitch(float degrees)
        {
            float current = Mathf.DeltaAngle(0, transform.localEulerAngles.x);
            float next = Mathf.Clamp(current + degrees, -pitchLimit, pitchLimit);
            guidedPitch = Mathf.Clamp(guidedPitch + next - current, -pitchLimit, pitchLimit);
            transform.localRotation = Quaternion.Euler(next, transform.localEulerAngles.y, 0);
        }

        protected override void ApplyOpeningPitch(float degrees)
        {
            viewYaw = guidedPitch = 0;
            viewPitch = Mathf.Clamp(degrees, -pitchLimit, pitchLimit);
            transform.localRotation = Quaternion.Euler(viewPitch, 0, 0);
        }

        private void LateUpdate()
        {
            if (!SessionInputEnabled) return;
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Recenter();
            ReadDrag();
            var target = Quaternion.Euler(Mathf.Clamp(viewPitch + guidedPitch, -pitchLimit, pitchLimit), viewYaw, 0);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, target,
                1 - Mathf.Exp(-responsiveness * Time.unscaledDeltaTime));
        }

        private void ReadDrag()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.isPressed) { ResetPointer(); return; }
            Vector2 position = mouse.position.ReadValue();
            if (!pointerHeld)
            {
                pointerHeld = true;
                if (PointerHitsUI(position)) return;
                previousPointer = position;
                dragging = true;
                return;
            }
            if (!dragging) return;
            Vector2 delta = position - previousPointer;
            previousPointer = position;
            viewYaw += delta.x * dragDegreesPerPixel;
            viewPitch = Mathf.Clamp(viewPitch - delta.y * dragDegreesPerPixel, -pitchLimit, pitchLimit);
        }

        private bool PointerHitsUI(Vector2 position)
        {
            if (EventSystem.current == null) return false;
            uiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, uiHits);
            return uiHits.Count > 0;
        }
    }
}
