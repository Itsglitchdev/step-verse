using UnityEngine;
using TMPro;

namespace StepVerse
{
    /// <summary>Shared parchment and woodland UI styling.</summary>
    [CreateAssetMenu(menuName = "StepVerse/UI Theme")]
    public sealed class UiTheme : ScriptableObject
    {
        [SerializeField] private Color background = new(.12f,.18f,.12f);
        [SerializeField] private Color parchment = new(.98f,.90f,.73f);
        [SerializeField] private Color ink = new(.19f,.24f,.12f);
        [SerializeField] private Color primary = new(.24f,.39f,.12f);
        [SerializeField] private Color muted = new(.59f,.51f,.38f);
        [SerializeField] private Color[] swatches = {new(.58f,.72f,.32f),new(.42f,.72f,.89f),new(.94f,.51f,.25f),new(.94f,.48f,.65f),new(.65f,.55f,.86f)};
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private float pressScale = .95f, pressSeconds = .12f, fadeSeconds = .35f;
        [SerializeField] private int titleSize = 90, bodySize = 39, smallSize = 28, cornerRadius = 24, spacing = 24, buttonHeight = 112;
        public Color Background => background;
        public Color Parchment => parchment;
        public Color Ink => ink;
        public Color Primary => primary;
        public Color Muted => muted;
        public Color[] Swatches => swatches;
        public TMP_FontAsset Font => font;
        public float PressScale => pressScale;
        public float PressSeconds => pressSeconds;
        public float FadeSeconds => fadeSeconds;
        public int TitleSize => titleSize;
        public int BodySize => bodySize;
        public int SmallSize => smallSize;
        public int CornerRadius => cornerRadius;
        public int Spacing => spacing;
        public int ButtonHeight => buttonHeight;
    }
}