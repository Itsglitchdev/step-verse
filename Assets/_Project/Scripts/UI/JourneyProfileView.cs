using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    /// <summary>Displays the traveler's level, XP progress and saved walking statistics.</summary>
    public sealed class JourneyProfileView : MonoBehaviour
    {
        [SerializeField] private Button close;
        [SerializeField] private Image portrait, xpFill;
        [SerializeField] private TMP_Text handle, level, lifetime, today, currentStreak, longestStreak, reservationStatus;

        private void Awake() => close.onClick.AddListener(() => gameObject.SetActive(false));

        public void Refresh(string displayHandle, Sprite avatar, JourneyProgress progress, System.DateTime date,
            int dailyGoal, bool handlePending)
        {
            portrait.sprite = avatar;
            handle.text = displayHandle;
            level.text = $"Level {progress.Level}";
            xpFill.fillAmount = progress.LevelProgress;
            lifetime.text = JourneyIdentity.Compact(progress.lifetimeSteps);
            today.text = JourneyIdentity.Compact(progress.Today(date).steps);
            currentStreak.text = Days(progress.CurrentStreak(date, dailyGoal));
            longestStreak.text = Days(progress.LongestStreak(dailyGoal));
            reservationStatus.gameObject.SetActive(handlePending);
        }

        private static string Days(int count) => $"{JourneyIdentity.Compact(count)} {(count == 1 ? "day" : "days")}";
    }
}

