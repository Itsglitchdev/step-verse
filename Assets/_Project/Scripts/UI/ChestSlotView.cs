using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class ChestSlotView : MonoBehaviour
    {
        [SerializeField] private Button tap;
        [SerializeField] private Image progress, icon, glow;
        [SerializeField] private TMP_Text status, reward;
        [SerializeField] private Color lockedColor, activeColor;
        private AudioManager sounds;
        private PivotConfig settings;
        private float shake;
        public ChestState State { get; private set; }

        public void Bind(AudioManager sounds, PivotConfig config)
        {
            this.sounds = sounds;
            settings = config;
            tap.onClick.AddListener(Shake);
        }

        public void Refresh(int steps, int start, ChestRule rule, bool paid)
        {
            State = ChestStatus.FromSteps(steps, start, rule.steps, paid);
            status.text = State switch
            {
                ChestState.Collected => "COLLECTED",
                ChestState.Reached => "READY",
                ChestState.Filling => StepCounterFormat.Number(rule.steps - steps) + " left",
                _ => StepCounterFormat.Number(rule.steps)
            };
            progress.fillAmount = State == ChestState.Collected ? 1 : Mathf.InverseLerp(start, rule.steps, steps);
            reward.text = $"+{rule.coins} Coins" + (rule.xp > 0 ? $" · +{rule.xp} XP" : "") +
                (rule.dropsItem ? "\nItem" : "");
            tap.interactable = State == ChestState.Reached;
            icon.color = State == ChestState.Locked ? lockedColor : activeColor;
            glow.enabled = State == ChestState.Reached;
        }

        private void Shake()
        {
            if (State != ChestState.Reached) return;
            shake = settings.chestShakeSeconds;
            sounds?.PlayChestShake();
        }

        private void Update()
        {
            if (settings == null) return;
            if (glow.enabled)
            {
                var color = glow.color;
                color.a = Mathf.PingPong(Time.unscaledTime * settings.worldPulseRate, .5f);
                glow.color = color;
            }

            if (shake <= 0) return;
            shake = Mathf.Max(0, shake - Time.unscaledDeltaTime);
            icon.rectTransform.localRotation = Quaternion.Euler(0, 0,
                Mathf.Sin(shake * settings.chestShakeFrequency) * settings.chestShakeAngle *
                shake / settings.chestShakeSeconds);
        }
    }
}
