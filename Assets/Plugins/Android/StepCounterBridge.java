package com.saurav.stepverse;

import android.hardware.Sensor;
import android.hardware.SensorEvent;
import android.hardware.SensorEventListener2;
import android.hardware.SensorManager;

public final class StepCounterBridge implements SensorEventListener2 {
    public interface Receiver extends SensorEventListener2 {
        void onReading(long count, long timestampNanos);
        void onDrained();
    }

    private final SensorManager manager;
    private final Sensor sensor;
    private final Receiver receiver;

    public StepCounterBridge(SensorManager manager, Sensor sensor, Receiver receiver) {
        this.manager = manager;
        this.sensor = sensor;
        this.receiver = receiver;
    }

    public boolean start() {
        return manager.registerListener(this, sensor, SensorManager.SENSOR_DELAY_NORMAL);
    }

    public void stop() {
        manager.unregisterListener(this);
    }

    public boolean flush() {
        return manager.flush(this);
    }

    @Override public void onSensorChanged(SensorEvent event) {
        if (event.values.length > 0 && Float.isFinite(event.values[0]) && event.values[0] >= 0) {
            receiver.onReading((long) event.values[0], event.timestamp);
        }
    }

    @Override public void onAccuracyChanged(Sensor sensor, int accuracy) {}
    @Override public void onFlushCompleted(Sensor sensor) { receiver.onDrained(); }
}
