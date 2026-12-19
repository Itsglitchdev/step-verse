using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class StepRingView : MonoBehaviour
    {
        [SerializeField] private LongPress hold;
        [SerializeField] private Image ring;
        [SerializeField] private TMP_Text total;
        public void Bind(DebugPanelView debug) => hold.Held += debug.Toggle;

        public void SetProgress(int steps, RuleSet rules)
        {
            ring.fillAmount = Mathf.Clamp01((float)steps / rules.dailyGoal);
            total.text = steps > rules.rewardCap
                ? $"{LobbyView.Number(steps)}\nRest day unlocked"
                : $"{LobbyView.Number(steps)}\n/ {LobbyView.Number(rules.dailyGoal)}";
        }
    }
}
