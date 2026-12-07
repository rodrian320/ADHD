using UnityEngine;

namespace ClassroomPrototype
{
    // TEMPORARY prototype cue geometry, retained for the Desktop/legacy guidance fallback.
    [DefaultExecutionOrder(200)]
    public sealed class DistractionCueGraphic : UnityEngine.UI.MaskableGraphic
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private ClassroomViewController look;
        [SerializeField] private PrototypeSession session;
        [SerializeField] private HomeworkLessonPlayer homework;
        [SerializeField, Range(0.5f, 3f)] private float pulseSeconds = 1.2f;
        private Transform target;
        private float pulseTime;
        private Vector2 edgeDirection;

        public bool IsOffscreen
        {
            get; private set;
        }
        public bool IsShowing => target != null && gameObject.activeInHierarchy;
        public float BottomClearance { get; set; } = 120f;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void Show(Transform stimulus)
        {
            target = stimulus;
            pulseTime = 0;
            gameObject.SetActive(target != null);
        }

        public void Hide()
        {
            target = null;
            gameObject.SetActive(false);
        }

        public void SetPaused(bool paused) => gameObject.SetActive(target != null && !paused);

        private void LateUpdate()
        {
            if (look != null)
                viewCamera = look.ViewCamera;
            if (target == null || viewCamera == null || session == null || (!session.IsRunning && (homework == null || !homework.IsPresenting)))
                return;
            pulseTime += Time.unscaledDeltaTime;
            if (look != null && look.IsHeadTracked)
            {
                PositionInWorldCanvas();
                SetVerticesDirty();
                return;
            }
            Vector3 viewport = viewCamera.WorldToViewportPoint(target.position);
            Vector2 projected = new Vector2(viewport.x * Screen.width, viewport.y * Screen.height);
            Vector2 center = new Vector2(Screen.width, Screen.height) * 0.5f;
            if (viewport.z <= 0)
            {
                Vector2 direction = center - projected;
                if (direction.sqrMagnitude < 1)
                    direction = Vector2.left;
                projected = center + direction.normalized * Mathf.Max(Screen.width, Screen.height) * 2;
            }

            float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            Rect safe = Screen.safeArea;
            float margin = 60f * scale;
            float minX = safe.xMin + margin;
            float maxX = Mathf.Max(minX, safe.xMax - margin);
            float minY = safe.yMin + BottomClearance * scale;
            float maxY = Mathf.Max(minY, safe.yMax - 115f * scale);
            Vector2 clamped = new Vector2(Mathf.Clamp(projected.x, minX, maxX), Mathf.Clamp(projected.y, minY, maxY));
            IsOffscreen = viewport.z <= 0 || (clamped - projected).sqrMagnitude > 1f;
            edgeDirection = (projected - clamped).normalized;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform.parent, clamped, null, out Vector2 local))
                rectTransform.anchoredPosition = local;
            SetVerticesDirty();
        }

        private void PositionInWorldCanvas()
        {
            var parent = (RectTransform)transform.parent;
            Vector3 direction = target.position - viewCamera.transform.position;
            var plane = new Plane(parent.forward, parent.position);
            Vector2 projected;
            bool inFront = Vector3.Dot(direction, parent.forward) > 0;
            if (inFront && plane.Raycast(new Ray(viewCamera.transform.position, direction.normalized), out float distance))
                projected = parent.InverseTransformPoint(viewCamera.transform.position + direction.normalized * distance);
            else
            {
                Vector3 local = parent.InverseTransformDirection(direction);
                Vector2 edge = new Vector2(local.x, local.y);
                if (edge.sqrMagnitude < .01f)
                    edge = Vector2.left;
                projected = edge.normalized * 2000;
            }
            Rect bounds = parent.rect;
            Vector2 clamped = new Vector2(Mathf.Clamp(projected.x, bounds.xMin + 60, bounds.xMax - 60),
                Mathf.Clamp(projected.y, bounds.yMin + BottomClearance, bounds.yMax - 115));
            IsOffscreen = !inFront || (projected - clamped).sqrMagnitude > 1;
            edgeDirection = (projected - clamped).normalized;
            rectTransform.anchoredPosition = clamped;
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();
            float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * 0.30f;
            float pulse = Mathf.Repeat(pulseTime / Mathf.Max(0.1f, pulseSeconds), 1f);
            Ring(mesh, radius, 3f, 0.95f);
            Ring(mesh, radius + 5f + pulse * 10f, 2f, (1f - pulse) * 0.55f);
            if (IsOffscreen)
            {
                Vector2 direction = edgeDirection.sqrMagnitude > 0 ? edgeDirection : Vector2.left;
                Vector2 perpendicular = new Vector2(-direction.y, direction.x);
                int start = mesh.currentVertCount;
                mesh.AddVert(direction * (radius + 16f), color, Vector2.zero);
                mesh.AddVert(direction * (radius + 6f) + perpendicular * 6f, color, Vector2.zero);
                mesh.AddVert(direction * (radius + 6f) - perpendicular * 6f, color, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
            }
        }

        private void Ring(UnityEngine.UI.VertexHelper mesh, float radius, float thickness, float alpha)
        {
            const int segments = 64;
            Color stroke = color;
            stroke.a *= alpha;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                float b = (i + 1) * Mathf.PI * 2f / segments;
                Vector2 directionA = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 directionB = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                int start = mesh.currentVertCount;
                mesh.AddVert(directionA * radius, stroke, Vector2.zero);
                mesh.AddVert(directionB * radius, stroke, Vector2.zero);
                mesh.AddVert(directionB * (radius - thickness), stroke, Vector2.zero);
                mesh.AddVert(directionA * (radius - thickness), stroke, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start + 2, start + 3, start);
            }
        }
    }
}
