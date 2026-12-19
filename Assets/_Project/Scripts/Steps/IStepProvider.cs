using System;

namespace StepVerse
{
    public enum StepSource { Simulated, Sensor, HealthConnect }

    public interface IStepProvider
    {
        StepSource Source { get; }
        bool IsAvailable { get; }
        event Action<int, double, bool> StepsReported;
    }
}
