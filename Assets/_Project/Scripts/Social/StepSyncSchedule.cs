using System;

namespace StepVerse
{
    public sealed class StepSyncSchedule
    {
        private string day;
        private int steps;
        private double last = double.NegativeInfinity;

        public bool ShouldSend(string currentDay, int currentSteps, double time, bool dirty, bool flush, bool progressChanged = false) =>
            dirty && (flush || time - last >= 2 && (progressChanged || day != currentDay || Math.Abs((long)currentSteps - steps) >= 10));

        public void Sent(string currentDay, int currentSteps, double time)
        {
            day = currentDay;
            steps = currentSteps;
            last = time;
        }
    }
}
