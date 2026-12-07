using UnityEngine;
using UnityEngine.UI;

namespace ClassroomPrototype
{
    // First playable slice: shared session/UI/rig, an independent flow and bedroom environment.
    [DisallowMultipleComponent]
    public sealed class HomeworkScenarioController : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ExperienceFlowController flow;
        [SerializeField] private ClassroomPerspectiveController perspective;
        [SerializeField] private ExperienceFlowDefinition homeworkFlow;
        [SerializeField] private GameObject bedroom;
        [SerializeField] private Transform bedroomSeat;
        [SerializeField] private Renderer[] classroomRenderers = System.Array.Empty<Renderer>();
        [SerializeField] private Button continueButton;
        private ExperienceFlowDefinition classroomFlow;
        private Transform classroomSeat;
        private string classroomTitle, classroomIntroduction;
        private bool[] previousVisibility;
        public bool IsSelected
        {
            get; private set;
        }
        public bool IsInBedroom => bedroom != null && bedroom.activeSelf;
        public Transform BedroomSeat => bedroomSeat;

        private void Awake()
        {
            classroomFlow = flow.Definition;
            classroomSeat = perspective.StudentSeat;
            classroomTitle = session.IntroductionTitle;
            classroomIntroduction = session.IntroductionText;
            bedroom.SetActive(false);
        }
        private void OnEnable()
        {
            perspective.StudentEnvironmentChanged += SetEnvironment;
            continueButton.onClick.AddListener(flow.Advance);
        }
        public void Select()
        {
            flow.Configure(homeworkFlow);
            IsSelected = true;
            perspective.ConfigureStudentSeat(bedroomSeat);
            session.ConfigureIntroduction("Homework", "Aaron has not handed in his assignment. Look back at his evening at home.");
        }
        public void Deselect()
        {
            if (!IsSelected)
                return;
            RestoreClassroom();
            bedroom.SetActive(false);
            IsSelected = false;
            perspective.ConfigureStudentSeat(classroomSeat);
            flow.Configure(classroomFlow);
            session.ConfigureIntroduction(classroomTitle, classroomIntroduction);
        }
        private void SetEnvironment(bool student)
        {
            bool showBedroom = IsSelected && student;
            if (showBedroom && previousVisibility == null)
            {
                previousVisibility = new bool[classroomRenderers.Length];
                for (int i = 0; i < classroomRenderers.Length; i++)
                    if (classroomRenderers[i] != null)
                    {
                        previousVisibility[i] = classroomRenderers[i].forceRenderingOff;
                        classroomRenderers[i].forceRenderingOff = true;
                    }
            }
            else if (!showBedroom)
                RestoreClassroom();
            bedroom.SetActive(showBedroom);
        }
        private void RestoreClassroom()
        {
            if (previousVisibility == null)
                return;
            for (int i = 0; i < classroomRenderers.Length; i++)
                if (classroomRenderers[i] != null)
                    classroomRenderers[i].forceRenderingOff = previousVisibility[i];
            previousVisibility = null;
        }
        private void OnDisable()
        {
            if (perspective != null)
                perspective.StudentEnvironmentChanged -= SetEnvironment;
            if (continueButton != null && flow != null)
                continueButton.onClick.RemoveListener(flow.Advance);
            RestoreClassroom();
            if (bedroom != null)
                bedroom.SetActive(false);
        }
    }
}
