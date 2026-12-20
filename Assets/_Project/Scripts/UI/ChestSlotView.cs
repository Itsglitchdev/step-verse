using System;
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
        private PivotConfig settings;
        private Action claim;
        [SerializeField] private Sprite closed, opened;
        public ChestState State { get; private set; }

        public void Bind(PivotConfig config, Action claimChest)
        {
            this.claim = claimChest;
            settings = config;
            tap.onClick.AddListener(() => { if (State == ChestState.Ready) claim?.Invoke(); });
        }

        public void Refresh(int steps, int start, ChestRule rule, bool paid)
        {
            State = ChestStatus.FromSteps(steps, start, rule.steps, paid);
            status.text = State switch
            {
                ChestState.Claimed => "COLLECTED",
                ChestState.Ready => "READY",
                ChestState.Filling => StepCounterFormat.Number(rule.steps - steps) + " left",
                _ => StepCounterFormat.Number(rule.steps)
            };
            progress.fillAmount = State == ChestState.Claimed ? 1 : Mathf.InverseLerp(start, rule.steps, steps);
            reward.text = $"+{rule.coins} Coins" + (rule.xp > 0 ? $" · +{rule.xp} XP" : "") +
                (rule.dropsItem ? "\nItem" : "");
            tap.interactable = State == ChestState.Ready;
            icon.color = State == ChestState.Locked ? lockedColor : activeColor;
            glow.enabled = State == ChestState.Ready;
            icon.sprite = State == ChestState.Claimed ? opened : closed;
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


        }
    }
}
