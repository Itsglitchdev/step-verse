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
            Assert.That(schedule.ShouldSend("day", 100, 1, true, false, progressChanged: true), Is.False);
            Assert.That(schedule.ShouldSend("day", 100, 2, true, false, progressChanged: true), Is.True);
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


    }
}
