using System;
using System.Linq;
using UnityEngine;

namespace StepVerse
{
    /// <summary>Separates guest and progress storage by launch profile.</summary>
    public static class GuestStore
    {
        /// <summary>The base PlayerPrefs key for the current guest identity.</summary>
        public const string GuestKey = "StepVerse.Guest";
        public static string OverrideProfile { get; set; }
        public static string Profile => OverrideProfile ?? Environment.GetCommandLineArgs()
            .FirstOrDefault(arg => arg.StartsWith("-profile=", StringComparison.OrdinalIgnoreCase))?.Substring(9);
        public static string Scoped(string key) => string.IsNullOrEmpty(Profile) ? key : key + "_" + Profile;
        public static GuestIdentity LoadOrCreate()
        {
            string key = Scoped(GuestKey);
            var guest = JsonUtility.FromJson<GuestIdentity>(PlayerPrefs.GetString(key, "{}"));
            if (!string.IsNullOrEmpty(guest?.Key)) return guest;
            string legacy = PlayerPrefs.GetString(Scoped(GameServices.HandleKey), "");
            if (string.IsNullOrEmpty(legacy) && !string.IsNullOrEmpty(Profile)) legacy = Profile;
            guest = GuestIdentity.Create(legacy);
            Save(guest);
            return guest;
        }
        public static void Save(GuestIdentity guest)
        {
            PlayerPrefs.SetString(Scoped(GuestKey), JsonUtility.ToJson(guest));
            PlayerPrefs.Save();
        }
    }
}