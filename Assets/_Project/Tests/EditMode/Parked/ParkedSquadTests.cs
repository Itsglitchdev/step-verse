using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;

namespace StepVerse.Tests
{
    [Ignore("Squads are parked in Spec v2. Re-enable the legacy flow to run these tests.")]
    public sealed class ParkedSquadTests
    {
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

        private sealed class MemoryStore : ISaveStore
        {
            private string data;
            public GameState Load() => data == null ? new GameState() : UnityEngine.JsonUtility.FromJson<GameState>(data);
            public void Save(GameState state) => data = UnityEngine.JsonUtility.ToJson(state);
        }
    }
}
