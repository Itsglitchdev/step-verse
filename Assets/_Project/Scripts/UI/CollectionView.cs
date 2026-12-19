using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class CollectionView : MonoBehaviour
    {
        [SerializeField] private TMP_Text list;
        [SerializeField] private Button close;

        private void Awake() => close.onClick.AddListener(() => gameObject.SetActive(false));

        public void Open(GameServices services)
        {
            var unlocked = services.Session.State.unlocks;
            var entries = new List<string>();
            foreach (var level in services.Rules.levels)
                foreach (string item in level.unlocks)
                    entries.Add(Entry(item, $"Level {level.level}", unlocked.Contains(item)));
            foreach (var streak in services.Rules.streakUnlocks)
                entries.Add(Entry(streak.unlock, $"{streak.days}-day streak", unlocked.Contains(streak.unlock)));
            foreach (string item in unlocked)
                if (item.StartsWith("Daily sticker", System.StringComparison.Ordinal))
                    entries.Add(Entry(item, "", true));
            if (!unlocked.Exists(item => item.StartsWith("Daily sticker", System.StringComparison.Ordinal)))
                entries.Add(Entry("Daily sticker", "Claim all three missions", false));
            list.text = string.Join("\n", entries);
            gameObject.SetActive(true);
        }

        private static string Entry(string item, string condition, bool unlocked) => unlocked
            ? item : $"<color=#8290A0>{item}  ·  {condition}</color>";
    }
}
