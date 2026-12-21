using System;
using System.Threading;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace StepVerse
{
    public sealed class AndroidStepSelection : IDisposable
    {
        private const string PermissionName = "android.permission.ACTIVITY_RECOGNITION";
        private const string DenialsKey = "StepVerse.ActivityDenials";
        private const string PermanentKey = "StepVerse.ActivityPermanent";
        private readonly GameSession game;
        private readonly StepService steps;
        private readonly PivotConfig config;
        private readonly SensorReadingProcessor processor;
        private AndroidSensorStepProvider sensor;
        private int permissionReply;
        private bool catchUp, refreshOnDrain, readingAfterStart;
        private bool prompting;
        private double waitingUntil;
#if UNITY_ANDROID && !UNITY_EDITOR
        private PermissionCallbacks permissionCallbacks;
#endif
        public StepPermissionState State { get; private set; }
        public bool IsAndroid => Application.platform == RuntimePlatform.Android && !Application.isEditor;
        public bool Waiting => waitingUntil > Time.realtimeSinceStartupAsDouble && steps.Source == StepSource.Sensor;
        public bool AutoExplain => State == StepPermissionState.Explain && !game.State.preferSimulatedSteps;
        public string Error { get; private set; }
        public long Raw { get; private set; }
        public double Age => readingAfterStart ? Math.Max(0, Time.realtimeSinceStartupAsDouble - lastEventAt) : -1;
        private double lastEventAt;
        public SensorReadingResult Latest { get; private set; }
        public event Action Changed;
        public event Action CatchUpCredited;

        public AndroidStepSelection(GameSession game, StepService steps, RuleSet rules)
        {
            this.game = game;
            this.steps = steps;
            config = rules.pivot;
            processor = new SensorReadingProcessor(game.State.sensorReading, new StepValidator(rules));
            try
            {
                sensor = new AndroidSensorStepProvider(config.androidStepSensorType);
                RefreshPermission();
            }
            catch (Exception error) { Fail(error); }
        }

        public void UseSimulated()
        {
            game.State.preferSimulatedSteps = true;
            game.State.sensorReading.rebase = true;
            game.SaveLocal();
            try { sensor?.Stop(); } catch (Exception error) { Fail(error); }
            steps.Select(null);
            waitingUntil = 0;
            Changed?.Invoke();
            Debug.Log("STEPVERSE_STEPS source=simulated");
        }

        public void UseReal()
        {
            if (!IsAndroid || prompting) return;
            game.State.preferSimulatedSteps = false;
            game.SaveLocal();
            RefreshPermission();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (State == StepPermissionState.Settings)
            {
                try
                {
                    using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                    using var uriType = new AndroidJavaClass("android.net.Uri");
                    using var uri = uriType.CallStatic<AndroidJavaObject>("parse", "package:" + activity.Call<string>("getPackageName"));
                    using var intent = new AndroidJavaObject("android.content.Intent", "android.settings.APPLICATION_DETAILS_SETTINGS", uri);
                    activity.Call("startActivity", intent);
                }
                catch (Exception error) { Fail(error); }
            }
            else if (State == StepPermissionState.Explain || State == StepPermissionState.Denied)
            {
                try
                {
                    prompting = true;
                    permissionCallbacks = new PermissionCallbacks();
                    permissionCallbacks.PermissionGranted += _ => Interlocked.Exchange(ref permissionReply, 1);
                    permissionCallbacks.PermissionDenied += _ => Interlocked.Exchange(ref permissionReply, 2);
                    permissionCallbacks.PermissionDeniedAndDontAskAgain += _ => Interlocked.Exchange(ref permissionReply, 3);
                    permissionCallbacks.PermissionRequestDismissed += _ => Interlocked.Exchange(ref permissionReply, 4);
                    Permission.RequestUserPermission(PermissionName, permissionCallbacks);
                }
                catch (Exception error) { prompting = false; Fail(error); }
            }
#endif
        }

        private void RefreshPermission()
        {
            bool granted = false, rationale = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (sensor.IsAvailable && sensor.Api >= config.androidPermissionApi)
            {
                granted = Permission.HasUserAuthorizedPermission(PermissionName);
                if (!granted) rationale = Permission.ShouldShowRequestPermissionRationale(PermissionName);
            }
#endif
            State = StepPermissionFlow.Evaluate(IsAndroid, sensor.IsAvailable, sensor.Api, config.androidPermissionApi,
                granted, PlayerPrefs.GetInt(GuestStore.Scoped(DenialsKey)), rationale, PlayerPrefs.GetInt(GuestStore.Scoped(PermanentKey)) != 0,
                config.androidPermanentDenials);
            if (State == StepPermissionState.Granted && !game.State.preferSimulatedSteps)
            {
                if (!sensor.Registered)
                {
                    if (!sensor.Start()) throw new InvalidOperationException("Android rejected the step sensor registration.");
                    Error = null;
                    steps.Select(sensor);
                    ResumeSample(false);
                    Debug.Log("STEPVERSE_STEPS source=sensor registered=true");
                }
            }
            else
            {
                sensor.Stop();
                steps.Select(null);
                waitingUntil = 0;
            }
            Debug.Log($"STEPVERSE_STEPS_PERMISSION state={State} api={sensor.Api}");
            Changed?.Invoke();
        }

        public void Resume()
        {
            if (!IsAndroid || sensor == null) return;
            try
            {
                bool wasRegistered = sensor.Registered;
                RefreshPermission();
                if (wasRegistered && sensor.Registered) ResumeSample(true);
            }
            catch (Exception error) { Fail(error); }
        }

        private void ResumeSample(bool requestFlush)
        {
            catchUp = true;
            waitingUntil = Time.realtimeSinceStartupAsDouble + config.androidSampleTimeoutSeconds;
            if (requestFlush)
            {
                bool available = sensor.Flush();
                refreshOnDrain = available;
                if (!available) RestartSensor();
            }
        }

        private void RestartSensor()
        {
            sensor.Stop();
            if (!sensor.Start()) throw new InvalidOperationException("Could not refresh the Android step sensor.");
        }

        public void Tick()
        {
            int reply = Interlocked.Exchange(ref permissionReply, 0);
            if (reply != 0)
            {
                prompting = false;
                if (reply == 1)
                {
                    PlayerPrefs.SetInt(GuestStore.Scoped(DenialsKey), 0);
                    PlayerPrefs.SetInt(GuestStore.Scoped(PermanentKey), 0);
                }
                else if (reply == 2 || reply == 3)
                {
                    PlayerPrefs.SetInt(GuestStore.Scoped(DenialsKey), PlayerPrefs.GetInt(GuestStore.Scoped(DenialsKey)) + 1);
                    if (reply == 3) PlayerPrefs.SetInt(GuestStore.Scoped(PermanentKey), 1);
                }
                try { RefreshPermission(); }
                catch (Exception error) { Fail(error); }
            }
            if (steps.Source != StepSource.Sensor || sensor == null) return;
            try
            {
                if (sensor.Take(out long raw, out double seconds))
                {
                    Raw = raw;
                    readingAfterStart = true;
                    lastEventAt = Time.realtimeSinceStartupAsDouble - Math.Max(0, sensor.NowSeconds() - seconds);
                    Latest = processor.Process(game.State.dayKey, raw, seconds, !catchUp);
                    if (Latest.WasCatchUp && Latest.AcceptedDelta > 0) CatchUpCredited?.Invoke();
                    catchUp = false;
                    waitingUntil = 0;
                    sensor.PublishValidated(Latest);
                    if (Latest.AcceptedDelta == 0) game.SaveLocal();
                    Debug.Log($"STEPVERSE_SENSOR raw={Raw} today={Latest.TodaySteps} accepted={Latest.AcceptedDelta} rejected={Latest.RejectedDelta} catchUp={Latest.WasCatchUp}");
                }
                if (sensor.TakeDrained() && refreshOnDrain)
                {
                    refreshOnDrain = false;
                    if (Waiting) RestartSensor();
                }
                if (waitingUntil > 0 && !Waiting)
                {
                    waitingUntil = 0;
                    Debug.Log("STEPVERSE_SENSOR waiting for Android to deliver a fresh counter sample");
                    Changed?.Invoke();
                }
            }
            catch (Exception error) { Fail(error); }
        }

        private void Fail(Exception error)
        {
            Error = "Step sensor unavailable. Using simulated steps.";
            waitingUntil = 0;
            steps.Select(null);
            try { sensor?.Stop(); } catch (Exception stopError) { Debug.LogWarning(stopError.ToString()); }
            Debug.LogWarning($"STEPVERSE_SENSOR_ERROR {error}");
            Changed?.Invoke();
        }

        public void Dispose()
        {
            try { sensor?.Dispose(); }
            catch (Exception error) { Debug.LogWarning($"STEPVERSE_SENSOR_ERROR {error}"); }
        }
    }
}
