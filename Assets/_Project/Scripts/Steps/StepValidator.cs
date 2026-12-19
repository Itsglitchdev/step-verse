using System;

namespace StepVerse
{
    public readonly struct StepValidation
    {
        public int Accepted { get; }
        public int Rewardable { get; }
        public StepSource Source { get; }

        public StepValidation(int accepted, int rewardable, StepSource source)
        {
            Accepted = accepted;
            Rewardable = rewardable;
            Source = source;
        }
    }

    public sealed class StepValidator
    {
        private readonly RuleSet rules;
        public StepValidator(RuleSet rules) => this.rules = rules;

        public StepValidation Validate(int currentSteps, int delta, double elapsed, StepSource source, bool catchUp)
        {
            int accepted = Math.Max(0, delta);
            if (source != StepSource.Simulated || catchUp)
            {
                double allowance = double.IsNaN(elapsed) ? 0 : Math.Max(0, elapsed) * rules.stepsPerSecond;
                accepted = (int)Math.Min(accepted, Math.Floor(allowance));
            }

            int remaining = rules.rewardCap - Math.Clamp(currentSteps, 0, rules.rewardCap);
            return new StepValidation(accepted, Math.Min(accepted, remaining), source);
        }
    }
}
