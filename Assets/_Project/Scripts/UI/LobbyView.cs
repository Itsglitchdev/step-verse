using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepVerse
{
    public sealed class LobbyView : MonoBehaviour
    {
        [SerializeField] private GameObject content;
        [SerializeField] private TMP_Text loading;
        [SerializeField] private TMP_Text stats;
        [SerializeField] private RectTransform xpFill;
        [SerializeField] private StepRingView stepRing;
        [SerializeField] private DebugPanelView debug;
        [SerializeField] private ToastView toasts;
        [SerializeField] private ConnectionChipView connection;
        [SerializeField] private Button soloButton, squadButton, leaderboardButton, missionsButton;
        [SerializeField] private TMP_Text mode;
        [SerializeField] private SquadView squadView;
        [SerializeField] private LeaderboardView leaderboard;
        [SerializeField] private MissionsView missions;
        [SerializeField] private MapCarouselView maps;
        private GameServices services;
        private bool squad;

        private async void Start()
        {
            services = GameServices.Current;
            if (services == null || services.Backend == null)
                return;
            content.SetActive(false);
            loading.gameObject.SetActive(true);
            services.ProgressLoadFailed += OnProgressLoadFailed;
            await services.OpenLobby();
            if (this == null)
                return;
            services.ProgressLoadFailed -= OnProgressLoadFailed;
            if (services.Session == null)
                return;

            loading.gameObject.SetActive(false);
            content.SetActive(true);
            debug.Bind(services, toasts);
            stepRing.Bind(debug);
            maps.Bind(toasts);
            squadView.Bind(services);
            leaderboard.Bind(services);
            soloButton.onClick.AddListener(SelectSolo);
            squadButton.onClick.AddListener(SelectSquad);
            leaderboardButton.onClick.AddListener(OpenLeaderboard);
            missionsButton.onClick.AddListener(() => missions.Open(services.Rules, services.Session.State.dayKey, squad));

            services.Session.Events.StepsChanged += Refresh;
            services.Session.Events.MilestoneReached += Milestone;
            services.Social.Toast += toasts.Show;
            services.Social.Changed += RefreshSocial;
            Refresh(services.Session.State.todaySteps, services.Session.State.source);
            services.Social.Start();
            RefreshSocial();
            if (FirebaseStartupTrace.AutoLogin)
                FirebaseStartupTrace.Phase($"Lobby: ready, backend={(services.Social.IsMock ? "MOCK" : "Firebase")}");
        }

        private void OnProgressLoadFailed(string message) => loading.text = message;

        private void SelectSolo()
        {
            squad = false;
            mode.text = "Solo";
        }

        private void SelectSquad()
        {
            squad = true;
            mode.text = "Squad";
            leaderboard.Close();
            squadView.Open();
        }

        private void OpenLeaderboard()
        {
            squadView.Close();
            leaderboard.Open();
        }

        private void Refresh(int steps, StepSource source)
        {
            var session = services.Session;
            var state = session.State;
            stats.text = $"{services.Handle}   /   LV {session.Level}   /   {Number(state.lifetimeXp)} XP\n" +
                         $"{session.Ink} ink      ·      {state.streak.count} day streak";
            var level = session.Rewards.Levels.ForXp(state.lifetimeXp);
            var next = session.Rewards.Levels.Next(state.lifetimeXp);
            float xp = next == null ? 1f : (float)(state.lifetimeXp - level.xp) / (next.xp - level.xp);
            xpFill.anchorMax = new Vector2(xp, 1);
            stepRing.SetProgress(steps, services.Rules);
        }

        private void Milestone(MilestoneRule rule) => toasts.Show($"{Number(rule.steps)} reached, +{rule.ink} ink");

        private void RefreshSocial()
        {
            var social = services.Social;
            connection.SetState(social.IsMock, social.Connected);
            leaderboard.Refresh();
            squadView.Refresh();
        }

        private void OnDestroy()
        {
            if (services != null)
                services.ProgressLoadFailed -= OnProgressLoadFailed;
            if (services == null || services.Session == null)
                return;
            services.Session.Events.StepsChanged -= Refresh;
            services.Session.Events.MilestoneReached -= Milestone;
            services.Social.Toast -= toasts.Show;
            services.Social.Changed -= RefreshSocial;
        }

        internal static string Number(long value) => value.ToString("N0", CultureInfo.InvariantCulture);
    }
}
