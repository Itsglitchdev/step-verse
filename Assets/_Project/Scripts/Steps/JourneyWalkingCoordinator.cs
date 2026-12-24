using System;
using StepVerse.Gameplay.Story;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
#endif

namespace StepVerse.Gameplay.Walking
{
    internal sealed class JourneyWalkingCoordinator : IDisposable
    {
        private readonly IClock _clock;
        private JourneyStoryController _story;
        private string _dayKey;
#if UNITY_ANDROID && !UNITY_EDITOR
        private string _deviceKey;
        private bool _focused = true;
        private bool _recapOnReading = true;
        private int _walkingAwaySteps;
        private long _walkingAwayCoins;
        private int _permissionApi;
        private AndroidSensorStepProvider _sensor;
        private SensorReadingProcessor _processor;
        private bool _sensorStarted;
        private AndroidJavaObject _healthReading;
        private string _healthDay;
        private double _nextHealthRead;
        private bool _healthAvailable;
        private const string HealthStepPermission = "android.permission.health.READ_STEPS";

        public int UnshownSteps => _walkingAwaySteps;
        public long UnshownCoins => _walkingAwayCoins;
        public event Action SensorBaselineChanged;
        public event Action RecapChanged;
        public event Action<int, long> WalkRecapReady;
#endif
        public event Action<bool> StepsCredited;
        public event Action<string> StatusChanged;

        public JourneyWalkingCoordinator(IClock clock)
        {
            _clock = clock;
        }

        private DateTime Now => _clock.Now;

        public void Attach(JourneyStoryController story, string deviceKey)
        {
            _story = story;
            _dayKey = _clock.DayKey;
#if UNITY_ANDROID && !UNITY_EDITOR
            _deviceKey = deviceKey;
#endif
        }

        public bool RollDay()
        {
            string currentDay = _clock.DayKey;
            if (currentDay == _dayKey)
            {
                return false;
            }

            _dayKey = currentDay;
            _story.AdvanceDay(Now);
            return true;
        }

        public void SimulateSteps(int delta)
        {
            if (delta > 0)
            {
                StepsCredited?.Invoke(_story.Credit(delta, true, Now));
            }
        }

        public void SimulateStreak(int days)
        {
            DateTime today = Now;
            for (int i = days - 1; i > 0; i--)
            {
                _story.Progress.AddHistoricalSimulatedGoal(today.AddDays(-i), _story.Goal);
            }

            SimulateSteps(Math.Max(0, _story.Goal - _story.Progress.Today(today).steps));
        }

        public void StartSensors(GameConfig config, bool preview)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (preview) return;
            const string permission = "android.permission.ACTIVITY_RECOGNITION";
            _permissionApi = config.Rules.pivot.androidPermissionApi;
            _sensor = new AndroidSensorStepProvider(config.Rules.pivot.androidStepSensorType);
            if (!_sensor.IsAvailable) { StatusChanged?.Invoke("Step sensor unavailable"); return; }
            _processor = new SensorReadingProcessor(_story.Progress.sensor, new StepValidator(config.Rules));
            if (_sensor.Api >= config.Rules.pivot.androidPermissionApi && !UnityEngine.Android.Permission.HasUserAuthorizedPermission(permission))
                UnityEngine.Android.Permission.RequestUserPermission(permission);
#else
            StatusChanged?.Invoke("SIMULATED · editor preview");
#endif
        }

        public void PollSensors()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            PollHealthSteps();
            if (_sensor != null && _sensor.IsAvailable)
            {
                if (!_sensorStarted && (_sensor.Api < _permissionApi ||
                    UnityEngine.Android.Permission.HasUserAuthorizedPermission("android.permission.ACTIVITY_RECOGNITION")))
                    _sensorStarted = _sensor.Start();
                if (_sensorStarted && _sensor.Take(out long total, out double timestamp))
                {
                    var result = _processor.Process(Clock.Key(Now), total, timestamp, _focused && !_recapOnReading);
                    if (!_healthAvailable && (result.AcceptedDelta > 0 || _healthReading == null))
                        CreditWalkingSteps(result.AcceptedDelta);
                    SensorBaselineChanged?.Invoke();
                }
                if (!_healthAvailable) StatusChanged?.Invoke(_sensorStarted ? "REAL STEPS" : "Allow activity permission");
            }
#endif
        }

        public void SetFocused(bool focus)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _focused = focus;
            if (focus)
            {
                _recapOnReading = true;
                ResetHealthRead();
            }
#endif
        }

        public void ResumeSensors()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _recapOnReading = true;
            _nextHealthRead = 0;
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        public void RestoreRecap(int steps, long coins)
        {
            _walkingAwaySteps = steps;
            _walkingAwayCoins = coins;
        }

        private void ResetHealthRead()
        {
            _healthReading?.Dispose();
            _healthReading = null;
            _healthAvailable = false;
            _nextHealthRead = 0;
        }
#endif

        public void Dispose() => StopSensors();

        public void StopSensors()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _sensor?.Dispose();
            _sensor = null;
            _processor = null;
            _sensorStarted = false;
            ResetHealthRead();
#endif
        }

        public static bool TryOpenHealthSettings()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var bridge = new AndroidJavaClass("com.saurav.stepverse.JourneyHealthPermissionsActivity");
            bridge.CallStatic("open", activity);
            return true;
#else
            return false;
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void PollHealthSteps()
        {
            if (!_focused || _sensor == null || _sensor.Api < 34) return;
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(HealthStepPermission))
            {
                _healthAvailable = false;
                return;
            }
            try
            {
                if (_healthReading != null)
                {
                    long total = _healthReading.Call<long>("result");
                    if (total == -1 && Time.unscaledTimeAsDouble < _nextHealthRead) return;
                    _healthReading.Dispose();
                    _healthReading = null;
                    _healthAvailable = total >= 0 && _healthDay == Clock.Key(Now);
                    if (_healthAvailable)
                    {
                        StatusChanged?.Invoke("REAL STEPS · Health Connect");
                        CreditWalkingSteps(0, (int)Math.Min(int.MaxValue, total));
                    }
                }
                if (Time.unscaledTimeAsDouble < _nextHealthRead) return;
                _nextHealthRead = Time.unscaledTimeAsDouble + 30;
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                _healthReading = new AndroidJavaObject("com.saurav.stepverse.JourneyHealthSteps", activity);
                _healthDay = Clock.Key(Now);
                _healthReading.Call("read", new DateTimeOffset(Now.Date).ToUnixTimeMilliseconds(),
                    new DateTimeOffset(Now).ToUnixTimeMilliseconds());
            }
            catch (AndroidJavaException)
            {
                _healthReading?.Dispose();
                _healthReading = null;
                _healthAvailable = false;
            }
        }

        private void CreditWalkingSteps(int delta, int? healthTotal = null)
        {
            int before = _story.Progress.Today(Now).steps;
            long coinsBefore = _story.Progress.Coins;
            if (delta > 0 || healthTotal.HasValue)
            {
                bool unlocked = _story.CreditWalking(Now, _deviceKey, delta, healthTotal);
                StepsCredited?.Invoke(unlocked);
            }
            if (_focused && !_recapOnReading) return;
            _walkingAwaySteps += _story.Progress.Today(Now).steps - before;
            _walkingAwayCoins += _story.Progress.Coins - coinsBefore;
            if (!_focused)
            {
                RecapChanged?.Invoke();
                return;
            }
            _recapOnReading = false;
            WalkRecapReady?.Invoke(_walkingAwaySteps, _walkingAwayCoins);
            _walkingAwaySteps = 0;
            _walkingAwayCoins = 0;
            RecapChanged?.Invoke();
        }
#endif

    }
}
