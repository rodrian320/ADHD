using UnityEngine;

namespace ClassroomPrototype
{
    // TEMP screen-space veil. It does not sample, blur or distort either eye's rendered image.
    public sealed class MemoryVignetteGraphic : UnityEngine.UI.MaskableGraphic
    {
        private float strength;
        public void SetStrength(float value)
        {
            if (Mathf.Approximately(strength, value))
                return;
            strength = value;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            const int columns = 32, rows = 24;
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= columns; x++)
                {
                    float u = (float)x / columns, v = (float)y / rows;
                    float radial = new Vector2((u - .5f) * 2, (v - .5f) * 2).magnitude;
                    var tint = color;
                    tint.a *= strength * Mathf.SmoothStep(0, 1, Mathf.Clamp01((radial - .3f) / .7f));
                    mesh.AddVert(new Vector3(Mathf.Lerp(rect.xMin, rect.xMax, u), Mathf.Lerp(rect.yMin, rect.yMax, v)), tint, new Vector2(u, v));
                }
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    int i = y * (columns + 1) + x;
                    mesh.AddTriangle(i, i + columns + 1, i + 1);
                    mesh.AddTriangle(i + 1, i + columns + 1, i + columns + 2);
                }
        }
    }
}
