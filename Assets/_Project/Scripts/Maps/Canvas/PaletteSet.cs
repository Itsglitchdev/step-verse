using System;
using UnityEngine;

namespace StepVerse
{
    [Serializable]
    public sealed class CanvasPalette
    {
        public string name;
        public string unlock;
        public Color32[] colors;
    }

    [CreateAssetMenu(menuName = "The Next Stop/Palette Set")]
    public sealed class PaletteSet : ScriptableObject
    {
        public CanvasPalette[] palettes;
    }
}
