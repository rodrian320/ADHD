using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace ClassroomPrototype
{
    public sealed class DeskWritingHand : MonoBehaviour
    {
        [SerializeField] private XRDirectInteractor interactor;
        [SerializeField] private InputAction tracked;
        [SerializeField] private Transform pencil;
        [SerializeField] private Renderer cue;
        [SerializeField] private TrackedHandInteraction trackedHand;
        private bool available;
        public InputAction TrackingInput
        {
            get => tracked; set => tracked = value;
        }
        private void OnEnable() => tracked.Enable();
        private void OnDisable()
        {
            tracked.Disable();
            SetAvailable(false);
        }
        private void OnDestroy() => tracked?.Dispose();
        public void SetAvailable(bool value)
        {
            available = value;
            bool ready = value && tracked.ReadValue<float>() > .5f;
            interactor.enabled = ready;
            cue.enabled = ready && !interactor.hasSelection && Vector3.Distance(transform.position, pencil.position) < .25f;
        }
        private void Update() => SetAvailable(available);
    }
}
