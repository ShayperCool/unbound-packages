// Copyright (c) Unbound Contributors. Licensed under the MIT License.
package com.unity.androidnotifications;

import android.app.Notification;

public interface NotificationCallback {
    void onSentNotification(Notification notification);
}
