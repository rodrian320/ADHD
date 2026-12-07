using UnityEngine;

namespace ClassroomPrototype
{
    [DisallowMultipleComponent]
    public sealed class PassingCarStimulus : MonoBehaviour
    {
        [SerializeField] private Transform car;
        [SerializeField] private Vector3 localStart = new Vector3(8.2f, 0, -3.5f);
        [SerializeField] private Vector3 localEnd = new Vector3(8.2f, 0, 10.5f);
        [SerializeField, Min(0.1f)] private float travelSeconds = 12f;

        private bool paused;
        public bool IsMoving
        {
            get; private set;
        }
        public float Elapsed
        {
            get; private set;
        }

        private void Awake() => Stop();

        public void Play()
        {
            if (car == null)
                return;
            Elapsed = 0;
            paused = false;
            car.localPosition = localStart;
            car.gameObject.SetActive(true);
            IsMoving = true;
        }

        public void Pause() => paused = true;
        public void Resume() => paused = false;

        public void Stop()
        {
            IsMoving = false;
            paused = false;
            if (car != null)
            {
                car.gameObject.SetActive(false);
                car.localPosition = localStart;
            }
        }

        private void Update()
        {
            if (!IsMoving || paused)
                return;
            if (car == null)
            {
                IsMoving = false;
                return;
            }
            Elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(Elapsed / Mathf.Max(0.1f, travelSeconds));
            car.localPosition = Vector3.Lerp(localStart, localEnd, progress);
            if (progress >= 1)
                IsMoving = false;
        }

        private void OnDisable() => Stop();
    }
}
