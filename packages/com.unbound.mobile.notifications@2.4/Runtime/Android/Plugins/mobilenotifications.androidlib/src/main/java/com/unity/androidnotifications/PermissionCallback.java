// Copyright (c) Unbound Contributors. Licensed under the MIT License.
package com.unity.androidnotifications;

public interface PermissionCallback {
    void onPermissionGranted();
    void onPermissionDenied(boolean dontAskAgain);
}
