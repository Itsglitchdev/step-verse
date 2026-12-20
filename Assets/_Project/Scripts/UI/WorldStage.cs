using System.Globalization;

namespace StepVerse
{
    public static class WorldStage
    {
        public static int FromSteps(int steps, int[] thresholds)
        {
            for (int i = thresholds.Length - 1; i > 0; i--)
                if (steps >= thresholds[i])
                    return i;
            return 0;
        }
    }

    public enum ChestState { Locked, Filling, Reached, Collected }

    public static class ChestStatus
    {
        public static ChestState FromSteps(int steps, int start, int threshold, bool paid)
        {
            if (paid) return ChestState.Collected;
            if (steps >= threshold) return ChestState.Reached;
            return steps > start ? ChestState.Filling : ChestState.Locked;
        }
    }

    public static class StepCounterFormat
    {
        public static string Number(int value) => value.ToString("N0", CultureInfo.InvariantCulture);
    }
}