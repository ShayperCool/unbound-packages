// Copyright (c) Unbound Contributors. Licensed under the MIT License.
package com.unity.androidnotifications;

import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;

public class UnityNotificationRestartReceiver extends BroadcastReceiver {
    @Override
    public void onReceive(Context context, Intent intent) {
        if (context == null || intent == null || !Intent.ACTION_BOOT_COMPLETED.equals(intent.getAction())) {
            return;
        }
        UnityNotificationManager mgr = UnityNotificationManager.getNotificationManagerImpl(context);
        mgr.rescheduleAllPersisted(context);
    }
}
