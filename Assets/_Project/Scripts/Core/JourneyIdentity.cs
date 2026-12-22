using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace StepVerse
{
    /// <summary>Formatting and deterministic handle candidates for a journey profile.</summary>
    public static class JourneyIdentity
    {
        private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        public const int TagSpace = 36 * 36 * 36;

        public static string Compact(long value)
        {
            if (value < 1000) return value.ToString(CultureInfo.InvariantCulture);
            long scale = value >= 1000000000 ? 1000000000 : value >= 1000000 ? 1000000 : 1000;
            string suffix = scale == 1000000000 ? "b" : scale == 1000000 ? "m" : "k";
            decimal shortValue = Math.Floor((decimal)value / scale * 10) / 10;
            return shortValue.ToString("0.#", CultureInfo.InvariantCulture) + suffix;
        }

        public static string NameKey(string name)
        {
            using var hash = SHA256.Create();
            byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(name.Trim().Normalize().ToUpperInvariant()));
            return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }

        public static string Candidate(string name, string identity, int attempt = 0)
        {
            using var hash = SHA256.Create();
            byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(NameKey(name) + "|" + identity));
            uint seed = (uint)bytes[0] << 24 | (uint)bytes[1] << 16 | (uint)bytes[2] << 8 | bytes[3];
            int value = (int)((seed + (uint)attempt) % TagSpace);
            return new string(new[] { Alphabet[value / (36 * 36)], Alphabet[value / 36 % 36], Alphabet[value % 36] });
        }
    }
}

