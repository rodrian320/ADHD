using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ClassroomPrototype
{
    [DefaultExecutionOrder(-50), DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public sealed class HomeworkPickupProp : MonoBehaviour
    {
        [SerializeField] private HomeworkLessonPlayer lesson;
        // Keep existing scene references intact, then assemble a unit-scale grab root.
        // In particular the phone screen and its attention cue must move with the phone.
        [SerializeField] private Transform[] parts = System.Array.Empty<Transform>();
        private ExperienceModeController mode;
        private XRGrabInteractable grab;
        private Rigidbody body;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private bool wasAvailable, manipulated;

        private void Awake()
        {
            // The lesson controller lives in SharedSystems, so this environment
            // scene cannot serialize its reference directly.
            if (lesson == null)
                lesson = FindAnyObjectByType<HomeworkLessonPlayer>(FindObjectsInactive.Include);
            mode = FindAnyObjectByType<ExperienceModeController>(FindObjectsInactive.Include);
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            restPosition = transform.position;
            restRotation = transform.rotation;
            foreach (var part in parts)
                if (part != null) part.SetParent(transform, true);
            body.isKinematic = true;
            grab.enabled = false;
            grab.selectEntered.AddListener(PickedUp);
            grab.selectExited.AddListener(Released);
        }

        private void PickedUp(SelectEnterEventArgs _) => manipulated = true;
        private void Released(SelectExitEventArgs _) => body.isKinematic = false;

        private void Update()
        {
            bool available = lesson != null && lesson.IsPresenting && mode != null && mode.IsHeadTracked;
            if (!available && wasAvailable) PutBack();
            wasAvailable = available;
            grab.enabled = available;
            if (available && manipulated && !grab.isSelected &&
                (transform.position.y < restPosition.y - 1 || Vector3.Distance(transform.position, restPosition) > 2))
                PutBack();
        }

        public void PutBack()
        {
            if (body == null) return;
            grab.enabled = false;
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.isKinematic = true;
            body.position = restPosition;
            body.rotation = restRotation;
            transform.SetPositionAndRotation(restPosition, restRotation);
            manipulated = false;
        }

        private void OnDisable() => PutBack();
        private void OnDestroy()
        {
            if (grab == null) return;
            grab.selectEntered.RemoveListener(PickedUp);
            grab.selectExited.RemoveListener(Released);
        }
    }
}
