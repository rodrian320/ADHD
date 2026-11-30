using UnityEngine;
using UnityEngine.Rendering;

namespace ClassroomPrototype
{
    // HiveFive-inspired moving cluster; offscreen placement is a classroom-specific adaptation.
    // Only the swarm moves. Camera rotation and tracking remain entirely under the player's control.
    [DefaultExecutionOrder(250), DisallowMultipleComponent]
    public sealed class AttentionSwarmHint : MonoBehaviour
    {
        [SerializeField] private PrototypeSession session;
        [SerializeField] private ClassroomViewController view;
        [SerializeField] private ClassroomExperienceDirector director;
        [SerializeField] private Material swarmMaterial;
        [SerializeField] private AttentionCueController guidance;
        [SerializeField] private ExperienceComfortController comfort;
        [SerializeField, Range(16, 96)] private int particleCount = 48;
        [SerializeField, Range(15, 40)] private float peripheralAngle = 27;
        [SerializeField, Range(.06f, .3f)] private float angularRadius = .15f;
        [SerializeField, Range(.008f, .04f)] private float particleSize = .011f;
        [SerializeField, Min(.1f)] private float motionSpeed = 1.4f;
        [SerializeField, Range(1, 3)] private float centerDensity = 1.8f;
        [SerializeField, Range(5, 25)] private float acquiredAngle = 15;
        [SerializeField, Min(.1f)] private float acquiredSeconds = 1.2f;
        [SerializeField, Min(2)] private float maximumSeconds = 12;
        [SerializeField, Min(.1f)] private float fadeSeconds = .65f;
        private GameObject root;
        private Mesh mesh;
        private MeshRenderer meshRenderer;
        private Vector3[] vertices;
        private Color[] colors;
        private Transform target;
        private int eventIndex = -1;
        private int playbackRevision = -1;
        private float elapsed, dwell, alpha;
        private bool acquired;
        private Vector3 center;
        private float previousSide = 1;
        private Vector2 flowDirection = Vector2.right;
        public float VisibleAlpha => alpha;
        public bool TargetAcquired => acquired;
        public Vector3 SwarmCenter => center;

        private void CreateSwarm()
        {
            root = new GameObject("Attention Swarm", typeof(MeshFilter), typeof(MeshRenderer));
            // Use UI layer to exclude the swarm from optional secondary scene cameras.
            root.layer = 5;
            mesh = new Mesh { name = "Attention swarm billboards" };
            mesh.MarkDynamic();
            root.GetComponent<MeshFilter>().sharedMesh = mesh;
            meshRenderer = root.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = swarmMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            meshRenderer.enabled = false;
            int count = Mathf.Clamp(particleCount, 16, 96) + 32;
            vertices = new Vector3[count * 4];
            colors = new Color[count * 4];
            var uv = new Vector2[count * 4];
            var triangles = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                int v = i * 4, t = i * 6;
                uv[v] = Vector2.zero; uv[v + 1] = Vector2.right;
                uv[v + 2] = Vector2.one; uv[v + 3] = Vector2.up;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
        }

        private void LateUpdate()
        {
            if (session == null || view == null || director == null || view.ViewCamera == null || swarmMaterial == null) return;
            if (!session.IsRunning || director.UsesDesktopAttention)
            {
                if (meshRenderer != null) meshRenderer.enabled = false;
                if (!session.IsPaused) { target = null; eventIndex = -1; alpha = 0; }
                return;
            }
            Camera camera = view.ViewCamera;
            Transform next = director.GuidanceTarget;
            bool changed = next != null && (target != next || eventIndex != director.DistractionIndex || playbackRevision != director.PlaybackRevision);
            if (changed)
            {
                target = next;
                eventIndex = director.DistractionIndex;
                playbackRevision = director.PlaybackRevision;
                elapsed = dwell = alpha = 0;
                acquired = false;
                previousSide = 1;
                center = DesiredCenter(camera, next);
            }
            if (root == null)
            {
                if (next == null) return;
                CreateSwarm();
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (next != null)
            {
                elapsed += dt;
                float angle = Vector3.Angle(camera.transform.forward, next.position - camera.transform.position);
                dwell = angle <= acquiredAngle ? dwell + dt : 0;
                acquired |= dwell >= acquiredSeconds && elapsed >= 2;
                center = Vector3.Lerp(center, DesiredCenter(camera, next), 1 - Mathf.Exp(-5 * dt));
            }
            bool showing = next != null && !acquired && elapsed < maximumSeconds;
            float strength = guidance != null && guidance.isActiveAndEnabled && target != null ? guidance.LocalVisualStrength * (Vector3.Angle(camera.transform.forward, target.position-camera.transform.position) < 38 ? 1 : (guidance.Profile.peripheralCuesEnabled && guidance.Level == 3 ? guidance.Profile.peripheralStrengthScale : 0)) : 0;
            if (comfort != null) strength *= comfort.VisualScale;
            alpha = Mathf.MoveTowards(alpha, showing ? strength : 0, dt / Mathf.Max(.1f, fadeSeconds));
            meshRenderer.enabled = alpha > 0;
            if (alpha <= 0) return;
            DrawSwarm(camera);
        }

        private Vector3 DesiredCenter(Camera camera, Transform stimulus)
        {
            Transform head = camera.transform;
            Vector3 local = head.InverseTransformDirection(stimulus.position - head.position);
            float angle = Vector3.Angle(Vector3.forward, local);
            float yaw = Mathf.Atan2(local.x, local.z);
            if (local.z < 0 && Mathf.Abs(local.x) < .08f) yaw = Mathf.PI * previousSide;
            else if (Mathf.Abs(local.x) >= .08f) previousSide = Mathf.Sign(local.x);
            float pitch = Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude);
            Vector2 side = new Vector2(yaw, pitch).normalized;
            if (angle > 3 && side.sqrMagnitude > .01f) flowDirection = side;
            // Move outward once; individual particles carry the continuing directional motion.
            float entry = Mathf.SmoothStep(0, 1, elapsed / 1.1f);
            float edgeAngle = Mathf.Lerp(12, peripheralAngle, entry);
            float radius = Mathf.Tan(edgeAngle * Mathf.Deg2Rad);
            Vector3 edgeDirection = new Vector3(side.x * radius, side.y * radius, 1).normalized;
            Vector3 edge = head.position + head.rotation * edgeDirection * 1.8f;
            // As the target enters view, settle just in front of its actual world position.
            Vector3 toTarget = stimulus.position - head.position;
            Vector3 destination = head.position + toTarget.normalized * Mathf.Max(.7f, toTarget.magnitude - .35f);
            float blend = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(15, 38, angle));
            return Vector3.Lerp(edge, destination, blend);
        }

        private void DrawSwarm(Camera camera)
        {
            float distance = Mathf.Max(.7f, Vector3.Distance(center, camera.transform.position));
            float radius = angularRadius * Mathf.Min(distance, 4);
            float time = elapsed * motionSpeed;
            Vector3 right = camera.transform.right, up = camera.transform.up;
            Vector3 along = right * flowDirection.x + up * flowDirection.y;
            Vector3 across = -right * flowDirection.y + up * flowDirection.x;
            float angle = target != null ? Vector3.Angle(camera.transform.forward, target.position - camera.transform.position) : 180;
            float streamOpacity = Mathf.Lerp(.3f, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(20, 38, angle)));
            for (int i = 0; i < vertices.Length / 4 - 32; i++)
            {
                float seed = i * 2.399963f;
                // Broad, curved streams suggest a direction without outlining an arrow icon.
                float phase = Mathf.Repeat(time * (.22f + .025f * Mathf.Sin(seed)) + i * .618034f, 1);
                float progress = 1 - Mathf.Pow(1 - phase, centerDensity);
                float armSign = i % 2 == 0 ? -1 : 1;
                float spread = .16f + .12f * (1 - progress);
                float drift = .7f * Mathf.Sin(seed * 1.7f) + .3f * Mathf.Sin(seed + time * .65f);
                // Interleave central dots with the two streams; never converge on a sharp tip.
                float band = i % 4 == 0 ? .2f : 1;
                float sideways = armSign * band * .65f * Mathf.Pow(1 - progress, .75f) + drift * spread;
                Vector3 offset = radius * (along * (Mathf.Lerp(-.65f, .55f, progress) + .12f * Mathf.Sin(seed * 2.1f)) +
                    across * sideways + camera.transform.forward * (.12f * Mathf.Cos(seed + time * .4f)));
                Vector3 p = center + offset;
                float size = particleSize * distance * (.7f + .3f * Mathf.Sin(seed) * Mathf.Sin(seed));
                Vector3 r = right * size, u = up * size;
                int v = i * 4;
                vertices[v] = p - r - u; vertices[v + 1] = p + r - u;
                vertices[v + 2] = p + r + u; vertices[v + 3] = p - r + u;
                Color tint = Color.Lerp(new Color(1, .58f, .08f), new Color(1, .96f, .64f), (i % 7) / 6f);
                float edgeFade = Mathf.SmoothStep(0, 1, phase / .06f) * Mathf.SmoothStep(0, 1, (1 - phase) / .06f);
                tint.a = alpha * streamOpacity * edgeFade * Mathf.Lerp(.55f, 1, 1 - Mathf.Abs(drift));
                colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = tint;
            }
            // A slow, world-depth halo identifies the source without strobing or camera motion.
            float haloAlpha = alpha * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(28, 42, angle)));
            float pulse = .86f + .14f * Mathf.Sin(elapsed * Mathf.PI * 2 / 1.8f);
            float haloRadius = distance * .105f * (1 + .025f * Mathf.Sin(elapsed * 3.49f));
            int first = vertices.Length / 4 - 32;
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI * 2 / 32;
                Vector3 p = center + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * haloRadius;
                Vector3 r = right * distance * .014f, u = up * distance * .014f;
                int v = (first + i) * 4;
                vertices[v] = p-r-u; vertices[v+1] = p+r-u; vertices[v+2] = p+r+u; vertices[v+3] = p-r+u;
                Color tint = new Color(1, .82f, .12f, haloAlpha * pulse);
                colors[v] = colors[v+1] = colors[v+2] = colors[v+3] = tint;
            }
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.RecalculateBounds();
        }

        private void OnDisable()
        {
            if (root != null) Destroy(root);
            if (mesh != null) Destroy(mesh);
            target = null;
            eventIndex = -1;
            alpha = 0;
        }
    }
}

