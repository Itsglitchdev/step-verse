package com.saurav.stepverse;

import android.app.Activity;
import android.content.Intent;
import android.content.ActivityNotFoundException;
import android.net.Uri;
import android.provider.Settings;
import android.os.Build;
import android.widget.Toast;
import android.app.AlertDialog;
import android.os.Bundle;

public final class JourneyHealthPermissionsActivity extends Activity {
    public static void open(Activity activity) {
        activity.runOnUiThread(() -> {
            if (Build.VERSION.SDK_INT >= 34) {
                Intent manage = new Intent("android.health.connect.action.MANAGE_HEALTH_PERMISSIONS")
                    .putExtra(Intent.EXTRA_PACKAGE_NAME, activity.getPackageName());
                if (launch(activity, manage)) return;
                if (launch(activity, new Intent("android.health.connect.action.HEALTH_HOME_SETTINGS"))) return;
            }
            if (launch(activity, new Intent("androidx.health.ACTION_HEALTH_CONNECT_SETTINGS"))) return;
            Toast.makeText(activity, "Health Connect unavailable. Opening app permissions.", Toast.LENGTH_LONG).show();
            launch(activity, new Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS,
                Uri.parse("package:" + activity.getPackageName())));
        });
    }

    private static boolean launch(Activity activity, Intent intent) {
        try {
            activity.startActivity(intent);
            return true;
        } catch (ActivityNotFoundException | SecurityException unavailable) {
            return false;
        }
    }

    @Override protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        new AlertDialog.Builder(this)
            .setTitle("Step data in The Next Stop")
            .setMessage("When you grant step access, the game reads the daily step total from Health Connect to advance your journey. The credited totals are saved to your Firebase account and real totals can appear on the leaderboard. You can revoke access in Health Connect settings.")
            .setPositiveButton("Done", (dialog, button) -> finish())
            .setOnDismissListener(dialog -> finish())
            .show();
    }
}
