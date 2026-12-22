using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    /// <summary>Moves the illustrated switch highlight while keeping both choices visible.</summary>
    public sealed class SwitchTrackView : MonoBehaviour
    {
        [SerializeField] private Toggle toggle;
        [SerializeField] private RectTransform highlight;
        [SerializeField] private TMP_Text off, on;
        [SerializeField] private Color active, inactive;
        [SerializeField] private bool onAtLeft;
        private float position;

        private void OnEnable()
        {
            position = toggle.isOn ? 1f : 0f;
            Render();
        }

        private void Update()
        {
            position = Mathf.MoveTowards(position, toggle.isOn ? 1f : 0f, 9f * Time.unscaledDeltaTime);
            Render();
        }

        private void Render()
        {
            float edge = Mathf.Lerp(.025f, .505f, onAtLeft ? 1f - position : position);
            highlight.anchorMin = new Vector2(edge, .075f);
            highlight.anchorMax = new Vector2(edge + .47f, .925f);
            off.color = Color.Lerp(active, inactive, position);
            on.color = Color.Lerp(inactive, active, position);
        }
    }
}

