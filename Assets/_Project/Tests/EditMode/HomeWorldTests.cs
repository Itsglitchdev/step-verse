using NUnit.Framework;

namespace StepVerse.Tests
{
    public sealed class HomeWorldTests
    {
        [TestCase(-1, 0)]
        [TestCase(0, 0)]
        [TestCase(2499, 0)]
        [TestCase(2500, 1)]
        [TestCase(4999, 1)]
        [TestCase(5000, 2)]
        [TestCase(7499, 2)]
        [TestCase(7500, 3)]
        [TestCase(9999, 3)]
        [TestCase(10000, 4)]
        [TestCase(25000, 4)]
        public void StageAtEachBoundary(int steps, int stage) =>
            Assert.That(WorldStage.FromSteps(steps, new[] { 0, 2500, 5000, 7500, 10000 }), Is.EqualTo(stage));

        [TestCase(0, 2500)]
        [TestCase(2500, 5000)]
        [TestCase(5000, 7500)]
        [TestCase(7500, 10000)]
        public void ChestStatesAtEachBoundary(int start, int threshold)
        {
            Assert.That(ChestStatus.FromSteps(start - 1, start, threshold, false), Is.EqualTo(ChestState.Locked));
            Assert.That(ChestStatus.FromSteps(start, start, threshold, false), Is.EqualTo(ChestState.Locked));
            Assert.That(ChestStatus.FromSteps(start + 1, start, threshold, false), Is.EqualTo(ChestState.Filling));
            Assert.That(ChestStatus.FromSteps(threshold - 1, start, threshold, false), Is.EqualTo(ChestState.Filling));
            Assert.That(ChestStatus.FromSteps(threshold, start, threshold, false), Is.EqualTo(ChestState.Reached));
            Assert.That(ChestStatus.FromSteps(threshold + 1, start, threshold, false), Is.EqualTo(ChestState.Reached));
            Assert.That(ChestStatus.FromSteps(threshold, start, threshold, true), Is.EqualTo(ChestState.Collected));
        }

        [TestCase(0, "0")]
        [TestCase(2499, "2,499")]
        [TestCase(10000, "10,000")]
        [TestCase(25000, "25,000")]
        public void FormatsCounter(int steps, string formatted) =>
            Assert.That(StepCounterFormat.Number(steps), Is.EqualTo(formatted));
    }
}
