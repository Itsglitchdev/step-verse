using System.Collections.Generic;

namespace StepVerse
{
    /// <summary>Produces deterministic candidate tags without repeating a candidate.</summary>
    public static class TagGenerator
    {
        public const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        public static IEnumerable<string> Candidates(string guestKey, string normalizedName, int count)
        {
            var random = new SplitMix64(StableHash.Of(guestKey + "/" + normalizedName));
            var seen = new HashSet<string>();
            while (seen.Count < count)
            {
                string tag = new string(new[] { Alphabet[random.Index(Alphabet.Length)], Alphabet[random.Index(Alphabet.Length)],
                    Alphabet[random.Index(Alphabet.Length)] });
                if (seen.Add(tag)) yield return tag;
            }
        }
        public static string Normalize(string name) => name.ToLowerInvariant().Replace(' ', '_');
    }
}