using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class LeagueHomeView : MonoBehaviour
    {
        [SerializeField] private Button rival, dismissWeek;
        [SerializeField] private TMP_Text rivalText, joining, weekMessage;
        [SerializeField] private HomeNavigation navigation;
        [SerializeField] private LeaguePanelView panel;
        [SerializeField] private LeagueRevealView walking;
        [SerializeField] private GameObject lastWeek;
        private GameServices services;
        private ChestRevealView chest;
        private ToastView toasts;

        public void Bind(GameServices owner, ChestRevealView chestPopup, ToastView toastView)
        {
            services = owner;
            chest = chestPopup;
            toasts = toastView;
            var league = owner.League;
            if (league == null) return;
            panel.Bind(owner);
            rival.onClick.AddListener(navigation.OpenLeague);
            dismissWeek.onClick.AddListener(league.DismissWeek);
            walking.Wire(() => FinishWalk(false), () => FinishWalk(true));
            league.Changed += Refresh;
            league.Toast += toasts.Show;
            Refresh();
        }

        private void FinishWalk(bool visitLeague)
        {
            if (visitLeague) navigation.OpenLeague();
            else navigation.Close();
            services.League.DismissWalk();
        }

        public void TryChests()
        {
            if (services.League == null || services.League.CanShowChests) chest.ShowPending();
        }

        private void Refresh()
        {
            var league = services.League;
            bool ready = league.Ready;
            joining.gameObject.SetActive(!ready || league.Error != null);
            joining.text = league.Error ?? "Joining league...";
            rival.gameObject.SetActive(ready && league.Error == null);
            if (ready)
            {
                var next = LeagueEngine.FindRival(league.Rows, league.Uid);
                rivalText.text = next.Entry == null ? "You're #1. Defend it."
                    : $"{next.Entry.DisplayName} is {LobbyView.Number(next.Needed)} steps ahead. Go touch grass.";
            }
            panel.Refresh();
            bool week = league.State.weekResultPending;
            bool justOpened = week && !lastWeek.activeSelf;
            lastWeek.SetActive(week);
            if (week)
            {
                weekMessage.text = $"Final rank · #{league.State.lastRank}\n{league.State.lastResult}\n" +
                    services.Rules.pivot.tierNames[league.State.tier - 1];
                if (justOpened) Debug.Log($"STEPVERSE_LEAGUE_LAST_WEEK_POPUP rank={league.State.lastRank} tier={league.State.tier}");
            }
            if (!week && league.PendingWalk != null) walking.Show(league.PendingWalk, services);
            else walking.gameObject.SetActive(false);
            TryChests();
        }

        private void OnDestroy()
        {
            if (services == null || services.League == null) return;
            services.League.Changed -= Refresh;
            services.League.Toast -= toasts.Show;
        }
    }
}
