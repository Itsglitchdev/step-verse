using System;
using StepVerse.Gameplay.Story;
using StepVerse.Gameplay.Walking;
using StepVerse.UI;

namespace StepVerse
{
    internal sealed class JourneyBootstrap : IDisposable
    {
        private readonly Clock _clock = new();
        private readonly GameConfig _config;
        private readonly int[] _gates;
        private bool _disposed;

        public JourneyWalkingCoordinator Walking { get; }
        public JourneyAccountSession Account { get; }
        public JourneyStoryController Story { get; private set; }
        public JourneyStoryPresenter Presenter { get; private set; }
        public DateTime Now => _clock.Now;

        public JourneyBootstrap(GameConfig config, int[] gates, Func<double> uptime,
            Action<string, int, string, string, bool> rememberAccount, Action forgetTicket)
        {
            _config = config;
            _gates = gates;
            Walking = new JourneyWalkingCoordinator(_clock);
            Account = new JourneyAccountSession(gates[gates.Length - 1], () => Now, uptime,
                ReadWalkRecap, rememberAccount, forgetTicket);
#if UNITY_ANDROID && !UNITY_EDITOR
            Walking.SensorBaselineChanged += Account.Save;
            Walking.RecapChanged += Account.PersistRecap;
#endif
        }

        public void Open(string name, int pronoun, string userId, bool preview, bool offline,
            string tag, bool reserved, JourneyCloudSave.Snapshot restored)
        {
            if (restored != null)
            {
                Walking.StopSensors();
                _clock.AdvanceDays(-_clock.DayOffset);
            }

            var pending = Account.Open(name, pronoun, userId, preview, offline, tag, reserved, restored);
#if UNITY_ANDROID && !UNITY_EDITOR
            if (restored == null)
            {
                Walking.RestoreRecap(pending?.unshownWalkSteps ?? 0, pending?.unshownWalkCoins ?? 0);
            }
#endif
            Story = new JourneyStoryController(Account.Progress, _gates);
            Presenter = new JourneyStoryPresenter(Story);
            if (Story.Resume(Now))
            {
                Account.MarkAdvanced();
            }
            Walking.Attach(Story, Account.DeviceId);
        }

        public void StartWalking()
        {
            if (Account.HasBaseline)
            {
                Walking.StartSensors(_config, Account.IsPreview);
            }
        }

        public void AdvancePreviewDay()
        {
            _clock.AdvanceDay();
            Walking.RollDay();
        }

        public void SetFocused(bool focused, bool journeyOpen)
        {
            Walking.SetFocused(focused);
            if (!journeyOpen)
            {
                return;
            }

            if (focused)
            {
                Account.RegainFocus();
            }
            else
            {
                SaveBeforeSuspend();
            }
        }

        public void SetPaused(bool paused)
        {
            if (paused)
            {
                SaveBeforeSuspend();
            }
            else
            {
                Account.Resume();
                Walking.ResumeSensors();
            }
        }

        private void SaveBeforeSuspend()
        {
            Account.Save();
            _ = Account.SaveCloud();
        }

        private (int Steps, long Coins) ReadWalkRecap()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return (Walking.UnshownSteps, Walking.UnshownCoins);
#else
            return (0, 0);
#endif
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;

#if UNITY_ANDROID && !UNITY_EDITOR
            Walking.SensorBaselineChanged -= Account.Save;
            Walking.RecapChanged -= Account.PersistRecap;
#endif
            Walking.Dispose();
            Account.Dispose();
            Presenter = null;
            Story = null;
        }
    }
}
