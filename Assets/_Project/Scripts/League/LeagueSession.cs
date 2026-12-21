using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace StepVerse
{
    public sealed class WalkingUpdate
    {
        public long Steps;
        public int Before, After, ReadyMask;
        public string[] Names;
        public LeagueEntry Player;
    }

    public sealed class LeagueSession : IDisposable
    {
        private readonly IBackend backend;
        private readonly GameSession game;
        private readonly IClock clock;
        private readonly PivotConfig config;
        private readonly BotModel bots;
        private readonly string handle;
        private readonly StepSyncSchedule schedule = new();
        private readonly Dictionary<string, (int Steps, string Look, string Title)> received = new();
        private readonly Action<string> log;
        private DataNode scores = new(null), presence = new(null), roster = new(null);
        private IDisposable scoreWatch, presenceWatch;
        private bool joining, disposed, sending, dirty = true, metadata, resume = true, blockedWeek;
        private double nextRefresh, nextRetry, lastToast = double.NegativeInfinity;
        private int version;
        private int highestWritten;
        private string scoreScope;
        public LeagueEntry[] Rows { get; private set; } = Array.Empty<LeagueEntry>();
        public string Error { get; private set; }
        public WalkingUpdate PendingWalk { get; private set; }
        public bool Ready { get; private set; }
        public bool CanShowChests => ((Ready && !resume) || Error != null) && !State.weekResultPending && PendingWalk == null;
        public LeagueData State => game.State.league;
        public bool IsMock => backend.IsMock;
        public int Rank => LeagueEngine.Position(Rows, backend.Uid);
        public string Uid => backend.Uid;
        public DateTime Now => clock.Now;
        public event Action Changed;
        public event Action<string> Toast;

        public LeagueSession(IBackend backend, GameSession game, IClock clock, PivotConfig config, string handle, Action<string> log)
        {
            this.backend = backend;
            this.game = game;
            this.clock = clock;
            this.config = config;
            this.handle = handle;
            this.log = log;
            bots = new BotModel(config, game.Items);
            game.Events.StepsChanged += Track;
            game.WardrobeChanged += WardrobeChanged;
            backend.ConnectionChanged += ConnectionChanged;
            Track(game.State.todaySteps, game.State.source);
        }

        private void Track(int steps, StepSource source)
        {
            var day = State.days.Find(entry => entry.key == game.State.dayKey);
            if (day == null)
            {
                day = new LeagueDay { key = game.State.dayKey };
                State.days.Add(day);
            }
            if (steps > 0 && source == StepSource.Simulated && !State.simulatedDays.Contains(day.key))
            {
                State.simulatedDays.Add(day.key);
                metadata = true;
                Dirty();
                game.SaveLocal();
            }
            int capped = Math.Clamp(steps, 0, config.dailyLeagueCap);
            if (capped <= day.steps) return;
            day.steps = capped;
            Dirty();
            game.SaveLocal();
        }

        private void Dirty()
        {
            dirty = true;
            version++;
        }

        private void WardrobeChanged()
        {
            metadata = true;
            Dirty();
        }

        private void ConnectionChanged(bool online)
        {
            if (!online) return;
            nextRetry = 0;
            Dirty();
        }

        public void RequestResume()
        {
            blockedWeek = false;
            resume = true;
            nextRefresh = 0;
        }

        public void Capture()
        {
            if (!Ready || PendingWalk != null) return;
            State.lastSeenRank = Rank;
            State.lastSeenSteps = game.State.lifetimeSteps;
            State.lastSeenAt = SocialData.Now;
            State.lastSeenDayKey = game.State.dayKey;
            State.lastSeenReadyMask = ReadyMask();
            State.lastSeenRows = Rows.ToList();
            game.SaveLocal();
            metadata = true;
            Dirty();
        }

        public void DismissWalk()
        {
            PendingWalk = null;
            Capture();
            Changed?.Invoke();
        }

        public void DismissWeek()
        {
            State.weekResultPending = false;
            game.SaveLocal();
            WardrobeChanged();
            Changed?.Invoke();
        }

        public async void Tick(double time, bool flush = false)
        {
            if (disposed) return;
            string week = WeekKey.From(clock.Now);
            if ((!Ready || State.weekKey != week) && !joining && !blockedWeek && time >= nextRetry)
            {
                await Join(week, time);
                if (disposed) return;
            }
            if (!Ready) return;
            if (time >= nextRefresh || resume)
            {
                nextRefresh = time + config.leagueRefreshSeconds;
                Refresh(time);
            }
            if (sending || (!flush && time < nextRetry) || (!backend.IsMock && !backend.Connected && !flush) ||
                !schedule.ShouldSend(scoreScope, Player().steps, time, dirty, flush, metadata)) return;
            int sendingVersion = version;
            sending = true;
            try
            {
                var player = Player();
                string sendingScope = scoreScope;
                await backend.WriteLeagueScore(State.weekKey, State.groupId, LeagueWire.Score(player), State.tier);
                if (sendingScope == scoreScope) highestWritten = Math.Max(highestWritten, player.steps);
                await backend.WritePlayerLeague(State);
                Error = null;
                schedule.Sent(sendingScope, player.steps, time);
                if (version == sendingVersion) dirty = metadata = false;
            }
            catch (Exception exception)
            {
                nextRetry = time + config.leagueRefreshSeconds;
                Fail("League sync", exception);
                schedule.Sent(scoreScope, Player().steps, time);
            }
            finally { sending = false; }
        }

        private async Task Join(string week, double time)
        {
            joining = true;
            Ready = false;
            Error = null;
            Rows = Array.Empty<LeagueEntry>();
            received.Clear();
            ListenersOff();
            Changed?.Invoke();
            try
            {
                if (!string.IsNullOrEmpty(State.weekKey) && State.weekKey != week &&
                    !string.IsNullOrEmpty(State.groupId) && State.lastProcessedWeekKey != State.weekKey)
                {
                    string lastWeek = State.weekKey;
                    DataNode former;
                    try { former = await backend.ReadLeagueGroup(lastWeek, State.groupId, State.tier); }
                    catch { blockedWeek = true; throw; }
                    if (!backend.IsMock && (!former["bots"].Exists || !former["scores"][backend.Uid].Exists))
                    {
                        blockedWeek = true;
                        throw new InvalidOperationException("Last week's standings are unavailable. Reopen to retry.");
                    }
                    var real = backend.IsMock ? new[] { Player(lastWeek) } : Real(former["scores"], new DataNode(null));
                    var final = LeagueEngine.Rank(GroupPlanner.Fill(real,
                        Roster(former["bots"], State.groupId, lastWeek, WeekKey.Start(lastWeek).AddDays(WeekKey.Days).AddTicks(-1)),
                        config.groupSize));
                    if (LeagueEngine.ApplyWeek(State, lastWeek, LeagueEngine.Position(final, backend.Uid), config))
                    {
                        game.SaveLocal();
                        log($"STEPVERSE_LEAGUE_ROLLOVER week={lastWeek} rank={State.lastRank} result={State.lastResult} tier={State.tier}");
                        Changed?.Invoke();
                    }
                }

                DataNode group;
                if (State.weekKey == week && !string.IsNullOrEmpty(State.groupId))
                {
                    group = await backend.ReadLeagueGroup(week, State.groupId, State.tier);
                    if (!group["info"].Exists)
                    {
                        if (!backend.IsMock) throw new InvalidOperationException("Your league group is unavailable. Reopen to retry.");
                        await Create(week, State.groupId);
                        group = await backend.ReadLeagueGroup(week, State.groupId, State.tier);
                    }
                }
                else
                {
                    var selection = await PickGroup(week);
                    State.weekKey = week;
                    State.groupId = selection.Id;
                    group = selection.Group;
                    game.SaveLocal();
                }
                if (disposed) return;
                scoreScope = State.weekKey + "/" + State.tier + "/" + State.groupId;
                roster = group["bots"];
                scores = group["scores"];
                highestWritten = (int)scores[backend.Uid]["steps"].Number;
                await backend.WriteLeagueScore(week, State.groupId, LeagueWire.Score(Player()), State.tier);
                await backend.WritePlayerLeague(State);
                if (disposed) return;
                scoreWatch = backend.WatchLeagueScores(week, State.groupId, ReceiveScores, State.tier, error =>
                    Fail("League score listener", new InvalidOperationException(error)));
                if (!backend.IsMock) presenceWatch = backend.Watch("presence", value => presence = value);
                Ready = true;
                log($"STEPVERSE_LEAGUE_JOIN week={week} tier={State.tier} group={State.groupId} realCount={group["info"]["realCount"].Number} mode={(IsMock ? "MOCK" : "LIVE")}");
                nextRefresh = 0;
                Refresh(time);
            }
            catch (Exception exception)
            {
                nextRetry = time + config.leagueToastSeconds;
                Fail("Joining league", exception);
            }
            finally { joining = false; }
        }

        private async Task<(string Id, DataNode Group)> PickGroup(string week)
        {
            if (backend.IsMock)
            {
                const string id = "mock";
                var existing = await backend.ReadLeagueGroup(week, id, State.tier);
                if (!existing["info"].Exists) await Create(week, id);
                return (id, await backend.ReadLeagueGroup(week, id, State.tier));
            }
            for (int attempt = 0; attempt < config.leagueJoinAttempts; attempt++)
            {
                var found = await backend.ListLeagueGroups(week, State.tier, config.leagueGroupReadLimit);
                var groups = found.Children.Where(entry => new DataNode(entry.Value)["info"].Exists)
                    .OrderBy(entry => entry.Key, StringComparer.Ordinal).ToArray();
                var mine = groups.FirstOrDefault(entry => new DataNode(entry.Value)["scores"][backend.Uid].Exists);
                if (mine.Key != null) return (mine.Key, new DataNode(mine.Value));
                var counts = groups.Select(entry => (entry.Key, (int)new DataNode(entry.Value)["info"]["realCount"].Number)).ToList();
                string id;
                while ((id = GroupPlanner.Choose(counts, config.maxRealPerGroup)) != null)
                {
                    if (await backend.TryReserveLeagueSeat(week, id, config.maxRealPerGroup, State.tier))
                        return (id, await backend.ReadLeagueGroup(week, id, State.tier));
                    counts.RemoveAll(entry => entry.Key == id);
                }
                int last = groups.Select(entry => entry.Key.StartsWith("g", StringComparison.Ordinal) &&
                    int.TryParse(entry.Key.Substring(1), out int value) ? value : 0).DefaultIfEmpty(0).Max();
                id = "g" + (last + 1).ToString("D6", CultureInfo.InvariantCulture);
                try
                {
                    await Create(week, id);
                    return (id, await backend.ReadLeagueGroup(week, id, State.tier));
                }
                catch (Exception)
                {
                    if (!(await backend.ReadLeagueGroup(week, id, State.tier))["info"].Exists) throw;
                }
            }
            throw new InvalidOperationException("League enrollment is busy. Try again shortly.");
        }

        private Task Create(string week, string id)
        {
            var seedRoster = Enumerable.Range(1, config.leagueBotRosterSize).ToDictionary(
                index => "sim-" + index.ToString("D2", CultureInfo.InvariantCulture),
                index => (object)SocialData.Fields(("seed", Seed(week, id, index))));
            return backend.CreateLeagueGroup(week, id, SocialData.Fields(("createdAt", SocialData.Now),
                ("realCount", backend.IsMock ? 0 : 1)), seedRoster, State.tier);
        }

        private static long Seed(string week, string group, int index) =>
            (long)(StableHash.Of(FormattableString.Invariant($"{week}/{group}/{index}")) & 0x1FFFFFFFFFFFFFUL);

        private IEnumerable<LeagueEntry> Roster(DataNode saved, string group, string week, DateTime now)
        {
            if (saved.Exists)
                return saved.Children.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                    .Select(pair => bots.Evaluate(pair.Key, new DataNode(pair.Value)["seed"].Number, week, now));
            return Enumerable.Range(1, config.leagueBotRosterSize).Select(index => bots.Evaluate(
                "sim-" + index.ToString("D2", CultureInfo.InvariantCulture), Seed(week, group, index), week, now));
        }

        private LeagueEntry Player(string week = null)
        {
            string key = week ?? State.weekKey;
            int score = WeeklyScore.Sum(State.days, key, config.dailyLeagueCap);
            if (week == null) score = Math.Max(score, highestWritten);
            var start = WeekKey.Start(key);
            bool simulatedWeek = State.simulatedDays.Any(day => string.CompareOrdinal(day, Clock.Key(start)) >= 0 &&
                string.CompareOrdinal(day, Clock.Key(start.AddDays(WeekKey.Days))) < 0);
            return new LeagueEntry { id = backend.Uid, handle = handle, steps = score, color = game.State.profileColor,
                look = LookCode.Build(game.State.wardrobe.equipped), title = game.State.wardrobe.equippedTitle ?? "",
                source = simulatedWeek ? "simulated" : SocialData.SourceName(game.State.source), online = backend.Connected };
        }

        private static LeagueEntry[] Real(DataNode data, DataNode status) => data.Children.Select(entry =>
        {
            var row = LeagueWire.DecodeScore(entry.Key, new DataNode(entry.Value));
            row.online = status[entry.Key]["online"].True;
            return row;
        }).ToArray();

        private void ReceiveScores(DataNode snapshot)
        {
            scores = snapshot;
            highestWritten = Math.Max(highestWritten, (int)snapshot[backend.Uid]["steps"].Number);
            foreach (var entry in Real(snapshot, presence).Where(row => row.id != backend.Uid))
            {
                var current = (entry.steps, entry.look, entry.title);
                if (received.TryGetValue(entry.id, out var previous) && previous == current) continue;
                received[entry.id] = current;
                log($"STEPVERSE_LEAGUE_RECEIVED uid={entry.id} handle={entry.handle} score={entry.steps} look={entry.look} title={entry.title}");
            }
            nextRefresh = 0;
        }

        private void Refresh(double time)
        {
            if (disposed) return;
            var player = Player();
            var members = IsMock ? new[] { player } : Real(scores, presence).Where(row => row.id != backend.Uid).Append(player).ToArray();
            var previous = Rows;
            Rows = LeagueEngine.Rank(GroupPlanner.Fill(members, Roster(roster, State.groupId, State.weekKey, clock.Now), config.groupSize));
            int rank = Rank;
            int previousRank = LeagueEngine.Position(previous, backend.Uid);
            if (previous.Length == 0 || previous.Length != Rows.Length || previous.Count(row => row.sim) != Rows.Count(row => row.sim))
                log($"STEPVERSE_LEAGUE_ROWS total={Rows.Length} real={(IsMock ? 0 : members.Length)} sim={Rows.Count(row => row.sim)}");
            if (resume)
            {
                resume = false;
                long delta = Math.Max(0, game.State.lifetimeSteps - State.lastSeenSteps);
                int ready = ReadyMask() & ~(State.lastSeenDayKey == game.State.dayKey ? State.lastSeenReadyMask : 0);
                var changes = LeagueEngine.Passes(State.lastSeenRows, Rows, backend.Uid);
                if (State.lastSeenAt > 0 && LeagueEngine.ShouldReveal(delta, State.lastSeenRank, rank, ready, config.minStepsForReveal))
                {
                    PendingWalk = new WalkingUpdate { Steps = delta, Before = State.lastSeenRank, After = rank, ReadyMask = ready,
                        Player = player, Names = changes.Passed.Concat(changes.PassedBy).Take(config.revealNameLimit)
                            .Select(row => row.DisplayName).ToArray() };
                    log($"STEPVERSE_LEAGUE_REVEAL steps={delta} rankDelta={LeagueEngine.RankDelta(State.lastSeenRank, rank)} names={string.Join(", ", PendingWalk.Names)}");
                }
                if (changes.Passed.Length > 0) game.RecordRivalPass();
            }
            else if (previousRank > 0 && PendingWalk == null)
            {
                var changes = LeagueEngine.Passes(previous, Rows, backend.Uid);
                if (changes.Passed.Length > 0) game.RecordRivalPass();
                if (previousRank != rank) log($"STEPVERSE_LEAGUE_RANK {previousRank}->{rank}");
                if (time - lastToast >= config.leagueToastSeconds)
                {
                    var passed = changes.Passed.FirstOrDefault();
                    var passedBy = changes.PassedBy.FirstOrDefault();
                    if (passed != null || passedBy != null)
                    {
                        lastToast = time;
                        Toast?.Invoke(passed != null ? $"You passed {passed.DisplayName}" :
                            $"{passedBy.DisplayName} passed you. {passedBy.steps - player.steps + 1:N0} steps to take it back.");
                    }
                }
            }
            Changed?.Invoke();
        }

        private int ReadyMask()
        {
            int result = 0;
            for (int index = 0; index < config.chests.Length; index++)
                if (game.Chests?.Status(index) == ChestState.Ready) result |= 1 << index;
            return result;
        }

        private void Fail(string phase, Exception error)
        {
            Error = phase + ": " + error.GetBaseException().Message;
            log("STEPVERSE_LEAGUE_ERROR " + Error);
            Changed?.Invoke();
        }

        private void ListenersOff()
        {
            scoreWatch?.Dispose();
            presenceWatch?.Dispose();
            scoreWatch = presenceWatch = null;
        }

        public void Dispose()
        {
            disposed = true;
            ListenersOff();
            game.Events.StepsChanged -= Track;
            game.WardrobeChanged -= WardrobeChanged;
            backend.ConnectionChanged -= ConnectionChanged;
        }
    }
}
