// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#if UNITY_ANDROID
using System;
using System.Collections.Generic;
using Unity.Android.Gradle.Manifest;
using UnityEditor.Android;

namespace Unity.Notifications
{
    internal class AndroidNotificationPostProcessor : AndroidProjectFilesModifier
    {
        private const string k_ManifestRelativePath =
            "unityLibrary/mobilenotifications.androidlib/src/main/AndroidManifest.xml";
        private const string k_DrawableBasePath =
            "unityLibrary/mobilenotifications.androidlib/src/main/res";

        public override AndroidProjectFilesModifierContext Setup()
        {
            var context = new AndroidProjectFilesModifierContext();
            context.Outputs.AddManifestFile(k_ManifestRelativePath);

            var mgr = NotificationSettingsManager.Initialize();
            var seenPaths = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < mgr.DrawableResources.Count; i++)
            {
                var res = mgr.DrawableResources[i];
                if (res == null || string.IsNullOrEmpty(res.Id) || res.Asset == null)
                    continue;

                for (int b = 0; b < TextureAssetUtils.AndroidDensityBuckets.Length; b++)
                {
                    var bucket = TextureAssetUtils.AndroidDensityBuckets[b];
                    string outPath = k_DrawableBasePath + "/" + bucket.Folder + "/" + res.Id + ".png";
                    if (seenPaths.Add(outPath))
                        context.Outputs.AddFileWithContents(outPath);
                }
            }

            return context;
        }

        public override void OnModifyAndroidProjectFiles(AndroidProjectFiles projectFiles)
        {
            if (projectFiles == null)
                return;

            var manifestFile = new AndroidManifestFile();
            var manifest = manifestFile.Manifest;

            manifest.AddUsesPermission("android.permission.POST_NOTIFICATIONS");

            var managerReceiver = manifest.Application.AddReceiver("com.unity.androidnotifications.UnityNotificationManager");
            managerReceiver.Attributes.Exported.Set(false);

            if (NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart)
            {
                manifest.AddUsesPermission("android.permission.RECEIVE_BOOT_COMPLETED");
                var bootReceiver = manifest.Application.AddReceiver("com.unity.androidnotifications.UnityNotificationRestartReceiver");
                bootReceiver.Attributes.Exported.Set(false);
                var filter = new IntentFilter();
                var action = new Unity.Android.Gradle.Manifest.Action();
                action.Attributes.Name.Set("android.intent.action.BOOT_COMPLETED");
                filter.ActionList.AddElement(action);
                bootReceiver.IntentFilterList.AddElement(filter);
            }

            var exactOpt = NotificationSettings.AndroidSettings.ExactSchedulingOption;
            bool exactWhenAvailable = (exactOpt & AndroidExactSchedulingOption.ExactWhenAvailable) != 0;
            manifest.Application.AddMetaDataValue(
                "com.unity.androidnotifications.exact_scheduling",
                exactWhenAvailable ? "1" : "0");

            if ((exactOpt & AndroidExactSchedulingOption.AddScheduleExactPermission) != 0)
                manifest.AddUsesPermission("android.permission.SCHEDULE_EXACT_ALARM");

            if ((exactOpt & AndroidExactSchedulingOption.AddUseExactAlarmPermission) != 0)
                manifest.AddUsesPermission("android.permission.USE_EXACT_ALARM");

            if ((exactOpt & AndroidExactSchedulingOption.AddRequestIgnoreBatteryOptimizationsPermission) != 0)
                manifest.AddUsesPermissionSdk23("android.permission.REQUEST_IGNORE_BATTERY_OPTIMIZATIONS");

            if (NotificationSettings.AndroidSettings.UseCustomActivity)
            {
                manifest.Application.AddMetaDataValue(
                    "custom_notification_android_activity",
                    NotificationSettings.AndroidSettings.CustomActivityString ?? string.Empty);
            }

            projectFiles.SetManifestFile(k_ManifestRelativePath, manifestFile);

            var mgr = NotificationSettingsManager.Initialize();
            var emittedIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < mgr.DrawableResources.Count; i++)
            {
                var res = mgr.DrawableResources[i];
                if (res == null || string.IsNullOrEmpty(res.Id) || res.Asset == null)
                    continue;
                if (!emittedIds.Add(res.Id))
                    continue;

                bool isSmall = res.Type == NotificationIconType.Small;
                if (!TextureAssetUtils.TryReadSourcePixels(res.Asset, out var srcPixels, out int srcWidth, out int srcHeight))
                    continue;

                for (int b = 0; b < TextureAssetUtils.AndroidDensityBuckets.Length; b++)
                {
                    var bucket = TextureAssetUtils.AndroidDensityBuckets[b];
                    int size = isSmall ? bucket.SmallSize : bucket.LargeSize;
                    byte[] png = TextureAssetUtils.EncodeNotificationIconPng(srcPixels, srcWidth, srcHeight, size, isSmall);
                    if (png != null)
                    {
                        string outPath = k_DrawableBasePath + "/" + bucket.Folder + "/" + res.Id + ".png";
                        projectFiles.SetFileContents(outPath, png);
                    }
                }
            }
        }
    }
}
#endif
