using UnityEngine;

namespace ClassroomPrototype
{
    // TEMPORARY direction-hint experiment graphic; retained for the existing comparison toggle.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DirectionGlowGraphic : UnityEngine.UI.MaskableGraphic
    {
        private float pulse = 1;
        public float Pulse
        {
            set
            {
                pulse = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();
            float width = rectTransform.rect.width;
            float height = rectTransform.rect.height;
            // Feathered ellipse plus a small chevron: readable without a flashing screen or text label.
            Color center = color;
            center.a *= .42f * pulse;
            Color edge = new Color(color.r, color.g, color.b, 0);
            mesh.AddVert(Vector2.zero, center, Vector2.zero);
            const int segments = 48;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * 2 * Mathf.PI / segments;
                mesh.AddVert(new Vector2(Mathf.Cos(angle) * width * .5f, Mathf.Sin(angle) * height * .5f), edge, Vector2.zero);
                if (i > 0)
                    mesh.AddTriangle(0, i, i + 1);
            }
            Stroke(mesh, new Vector2(-width * .10f, height * .12f), new Vector2(width * .14f, 0), width * .035f);
            Stroke(mesh, new Vector2(width * .14f, 0), new Vector2(-width * .10f, -height * .12f), width * .035f);
        }

        private void Stroke(UnityEngine.UI.VertexHelper mesh, Vector2 a, Vector2 b, float thickness)
        {
            Vector2 d = (b - a).normalized;
            Vector2 n = new Vector2(-d.y, d.x) * thickness;
            Color tint = color;
            tint.a *= pulse;
            int first = mesh.currentVertCount;
            mesh.AddVert(a + n, tint, Vector2.zero);
            mesh.AddVert(b + n, tint, Vector2.zero);
            mesh.AddVert(b - n, tint, Vector2.zero);
            mesh.AddVert(a - n, tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
