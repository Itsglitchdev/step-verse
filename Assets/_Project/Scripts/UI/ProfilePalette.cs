using UnityEngine;

namespace StepVerse
{
    /// <summary>Resolves saved profile colors against the authored theme.</summary>
    public static class ProfilePalette
    {
        private static UiTheme theme;
        public static void SetTheme(UiTheme value) => theme = value;
        public static Color Color(int index) => theme == null ? UnityEngine.Color.white :
            theme.Swatches[Mathf.Clamp(index, 0, theme.Swatches.Length - 1)];
    }
}