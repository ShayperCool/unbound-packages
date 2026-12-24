// Copyright (c) Unbound Contributors. Licensed under the MIT License.
package com.unity.androidnotifications;

import android.app.Activity;
import android.app.Fragment;
import android.app.FragmentManager;
import android.content.pm.PackageManager;
import android.os.Build;
import android.os.Bundle;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.atomic.AtomicInteger;

@SuppressWarnings("deprecation")
public class UnityNotificationPermissionFragment extends Fragment {
    private static final String TAG_PREFIX = "UnboundNotificationPermissionFragment_";
    private static final String ARG_REQUEST_CODE = "requestCode";
    private static final String PERMISSION_POST_NOTIFICATIONS = "android.permission.POST_NOTIFICATIONS";

    private static final AtomicInteger sNextRequestCode = new AtomicInteger(1001);
    private static final ConcurrentHashMap<Integer, PermissionCallback> sPendingCallbacks = new ConcurrentHashMap<>();

    public static boolean request(Activity activity, PermissionCallback callback) {
        if (activity == null || activity.isFinishing() || (Build.VERSION.SDK_INT >= 17 && activity.isDestroyed())) {
            if (callback != null) {
                callback.onPermissionDenied(false);
            }
            return false;
        }
        FragmentManager fm = activity.getFragmentManager();
        if (fm == null) {
            if (callback != null) {
                callback.onPermissionDenied(false);
            }
            return false;
        }

        int requestCode = sNextRequestCode.getAndIncrement();
        if (requestCode > 65000 || requestCode < 1001) {
            sNextRequestCode.set(1001);
            requestCode = 1001;
        }
        if (callback != null) {
            sPendingCallbacks.put(requestCode, callback);
        }

        try {
            UnityNotificationPermissionFragment fragment = new UnityNotificationPermissionFragment();
            Bundle args = new Bundle();
            args.putInt(ARG_REQUEST_CODE, requestCode);
            fragment.setArguments(args);
            fm.beginTransaction().add(fragment, TAG_PREFIX + requestCode).commitAllowingStateLoss();
            return true;
        } catch (IllegalStateException ex) {
            PermissionCallback cb = sPendingCallbacks.remove(requestCode);
            if (cb != null) {
                cb.onPermissionDenied(false);
            }
            return false;
        }
    }

    @Override
    public void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        int requestCode = getArguments() != null ? getArguments().getInt(ARG_REQUEST_CODE, 1001) : 1001;
        if (savedInstanceState != null) {
            // Recreated after configuration change while dialog is already active; wait for result.
            return;
        }
        if (Build.VERSION.SDK_INT >= 33) {
            requestPermissions(new String[] { PERMISSION_POST_NOTIFICATIONS }, requestCode);
        } else {
            PermissionCallback cb = sPendingCallbacks.remove(requestCode);
            if (cb != null) {
                cb.onPermissionGranted();
            }
            detachSelf();
        }
    }

    @Override
    public void onRequestPermissionsResult(int requestCode, String[] permissions, int[] grantResults) {
        PermissionCallback cb = sPendingCallbacks.remove(requestCode);
        if (cb != null) {
            boolean granted = grantResults != null
                    && grantResults.length > 0
                    && grantResults[0] == PackageManager.PERMISSION_GRANTED;
            if (granted) {
                cb.onPermissionGranted();
            } else {
                boolean dontAskAgain = Build.VERSION.SDK_INT >= 23
                        && !shouldShowRequestPermissionRationale(PERMISSION_POST_NOTIFICATIONS);
                cb.onPermissionDenied(dontAskAgain);
            }
        }
        detachSelf();
    }

    private void detachSelf() {
        Activity act = getActivity();
        if (act == null || act.isFinishing() || (Build.VERSION.SDK_INT >= 17 && act.isDestroyed())) {
            return;
        }
        FragmentManager fm = getFragmentManager();
        if (fm != null) {
            try {
                fm.beginTransaction().remove(this).commitAllowingStateLoss();
            } catch (IllegalStateException ignored) {
            }
        }
    }
}
