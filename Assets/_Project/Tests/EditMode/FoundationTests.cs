using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace StepVerse.Tests
{
    public sealed class FoundationTests
    {
        private RuleSet rules;
        private RewardEngine rewards;
        private StepValidator validator;

        [SetUp]
        public void SetUp()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/ScriptableObjects/GameConfig.asset");
            Assert.That(config, Is.Not.Null);
            rules = config.Rules;
            rewards = new RewardEngine(rules);
            validator = new StepValidator(rules);
        }

        [TestCase(0, 0, 0)]
        [TestCase(2500, 25, 250)]
        [TestCase(5000, 50, 500)]
        [TestCase(7500, 75, 750)]
        [TestCase(10000, 100, 1000)]
        [TestCase(19999, 199, 1999)]
        [TestCase(20000, 200, 2000)]
        [TestCase(25000, 200, 2000)]
        public void StepRewardsAreFlooredAndCapped(int steps, int ink, int xp)
        {
            Assert.That(rewards.InkFromSteps(steps), Is.EqualTo(ink));
            Assert.That(rewards.XpFromSteps(steps), Is.EqualTo(xp));
        }

        [TestCase(2500, 0)]
        [TestCase(5000, 1)]
        [TestCase(7500, 2)]
        [TestCase(10000, 3)]
        public void MilestoneThresholdIsInclusive(int steps, int index)
        {
            Assert.That(rewards.NewMilestones(steps - 2, steps - 1, 0), Is.EqualTo(MilestoneSet.None));
            var bit = rewards.NewMilestones(steps - 1, steps, 0);
            Assert.That(bit, Is.EqualTo(RewardEngine.Bit(index)));
            Assert.That(rewards.NewMilestones(steps - 1, steps, bit), Is.EqualTo(MilestoneSet.None));
        }

        [Test]
        public void MultiMilestoneJumpIsOrderedAndCannotPayAgain()
        {
            var clock = new FakeClock();
            var save = new MemoryStore();
            var session = new GameSession(rules, save, clock);
            var reached = new List<int>();
            session.Events.MilestoneReached += milestone => reached.Add(milestone.steps);
            session.Record(10000, StepSource.Simulated);
            session.Record(0, StepSource.Simulated);
            Assert.That(reached, Is.EqualTo(new[] { 2500, 5000, 7500, 10000 }));
            Assert.That(session.State.milestoneMask, Is.EqualTo(15));
            Assert.That(session.Ink, Is.EqualTo(215));
            Assert.That(session.State.lifetimeXp, Is.EqualTo(1100));
            Assert.That(session.State.streak.count, Is.EqualTo(1));
            Assert.That(session.State.megaStamps, Is.EqualTo(1));

            var reloaded = new GameSession(rules, save, clock);
            reloaded.Record(100, StepSource.Simulated);
            Assert.That(reloaded.Ink, Is.EqualTo(216));
            Assert.That(reloaded.State.lifetimeXp, Is.EqualTo(1110));
            Assert.That(reloaded.State.megaStamps, Is.EqualTo(1));
            Assert.That(rewards.NewMilestones(0, 10000, (MilestoneSet)reloaded.State.milestoneMask), Is.EqualTo(MilestoneSet.None));
        }

        [Test]
        public void LevelAndUnlockLookupUseEveryBoundary()
        {
            int[] thresholds = { 0, 1000, 2500, 5000, 8000, 12000, 17000, 23000, 30000, 40000 };
            for (int i = 0; i < thresholds.Length; i++)
            {
                Assert.That(rewards.LevelForXp(thresholds[i]), Is.EqualTo(i + 1));
                if (i > 0)
                    Assert.That(rewards.LevelForXp(thresholds[i] - 1), Is.EqualTo(i));
            }

            Assert.That(rewards.Levels.UnlocksForXp(1000), Does.Contain("Hoodie skin"));
            Assert.That(rewards.Levels.UnlocksForXp(999), Does.Not.Contain("Hoodie skin"));
            Assert.That(rewards.Levels.Next(40000), Is.Null);
        }

        [Test]
        public void StreakEarnsTokenAndCapsBonus()
        {
            var goal = rewards.ApplyDay(new StreakState { count = 6 }, true, false);
            Assert.That(goal.State.count, Is.EqualTo(7));
            Assert.That(goal.State.restTokens, Is.EqualTo(1));
            Assert.That(goal.BonusInk, Is.EqualTo(35));
            Assert.That(rewards.ApplyDay(goal.State, true, true).BonusInk, Is.EqualTo(35));
        }

        [Test]
        public void MissConsumesOneRestTokenThenResetsStreak()
        {
            var missed = rewards.ApplyDay(new StreakState { count = 7, restTokens = 1 }, false, true);
            Assert.That(missed.State.count, Is.EqualTo(7));
            Assert.That(missed.State.restTokens, Is.Zero);
            Assert.That(missed.BonusInk, Is.Zero);
            Assert.That(rewards.ApplyDay(missed.State, false, false).State.count, Is.Zero);
        }

        [Test]
        public void RolloverAndResetPreservePriorDays()
        {
            var clock = new FakeClock();
            var save = new MemoryStore();
            var first = new GameSession(rules, save, clock);
            first.Record(10000, StepSource.Simulated);
            clock.Now = clock.Now.AddDays(1);
            var second = new GameSession(rules, save, clock);
            Assert.That(second.State.todaySteps, Is.Zero);
            Assert.That(second.State.milestoneMask, Is.Zero);
            Assert.That(second.State.streak.count, Is.EqualTo(1));
            second.Record(10000, StepSource.Simulated);
            second.ResetDay();
            Assert.That(second.State.lifetimeXp, Is.EqualTo(1100));
            Assert.That(second.State.lifetimeSteps, Is.EqualTo(10000));
            Assert.That(second.State.streak.count, Is.EqualTo(1));
            Assert.That(second.State.unlocks, Does.Contain("Hoodie skin"));
            clock.Now = clock.Now.AddDays(1);
            second.RefreshDay();
            Assert.That(second.State.streak.count, Is.Zero);
        }

        [Test]
        public void RateLimitDropsLiveExcess()
        {
            var result = validator.Validate(0, 15, 2.5, StepSource.Sensor, false);
            Assert.That(result.Accepted, Is.EqualTo(10));
            Assert.That(result.Source, Is.EqualTo(StepSource.Sensor));
        }

        [TestCase(100, 8, 32)]
        [TestCase(15, 8, 15)]
        [TestCase(15, 0, 0)]
        public void CatchUpIsBoundedByReadingAndElapsedTime(int delta, double seconds, int expected)
        {
            Assert.That(validator.Validate(0, delta, seconds, StepSource.HealthConnect, true).Accepted, Is.EqualTo(expected));
        }

        [Test]
        public void AboveCapStepsAreVisibleButNotRewardable()
        {
            var result = validator.Validate(19999, 1000, 0, StepSource.Simulated, false);
            Assert.That(result.Accepted, Is.EqualTo(1000));
            Assert.That(result.Rewardable, Is.EqualTo(1));
            Assert.That(validator.Validate(25000, 10, 0, StepSource.Simulated, false).Rewardable, Is.Zero);
        }

        [Test]
        public void SensorStartsAtZeroOnFirstLaunchMidDay()
        {
            Assert.That(new SensorBaseline().Record("2026-12-19", 8400), Is.Zero);
        }

        [Test]
        public void SensorTracksDeltaOnNormalDay()
        {
            var sensor = new SensorBaseline();
            sensor.Record("2026-12-19", 8400);
            Assert.That(sensor.Record("2026-12-19", 9000), Is.EqualTo(600));
        }

        [Test]
        public void SensorResetsAtFirstReadingAfterMidnight()
        {
            var sensor = new SensorBaseline();
            sensor.Record("2026-12-19", 8400);
            sensor.Record("2026-12-19", 9000);
            Assert.That(sensor.Record("2026-12-20", 9100), Is.Zero);
            Assert.That(sensor.Record("2026-12-20", 9142), Is.EqualTo(42));
        }

        [Test]
        public void SensorPreservesCarryAcrossReboot()
        {
            var sensor = new SensorBaseline();
            sensor.Record("2026-12-19", 8400);
            sensor.Record("2026-12-19", 9000);
            Assert.That(sensor.Record("2026-12-19", 20), Is.EqualTo(620));
            Assert.That(sensor.Record("2026-12-19", 30), Is.EqualTo(630));
        }

        [Test]
        public void SimulatorFallbackSupportsButtonsAndFractionalAutoWalk()
        {
            var clock = new Clock();
            var session = new GameSession(rules, new MemoryStore(), clock);
            var provider = new SimulatedStepProvider(clock) { AutoWalk = true };
            using var service = new StepService(session, validator, provider);
            Assert.That(service.Source, Is.EqualTo(StepSource.Simulated));
            foreach (var increment in rules.simulatedIncrements)
                provider.Add(increment);
            provider.Tick(0.125, 4);
            provider.Tick(0.125, 4);
            Assert.That(session.State.todaySteps, Is.EqualTo(1111));
            provider.AdvanceDay();
            Assert.That(session.State.todaySteps, Is.Zero);
            Assert.That(session.State.lifetimeSteps, Is.EqualTo(1111));
        }

        private sealed class FakeClock : IClock
        {
            public DateTime Now { get; set; } = new(2026, 12, 19);
            public string DayKey => Clock.Key(Now);
        }

        private sealed class MemoryStore : ISaveStore
        {
            private string serialized;
            public GameState Load() => serialized == null ? new GameState() : UnityEngine.JsonUtility.FromJson<GameState>(serialized);
            public void Save(GameState state) => serialized = UnityEngine.JsonUtility.ToJson(state);
        }
    }
}
