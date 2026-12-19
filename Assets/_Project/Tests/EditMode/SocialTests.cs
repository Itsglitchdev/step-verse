using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;

namespace StepVerse.Tests
{
    public sealed class SocialTests
    {
        [Test]
        public async Task MockLeaderboardUpdatesAndPresenceDisconnects()
        {
            var db = new MockDatabase();
            var a = new MockBackend(db);
            var b = new MockBackend(db);
            await a.SignIn("Alice");
            await b.SignIn("Bobby");
            DataNode board = null;
            using var watch = b.Watch("leaderboard/day", n => board = n, "steps", 20);
            await a.Update(new Dictionary<string, object>
            {
                ["leaderboard/day/alice"] = SocialData.Fields(("steps", 1000), ("source", "simulated"))
            });
            Assert.That(board["alice"]["steps"].Number, Is.EqualTo(1000));
            Assert.That(board["alice"]["source"].Text, Is.EqualTo("simulated"));
            await a.RegisterPresence();
            Assert.That((await b.Read("presence/alice"))["online"].True, Is.True);
            a.SetConnected(false);
            Assert.That((await b.Read("presence/alice"))["online"].True, Is.False);
        }

        [Test]
        public async Task SquadCapacityAndLeaveOpenOneSeat()
        {
            var db = new MockDatabase();
            var backends = Enumerable.Range(0, 5).Select(_ => new MockBackend(db)).ToArray();
            for (int i = 0; i < backends.Length; i++)
                await backends[i].SignIn("Player" + i);
            var squads = backends.Select(b => new SquadService(b)).ToArray();
            string code = await squads[0].Create("Player0", "day", 8000);
            Assert.That(code, Does.Match("^[A-Z]{4}$"));
            for (int i = 1; i < 4; i++)
                Assert.That(await squads[i].Join(code, "day", 8000), Is.EqualTo(code));
            Assert.ThrowsAsync<System.InvalidOperationException>(async () => await squads[4].Join(code, "day", 0));
            Assert.That(SquadService.GoalReached(4, 31999, 8000), Is.False);
            Assert.That(SquadService.GoalReached(4, 32000, 8000), Is.True);
            await squads[1].Leave(code, "day");
            Assert.That((await backends[0].Read($"squads/{code}/members"))["player1"].Exists, Is.False);
            Assert.That(await squads[4].Join(code, "day", 10), Is.EqualTo(code));
            Assert.That((await backends[0].Read($"squads/{code}/members")).Children.Count(), Is.EqualTo(4));
        }

        [Test]
        public void GoalRewardIsPersistedAndAwardedOnce()
        {
            var rules = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/ScriptableObjects/GameConfig.asset").Rules;
            var store = new MemoryStore();
            var clock = new Clock();
            var game = new GameSession(rules, store, clock);
            Assert.That(game.AwardSquadGoal(), Is.True);
            Assert.That(game.AwardSquadGoal(), Is.False);
            var reloaded = new GameSession(rules, store, clock);
            Assert.That(reloaded.AwardSquadGoal(), Is.False);
            Assert.That(reloaded.Ink, Is.EqualTo(25));
            clock.AdvanceDay();
            reloaded.RefreshDay();
            Assert.That(reloaded.AwardSquadGoal(), Is.True);
            Assert.That(reloaded.Ink, Is.EqualTo(25));
        }

        [Test]
        public void ThrottleRequiresTimeAndDeltaAndFlushBypassesBoth()
        {
            var schedule = new StepSyncSchedule();
            Assert.That(schedule.ShouldSend("day", 0, 0, true, false), Is.True);
            schedule.Sent("day", 100, 0);
            Assert.That(schedule.ShouldSend("day", 110, 1.99, true, false), Is.False);
            Assert.That(schedule.ShouldSend("day", 109, 2, true, false), Is.False);
            Assert.That(schedule.ShouldSend("day", 110, 2, true, false), Is.True);
            Assert.That(schedule.ShouldSend("day", 101, 0.1, true, true), Is.True);
            Assert.That(schedule.ShouldSend("day", 101, 2, false, true), Is.False);
        }

        [Test]
        public void ReconcileUsesServerOnTieButPreservesHigherLocalTodayAndServerSpending()
        {
            const string day = "2026-12-19";
            var local = new GameState { dayKey = day, todaySteps = 100, inkSpent = 1 };
            var remote = new GameState { dayKey = day, todaySteps = 100, inkSpent = 4 };
            Assert.That(SocialData.Reconcile(local, remote, day), Is.SameAs(remote));
            local.todaySteps++;
            Assert.That(SocialData.Reconcile(local, remote, day), Is.SameAs(local));
            Assert.That(local.inkSpent, Is.EqualTo(4));
            local.dayKey = "2026-12-18";
            Assert.That(SocialData.Reconcile(local, remote, day), Is.SameAs(remote));
        }

        private sealed class MemoryStore : ISaveStore
        {
            private string data;
            public GameState Load() => data == null ? new GameState() : UnityEngine.JsonUtility.FromJson<GameState>(data);
            public void Save(GameState state) => data = UnityEngine.JsonUtility.ToJson(state);
        }
    }
}
