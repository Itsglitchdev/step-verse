using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class PixelFlash : MonoBehaviour
    {
        [SerializeField] private RectTransform view;
        [SerializeField] private Image tint;
        private float remaining;

        public void Show(Vector2 center, float size, Color color)
        {
            view.anchoredPosition = center;
            view.sizeDelta = Vector2.one * size;
            remaining = .3f;
            tint.color = color;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            remaining -= Time.unscaledDeltaTime;
            if (remaining <= 0)
            {
                gameObject.SetActive(false);
                return;
            }
            float t = remaining / .3f;
            view.localScale = Vector3.one * Mathf.Lerp(1, .65f, t);
            var color = tint.color;
            color.a = t * .8f;
            tint.color = color;
        }
    }
}
