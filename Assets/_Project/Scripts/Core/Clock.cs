using System;
using System.Globalization;

namespace StepVerse
{
    public interface IClock
    {
        DateTime Now { get; }
        string DayKey { get; }
    }

    public sealed class Clock : IClock
    {
        private int dayOffset;
        public Clock(int dayOffset = 0) => this.dayOffset = dayOffset;
        public DateTime Now => DateTime.Now.AddDays(dayOffset);
        public string DayKey => Key(Now);
        public int DayOffset => dayOffset;
        public void AdvanceDay() => AdvanceDays(1);
        public void AdvanceDays(int days) => dayOffset += days;
        public static string Key(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
