using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;

namespace StepVerse.Tests
{
    public sealed class LeagueTests
    {
        private static GameConfig Config => AssetDatabase.LoadAssetAtPath<GameConfig>(
            "Assets/_Project/ScriptableObjects/GameConfig.asset");

        [TestCase(2026, 12, 31, "2026-W53")]
        [TestCase(2027, 1, 1, "2026-W53")]
        [TestCase(2027, 1, 4, "2027-W01")]
        public void IsoWeekAcrossNewYear(int year, int month, int day, string expected) =>
            Assert.That(WeekKey.From(new DateTime(year, month, day)), Is.EqualTo(expected));

        [Test]
        public void MidnightStartsMondayAndHashUsesFixedVectors()
        {
            var monday = new DateTime(2027, 1, 4);
            Assert.That(WeekKey.From(monday.AddMinutes(-1)), Is.EqualTo("2026-W53"));
            Assert.That(WeekKey.Start(WeekKey.From(monday)), Is.EqualTo(monday));
            Assert.That(StableHash.Of("hello"), Is.EqualTo(0xa430d84680aabd0bUL));
            Assert.That(StableHash.Of(""), Is.EqualTo(0xcbf29ce484222325UL));
            var rng = new SplitMix64(0);
            Assert.That(rng.Next(), Is.EqualTo(0xe220a8397b1dcdafUL));
            Assert.That(rng.Next(), Is.EqualTo(0x6e789e6aa1b965f4UL));
        }

        [Test]
        public void BotsAreDeterministicMonotonicAndCappedWithARestDay()
        {
            var config = Config.Rules.pivot;
            var model = new BotModel(config, Config.ItemCatalog.items);
            const string week = "2026-W53";
            var monday = WeekKey.Start(week);
            int previous = 0;
            for (int hour = 0; hour <= 168; hour++)
            {
                var bot = model.Evaluate("sim-01", 15, week, monday.AddHours(hour));
                var again = model.Evaluate("sim-01", 15, week, monday.AddHours(hour));
                Assert.That((bot.steps, bot.look, bot.handle, bot.color), Is.EqualTo((again.steps, again.look, again.handle, again.color)));
                Assert.That(bot.sim, Is.True);
                Assert.That(bot.steps, Is.GreaterThanOrEqualTo(previous));
                previous = bot.steps;
            }
            var totals = Enumerable.Range(0, 7).Select(i => model.Evaluate("sim-01", 15, week, monday.AddDays(i + 1)).steps -
                model.Evaluate("sim-01", 15, week, monday.AddDays(i)).steps).ToArray();
            Assert.That(totals.Count(steps => steps < totals.Max()), Is.EqualTo(1));
            Assert.That(totals.Max(), Is.LessThanOrEqualTo(config.dailyLeagueCap));
            Assert.That(model.Evaluate("sim-02", 72, week, monday.AddDays(7)).steps, Is.Not.EqualTo(previous));
            Assert.That(config.botNames.Length, Is.GreaterThanOrEqualTo(40));
        }

        [Test]
        public void RanksPromotionsRivalsAndPassEvents()
        {
            var config = Config.Rules.pivot;
            var first = new LeagueEntry { id = "a", steps = 100 };
            var me = new LeagueEntry { id = "b", steps = 100 };
            var last = new LeagueEntry { id = "c", steps = 90 };
            var before = LeagueEngine.Rank(new[] { last, me, first });
            Assert.That(before.Select(row => row.id), Is.EqualTo(new[] { "a", "b", "c" }));
            Assert.That(LeagueEngine.FindRival(before, "b").Needed, Is.EqualTo(1));
            Assert.That(LeagueEngine.FindRival(before, "a").Entry, Is.Null);
            var after = LeagueEngine.Rank(new[] { new LeagueEntry { id = "b", steps = 120 },
                first, new LeagueEntry { id = "c", steps = 130 } });
            var passes = LeagueEngine.Passes(before, after, "b");
            Assert.That(passes.Passed.Select(row => row.id), Is.EqualTo(new[] { "a" }));
            Assert.That(passes.PassedBy.Select(row => row.id), Is.EqualTo(new[] { "c" }));
            Assert.That(LeagueEngine.RankDelta(7, 3), Is.EqualTo(4));
            Assert.That(LeagueEngine.Result(5, 1, config), Is.EqualTo(PromotionResult.Promoted));
            Assert.That(LeagueEngine.Result(1, 4, config), Is.EqualTo(PromotionResult.Stayed));
            Assert.That(LeagueEngine.Result(16, 4, config), Is.EqualTo(PromotionResult.Demoted));
            Assert.That(LeagueEngine.Result(20, 1, config), Is.EqualTo(PromotionResult.Stayed));
        }

        [Test]
        public void GroupFillScoreRevealAndRollover()
        {
            var config = Config.Rules.pivot;
            var available = new[] { ("one", 10), ("two", 9), ("three", 0) };
            Assert.That(GroupPlanner.Choose(available, 10), Is.EqualTo("two"));
            Assert.That(GroupPlanner.Choose(available.Take(1), 10), Is.Null);
            var simulated = Enumerable.Range(1, 19).Select(i => new LeagueEntry { id = "sim-" + i, sim = true });
            var fill = GroupPlanner.Fill(new[] { new LeagueEntry(), new LeagueEntry() }, simulated, 20);
            Assert.That(fill.Length, Is.EqualTo(20));
            Assert.That(fill.Count(entry => entry.sim), Is.EqualTo(18));
            Assert.That(fill.Last().id, Is.EqualTo("sim-18"));
            Assert.That(WeeklyScore.Sum(new[] { new LeagueDay { key = "2027-01-04", steps = 50000 },
                new LeagueDay { key = "2027-01-05", steps = 75 }, new LeagueDay { key = "2027-01-03", steps = 150 },
                new LeagueDay { key = "2027-01-05", steps = 50 } }, "2027-W01", 20000), Is.EqualTo(20075));
            Assert.That(LeagueEngine.ShouldReveal(49, 2, 2, 0, 50), Is.False);
            Assert.That(LeagueEngine.ShouldReveal(50, 2, 2, 0, 50), Is.True);
            Assert.That(LeagueEngine.ShouldReveal(0, 2, 1, 0, 50), Is.True);
            Assert.That(LeagueEngine.ShouldReveal(0, 2, 2, 1, 50), Is.True);
            var data = new LeagueData { tier = 1 };
            Assert.That(LeagueEngine.ApplyWeek(data, "2026-W53", 5, config), Is.True);
            Assert.That(LeagueEngine.ApplyWeek(data, "2026-W53", 5, config), Is.False);
            Assert.That(data.tier, Is.EqualTo(2));
            var acknowledged = new LeagueData { tier = 2, lastProcessedWeekKey = "2026-W53", weekResultPending = false };
            Assert.That(LeagueWire.Reconcile(acknowledged, data).weekResultPending, Is.False);
        }

        [Test]
        public async Task MockTypedGroupUsesScopedPathsAndSeatLimit()
        {
            var mock = new MockBackend();
            await mock.SignIn("LeagueCheck");
            await mock.CreateLeagueGroup("2027-W01", "g000001", SocialData.Fields(("realCount", 1), ("createdAt", 1)),
                SocialData.Fields(("sim-01", SocialData.Fields(("seed", 18)))), 2);
            var byTier = await mock.ListLeagueGroups("2027-W01", 2, 10);
            Assert.That(byTier["g000001"]["info"]["realCount"].Number, Is.EqualTo(1));
            Assert.That(await mock.TryReserveLeagueSeat("2027-W01", "g000001", 2, 2), Is.True);
            Assert.That(await mock.TryReserveLeagueSeat("2027-W01", "g000001", 2, 2), Is.False);
            var payload = SocialData.Fields(("steps", 11000), ("look", "beanie.-.-.-"));
            await mock.WriteLeagueScore("2027-W01", "g000001", payload, 2);
            Assert.That((await mock.ReadLeagueGroup("2027-W01", "g000001", 2))["scores"]["leaguecheck"]["look"].Text,
                Is.EqualTo("beanie.-.-.-"));
        }
    }
}
