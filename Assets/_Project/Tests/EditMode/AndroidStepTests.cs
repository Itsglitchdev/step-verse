using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace StepVerse.Tests
{
    public sealed class AndroidStepTests
    {
        private const string Day = "2026-12-20";
        private const string Next = "2026-12-21";
        private SavedSensorReading saved;
        private StepValidator validator;
        private SensorReadingProcessor processor;

        [SetUp]
        public void SetUp()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/ScriptableObjects/GameConfig.asset");
            saved = new SavedSensorReading();
            validator = new StepValidator(config.Rules);
            processor = new SensorReadingProcessor(saved, validator);
        }

        [Test]
        public void FirstRunDiscardsAlreadyWalkedStepsAndIdenticalSamples()
        {
            Assert.That(processor.Process(Day, 9100, 30, true).TodaySteps, Is.Zero);
            Assert.That(processor.Process(Day, 9100, 31, true).AcceptedDelta, Is.Zero);
            Assert.That(processor.Process(Day, 9104, 32, true).TodaySteps, Is.EqualTo(4));
            Assert.That(saved.counter.baseline, Is.EqualTo(9100));
        }

        [Test]
        public void LiveBurstIsClippedAndItsExcessCannotBeReplayed()
        {
            processor.Process(Day, 100, 10, true);
            var burst = processor.Process(Day, 120, 11, true);
            Assert.That((burst.TodaySteps, burst.AcceptedDelta, burst.RejectedDelta, burst.WasCatchUp),
                Is.EqualTo((4, 4, 16, false)));
            Assert.That(processor.Process(Day, 120, 50, true).TodaySteps, Is.EqualTo(4));
            var walk = processor.Process(Day, 124, 51, true);
            Assert.That((walk.TodaySteps, walk.AcceptedDelta, walk.RejectedDelta), Is.EqualTo((8, 4, 0)));
        }

        [Test]
        public void BackgroundAcceptsElapsedTimesFourBeyondRewardCap()
        {
            processor.Process(Day, 100, 1, true);
            var catchUp = processor.Process(Day, 30100, 6001, false);
            Assert.That((catchUp.TodaySteps, catchUp.AcceptedDelta, catchUp.RejectedDelta, catchUp.WasCatchUp),
                Is.EqualTo((24000, 24000, 6000, true)));
        }

        [Test]
        public void RebootAndMidnightKeepOnlyTheCorrectDay()
        {
            processor.Process(Day, 8000, 60, true);
            processor.Process(Day, 8015, 65, true);
            var reboot = processor.Process(Day, 3, 2, false);
            Assert.That(reboot.TodaySteps, Is.EqualTo(18));
            Assert.That(saved.counter.carry, Is.EqualTo(15));
            Assert.That(saved.counter.baseline, Is.Zero);
            Assert.That(processor.Process(Next, 80, 900, false).TodaySteps, Is.Zero);
            Assert.That(saved.counter.baseline, Is.EqualTo(80));
            Assert.That(processor.Process(Next, 84, 902, true).TodaySteps, Is.EqualTo(4));
        }

        [Test]
        public void MissingDayKeyTreatsAnEarlierHardwareTotalAsFirstLaunch()
        {
            saved.counter.dayKey = Day;
            saved.counter.baseline = 10000;
            Assert.That(processor.Process(Day, 10, 20, true).TodaySteps, Is.Zero);
            Assert.That(saved.counter.baseline, Is.EqualTo(10));
        }

        [Test]
        public void LastTotalAndAcceptedDeltaSurviveJsonReload()
        {
            processor.Process(Day, 900, 50, true);
            processor.Process(Day, 940, 52, true);
            var readback = JsonUtility.FromJson<SavedSensorReading>(JsonUtility.ToJson(saved));
            Assert.That(readback.lastTimestamp, Is.EqualTo(52));
            Assert.That(readback.counter.lastTotal, Is.EqualTo(940));
            Assert.That(readback.counter.baseline, Is.EqualTo(900));
            var next = new SensorReadingProcessor(readback, validator).Process(Day, 944, 54, false);
            Assert.That((next.TodaySteps, next.AcceptedDelta, next.RejectedDelta), Is.EqualTo((12, 4, 0)));
        }

        [Test]
        public void ExplicitSimulationRebasesWithoutConvertingTheGapToRealSteps()
        {
            processor.Process(Day, 100, 10, true);
            processor.Process(Day, 104, 12, true);
            saved.rebase = true;
            Assert.That(processor.Process(Day, 701, 500, false).TodaySteps, Is.EqualTo(4));
            Assert.That(processor.Process(Day, 705, 501, true).TodaySteps, Is.EqualTo(8));
        }

        [TestCase(true, true, 28, false, 0, false, false, StepPermissionState.Granted)]
        [TestCase(true, true, 29, true, 0, false, false, StepPermissionState.Granted)]
        [TestCase(true, true, 33, false, 0, false, false, StepPermissionState.Explain)]
        [TestCase(true, true, 33, false, 1, true, false, StepPermissionState.Denied)]
        [TestCase(true, true, 33, false, 2, false, false, StepPermissionState.Settings)]
        [TestCase(true, true, 33, false, 1, false, true, StepPermissionState.Settings)]
        [TestCase(true, false, 33, false, 0, false, false, StepPermissionState.NoSensor)]
        [TestCase(false, false, 0, false, 0, false, false, StepPermissionState.Unsupported)]
        public void PermissionFlow(bool android, bool sensor, int api, bool granted,
            int denials, bool rationale, bool permanent, StepPermissionState expected) =>
            Assert.That(StepPermissionFlow.Evaluate(android, sensor, api, 29, granted, denials, rationale, permanent, 2),
                Is.EqualTo(expected));
    }
}
