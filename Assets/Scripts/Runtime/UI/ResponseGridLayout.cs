using UnityEngine;
using UnityEngine.UI;
namespace ClassroomPrototype
{
    [RequireComponent(typeof(GridLayoutGroup)), DisallowMultipleComponent]
    public sealed class ResponseGridLayout : MonoBehaviour
    {
        private GridLayoutGroup grid;
        private void Awake() => grid = GetComponent<GridLayoutGroup>();
        private void OnEnable() => Canvas.preWillRenderCanvases += Refresh;
        private void OnDisable() => Canvas.preWillRenderCanvases -= Refresh;
        private void LateUpdate() => Refresh();
        private void Refresh()
        {
            if (grid == null)
                grid = GetComponent<GridLayoutGroup>();
            var rect = ((RectTransform)transform).rect;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 1;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            int rows = 0;
            foreach (Transform child in transform)
                if (child.gameObject.activeSelf)
                    rows++;
            rows = Mathf.Max(1, rows);
            grid.cellSize = new Vector2(Mathf.Max(1, rect.width - grid.padding.horizontal),
                Mathf.Max(1, (rect.height - grid.padding.vertical - grid.spacing.y * (rows - 1)) / rows));
        }
    }
}
