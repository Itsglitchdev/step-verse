using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class GremlinView : MonoBehaviour
    {
        [SerializeField] private Image body, head, face, clothing, feet;
        [SerializeField] private Sprite[] poses;

        public void SetPose(int stage) => body.sprite = poses[stage];

        public void Move(float height, float squash)
        {
            var root = (RectTransform)transform;
            root.anchoredPosition = new Vector2(0, height);
            root.localScale = new Vector3(1 + squash, 1 - squash, 1);
        }
    }
}
