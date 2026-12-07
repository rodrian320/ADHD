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
        private float viewYaw, viewPitch;

        public Transform AttentionOffset => attentionOffset;
        public void AddAttentionPitch(float degrees)
        {
            if (!SessionInputEnabled)
                return;
            float next = Mathf.Clamp(viewPitch + degrees, -pitchLimit, pitchLimit);
            // Apply the delta after mouse smoothing so vertical guidance has no one-frame lag.
            transform.localRotation *= Quaternion.Euler(next - viewPitch, 0, 0);
            viewPitch = next;
        }

        public override Camera ViewCamera => GetComponent<Camera>();
        public override string InputHint => presentation != null ? presentation.desktopHint : string.Empty;

        protected override void OnSessionInputChanged(bool enabled) => ResetPointer();
        private void OnDisable() => ResetPointer();
        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                ResetPointer();
        }
        private void ResetPointer()
        {
            pointerHeld = dragging = false;
        }

        public override void Recenter()
        {
            viewYaw = viewPitch = 0;
            transform.localRotation = Quaternion.identity;
            if (attentionOffset != null)
                attentionOffset.localRotation = Quaternion.identity;
            ResetPointer();
            NotifyRecentered();
        }

        public override void SetSeatAnchor(Transform anchor)
        {
            if (anchor == null || attentionOffset == null || attentionOffset.parent == null)
                return;
            attentionOffset.parent.SetPositionAndRotation(anchor.position, anchor.rotation);
            Recenter();
        }

        public override void SetTransitionPose(Vector3 position, Quaternion rotation)
        {
            if (attentionOffset == null || attentionOffset.parent == null)
                return;
            Transform rig = attentionOffset.parent;
            Quaternion delta = rotation * Quaternion.Inverse(transform.rotation);
            rig.rotation = delta * rig.rotation;
            rig.position += position - transform.position;
        }

        protected override void ApplyOpeningPitch(float degrees)
        {
            viewYaw = 0;
            viewPitch = Mathf.Clamp(degrees, -pitchLimit, pitchLimit);
            transform.localRotation = Quaternion.Euler(viewPitch, 0, 0);
        }

        private void LateUpdate()
        {
            if (!SessionInputEnabled)
                return;
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                Recenter();
            ReadDrag();
            var target = Quaternion.Euler(viewPitch, viewYaw, 0);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, target,
                1 - Mathf.Exp(-responsiveness * Time.unscaledDeltaTime));
        }

        private void ReadDrag()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.isPressed)
            {
                ResetPointer();
                return;
            }
            Vector2 position = mouse.position.ReadValue();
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
            uiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, uiHits);
            return uiHits.Count > 0;
        }
    }
}
