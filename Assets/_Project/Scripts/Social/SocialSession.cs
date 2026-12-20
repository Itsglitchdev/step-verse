using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace StepVerse
{
    public sealed class SocialSession : IDisposable
    {
        private readonly IBackend backend;
        private readonly GameSession game;
        private readonly RuleSet rules;
        private readonly string handle;
        private readonly long created;
        private readonly StepSyncSchedule schedule = new();
        private readonly SquadService squads;
        private readonly Queue<(string Path, object Data)> feedQueue = new();
        private readonly List<IDisposable> dayListeners = new();
        private readonly List<IDisposable> squadListeners = new();
        private readonly HashSet<string> seenFeed = new();
        private string day;
        private int changeVersion = 1;
        private int sentVersion;
        private int rewardVersion;
        private bool sending;
        private bool started;
        private bool writingCanvas;
        private string syncedDay;
        private bool disposed;
        private bool immediate = true;
        private bool seenInitialFeed;
        private double nextRetry;
        private DataNode members = new(null);
        private DataNode daily = new(null);

        public event Action Changed;
        public event Action<string> Toast;
        public string Squad { get; private set; }
        public bool Connected => backend.Connected;
        public bool IsMock => backend.IsMock;
        public string Uid => backend.Uid;
        public DataNode Leaderboard { get; private set; } = new(null);
        public DataNode OwnRow { get; private set; } = new(null);
        public DataNode Presence { get; private set; } = new(null);
        public DataNode SquadTotals { get; private set; } = new(null);

        public IEnumerable<(string Uid, long Steps)> Members =>
            members.Children.Where(p => p.Value is true).Select(p => (p.Key, daily[p.Key].Number));
        public int MemberCount => Members.Count();
        public long SquadSteps => Members.Sum(p => p.Steps);

        public SocialSession(IBackend backend, GameSession game, RuleSet rules, string handle, DataNode initial)
        {
            this.backend = backend;
            this.game = game;
            this.rules = rules;
            this.handle = handle;
            created = initial["profile"]["createdAt"].Exists ? initial["profile"]["createdAt"].Number : SocialData.Now;
            Squad = rules.parkedFeaturesEnabled ? initial["squadId"].Text : "";
            squads = new SquadService(backend);
        }

        public void Start()
        {
            if (started)
                return;
            started = true;
            game.Events.StepsChanged += OnSteps;
            game.Events.MilestoneReached += OnMilestone;
            game.WardrobeChanged += OnRewardChanged;
            if (game.Chests != null) game.Chests.ChestClaimed += OnChestClaimed;
            backend.ConnectionChanged += OnConnection;
            WatchDay();
            if (Connected)
                OnConnection(true);
        }

        private async void OnConnection(bool connected)
        {
            immediate = true;
            Changed?.Invoke();
            if (!connected)
                return;
            try
            {
                await backend.RegisterPresence();
            }
            catch (Exception error)
            {
                new Logger().Warning($"Presence: {error.GetBaseException().Message}");
            }
        }

        private void OnSteps(int steps, StepSource source)
        {
            changeVersion++;
            if (game.State.dayKey != day)
            {
                immediate = true;
                WatchDay();
            }
        }

        private void OnRewardChanged() => rewardVersion = changeVersion;
        private void OnChestClaimed(ChestReceipt receipt) => OnRewardChanged();

        private void OnMilestone(MilestoneRule rule)
        {
            bool goal = rule.steps == rules.dailyGoal;
            string type = goal ? "daily-goal" : "milestone";
            string message = goal ? $"{handle} reached the daily goal. Respect."
                : $"{handle} just hit {rule.steps:N0}. Respect.";
            feedQueue.Enqueue(($"feed/{day}", SocialData.Fields(("uid", Uid), ("handle", handle),
                ("type", type), ("text", message), ("t", SocialData.Now))));
        }

        private void WatchDay()
        {
            Clear(dayListeners);
            day = game.State.dayKey;
            seenInitialFeed = false;
            seenFeed.Clear();
            dayListeners.Add(backend.Watch($"leaderboard/{day}", value =>
            {
                Leaderboard = value;
                Changed?.Invoke();
            }, "steps", 20));
            dayListeners.Add(backend.Watch($"leaderboard/{day}/{Uid}", value =>
            {
                OwnRow = value;
                Changed?.Invoke();
            }));
            dayListeners.Add(backend.Watch("presence", value =>
            {
                Presence = value;
                Changed?.Invoke();
            }));
            if (rules.parkedFeaturesEnabled)
                dayListeners.Add(backend.Watch($"squadDaily/{day}", value =>
            {
                SquadTotals = value;
                Changed?.Invoke();
            }));
            dayListeners.Add(backend.Watch($"feed/{day}", value =>
            {
                foreach (var item in value.Children.OrderBy(p => new DataNode(p.Value)["t"].Number))
                {
                    var entry = new DataNode(item.Value);
                    if (seenFeed.Add(item.Key) && seenInitialFeed && entry["uid"].Text != Uid)
                        Toast?.Invoke(entry["text"].Text);
                }
                seenInitialFeed = true;
            }, "t", 30));
            WatchSquad();
        }

        private void WatchSquad()
        {
            Clear(squadListeners);
            members = daily = new DataNode(null);
            if (!string.IsNullOrEmpty(Squad))
            {
                squadListeners.Add(backend.Watch($"squads/{Squad}/members", value =>
                {
                    members = value;
                    CheckSquadGoal();
                }));
                squadListeners.Add(backend.Watch($"squadDaily/{day}/{Squad}", value =>
                {
                    daily = value;
                    CheckSquadGoal();
                }));
            }
            Changed?.Invoke();
        }

        private void CheckSquadGoal()
        {
            if (members[Uid].True && SquadService.GoalReached(MemberCount, SquadSteps, rules.squadStepsPerMember)
                && game.AwardSquadGoal())
            {
                immediate = true;
                Toast?.Invoke($"Squad goal reached, +{rules.squadGoalInk} Coins");
            }
            Changed?.Invoke();
        }

        public async Task CreateSquad()
        {
            RequireAvailableSquadAction();
            Squad = await squads.Create(handle, day, game.State.todaySteps);
            WatchSquad();
        }

        public async Task JoinSquad(string code)
        {
            RequireAvailableSquadAction();
            Squad = await squads.Join(code, day, game.State.todaySteps);
            WatchSquad();
        }

        public async Task LeaveSquad()
        {
            if (!Connected)
                throw new InvalidOperationException("Reconnect before leaving the squad.");
            if (string.IsNullOrEmpty(Squad))
                return;
            await squads.Leave(Squad, day);
            Squad = "";
            WatchSquad();
        }

        private void RequireAvailableSquadAction()
        {
            if (!Connected)
                throw new InvalidOperationException("Reconnect before changing squads.");
            if (!string.IsNullOrEmpty(Squad))
                throw new InvalidOperationException("Leave your current squad first.");
        }

        public void RequestProgressSync() => immediate = true;

        public async Task WithCanvasWrite(double time, Func<Task> write)
        {
            if (writingCanvas || !Connected)
                throw new InvalidOperationException("Reconnect before painting.");
            writingCanvas = true;
            try
            {
                var deadline = DateTime.UtcNow.AddSeconds(4);
                while (sending && Connected && DateTime.UtcNow < deadline)
                    await Task.Delay(15);
                if (sending || !Connected)
                    throw new InvalidOperationException("Progress sync is pending. Please try again.");
                if (syncedDay != game.State.dayKey)
                    await Sync(time, true, true);
                if (!Connected || syncedDay != game.State.dayKey)
                    throw new InvalidOperationException("Progress sync is pending. Please try again.");
                await write();
            }
            finally
            {
                writingCanvas = false;
            }
        }

        public async void Tick(double time, bool flush = false) => await Sync(time, flush);

        private async Task Sync(double time, bool flush, bool insideCanvas = false)
        {
            if (disposed || sending || (writingCanvas && !insideCanvas) || (!Connected && !flush) || (!flush && time < nextRetry))
                return;

            var state = game.State;
            bool due = schedule.ShouldSend(state.dayKey, state.todaySteps, time, changeVersion != sentVersion,
                flush || immediate, rewardVersion > sentVersion);
            if (!due && feedQueue.Count == 0)
                return;

            sending = true;
            try
            {
                if (due)
                {
                    int version = changeVersion;
                    string updateDay = state.dayKey;
                    int updateSteps = state.todaySteps;
                    immediate = false;
                    await backend.Update(SocialData.Snapshot(Uid, handle, Squad, created, game));
                    sentVersion = version;
                    schedule.Sent(updateDay, updateSteps, time);
                    syncedDay = updateDay;
                }

                while (feedQueue.Count > 0)
                {
                    var entry = feedQueue.Peek();
                    await backend.Publish(entry.Path, entry.Data);
                    feedQueue.Dequeue();
                }
            }
            catch (Exception error)
            {
                nextRetry = time + 2;
                new Logger().Warning($"Social sync: {error.GetBaseException().Message}");
            }
            finally
            {
                sending = false;
            }
        }

        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;
            game.Events.StepsChanged -= OnSteps;
            game.Events.MilestoneReached -= OnMilestone;
            game.WardrobeChanged -= OnRewardChanged;
            if (game.Chests != null) game.Chests.ChestClaimed -= OnChestClaimed;
            backend.ConnectionChanged -= OnConnection;
            Clear(dayListeners);
            Clear(squadListeners);
        }

        private static void Clear(List<IDisposable> subscriptions)
        {
            foreach (var item in subscriptions)
                item.Dispose();
            subscriptions.Clear();
        }
    }
}
