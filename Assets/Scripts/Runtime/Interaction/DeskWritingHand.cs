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
        private HomeworkLessonPlayer homework;
        private ExperienceModeController mode;
        private VRClassroomUI ui;
        public InputAction TrackingInput
        {
            get => tracked; set => tracked = value;
        }
        private void Awake()
        {
            homework = FindAnyObjectByType<HomeworkLessonPlayer>(FindObjectsInactive.Include);
            mode = FindAnyObjectByType<ExperienceModeController>(FindObjectsInactive.Include);
            ui = FindAnyObjectByType<VRClassroomUI>(FindObjectsInactive.Include);
        }
        private void OnEnable() => tracked.Enable();
        private void OnDisable()
        {
            tracked.Disable();
            available = false;
            interactor.enabled = false;
            cue.enabled = false;
        }
        private void OnDestroy() => tracked?.Dispose();
        public void SetAvailable(bool value)
        {
            available = value;
            bool inHomework = homework != null && homework.IsPresenting && mode != null && mode.IsHeadTracked;
            bool ready = (value || inHomework) && tracked.ReadValue<float>() > .5f &&
                (ui == null || !ui.IsMenuVisible);
            interactor.enabled = ready;
            // Show the tracked controller position throughout desk interaction,
            // including when the classroom pencil is in another scene.
            cue.enabled = ready;
        }
        private void Update() => SetAvailable(available);
    }
}
