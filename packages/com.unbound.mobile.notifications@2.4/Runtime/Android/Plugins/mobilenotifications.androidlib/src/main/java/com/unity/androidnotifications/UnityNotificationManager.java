// Copyright (c) Unbound Contributors. Licensed under the MIT License.
package com.unity.androidnotifications;

import android.app.Activity;
import android.app.ActivityManager;
import android.app.AlarmManager;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationChannelGroup;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.ApplicationInfo;
import android.content.pm.PackageManager;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.PowerManager;
import android.provider.Settings;
import android.service.notification.StatusBarNotification;
import java.io.File;
import java.util.ArrayList;
import java.util.Collections;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.WeakHashMap;
import java.util.concurrent.ConcurrentHashMap;
import org.json.JSONObject;

public class UnityNotificationManager extends BroadcastReceiver {
    public static final String KEY_ID = "id";
    public static final String KEY_CHANNEL_ID = "channelID";
    public static final String KEY_TITLE = "title";
    public static final String KEY_TEXT = "text";
    public static final String KEY_SMALL_ICON = "smallIcon";
    public static final String KEY_LARGE_ICON = "largeIcon";
    public static final String KEY_DATA = "data";
    public static final String KEY_FIRE_TIME = "fireTime";
    public static final String KEY_REPEAT_INTERVAL = "repeatInterval";
    public static final String KEY_STYLE = "style";
    public static final String KEY_COLOR = "color";
    public static final String KEY_NUMBER = "number";
    public static final String KEY_AUTO_CANCEL = "autoCancel";
    public static final String KEY_USES_STOPWATCH = "usesStopwatch";
    public static final String KEY_GROUP = "group";
    public static final String KEY_GROUP_SUMMARY = "groupSummary";
    public static final String KEY_GROUP_ALERT_BEHAVIOUR = "groupAlertBehaviour";
    public static final String KEY_SORT_KEY = "sortKey";
    public static final String KEY_SHOW_TIMESTAMP = "showTimestamp";
    public static final String KEY_CUSTOM_TIMESTAMP = "customTimestamp";
    public static final String KEY_SHOW_IN_FOREGROUND = "showInForeground";
    public static final String KEY_BIG_PICTURE = "bigPicture";
    public static final String KEY_BIG_PICTURE_LARGE_ICON = "bigPictureLargeIcon";
    public static final String KEY_BIG_PICTURE_CONTENT_TITLE = "bigPictureContentTitle";
    public static final String KEY_BIG_PICTURE_CONTENT_DESC = "bigPictureContentDesc";
    public static final String KEY_BIG_PICTURE_SUMMARY = "bigPictureSummary";
    public static final String KEY_BIG_PICTURE_SHOW_COLLAPSED = "bigPictureShowCollapsed";
    public static final String KEY_NOTIFICATION_EXTRAS = "unityNotificationExtras";

    private static final String PREFS_NAME = "unbound_mobile_notifications";
    private static final String PREFS_IDS_KEY = "scheduled_ids";
    private static final String META_EXACT_SCHEDULING = "com.unity.androidnotifications.exact_scheduling";
    private static final String META_CUSTOM_ACTIVITY = "custom_notification_android_activity";

    private static volatile UnityNotificationManager sInstance;
    private static volatile NotificationCallback sCallback;
    private static final ConcurrentHashMap<Integer, Notification.Builder> sScheduled = new ConcurrentHashMap<>();
    private static final Map<Notification.Builder, Bundle> sBuilderExtras =
            Collections.synchronizedMap(new WeakHashMap<>());

    private Context mContext;
    private Activity mActivity;

    public static final class ChannelWrapper {
        public String id;
        public String name;
        public int importance;
        public String description;
        public boolean enableLights;
        public boolean enableVibration;
        public boolean canBypassDnd;
        public boolean canShowBadge;
        public long[] vibrationPattern;
        public int lockscreenVisibility;
        public String group;
        public boolean enabled;
    }

    public static synchronized UnityNotificationManager getNotificationManagerImpl(Activity activity) {
        if (sInstance == null) {
            sInstance = new UnityNotificationManager();
        }
        sInstance.initialize(activity);
        return sInstance;
    }

    public static synchronized UnityNotificationManager getNotificationManagerImpl(Context context) {
        if (sInstance == null) {
            sInstance = new UnityNotificationManager();
        }
        if (sInstance.mContext == null && context != null) {
            sInstance.mContext = context.getApplicationContext();
        }
        return sInstance;
    }

    public void initialize(Activity activity) {
        mActivity = activity;
        mContext = activity.getApplicationContext();
    }

    public void setNotificationCallback(NotificationCallback callback) {
        sCallback = callback;
    }

    public int areNotificationsEnabled() {
        NotificationManager nm = getNotificationManager(mContext);
        if (nm == null) {
            return 2; // Denied
        }
        if (Build.VERSION.SDK_INT >= 33 && mContext != null) {
            int targetSdk = mContext.getApplicationInfo() != null ? mContext.getApplicationInfo().targetSdkVersion : 33;
            if (targetSdk >= 33) {
                int state = mContext.checkSelfPermission("android.permission.POST_NOTIFICATIONS");
                if (state != PackageManager.PERMISSION_GRANTED) {
                    return 2; // Denied (permission not yet granted; prompt may still be shown)
                }
                return nm.areNotificationsEnabled() ? 1 : 5; // Allowed vs NotificationsBlockedForApp
            }
        }
        if (Build.VERSION.SDK_INT >= 24 && !nm.areNotificationsEnabled()) {
            return 5; // NotificationsBlockedForApp
        }
        return 1; // Allowed
    }

    public boolean shouldShowRequestPermissionRationale() {
        if (Build.VERSION.SDK_INT >= 33 && mActivity != null) {
            return mActivity.shouldShowRequestPermissionRationale("android.permission.POST_NOTIFICATIONS");
        }
        return false;
    }

    public boolean requestNotificationPermission(PermissionCallback callback) {
        if (Build.VERSION.SDK_INT < 33) {
            if (callback != null) {
                if (areNotificationsEnabled() == 1) {
                    callback.onPermissionGranted();
                } else {
                    callback.onPermissionDenied(false);
                }
            }
            return false;
        }
        if (mActivity == null || mActivity.isFinishing() || mActivity.isDestroyed()) {
            if (callback != null) {
                callback.onPermissionDenied(false);
            }
            return false;
        }
        final Activity act = mActivity;
        act.runOnUiThread(() -> UnityNotificationPermissionFragment.request(act, callback));
        return true;
    }

    public boolean canScheduleExactAlarms() {
        return isExactSchedulingEnabled(mContext) && canScheduleExactAlarmsForContext(mContext);
    }

    public boolean isIgnoringBatteryOptimizations() {
        if (Build.VERSION.SDK_INT < 23 || mContext == null) {
            return true;
        }
        PowerManager pm = (PowerManager) mContext.getSystemService(Context.POWER_SERVICE);
        return pm != null && pm.isIgnoringBatteryOptimizations(mContext.getPackageName());
    }

    public void registerNotificationChannelGroup(String id, String name, String description) {
        if (Build.VERSION.SDK_INT < 26 || id == null) {
            return;
        }
        NotificationManager nm = getNotificationManager(mContext);
        if (nm == null) {
            return;
        }
        NotificationChannelGroup group = new NotificationChannelGroup(id, name != null ? name : id);
        if (Build.VERSION.SDK_INT >= 28 && description != null) {
            group.setDescription(description);
        }
        nm.createNotificationChannelGroup(group);
    }

    public void deleteNotificationChannelGroup(String id) {
        if (Build.VERSION.SDK_INT < 26 || id == null) {
            return;
        }
        NotificationManager nm = getNotificationManager(mContext);
        if (nm != null) {
            nm.deleteNotificationChannelGroup(id);
        }
    }

    public void registerNotificationChannel(
            String id,
            String name,
            int importance,
            String description,
            boolean enableLights,
            boolean enableVibration,
            boolean canBypassDnd,
            boolean canShowBadge,
            long[] vibrationPattern,
            int lockscreenVisibility,
            String group) {
        if (Build.VERSION.SDK_INT < 26 || id == null) {
            return;
        }
        NotificationManager nm = getNotificationManager(mContext);
        if (nm == null) {
            return;
        }
        NotificationChannel channel = new NotificationChannel(id, name != null ? name : id, importance);
        channel.setDescription(description);
        channel.enableLights(enableLights);
        channel.enableVibration(enableVibration);
        channel.setBypassDnd(canBypassDnd);
        channel.setShowBadge(canShowBadge);
        if (vibrationPattern != null) {
            channel.setVibrationPattern(vibrationPattern);
        }
        channel.setLockscreenVisibility(lockscreenVisibility);
        if (group != null && !group.isEmpty()) {
            channel.setGroup(group);
        }
        nm.createNotificationChannel(channel);
    }

    public ChannelWrapper[] getNotificationChannels() {
        if (Build.VERSION.SDK_INT < 26) {
            return new ChannelWrapper[0];
        }
        NotificationManager nm = getNotificationManager(mContext);
        if (nm == null) {
            return new ChannelWrapper[0];
        }
        List<NotificationChannel> list = nm.getNotificationChannels();
        if (list == null) {
            return new ChannelWrapper[0];
        }
        List<ChannelWrapper> out = new ArrayList<>(list.size());
        for (NotificationChannel ch : list) {
            ChannelWrapper w = new ChannelWrapper();
            w.id = ch.getId();
            w.name = ch.getName() != null ? ch.getName().toString() : "";
            w.importance = ch.getImportance();
            w.description = ch.getDescription();
            w.enableLights = ch.shouldShowLights();
            w.enableVibration = ch.shouldVibrate();
            w.canBypassDnd = ch.canBypassDnd();
            w.canShowBadge = ch.canShowBadge();
            w.vibrationPattern = ch.getVibrationPattern();
            w.lockscreenVisibility = ch.getLockscreenVisibility();
            w.group = ch.getGroup();
            w.enabled = ch.getImportance() != NotificationManager.IMPORTANCE_NONE;
            out.add(w);
        }
        return out.toArray(new ChannelWrapper[0]);
    }

    public void deleteNotificationChannel(String channelId) {
        if (Build.VERSION.SDK_INT < 26 || channelId == null) {
            return;
        }
        NotificationManager nm = getNotificationManager(mContext);
        if (nm != null) {
            nm.deleteNotificationChannel(channelId);
        }
    }

    public Notification.Builder createNotificationBuilder(
            int id,
            String channelId,
            String title,
            String text,
            String smallIcon,
            String largeIcon,
            long fireTimeMs,
            long repeatIntervalMs,
            int style,
            int colorArgb,
            int number,
            boolean autoCancel,
            boolean usesStopwatch,
            String group,
            boolean groupSummary,
            int groupAlertBehaviour,
            String sortKey,
            String intentData,
            boolean showTimestamp,
            long customTimestampMs,
            boolean showInForeground,
            String bigPicture,
            String bigPictureLargeIcon,
            String bigPictureContentTitle,
            String bigPictureContentDesc,
            String bigPictureSummary,
            boolean bigPictureShowWhenCollapsed) {
        return createNotificationBuilderForContext(
                mContext,
                id, channelId, title, text, smallIcon, largeIcon,
                fireTimeMs, repeatIntervalMs, style, colorArgb, number,
                autoCancel, usesStopwatch, group, groupSummary, groupAlertBehaviour,
                sortKey, intentData, showTimestamp, customTimestampMs, showInForeground,
                bigPicture, bigPictureLargeIcon, bigPictureContentTitle,
                bigPictureContentDesc, bigPictureSummary, bigPictureShowWhenCollapsed);
    }

    private Notification.Builder createNotificationBuilderForContext(
            Context ctx,
            int id,
            String channelId,
            String title,
            String text,
            String smallIcon,
            String largeIcon,
            long fireTimeMs,
            long repeatIntervalMs,
            int style,
            int colorArgb,
            int number,
            boolean autoCancel,
            boolean usesStopwatch,
            String group,
            boolean groupSummary,
            int groupAlertBehaviour,
            String sortKey,
            String intentData,
            boolean showTimestamp,
            long customTimestampMs,
            boolean showInForeground,
            String bigPicture,
            String bigPictureLargeIcon,
            String bigPictureContentTitle,
            String bigPictureContentDesc,
            String bigPictureSummary,
            boolean bigPictureShowWhenCollapsed) {
        if (ctx == null) {
            return null;
        }
        Notification.Builder builder = Build.VERSION.SDK_INT >= 26
                ? new Notification.Builder(ctx, channelId)
                : new Notification.Builder(ctx);

        builder.setContentTitle(title);
        builder.setContentText(text);
        builder.setAutoCancel(autoCancel);
        builder.setUsesChronometer(usesStopwatch);
        builder.setShowWhen(showTimestamp);
        if (customTimestampMs > 0) {
            builder.setWhen(customTimestampMs);
        }
        if (number >= 0) {
            builder.setNumber(number);
        }
        if (colorArgb != 0 && Build.VERSION.SDK_INT >= 21) {
            builder.setColor(colorArgb);
        }
        if (group != null && !group.isEmpty()) {
            builder.setGroup(group);
            builder.setGroupSummary(groupSummary);
            if (Build.VERSION.SDK_INT >= 26) {
                builder.setGroupAlertBehavior(groupAlertBehaviour);
            }
        }
        if (sortKey != null && !sortKey.isEmpty()) {
            builder.setSortKey(sortKey);
        }

        Bitmap largeBmp = loadBitmap(ctx, largeIcon);
        if (largeBmp != null) {
            builder.setLargeIcon(largeBmp);
        }

        if (style == 1) {
            Notification.BigPictureStyle bpStyle = new Notification.BigPictureStyle();
            Bitmap picBmp = loadBitmap(ctx, bigPicture);
            if (picBmp != null) {
                bpStyle.bigPicture(picBmp);
            }
            Bitmap bpLarge = loadBitmap(ctx, bigPictureLargeIcon);
            if (bpLarge != null) {
                bpStyle.bigLargeIcon(bpLarge);
            }
            if (bigPictureContentTitle != null && !bigPictureContentTitle.isEmpty()) {
                bpStyle.setBigContentTitle(bigPictureContentTitle);
            }
            if (bigPictureSummary != null && !bigPictureSummary.isEmpty()) {
                bpStyle.setSummaryText(bigPictureSummary);
            }
            if (Build.VERSION.SDK_INT >= 31) {
                if (bigPictureContentDesc != null && !bigPictureContentDesc.isEmpty()) {
                    bpStyle.setContentDescription(bigPictureContentDesc);
                }
                bpStyle.showBigPictureWhenCollapsed(bigPictureShowWhenCollapsed);
            }
            builder.setStyle(bpStyle);
        } else if (style == 2) {
            builder.setStyle(new Notification.BigTextStyle().bigText(text));
        }

        int iconRes = resolveDrawableResource(ctx, smallIcon);
        if (iconRes != 0) {
            builder.setSmallIcon(iconRes);
        } else if (ctx.getApplicationInfo() != null) {
            builder.setSmallIcon(ctx.getApplicationInfo().icon);
        }

        Bundle extras = new Bundle();
        extras.putInt(KEY_ID, id);
        extras.putString(KEY_CHANNEL_ID, channelId);
        extras.putString(KEY_TITLE, title);
        extras.putString(KEY_TEXT, text);
        extras.putString(KEY_SMALL_ICON, smallIcon);
        extras.putString(KEY_LARGE_ICON, largeIcon);
        extras.putString(KEY_DATA, intentData);
        extras.putLong(KEY_FIRE_TIME, fireTimeMs);
        extras.putLong(KEY_REPEAT_INTERVAL, repeatIntervalMs);
        extras.putInt(KEY_STYLE, style);
        extras.putInt(KEY_COLOR, colorArgb);
        extras.putInt(KEY_NUMBER, number);
        extras.putBoolean(KEY_AUTO_CANCEL, autoCancel);
        extras.putBoolean(KEY_USES_STOPWATCH, usesStopwatch);
        extras.putString(KEY_GROUP, group);
        extras.putBoolean(KEY_GROUP_SUMMARY, groupSummary);
        extras.putInt(KEY_GROUP_ALERT_BEHAVIOUR, groupAlertBehaviour);
        extras.putString(KEY_SORT_KEY, sortKey);
        extras.putBoolean(KEY_SHOW_TIMESTAMP, showTimestamp);
        extras.putLong(KEY_CUSTOM_TIMESTAMP, customTimestampMs);
        extras.putBoolean(KEY_SHOW_IN_FOREGROUND, showInForeground);
        extras.putString(KEY_BIG_PICTURE, bigPicture);
        extras.putString(KEY_BIG_PICTURE_LARGE_ICON, bigPictureLargeIcon);
        extras.putString(KEY_BIG_PICTURE_CONTENT_TITLE, bigPictureContentTitle);
        extras.putString(KEY_BIG_PICTURE_CONTENT_DESC, bigPictureContentDesc);
        extras.putString(KEY_BIG_PICTURE_SUMMARY, bigPictureSummary);
        extras.putBoolean(KEY_BIG_PICTURE_SHOW_COLLAPSED, bigPictureShowWhenCollapsed);
        builder.setExtras(extras);
        sBuilderExtras.put(builder, extras);

        return builder;
    }

    private static Bundle getBuilderExtras(Notification.Builder builder) {
        if (builder == null) {
            return null;
        }
        if (Build.VERSION.SDK_INT >= 24) {
            return builder.getExtras();
        }
        Bundle tracked = sBuilderExtras.get(builder);
        if (tracked != null) {
            return tracked;
        }
        Notification built = builder.build();
        Bundle copy = new Bundle();
        if (built != null && built.extras != null) {
            for (String key : built.extras.keySet()) {
                Object val = built.extras.get(key);
                if (val instanceof String) {
                    copy.putString(key, (String) val);
                } else if (val instanceof Integer) {
                    copy.putInt(key, (Integer) val);
                } else if (val instanceof Long) {
                    copy.putLong(key, (Long) val);
                } else if (val instanceof Boolean) {
                    copy.putBoolean(key, (Boolean) val);
                }
            }
        }
        sBuilderExtras.put(builder, copy);
        return copy;
    }

    private void attachContentIntent(Context ctx, Notification.Builder builder, int id, Bundle extras) {
        Intent launchIntent = createLaunchActivityIntent(ctx);
        if (launchIntent == null) {
            return;
        }
        launchIntent.addFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP | Intent.FLAG_ACTIVITY_CLEAR_TOP);
        launchIntent.putExtra(KEY_ID, id);
        if (extras != null) {
            // Pass lightweight bitmap-free metadata Bundle to avoid Binder TransactionTooLargeException.
            launchIntent.putExtra(KEY_NOTIFICATION_EXTRAS, new Bundle(extras));
        }
        int piFlags = PendingIntent.FLAG_UPDATE_CURRENT
                | (Build.VERSION.SDK_INT >= 23 ? PendingIntent.FLAG_IMMUTABLE : 0);
        PendingIntent contentPi = PendingIntent.getActivity(ctx, id, launchIntent, piFlags);
        builder.setContentIntent(contentPi);
    }

    public int scheduleNotification(Notification.Builder builder) {
        return scheduleNotificationForContext(mContext, builder);
    }

    int scheduleNotificationForContext(Context ctx, Notification.Builder builder) {
        if (builder == null || ctx == null) {
            return -1;
        }
        Bundle extras = getBuilderExtras(builder);
        int id = extras != null ? extras.getInt(KEY_ID, -1) : -1;
        long fireTimeMs = extras != null ? extras.getLong(KEY_FIRE_TIME, 0L) : 0L;
        long repeatMs = extras != null ? extras.getLong(KEY_REPEAT_INTERVAL, -1L) : -1L;

        attachContentIntent(ctx, builder, id, extras);
        sScheduled.put(id, builder);
        persistScheduledExtras(ctx, id, extras);

        long now = System.currentTimeMillis();
        if (fireTimeMs <= now) {
            deliverNotification(ctx, id, builder.build(), extras);
            if (repeatMs > 0) {
                long nextFire = now + repeatMs;
                extras.putLong(KEY_FIRE_TIME, nextFire);
                builder.setExtras(extras);
                sBuilderExtras.put(builder, extras);
                persistScheduledExtras(ctx, id, extras);
                scheduleAlarm(ctx, id, nextFire);
            }
            return id;
        }

        scheduleAlarm(ctx, id, fireTimeMs);
        return id;
    }

    private void scheduleAlarm(Context ctx, int id, long fireTimeMs) {
        // Carry only KEY_ID in the alarm PendingIntent (zero bitmaps across Binder IPC).
        Intent intent = new Intent(ctx, UnityNotificationManager.class);
        intent.putExtra(KEY_ID, id);
        int flags = PendingIntent.FLAG_UPDATE_CURRENT
                | (Build.VERSION.SDK_INT >= 23 ? PendingIntent.FLAG_IMMUTABLE : 0);
        PendingIntent pending = PendingIntent.getBroadcast(ctx, id, intent, flags);
        AlarmManager am = getAlarmManager(ctx);
        if (am == null) {
            return;
        }
        boolean useExact = isExactSchedulingEnabled(ctx) && canScheduleExactAlarmsForContext(ctx);
        if (useExact) {
            if (Build.VERSION.SDK_INT >= 23) {
                am.setExactAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, fireTimeMs, pending);
            } else {
                am.setExact(AlarmManager.RTC_WAKEUP, fireTimeMs, pending);
            }
        } else {
            am.set(AlarmManager.RTC_WAKEUP, fireTimeMs, pending);
        }
    }

    public void cancelPendingNotification(int id) {
        sScheduled.remove(id);
        removePersistedExtras(mContext, id);
        if (mContext == null) {
            return;
        }
        Intent intent = new Intent(mContext, UnityNotificationManager.class);
        int flags = PendingIntent.FLAG_NO_CREATE
                | (Build.VERSION.SDK_INT >= 23 ? PendingIntent.FLAG_IMMUTABLE : 0);
        PendingIntent pending = PendingIntent.getBroadcast(mContext, id, intent, flags);
        AlarmManager am = getAlarmManager(mContext);
        if (pending != null && am != null) {
            am.cancel(pending);
            pending.cancel();
        }
    }

    public void cancelAllPendingNotificationIntents() {
        Set<Integer> ids = new HashSet<>(sScheduled.keySet());
        if (mContext != null) {
            SharedPreferences prefs = mContext.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE);
            Set<String> saved = prefs.getStringSet(PREFS_IDS_KEY, null);
            if (saved != null) {
                for (String s : saved) {
                    try {
                        ids.add(Integer.parseInt(s));
                    } catch (NumberFormatException ignored) {
                    }
                }
            }
        }
        for (Integer id : ids) {
            cancelPendingNotification(id);
        }
    }

    public void cancelDisplayedNotification(int id) {
        NotificationManager nm = getNotificationManager(mContext);
        if (nm != null) {
            nm.cancel(id);
        }
    }

    public void cancelAllNotifications() {
        NotificationManager nm = getNotificationManager(mContext);
        if (nm != null) {
            nm.cancelAll();
        }
    }

    public int checkNotificationStatus(int id) {
        if (Build.VERSION.SDK_INT >= 23) {
            NotificationManager nm = getNotificationManager(mContext);
            if (nm != null) {
                for (StatusBarNotification sbn : nm.getActiveNotifications()) {
                    if (sbn.getId() == id) {
                        return 2; // Delivered
                    }
                }
            }
        }
        if (sScheduled.containsKey(id) || hasPersistedExtras(mContext, id)) {
            return 1; // Scheduled
        }
        return 0; // Unknown
    }

    public Notification getNotificationFromIntent(Intent intent) {
        if (intent == null) {
            return null;
        }
        Bundle extras = intent.getBundleExtra(KEY_NOTIFICATION_EXTRAS);
        if (extras != null) {
            Notification n = new Notification();
            n.extras = new Bundle(extras);
            return n;
        }
        return null;
    }

    public int getNotificationId(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getInt(KEY_ID, -1) : -1;
    }

    public String getNotificationChannelId(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getString(KEY_CHANNEL_ID, "") : "";
    }

    public String getNotificationTitle(Notification notification) {
        if (notification == null || notification.extras == null) return "";
        String direct = notification.extras.getString(KEY_TITLE, null);
        if (direct != null) return direct;
        CharSequence cs = notification.extras.getCharSequence(Notification.EXTRA_TITLE);
        return cs != null ? cs.toString() : "";
    }

    public String getNotificationText(Notification notification) {
        if (notification == null || notification.extras == null) return "";
        String direct = notification.extras.getString(KEY_TEXT, null);
        if (direct != null) return direct;
        CharSequence cs = notification.extras.getCharSequence(Notification.EXTRA_TEXT);
        return cs != null ? cs.toString() : "";
    }

    public String getNotificationSmallIcon(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getString(KEY_SMALL_ICON, "") : "";
    }

    public String getNotificationLargeIcon(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getString(KEY_LARGE_ICON, "") : "";
    }

    public String getNotificationData(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getString(KEY_DATA, "") : "";
    }

    public long getNotificationFireTime(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getLong(KEY_FIRE_TIME, 0L) : 0L;
    }

    public long getNotificationRepeatInterval(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getLong(KEY_REPEAT_INTERVAL, -1L) : -1L;
    }

    public int getNotificationStyle(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getInt(KEY_STYLE, 0) : 0;
    }

    public int getNotificationColor(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getInt(KEY_COLOR, 0) : 0;
    }

    public int getNotificationNumber(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getInt(KEY_NUMBER, -1) : -1;
    }

    public boolean getNotificationAutoCancel(Notification notification) {
        return notification != null && notification.extras != null && notification.extras.getBoolean(KEY_AUTO_CANCEL, false);
    }

    public boolean getNotificationUsesStopwatch(Notification notification) {
        return notification != null && notification.extras != null && notification.extras.getBoolean(KEY_USES_STOPWATCH, false);
    }

    public String getNotificationGroup(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getString(KEY_GROUP, "") : "";
    }

    public boolean getNotificationGroupSummary(Notification notification) {
        return notification != null && notification.extras != null && notification.extras.getBoolean(KEY_GROUP_SUMMARY, false);
    }

    public int getNotificationGroupAlertBehaviour(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getInt(KEY_GROUP_ALERT_BEHAVIOUR, 0) : 0;
    }

    public String getNotificationSortKey(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getString(KEY_SORT_KEY, "") : "";
    }

    public boolean getNotificationShowTimestamp(Notification notification) {
        return notification != null && notification.extras != null && notification.extras.getBoolean(KEY_SHOW_TIMESTAMP, false);
    }

    public long getNotificationCustomTimestamp(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getLong(KEY_CUSTOM_TIMESTAMP, -1L) : -1L;
    }

    public boolean getNotificationShowInForeground(Notification notification) {
        return notification == null || notification.extras == null || notification.extras.getBoolean(KEY_SHOW_IN_FOREGROUND, true);
    }

    public String getNotificationBigPicture(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getString(KEY_BIG_PICTURE, "") : "";
    }

    public String getNotificationBigPictureLargeIcon(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getString(KEY_BIG_PICTURE_LARGE_ICON, "") : "";
    }

    public String getNotificationBigPictureContentTitle(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getString(KEY_BIG_PICTURE_CONTENT_TITLE, "") : "";
    }

    public String getNotificationBigPictureContentDesc(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getString(KEY_BIG_PICTURE_CONTENT_DESC, "") : "";
    }

    public String getNotificationBigPictureSummary(Notification notification) {
        return notification != null && notification.extras != null ? notification.extras.getString(KEY_BIG_PICTURE_SUMMARY, "") : "";
    }

    public boolean getNotificationBigPictureShowCollapsed(Notification notification) {
        return notification != null && notification.extras != null && notification.extras.getBoolean(KEY_BIG_PICTURE_SHOW_COLLAPSED, false);
    }

    public void showNotificationSettings(String channelId) {
        if (mActivity == null) {
            return;
        }
        Intent intent;
        if (Build.VERSION.SDK_INT >= 26 && channelId != null && !channelId.isEmpty()) {
            intent = new Intent(Settings.ACTION_CHANNEL_NOTIFICATION_SETTINGS);
            intent.putExtra(Settings.EXTRA_APP_PACKAGE, mActivity.getPackageName());
            intent.putExtra(Settings.EXTRA_CHANNEL_ID, channelId);
        } else if (Build.VERSION.SDK_INT >= 26) {
            intent = new Intent(Settings.ACTION_APP_NOTIFICATION_SETTINGS);
            intent.putExtra(Settings.EXTRA_APP_PACKAGE, mActivity.getPackageName());
        } else {
            intent = new Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS,
                    Uri.parse("package:" + mActivity.getPackageName()));
        }
        mActivity.startActivity(intent);
    }

    public void requestExactAlarmPermission() {
        if (Build.VERSION.SDK_INT >= 31 && mActivity != null) {
            Intent intent = new Intent(Settings.ACTION_REQUEST_SCHEDULE_EXACT_ALARM,
                    Uri.parse("package:" + mActivity.getPackageName()));
            mActivity.startActivity(intent);
        }
    }

    public void requestIgnoreBatteryOptimizations() {
        if (Build.VERSION.SDK_INT >= 23 && mActivity != null) {
            Intent intent = new Intent(Settings.ACTION_REQUEST_IGNORE_BATTERY_OPTIMIZATIONS,
                    Uri.parse("package:" + mActivity.getPackageName()));
            mActivity.startActivity(intent);
        }
    }

    @Override
    public void onReceive(Context context, Intent intent) {
        if (context == null || intent == null) {
            return;
        }
        Context appCtx = context.getApplicationContext();
        UnityNotificationManager mgr = getNotificationManagerImpl(appCtx);
        int id = intent.getIntExtra(KEY_ID, -1);
        if (id < 0) {
            return;
        }

        Notification.Builder builder = sScheduled.get(id);
        if (builder == null) {
            builder = mgr.rebuildFromPersisted(appCtx, id);
        }
        if (builder == null) {
            return;
        }

        Bundle extras = getBuilderExtras(builder);
        mgr.attachContentIntent(appCtx, builder, id, extras);
        Notification notification = builder.build();
        mgr.deliverNotification(appCtx, id, notification, extras);

        long repeatMs = extras != null ? extras.getLong(KEY_REPEAT_INTERVAL, -1L) : -1L;
        if (repeatMs > 0) {
            long nextFire = System.currentTimeMillis() + repeatMs;
            extras.putLong(KEY_FIRE_TIME, nextFire);
            builder.setExtras(extras);
            sBuilderExtras.put(builder, extras);
            sScheduled.put(id, builder);
            mgr.persistScheduledExtras(appCtx, id, extras);
            mgr.scheduleAlarm(appCtx, id, nextFire);
        }
    }

    private Notification.Builder rebuildFromPersisted(Context appCtx, int id) {
        SharedPreferences prefs = appCtx.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE);
        String raw = prefs.getString("notif_" + id, null);
        if (raw == null) {
            return null;
        }
        try {
            JSONObject obj = new JSONObject(raw);
            return createNotificationBuilderForContext(
                    appCtx,
                    obj.optInt(KEY_ID, id),
                    obj.optString(KEY_CHANNEL_ID, ""),
                    obj.optString(KEY_TITLE, ""),
                    obj.optString(KEY_TEXT, ""),
                    obj.optString(KEY_SMALL_ICON, ""),
                    obj.optString(KEY_LARGE_ICON, ""),
                    obj.optLong(KEY_FIRE_TIME, 0L),
                    obj.optLong(KEY_REPEAT_INTERVAL, -1L),
                    obj.optInt(KEY_STYLE, 0),
                    obj.optInt(KEY_COLOR, 0),
                    obj.optInt(KEY_NUMBER, -1),
                    obj.optBoolean(KEY_AUTO_CANCEL, false),
                    obj.optBoolean(KEY_USES_STOPWATCH, false),
                    obj.optString(KEY_GROUP, ""),
                    obj.optBoolean(KEY_GROUP_SUMMARY, false),
                    obj.optInt(KEY_GROUP_ALERT_BEHAVIOUR, 0),
                    obj.optString(KEY_SORT_KEY, ""),
                    obj.optString(KEY_DATA, ""),
                    obj.optBoolean(KEY_SHOW_TIMESTAMP, false),
                    obj.optLong(KEY_CUSTOM_TIMESTAMP, -1L),
                    obj.optBoolean(KEY_SHOW_IN_FOREGROUND, true),
                    obj.optString(KEY_BIG_PICTURE, ""),
                    obj.optString(KEY_BIG_PICTURE_LARGE_ICON, ""),
                    obj.optString(KEY_BIG_PICTURE_CONTENT_TITLE, ""),
                    obj.optString(KEY_BIG_PICTURE_CONTENT_DESC, ""),
                    obj.optString(KEY_BIG_PICTURE_SUMMARY, ""),
                    obj.optBoolean(KEY_BIG_PICTURE_SHOW_COLLAPSED, false));
        } catch (Exception ignored) {
            return null;
        }
    }

    void rescheduleAllPersisted(Context context) {
        if (context == null) {
            return;
        }
        Context appCtx = context.getApplicationContext();
        SharedPreferences prefs = appCtx.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE);
        Set<String> saved = prefs.getStringSet(PREFS_IDS_KEY, null);
        if (saved == null || saved.isEmpty()) {
            return;
        }
        for (String idStr : new ArrayList<>(saved)) {
            try {
                int id = Integer.parseInt(idStr);
                Notification.Builder builder = rebuildFromPersisted(appCtx, id);
                if (builder != null) {
                    scheduleNotificationForContext(appCtx, builder);
                }
            } catch (Exception ignored) {
            }
        }
    }

    private void deliverNotification(Context ctx, int id, Notification notification, Bundle extras) {
        long repeatMs = extras != null ? extras.getLong(KEY_REPEAT_INTERVAL, -1L) : -1L;
        if (repeatMs <= 0) {
            sScheduled.remove(id);
            removePersistedExtras(ctx, id);
        }

        boolean showInForeground = extras == null || extras.getBoolean(KEY_SHOW_IN_FOREGROUND, true);
        boolean suppressDisplay = !showInForeground && isAppInForeground(ctx);
        if (!suppressDisplay) {
            NotificationManager nm = getNotificationManager(ctx);
            if (nm != null) {
                nm.notify(id, notification);
            }
        }

        NotificationCallback cb = sCallback;
        if (cb != null) {
            cb.onSentNotification(notification);
        }
    }

    private void persistScheduledExtras(Context ctx, int id, Bundle extras) {
        if (ctx == null || extras == null) {
            return;
        }
        try {
            JSONObject obj = new JSONObject();
            obj.put(KEY_ID, id);
            obj.put(KEY_CHANNEL_ID, extras.getString(KEY_CHANNEL_ID, ""));
            obj.put(KEY_TITLE, extras.getString(KEY_TITLE, ""));
            obj.put(KEY_TEXT, extras.getString(KEY_TEXT, ""));
            obj.put(KEY_SMALL_ICON, extras.getString(KEY_SMALL_ICON, ""));
            obj.put(KEY_LARGE_ICON, extras.getString(KEY_LARGE_ICON, ""));
            obj.put(KEY_DATA, extras.getString(KEY_DATA, ""));
            obj.put(KEY_FIRE_TIME, extras.getLong(KEY_FIRE_TIME, 0L));
            obj.put(KEY_REPEAT_INTERVAL, extras.getLong(KEY_REPEAT_INTERVAL, -1L));
            obj.put(KEY_STYLE, extras.getInt(KEY_STYLE, 0));
            obj.put(KEY_COLOR, extras.getInt(KEY_COLOR, 0));
            obj.put(KEY_NUMBER, extras.getInt(KEY_NUMBER, -1));
            obj.put(KEY_AUTO_CANCEL, extras.getBoolean(KEY_AUTO_CANCEL, false));
            obj.put(KEY_USES_STOPWATCH, extras.getBoolean(KEY_USES_STOPWATCH, false));
            obj.put(KEY_GROUP, extras.getString(KEY_GROUP, ""));
            obj.put(KEY_GROUP_SUMMARY, extras.getBoolean(KEY_GROUP_SUMMARY, false));
            obj.put(KEY_GROUP_ALERT_BEHAVIOUR, extras.getInt(KEY_GROUP_ALERT_BEHAVIOUR, 0));
            obj.put(KEY_SORT_KEY, extras.getString(KEY_SORT_KEY, ""));
            obj.put(KEY_SHOW_TIMESTAMP, extras.getBoolean(KEY_SHOW_TIMESTAMP, false));
            obj.put(KEY_CUSTOM_TIMESTAMP, extras.getLong(KEY_CUSTOM_TIMESTAMP, -1L));
            obj.put(KEY_SHOW_IN_FOREGROUND, extras.getBoolean(KEY_SHOW_IN_FOREGROUND, true));
            obj.put(KEY_BIG_PICTURE, extras.getString(KEY_BIG_PICTURE, ""));
            obj.put(KEY_BIG_PICTURE_LARGE_ICON, extras.getString(KEY_BIG_PICTURE_LARGE_ICON, ""));
            obj.put(KEY_BIG_PICTURE_CONTENT_TITLE, extras.getString(KEY_BIG_PICTURE_CONTENT_TITLE, ""));
            obj.put(KEY_BIG_PICTURE_CONTENT_DESC, extras.getString(KEY_BIG_PICTURE_CONTENT_DESC, ""));
            obj.put(KEY_BIG_PICTURE_SUMMARY, extras.getString(KEY_BIG_PICTURE_SUMMARY, ""));
            obj.put(KEY_BIG_PICTURE_SHOW_COLLAPSED, extras.getBoolean(KEY_BIG_PICTURE_SHOW_COLLAPSED, false));

            SharedPreferences prefs = ctx.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE);
            Set<String> ids = new HashSet<>(prefs.getStringSet(PREFS_IDS_KEY, new HashSet<>()));
            ids.add(Integer.toString(id));
            prefs.edit()
                    .putString("notif_" + id, obj.toString())
                    .putStringSet(PREFS_IDS_KEY, ids)
                    .apply();
        } catch (Exception ignored) {
        }
    }

    private void removePersistedExtras(Context ctx, int id) {
        if (ctx == null) {
            return;
        }
        SharedPreferences prefs = ctx.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE);
        Set<String> existing = prefs.getStringSet(PREFS_IDS_KEY, null);
        if (existing == null) {
            return;
        }
        Set<String> ids = new HashSet<>(existing);
        ids.remove(Integer.toString(id));
        prefs.edit()
                .remove("notif_" + id)
                .putStringSet(PREFS_IDS_KEY, ids)
                .apply();
    }

    private boolean hasPersistedExtras(Context ctx, int id) {
        if (ctx == null) {
            return false;
        }
        SharedPreferences prefs = ctx.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE);
        return prefs.contains("notif_" + id);
    }

    private static Intent createLaunchActivityIntent(Context ctx) {
        if (ctx == null) {
            return null;
        }
        try {
            ApplicationInfo ai = ctx.getPackageManager()
                    .getApplicationInfo(ctx.getPackageName(), PackageManager.GET_META_DATA);
            if (ai != null && ai.metaData != null) {
                String customActivity = ai.metaData.getString(META_CUSTOM_ACTIVITY);
                if (customActivity != null && !customActivity.isEmpty()) {
                    Class<?> cls = Class.forName(customActivity);
                    return new Intent(ctx, cls);
                }
            }
        } catch (Exception ignored) {
        }
        return ctx.getPackageManager().getLaunchIntentForPackage(ctx.getPackageName());
    }

    private static boolean isExactSchedulingEnabled(Context ctx) {
        if (ctx == null) {
            return false;
        }
        try {
            ApplicationInfo ai = ctx.getPackageManager()
                    .getApplicationInfo(ctx.getPackageName(), PackageManager.GET_META_DATA);
            if (ai != null && ai.metaData != null) {
                Object val = ai.metaData.get(META_EXACT_SCHEDULING);
                if (val instanceof Integer) {
                    return ((Integer) val) == 1;
                }
                if (val instanceof String) {
                    return "1".equals(val) || "true".equalsIgnoreCase((String) val);
                }
                if (val instanceof Boolean) {
                    return (Boolean) val;
                }
            }
        } catch (Exception ignored) {
        }
        return false;
    }

    private static boolean canScheduleExactAlarmsForContext(Context ctx) {
        if (Build.VERSION.SDK_INT < 31) {
            return true;
        }
        AlarmManager am = getAlarmManager(ctx);
        return am != null && am.canScheduleExactAlarms();
    }

    private static boolean isAppInForeground(Context ctx) {
        if (ctx == null) {
            return false;
        }
        ActivityManager am = (ActivityManager) ctx.getSystemService(Context.ACTIVITY_SERVICE);
        if (am == null) {
            return false;
        }
        List<ActivityManager.RunningAppProcessInfo> procs = am.getRunningAppProcesses();
        if (procs == null) {
            return false;
        }
        String pkg = ctx.getPackageName();
        for (ActivityManager.RunningAppProcessInfo p : procs) {
            if (pkg.equals(p.processName)
                    && p.importance == ActivityManager.RunningAppProcessInfo.IMPORTANCE_FOREGROUND) {
                return true;
            }
        }
        return false;
    }

    private static Bitmap loadBitmap(Context ctx, String nameOrPath) {
        if (ctx == null || nameOrPath == null || nameOrPath.isEmpty()) {
            return null;
        }
        int resId = resolveDrawableResource(ctx, nameOrPath);
        if (resId != 0) {
            return BitmapFactory.decodeResource(ctx.getResources(), resId);
        }
        File f = new File(nameOrPath);
        if (f.isFile()) {
            return BitmapFactory.decodeFile(nameOrPath);
        }
        return null;
    }

    private static int resolveDrawableResource(Context ctx, String name) {
        if (ctx == null || name == null || name.isEmpty()) {
            return 0;
        }
        return ctx.getResources().getIdentifier(name, "drawable", ctx.getPackageName());
    }

    private static NotificationManager getNotificationManager(Context ctx) {
        return ctx != null
                ? (NotificationManager) ctx.getSystemService(Context.NOTIFICATION_SERVICE)
                : null;
    }

    private static AlarmManager getAlarmManager(Context ctx) {
        return ctx != null
                ? (AlarmManager) ctx.getSystemService(Context.ALARM_SERVICE)
                : null;
    }
}
