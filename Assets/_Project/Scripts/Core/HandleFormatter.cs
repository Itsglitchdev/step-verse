namespace StepVerse
{
    /// <summary>Formats a name and tag for storage or TextMeshPro.</summary>
    public static class HandleFormatter
    {
        public static string Plain(string name, string tag) => $"{name}#{tag}";
        public static string Rich(string handle, string color = "#9A866A")
        {
            int split = handle?.LastIndexOf('#') ?? -1;
            return split < 0 ? handle : $"{handle.Substring(0, split)}<color={color}>{handle.Substring(split)}</color>";
        }
    }
}