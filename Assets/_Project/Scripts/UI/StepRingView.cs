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
        private int start, target, displayed, goal;
        private float elapsed, duration;
        private bool initialized;

        public void Bind(DebugPanelView debug) => hold.Held += debug.Toggle;

        public void SetProgress(int steps, RuleSet rules)
        {
            ring.fillAmount = Mathf.Clamp01((float)steps / rules.dailyGoal);
            duration = rules.pivot.stepCountSeconds;
            goal = rules.dailyGoal;
            if (!initialized || steps < displayed)
            {
                initialized = true;
                target = displayed = steps;
                elapsed = duration;
                Render();
                return;
            }

            if (target == steps) return;
            start = displayed;
            target = steps;
            elapsed = 0;
        }

        private void Update()
        {
            if (!initialized || displayed == target) return;
            elapsed += Time.unscaledDeltaTime;
            displayed = elapsed >= duration ? target :
                Mathf.RoundToInt(Mathf.Lerp(start, target, Mathf.SmoothStep(0, 1, elapsed / duration)));
            Render();
        }

        private void Render() =>
            total.text = $"{StepCounterFormat.Number(displayed)}\nof {StepCounterFormat.Number(goal)}";
    }
}
