using System;
using System.Linq;

namespace StepVerse
{
    /// <summary>Validates the normalized display name.</summary>
    public static class NameValidator
    {
        public static (bool Valid, string Name, string Message) Validate(string input, int min, int max, string[] blocked)
        {
            string name = (input ?? "").Trim();
            if (name.Length < min || name.Length > max) return (false, name, $"Use {min}–{max} characters.");
            if (name.Contains("  ") || name.Any(c => !(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' ||
                c >= '0' && c <= '9' || c == '_' || c == ' '))) return (false, name, "Use letters, digits, underscores and single spaces.");
            if (blocked.Any(word => name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0))
                return (false, name, "Choose a friendly name.");
            return (true, name, "");
        }
    }
}