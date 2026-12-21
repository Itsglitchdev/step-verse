using System;
using System.Linq;

namespace StepVerse
{
    public sealed class StepService : IDisposable
    {
        private readonly GameSession session;
        private readonly StepValidator validator;
        private readonly SimulatedStepProvider simulated;
        private IStepProvider provider;

        public StepSource Source => provider.Source;

        public StepService(GameSession session, StepValidator validator, SimulatedStepProvider simulated,
            params IStepProvider[] candidates)
        {
            this.session = session;
            this.validator = validator;
            this.simulated = simulated;
            simulated.ResetRequested += session.ResetDay;
            simulated.DayAdvanced += session.RefreshDay;
            Select(candidates.Where(candidate => candidate.IsAvailable).OrderBy(candidate =>
                candidate.Source == StepSource.Sensor ? 0 : candidate.Source == StepSource.HealthConnect ? 1 : 2)
                .FirstOrDefault());
        }

        public void Select(IStepProvider candidate)
        {
            if (provider != null)
                provider.StepsReported -= OnSteps;
            provider = candidate is { IsAvailable: true } ? candidate : simulated;
            provider.StepsReported += OnSteps;
        }

        private void OnSteps(int delta, double elapsed, bool catchUp)
        {
            session.RefreshDay();
            if (provider is AndroidSensorStepProvider)
            {
                session.Record(delta, StepSource.Sensor);
                return;
            }
            var accepted = validator.Validate(session.State.todaySteps, delta, elapsed, provider.Source, catchUp);
            session.Record(accepted.Accepted, accepted.Source);
        }

        public void Dispose()
        {
            provider.StepsReported -= OnSteps;
            simulated.ResetRequested -= session.ResetDay;
            simulated.DayAdvanced -= session.RefreshDay;
        }
    }
}
