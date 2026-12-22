using System;
using System.Security.Cryptography;
using UnityEngine;

namespace StepVerse
{
    /// <summary>Persistent installation identity and profile.</summary>
    [Serializable]
    public sealed class GuestIdentity
    {
        [SerializeField] private string key, secret, name, tag, uid, legacyName, pendingEmail;
        [SerializeField] private int color;
        [SerializeField] private bool linked;
        public string Key => key;
        public string Secret => secret;
        public string Name => name;
        public string Tag => tag;
        public string Uid => uid;
        public string LegacyName => legacyName;
        public int Color => color;
        public bool Linked => linked;
        public string PendingEmail => pendingEmail;
        public void RememberPendingEmail(string email) => pendingEmail = email;

        public void MarkLinked()
        {
            linked = true;
            pendingEmail = null;
        }
        public bool Returning => !string.IsNullOrEmpty(uid) && !string.IsNullOrEmpty(tag);
        public string Handle => HandleFormatter.Plain(name, tag);
        public static GuestIdentity Create(string legacy = null) => new GuestIdentity { key = RandomHex(), secret = RandomHex(), legacyName = legacy };
        public void Claim(string displayName, string displayTag, string userId, int colorIndex)
        {
            name = displayName; tag = displayTag; uid = userId; color = colorIndex;
        }
        private static string RandomHex()
        {
            var bytes = new byte[16];
            using var random = RandomNumberGenerator.Create();
            random.GetBytes(bytes);
            return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }
    }
}