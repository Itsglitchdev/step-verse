using UnityEngine;

namespace StepVerse
{
    [ExecuteAlways]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private RectTransform root;
        private Rect previous;
        private Vector2Int resolution;

        private void OnEnable() => Apply();
        private void Update()
        {
            if (previous != Screen.safeArea || resolution.x != Screen.width || resolution.y != Screen.height)
                Apply();
        }

        private void Apply()
        {
            if (root == null || Screen.width <= 0 || Screen.height <= 0)
                return;
            previous = Screen.safeArea;
            resolution = new Vector2Int(Screen.width, Screen.height);
            root.anchorMin = new Vector2(previous.xMin / resolution.x, previous.yMin / resolution.y);
            root.anchorMax = new Vector2(previous.xMax / resolution.x, previous.yMax / resolution.y);
        }
    }
}
