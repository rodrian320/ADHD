using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ClassroomPrototype
{
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public sealed class ClassroomPickupProp : MonoBehaviour
    {
        [SerializeField] private DeskWritingInteraction writing;
        [SerializeField] private ExperienceModeController mode;
        private XRGrabInteractable grab;
        private Rigidbody body;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private bool wasAvailable;
        public bool Manipulated { get; private set; }
        private void Awake()
        {
            grab = GetComponent<XRGrabInteractable>(); body = GetComponent<Rigidbody>();
            restPosition = transform.position; restRotation = transform.rotation;
            body.isKinematic = true;
            grab.selectEntered.AddListener(PickedUp);
            grab.selectExited.AddListener(Released);
        }
        private void PickedUp(SelectEnterEventArgs args)
        {
            Manipulated = true;
            Debug.Log("[HandDebug] PICKUP " + name + " hand=" + args.interactorObject.transform.name, this);
        }
        private void Released(SelectExitEventArgs args)
        {
            body.isKinematic = false;
            Debug.Log("[HandDebug] RELEASE " + name + " position=" + transform.position, this);
        }
        private void Update()
        {
            bool available = writing != null && writing.Available && mode != null && mode.ActiveMode == ExperienceModeController.ExperienceMode.VR;
            if (!available && wasAvailable) PutBack();
            wasAvailable = available;
            grab.enabled = available;
            if (available && Manipulated && !grab.isSelected &&
                (transform.position.y < restPosition.y - 1.5f || Vector3.Distance(transform.position, restPosition) > 2f)) PutBack();
        }
        public void PutBack()
        {
            if (body == null) return;
            grab.enabled = false;
            if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
            body.isKinematic = true;
            transform.SetPositionAndRotation(restPosition, restRotation);
            Manipulated = false;
        }
        private void OnDisable() => PutBack();
    }
}
