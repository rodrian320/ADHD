using UnityEngine;
using UnityEngine.UI;
namespace ClassroomPrototype
{
    [AddComponentMenu("Open Tabs/UI Header Gradient")]
    public sealed class UIHeaderGradient : BaseMeshEffect
    {
        [SerializeField] private Color left = new Color32(142, 232, 207, 255);
        [SerializeField] private Color right = new Color32(85, 188, 216, 255);
        [SerializeField] private RectTransform follow;
        private void LateUpdate()
        {
            if (follow == null)
                return;
            var rect = graphic.rectTransform;
            rect.anchorMin = follow.anchorMin;
            rect.anchorMax = follow.anchorMax;
            rect.pivot = follow.pivot;
            rect.offsetMin = follow.offsetMin + new Vector2(-12, 0);
            rect.offsetMax = follow.offsetMax + new Vector2(12, 0);
        }
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive())
                return;
            var rect = graphic.rectTransform.rect;
            var vertex = new UIVertex();
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                vertex.color *= Color.Lerp(left, right, Mathf.InverseLerp(rect.xMin, rect.xMax, vertex.position.x));
                mesh.SetUIVertex(vertex, i);
            }
        }
    }
}
