using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class DebugPanelView : MonoBehaviour
    {
        [SerializeField] private Button[] increments, stageButtons;
        [SerializeField] private TMP_Text[] incrementLabels;
        [SerializeField] private Button auto, reset, advance, close, resetWardrobe, grantWardrobe, claimChests;
        [SerializeField] private Button advanceWeek, simulateResume, leagueIncrement;
        [SerializeField] private TMP_Text autoLabel;
        [SerializeField] private TMP_InputField speed;
        private GameServices services;
        private ToastView toasts;

        public void Bind(GameServices owner, ToastView toastView)
        {
            services = owner;
            toasts = toastView;
            for (int i = 0; i < increments.Length; i++)
            {
                int amount = owner.Rules.simulatedIncrements[i];
                incrementLabels[i].text = "+" + LobbyView.Number(amount);
                increments[i].onClick.AddListener(() => owner.Simulator.Add(amount));
            }

            auto.onClick.AddListener(() =>
            {
                owner.Simulator.AutoWalk = !owner.Simulator.AutoWalk;
                autoLabel.text = owner.Simulator.AutoWalk ? "Auto-walk on" : "Auto-walk off";
            });
            speed.text = owner.Rules.stepsPerSecond.ToString(CultureInfo.InvariantCulture);
            speed.onEndEdit.AddListener(value =>
            {
                if (int.TryParse(value, out int parsed))
                    owner.AutoSpeed = Mathf.Clamp(parsed, 1, 99);
                speed.text = owner.AutoSpeed.ToString(CultureInfo.InvariantCulture);
            });
            reset.onClick.AddListener(() => { toasts.Clear(); owner.Simulator.ResetDay(); });
            advance.gameObject.SetActive(Debug.isDebugBuild);
            advance.onClick.AddListener(() => { toasts.Clear(); owner.Simulator.AdvanceDay(); });
            for (int i = 0; i < stageButtons.Length; i++)
            {
                int steps = owner.Rules.pivot.worldStageThresholds[i];
                stageButtons[i].onClick.AddListener(() => SetStage(steps));
            }
            resetWardrobe.onClick.AddListener(() => owner.Session.DebugWardrobe(false));
            grantWardrobe.onClick.AddListener(() => owner.Session.DebugWardrobe(true));
            claimChests.onClick.AddListener(() =>
            {
                for (int i = 0; i < owner.Rules.pivot.chests.Length; i++)
                    owner.Session.ClaimChest(i);
            });
            advanceWeek.onClick.AddListener(owner.AdvanceLeagueWeek);
            simulateResume.onClick.AddListener(owner.SimulateLeagueResume);
            leagueIncrement.onClick.AddListener(() => owner.Simulator.Add(owner.Rules.pivot.debugLeagueIncrement));
            close.onClick.AddListener(Toggle);
        }

        private void SetStage(int steps)
        {
            if (services.Steps.Source != StepSource.Simulated) return;
            services.Simulator.AutoWalk = false;
            autoLabel.text = "Auto-walk off";
            toasts.Clear();
            if (services.Session.State.todaySteps > steps)
                services.Simulator.ResetDay();
            services.Simulator.Add(steps - services.Session.State.todaySteps);
        }

        public void Toggle()
        {
            if (services.Steps.Source != StepSource.Simulated)
                return;
            bool show = !gameObject.activeSelf;
            gameObject.SetActive(show);
            toasts.ShowAboveDebug(show);
        }
    }
}
