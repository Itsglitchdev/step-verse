using System;

namespace StepVerse
{
    [Serializable]
    public sealed class SensorBaseline
    {
        public string dayKey;
        public long baseline;
        public long lastTotal;
        public long carry;

        public long Record(string currentDay, long currentTotal)
        {
            if (currentTotal < 0)
                throw new ArgumentOutOfRangeException(nameof(currentTotal));

            if (dayKey != currentDay)
            {
                dayKey = currentDay;
                carry = 0;
                baseline = currentTotal;
            }
            else if (currentTotal < lastTotal)
            {
                carry += lastTotal - baseline;
                baseline = 0;
            }
            lastTotal = currentTotal;
            return carry + currentTotal - baseline;
        }
    }
}
