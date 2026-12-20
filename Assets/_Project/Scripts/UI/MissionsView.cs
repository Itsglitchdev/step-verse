using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class MissionsView : MonoBehaviour
    {
        [SerializeField] private Button close;
        [SerializeField] private TMP_Text[] rows;
        [SerializeField] private Button[] claims;
        [SerializeField] private TMP_Text[] labels;
        [SerializeField] private TMP_Text note;
        private GameServices services;
        private ToastView toasts;
        private int[] selected;

        public void Open(GameServices owner, ToastView toastView)
        {
            services = owner;
            toasts = toastView;
            gameObject.SetActive(true);
            Refresh();
        }

        private void Awake()
        {
            close.onClick.AddListener(() => gameObject.SetActive(false));
            for (int i = 0; i < claims.Length; i++)
            {
                int row = i;
                claims[i].onClick.AddListener(() => Claim(row));
            }
        }

        private void Update()
        {
            if (services != null)
                Refresh();
        }

        private void Refresh()
        {
            var session = services.Session;
            var state = session.State;
            selected = session.Missions.Select(state.dayKey);
            for (int i = 0; i < selected.Length; i++)
            {
                int index = selected[i];
                var rule = services.Rules.ActiveMissions[index];
                long value = session.Missions.Progress(state, index, services.SquadMode, services.Social.SquadSteps);
                long target = session.Missions.Target(index, services.SquadMode, services.Social.MemberCount);
                bool claimed = session.Missions.IsClaimed(state, index);
                rows[i].text = $"{rule.name}\n{LobbyView.Number(Math.Min(value, target))} / {LobbyView.Number(target)}";
                claims[i].interactable = !claimed && value >= target;
                labels[i].text = claimed ? "Claimed" : $"Claim +{rule.ink} Coins";
                if (!services.Rules.parkedFeaturesEnabled && (index == 1 || index == 2 || index == 4) && value < target)
                    labels[i].text = "Coming later";
            }
            note.text = session.Missions.IsBonusClaimed(state) ? "Daily sticker unlocked" : $"Claim all three for +{services.Rules.allMissionsInk} Coins and a sticker";
        }

        private void Claim(int row)
        {
            var social = services.Social;
            if (!services.Session.ClaimMission(selected[row], services.SquadMode, social.SquadSteps, social.MemberCount))
                return;
            social.RequestProgressSync();
            toasts.Show($"+{services.Rules.ActiveMissions[selected[row]].ink} Coins · mission claimed");
            Refresh();
        }
    }
}
