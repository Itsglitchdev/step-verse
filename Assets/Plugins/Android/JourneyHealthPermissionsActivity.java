package com.saurav.stepverse;

import android.app.Activity;
import android.app.AlertDialog;
import android.os.Bundle;

public final class JourneyHealthPermissionsActivity extends Activity {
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
