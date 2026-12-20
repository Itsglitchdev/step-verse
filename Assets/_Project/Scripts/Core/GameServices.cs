using System;
using System.Threading.Tasks;
using UnityEngine;

namespace StepVerse
{
    public sealed class GameServices : MonoBehaviour
    {
        public const string HandleKey = "StepVerse.Handle";
        public static GameServices Current { get; private set; }

        [SerializeField] private GameConfig config;
        [SerializeField] private AudioManager audioManager;
        public AudioManager Audio => audioManager;
        public RuleSet Rules => config.Rules;
        public GameSession Session { get; private set; }
        public SocialSession Social { get; private set; }
        public LeagueSession League { get; private set; }
        private Clock clock;
        private int autowalkSteps;
        private float nextAutowalk;
        public SimulatedStepProvider Simulator { get; private set; }
        public StepService Steps { get; private set; }
        public ISaveStore SaveStore { get; private set; }
        public IBackend Backend { get; private set; }
        public string Handle { get; private set; }
        public float AutoSpeed { get; set; }
        public bool SquadMode { get; set; }
        public event Action<string> ProgressLoadFailed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCurrent() => Current = null;

        private void Awake()
        {
            if (Current != null && Current != this)
            {
                Destroy(gameObject);
                return;
            }

            Current = this;
            if (FirebaseStartupTrace.AutoLogin) Application.runInBackground = true;
            DontDestroyOnLoad(gameObject);
        }

        public async Task SignIn(string handle, bool useMock = false)
        {
            Backend = await BackendSession.SignIn(handle, useMock);
            Handle = handle;
            PlayerPrefs.SetString(HandleKey, handle);
            PlayerPrefs.Save();
        }

        public async Task OpenLobby()
        {
            if (Session != null)
                return;

            SaveStore = new PlayerPrefsSaveStore(Handle);
            var saved = SaveStore.Load();
            clock = new Clock(saved.debugDayOffset);
            var initial = new DataNode(null);
            try
            {
                var load = Backend.Read($"users/{Backend.Uid}");
                if (await Task.WhenAny(load, Task.Delay(8000)) != load)
                    throw new TimeoutException("Progress sync timed out.");
                initial = await load;
                if (FirebaseStartupTrace.Probe == "read")
                {
                    await FirebaseStartupTrace.CompleteProbe("read");
                    return;
                }
                saved = SocialData.Reconcile(saved, SocialData.Decode(initial, Rules), clock.DayKey, older =>
                {
                    var previousDay = new GameSession(Rules, SaveStore, clock, older, config.ItemCatalog.items,
                        Backend.Uid, initializeDay: false);
                    return previousDay.SettleUnclaimedChests();
                });
                if (Backend is FirebaseBackend firebase)
                    firebase.StartConnectionMonitoring();
            }
            catch (Exception error)
            {
                FirebaseStartupTrace.Failure("initial remote progress", error);
                if (FirebaseStartupTrace.Probe != null)
                {
                    await FirebaseStartupTrace.CompleteProbe(FirebaseStartupTrace.Probe, 2);
                    return;
                }
                ProgressLoadFailed?.Invoke($"Firebase progress could not be loaded.\n{error.GetBaseException().Message}\nContinuing in MOCK.");
                await Task.Delay(2000);
                Backend = new MockBackend();
                FirebaseStartupTrace.Phase("progress load: MOCK fallback after visible error");
                await Backend.SignIn(Handle);
            }

            Session = new GameSession(Rules, SaveStore, clock, saved, config.ItemCatalog.items, Backend.Uid);
            SaveStore.Save(Session.State);
            audioManager?.SetMuted(Session.State.audioMuted);
            Social = new SocialSession(Backend, Session, Rules, Handle, initial);
            Simulator = new SimulatedStepProvider(clock);
            Steps = new StepService(Session, new StepValidator(Rules), Simulator);
            AutoSpeed = Rules.stepsPerSecond;
            if (!Rules.parkedFeaturesEnabled)
                League = new LeagueSession(Backend, Session, clock, Rules.pivot, Handle, message => Debug.Log(message));
            autowalkSteps = Mathf.Clamp(FirebaseStartupTrace.AutowalkSteps, 0, Rules.pivot.dailyLeagueCap);
            nextAutowalk = Time.unscaledTime + Rules.pivot.debugAutowalkSeconds;
        }

        private void Update()
        {
            if (Session == null)
                return;
            Session.RefreshDay();
            Simulator.Tick(Time.unscaledDeltaTime, AutoSpeed);
            if (autowalkSteps > 0 && Time.unscaledTime >= nextAutowalk && Steps.Source == StepSource.Simulated)
            {
                nextAutowalk = Time.unscaledTime + Rules.pivot.debugAutowalkSeconds;
                Simulator.Add(autowalkSteps);
            }
            Social.Tick(Time.unscaledTime);
            League?.Tick(Time.unscaledTime);
        }

        public void AdvanceLeagueWeek()
        {
            if (League == null || Steps.Source != StepSource.Simulated) return;
            League.Capture();
            var nextMonday = WeekKey.Start(clock.Now).AddDays(WeekKey.Days);
            League.RequestResume();
            clock.AdvanceDays((nextMonday - clock.Now.Date).Days);
            Session.RefreshDay();
            League.Tick(Time.unscaledTime);
        }

        public void SimulateLeagueResume()
        {
            if (League == null || Steps.Source != StepSource.Simulated) return;
            League.Capture();
            League.RequestResume();
            Simulator.Add(Rules.pivot.debugResumeSteps);
            League.Tick(Time.unscaledTime);
        }

        private void OnApplicationPause(bool paused) => SetBackground(paused);
        private void OnApplicationFocus(bool focused) => SetBackground(!focused);

        private void SetBackground(bool background)
        {
            if (!background)
            {
                League?.RequestResume();
                return;
            }
            League?.Capture();
            League?.Tick(Time.unscaledTime, true);
            Social?.Tick(Time.unscaledTime, true);
        }

        private void OnApplicationQuit() => SetBackground(true);

        private void OnDestroy()
        {
            if (Current != this)
                return;
            Steps?.Dispose();
            Social?.Dispose();
            League?.Dispose();
            Current = null;
        }
    }
}
