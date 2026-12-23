package com.saurav.stepverse;

import android.content.Context;
import android.health.connect.AggregateRecordsRequest;
import android.health.connect.AggregateRecordsResponse;
import android.health.connect.HealthConnectException;
import android.health.connect.HealthConnectManager;
import android.health.connect.TimeInstantRangeFilter;
import android.health.connect.datatypes.StepsRecord;
import android.os.OutcomeReceiver;
import java.time.Instant;

public final class JourneyHealthSteps {
    private static final long PENDING = -1;
    private static final long UNAVAILABLE = -2;
    private final Context context;
    private volatile long result = PENDING;

    public JourneyHealthSteps(Context context) {
        this.context = context.getApplicationContext();
    }

    public void read(long startMillis, long endMillis) {
        HealthConnectManager manager = context.getSystemService(HealthConnectManager.class);
        if (manager == null) {
            result = UNAVAILABLE;
            return;
        }

        TimeInstantRangeFilter range = new TimeInstantRangeFilter.Builder()
            .setStartTime(Instant.ofEpochMilli(startMillis))
            .setEndTime(Instant.ofEpochMilli(endMillis))
            .build();
        AggregateRecordsRequest<Long> request = new AggregateRecordsRequest.Builder<Long>(range)
            .addAggregationType(StepsRecord.STEPS_COUNT_TOTAL)
            .build();
        try {
            manager.aggregate(request, context.getMainExecutor(),
                new OutcomeReceiver<AggregateRecordsResponse<Long>, HealthConnectException>() {
                    @Override public void onResult(AggregateRecordsResponse<Long> response) {
                        Long count = response.get(StepsRecord.STEPS_COUNT_TOTAL);
                        result = count == null ? UNAVAILABLE : count;
                    }

                    @Override public void onError(HealthConnectException error) {
                        result = UNAVAILABLE;
                    }
                });
        } catch (SecurityException denied) {
            result = UNAVAILABLE;
        }
    }

    public long result() { return result; }
}
