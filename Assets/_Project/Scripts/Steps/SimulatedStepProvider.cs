using System;

namespace StepVerse
{
    public sealed class SimulatedStepProvider : IStepProvider
    {
        private readonly Clock clock;
        private double fraction;
        public StepSource Source => StepSource.Simulated;
        public bool IsAvailable => true;
        public bool AutoWalk { get; set; }
        public event Action<int, double, bool> StepsReported;
        public event Action ResetRequested;
        public event Action DayAdvanced;

        public SimulatedStepProvider(Clock clock) => this.clock = clock;

        public void Add(int steps)
        {
            if (steps > 0)
                StepsReported?.Invoke(steps, 0, false);
        }

        public void Tick(double elapsed, double stepsPerSecond)
        {
            if (!AutoWalk || elapsed <= 0 || stepsPerSecond <= 0)
                return;
            fraction += elapsed * stepsPerSecond;
            int steps = (int)fraction;
            fraction -= steps;
            Add(steps);
        }

        public void ResetDay()
        {
            fraction = 0;
            ResetRequested?.Invoke();
        }

        public void AdvanceDay()
        {
            fraction = 0;
            clock.AdvanceDay();
            DayAdvanced?.Invoke();
        }
    }
}
