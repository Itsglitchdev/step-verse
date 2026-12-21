using System;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Scripting;
#endif

namespace StepVerse
{
    public sealed class AndroidSensorStepProvider : IStepProvider, IDisposable
    {
        public StepSource Source => StepSource.Sensor;
        public bool IsAvailable { get; private set; }
        public bool Registered { get; private set; }
        public int Api { get; }
        public event Action<int, double, bool> StepsReported;
        private readonly object mailbox = new();
        private long total, timestamp, sequence, consumed;
        private bool drained;
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject manager, sensor, bridge;
        private Receiver receiver;

        [Preserve]
        private sealed class Receiver : AndroidJavaProxy
        {
            private readonly AndroidSensorStepProvider owner;
            public Receiver(AndroidSensorStepProvider owner) : base("com.saurav.stepverse.StepCounterBridge$Receiver") =>
                this.owner = owner;
            [Preserve] public void onReading(long count, long nanos)
            {
                lock (owner.mailbox)
                {
                    owner.total = count;
                    owner.timestamp = nanos;
                    owner.sequence++;
                }
            }
            [Preserve] public void onDrained()
            {
                lock (owner.mailbox) owner.drained = true;
            }
        }

        public AndroidSensorStepProvider(int sensorType)
        {
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            Api = version.GetStatic<int>("SDK_INT");
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            manager = activity.Call<AndroidJavaObject>("getSystemService", "sensor");
            sensor = manager?.Call<AndroidJavaObject>("getDefaultSensor", sensorType);
            IsAvailable = sensor != null;
        }

        public bool Start()
        {
            if (!IsAvailable) return false;
            if (Registered) return true;
            receiver ??= new Receiver(this);
            bridge ??= new AndroidJavaObject("com.saurav.stepverse.StepCounterBridge", manager, sensor, receiver);
            Registered = bridge.Call<bool>("start");
            return Registered;
        }

        public void Stop()
        {
            if (!Registered) return;
            try { bridge.Call("stop"); }
            finally { Registered = false; }
        }

        public bool Flush() => Registered && bridge.Call<bool>("flush");

        public double NowSeconds()
        {
            using var clock = new AndroidJavaClass("android.os.SystemClock");
            return clock.CallStatic<long>("elapsedRealtimeNanos") * 1e-9;
        }

        public void Dispose()
        {
            try { Stop(); }
            finally
            {
                bridge?.Dispose();
                sensor?.Dispose();
                manager?.Dispose();
                receiver = null;
            }
        }
#else
        public AndroidSensorStepProvider(int sensorType) { }
        public bool Start() => false;
        public void Stop() { }
        public bool Flush() => false;
        public double NowSeconds() => 0;
        public void Dispose() { }
#endif

        public bool Take(out long count, out double seconds)
        {
            lock (mailbox)
            {
                count = total;
                seconds = timestamp * 1e-9;
                if (consumed == sequence) return false;
                consumed = sequence;
                return true;
            }
        }

        public bool TakeDrained()
        {
            lock (mailbox)
            {
                bool result = drained;
                drained = false;
                return result;
            }
        }

        internal void PublishValidated(SensorReadingResult result)
        {
            if (result.AcceptedDelta > 0)
                StepsReported?.Invoke(result.AcceptedDelta, 0, result.WasCatchUp);
        }
    }
}
