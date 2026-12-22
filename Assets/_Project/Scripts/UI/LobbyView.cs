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
        [SerializeField] private TMP_Text coinCounter, streakCounter, profileDetails;
        [SerializeField] private GameObject profile;
        [SerializeField] private Button profileOpen, profileClose;
        [SerializeField] private RectTransform xpFill;
        [SerializeField] private StepRingView stepRing;
        [SerializeField] private WorldStageController world;
        [SerializeField] private ChestRevealView chestReveal;
        [SerializeField] private WardrobeView wardrobe;
        [SerializeField] private LeagueHomeView leagueHome;
        [SerializeField] private StepSettingsView stepSettings;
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
        private static bool openedDevCanvas;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDevLaunch() => openedDevCanvas = false;
        [SerializeField] private Button collectionButton;
        [SerializeField] private CollectionView collection;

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
            world.Bind(services);
            chestReveal.Bind(services);
            wardrobe.Bind(services);
            leagueHome.Bind(services, chestReveal, toasts);
            stepSettings.Bind(services);
            debug.Bind(services, toasts);
            stepRing.Bind(debug);
            if (services.Rules.parkedFeaturesEnabled)
            {
                maps.Bind(toasts);
                squadView.Bind(services);
                soloButton.onClick.AddListener(SelectSolo);
                squadButton.onClick.AddListener(SelectSquad);
            }
            leaderboard.Bind(services);
            leaderboardButton.onClick.AddListener(OpenLeaderboard);
            missionsButton.onClick.AddListener(() => missions.Open(services, toasts));

            collectionButton.onClick.AddListener(() => collection.Open(services));
            mode.text = services.SquadMode ? "Squad" : "Solo";
            if (profileOpen != null)
            {
                profileOpen.onClick.AddListener(OpenProfile);
                profileClose.onClick.AddListener(() => profile.SetActive(false));
            }
            services.Session.Events.LevelUp += LevelUp;
            services.Session.Events.StreakUnlocked += StreakUnlocked;
            services.Session.Events.StepsChanged += Refresh;
            services.Session.Events.MilestoneReached += Milestone;
            services.Social.Toast += toasts.Show;
            services.Social.Changed += RefreshSocial;
            Refresh(services.Session.State.todaySteps, services.Session.State.source);
            services.Social.Start();
            RefreshSocial();
            if (FirebaseStartupTrace.AutoLogin)
                FirebaseStartupTrace.Phase($"Home: ready, backend={(services.Social.IsMock ? "MOCK" : "Firebase")}");
            if (services.Rules.parkedFeaturesEnabled && CanvasLaunch.AutoOpen && !openedDevCanvas)
            {
                openedDevCanvas = true;
                UnityEngine.SceneManagement.SceneManager.LoadScene("MapCanvas");
            }
        }

        private void OnProgressLoadFailed(string message) => loading.text = message;

        private void SelectSolo()
        {
            services.SquadMode = false;
            mode.text = "Solo";
        }

        private void SelectSquad()
        {
            services.SquadMode = true;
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
            RefreshProfile();
            stepRing.SetProgress(steps, services.Rules);
            world.Refresh(steps);
            leagueHome.TryChests();
        }

        private void OpenProfile()
        {
            services.Audio?.PlayTap();
            RefreshProfile();
            profile.SetActive(true);
        }


        private void RefreshProfile()
        {
            var session = services.Session;
            var state = session.State;
            string title = string.IsNullOrEmpty(state.wardrobe.equippedTitle) ? "" : $" · {state.wardrobe.equippedTitle}";
            stats.text = $"{HandleFormatter.Rich(services.Handle)}{title}\nLevel {session.Level}  ·  {Number(state.lifetimeXp)} total XP";
            if (coinCounter != null)
            {
                coinCounter.text = $"{Number(session.Ink)} Coins";
                streakCounter.text = $"{state.streak.count} {(state.streak.count == 1 ? "day" : "days")}";
                profileDetails.text = $"Lifetime steps<pos=69%>{Number(state.lifetimeSteps)}\n" +
                    $"Steps today<pos=69%>{Number(state.todaySteps)}\n" +
                    $"Current streak<pos=69%>{state.streak.count} days\n" +
                    $"Longest streak<pos=69%>{state.longestStreak} days\n" +
                    $"Rest tokens<pos=69%>{state.streak.restTokens}";
            }
            var level = session.Rewards.Levels.ForXp(state.lifetimeXp);
            var next = session.Rewards.Levels.Next(state.lifetimeXp);
            float xp = next == null ? 1f : (float)(state.lifetimeXp - level.xp) / (next.xp - level.xp);
            xpFill.anchorMax = new Vector2(xp, 1);
        }

        private void LevelUp(int level) => toasts.Show($"Level {level} unlocked");
        private void StreakUnlocked(string unlock) => toasts.Show($"Streak unlock · {unlock}");

        private void Milestone(MilestoneRule rule)
        {
            if (services.Session.UsesChests)
                toasts.Show($"{Number(rule.steps)} reached · chest ready");
            else
            {
                services.Audio?.PlayCoin();
                toasts.Show($"{Number(rule.steps)} reached, +{rule.ink} Coins");
            }
        }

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
            services.Session.Events.LevelUp -= LevelUp;
            services.Session.Events.StreakUnlocked -= StreakUnlocked;
            services.Session.Events.StepsChanged -= Refresh;
            services.Session.Events.MilestoneReached -= Milestone;
            services.Social.Toast -= toasts.Show;
            services.Social.Changed -= RefreshSocial;
        }

        internal static string Number(long value) => value.ToString("N0", CultureInfo.InvariantCulture);
    }
}
