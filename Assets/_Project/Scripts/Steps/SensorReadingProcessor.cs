using System;

namespace StepVerse
{
    [Serializable]
    public sealed class SavedSensorReading
    {
        public SensorBaseline counter = new();
        public double lastTimestamp;
        public int todaySteps;
        public bool rebase;
    }

    public readonly struct SensorReadingResult
    {
        public readonly int TodaySteps, AcceptedDelta, RejectedDelta;
        public readonly bool WasCatchUp;

        public SensorReadingResult(int todaySteps, int accepted, int rejected, bool catchUp)
        {
            TodaySteps = todaySteps;
            AcceptedDelta = accepted;
            RejectedDelta = rejected;
            WasCatchUp = catchUp;
        }
    }

    public sealed class SensorReadingProcessor
    {
        private readonly SavedSensorReading saved;
        private readonly StepValidator validator;
        public SensorReadingProcessor(SavedSensorReading saved, StepValidator validator)
        {
            this.saved = saved;
            this.validator = validator;
            saved.counter ??= new SensorBaseline();
        }

        public SensorReadingResult Process(string dayKey, long total, double timestamp, bool inForeground)
        {
            if (total < 0 || timestamp < 0 || double.IsNaN(timestamp) || double.IsInfinity(timestamp))
                throw new ArgumentOutOfRangeException(nameof(total));
            var counter = saved.counter;
            bool newDay = counter.dayKey != dayKey;
            if (newDay)
            {
                counter.Record(dayKey, total);
                saved.lastTimestamp = timestamp;
                saved.todaySteps = 0;
                saved.rebase = false;
                return new SensorReadingResult(0, 0, 0, false);
            }
            if (saved.rebase || counter.lastTotal < counter.baseline)
            {
                counter.baseline = counter.lastTotal = total;
                counter.carry = saved.todaySteps;
                saved.lastTimestamp = timestamp;
                saved.rebase = false;
                return new SensorReadingResult(saved.todaySteps, 0, 0, false);
            }
            if (timestamp < saved.lastTimestamp && total >= counter.lastTotal)
                return new SensorReadingResult(saved.todaySteps, 0, 0, !inForeground);
            if (total == counter.lastTotal)
                return new SensorReadingResult(saved.todaySteps, 0, 0, !inForeground);

            long previous = counter.carry + counter.lastTotal - counter.baseline;
            long current = counter.Record(dayKey, total);
            int delta = (int)Math.Min(int.MaxValue, Math.Max(0, current - previous));
            double elapsed = timestamp >= saved.lastTimestamp ? timestamp - saved.lastTimestamp : timestamp;
            saved.lastTimestamp = timestamp;
            int accepted = validator.Validate(saved.todaySteps, delta, elapsed, StepSource.Sensor, !inForeground).Accepted;
            accepted = Math.Min(accepted, int.MaxValue - saved.todaySteps);
            saved.todaySteps += accepted;
            return new SensorReadingResult(saved.todaySteps, accepted, delta - accepted, !inForeground);
        }
    }

    public enum StepPermissionState { Unsupported, NoSensor, Explain, Granted, Denied, Settings }

    public static class StepPermissionFlow
    {
        public static StepPermissionState Evaluate(bool android, bool sensor, int api, int permissionApi,
            bool granted, int denials, bool rationale, bool permanent, int permanentAfter)
        {
            if (!android) return StepPermissionState.Unsupported;
            if (!sensor) return StepPermissionState.NoSensor;
            if (api < permissionApi || granted) return StepPermissionState.Granted;
            if (permanent || (denials >= permanentAfter && !rationale)) return StepPermissionState.Settings;
            return denials > 0 ? StepPermissionState.Denied : StepPermissionState.Explain;
        }
    }
}
