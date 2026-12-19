using System;

namespace StepVerse
{
    public sealed class EventBus
    {
        public event Action<int, StepSource> StepsChanged;
        public event Action<MilestoneRule> MilestoneReached;
        public event Action<int> InkChanged;
        public event Action<int> LevelUp;
        public event Action<string> StreakUnlocked;

        internal void PublishProgress(int steps, StepSource source, int ink)
        {
            StepsChanged?.Invoke(steps, source);
            InkChanged?.Invoke(ink);
        }

        internal void PublishMilestone(MilestoneRule rule) => MilestoneReached?.Invoke(rule);
        internal void PublishStreakUnlock(string name) => StreakUnlocked?.Invoke(name);

        internal void PublishLevel(int level) => LevelUp?.Invoke(level);
    }
}
