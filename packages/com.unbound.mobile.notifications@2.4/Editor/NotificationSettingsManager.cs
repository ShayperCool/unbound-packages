// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.IO;
using Unity.Notifications.iOS;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Notifications
{
    internal class NotificationSettingsManager : ScriptableObject
    {
        internal const string k_SettingsAssetPath = "ProjectSettings/NotificationsSettings.asset";

        internal const string k_AndroidRescheduleKey = "UnityNotificationAndroidRescheduleOnDeviceRestart";
        internal const string k_AndroidExactSchedulingKey = "UnityNotificationAndroidScheduleExactAlarms";
        internal const string k_AndroidUseCustomActivityKey = "UnityNotificationAndroidUseCustomActivity";
        internal const string k_AndroidCustomActivityStringKey = "UnityNotificationAndroidCustomActivityString";
        internal const string k_DefaultAndroidActivity = "com.unity3d.player.UnityPlayerActivity";

        internal const string k_iOSRequestAuthOnLaunchKey = "UnityNotificationRequestAuthorizationOnAppLaunch";
        internal const string k_iOSDefaultAuthOptionsKey = "UnityNotificationDefaultAuthorizationOptions";
        internal const string k_iOSAddRemoteCapabilityKey = "UnityAddRemoteNotificationCapability";
        internal const string k_iOSRequestRemoteOnLaunchKey = "UnityNotificationRequestAuthorizationForRemoteNotificationsOnAppLaunch";
        internal const string k_iOSRemoteFgPresentationKey = "UnityRemoteNotificationForegroundPresentationOptions";
        internal const string k_iOSUseApsReleaseKey = "UnityUseAPSReleaseEnvironment";
        internal const string k_iOSUseLocationTriggerKey = "UnityUseLocationNotificationTrigger";
        internal const string k_iOSAddTimeSensitiveKey = "UnityAddTimeSensitiveEntitlement";

        private const int k_DefaultiOSAuthOptions =
            (int)(AuthorizationOption.Badge | AuthorizationOption.Sound | AuthorizationOption.Alert);
        private const int k_DefaultiOSRemoteFgPresentation = -1;

        private static NotificationSettingsManager s_Instance;

        [FormerlySerializedAs("toolbarInt")]
        public int ToolbarIndex;

        [SerializeField, FormerlySerializedAs("iOSNotificationEditorSettingsValues")]
        private NotificationSettingsCollection m_iOSNotificationSettingsValues = new NotificationSettingsCollection();

        [SerializeField, FormerlySerializedAs("AndroidNotificationEditorSettingsValues")]
        private NotificationSettingsCollection m_AndroidNotificationSettingsValues = new NotificationSettingsCollection();

        [FormerlySerializedAs("TrackedResourceAssets")]
        public List<DrawableResourceData> DrawableResources = new List<DrawableResourceData>();

        [NonSerialized]
        public List<NotificationSetting> iOSNotificationSettings;

        [NonSerialized]
        public List<NotificationSetting> AndroidNotificationSettings;

        internal NotificationSettingsCollection iOSValues
        {
            get
            {
                if (m_iOSNotificationSettingsValues == null)
                    m_iOSNotificationSettingsValues = new NotificationSettingsCollection();
                return m_iOSNotificationSettingsValues;
            }
        }

        internal NotificationSettingsCollection AndroidValues
        {
            get
            {
                if (m_AndroidNotificationSettingsValues == null)
                    m_AndroidNotificationSettingsValues = new NotificationSettingsCollection();
                return m_AndroidNotificationSettingsValues;
            }
        }

        internal static NotificationSettingsManager Initialize()
        {
            if (s_Instance != null)
                return s_Instance;

            var manager = CreateInstance<NotificationSettingsManager>();
            manager.hideFlags = HideFlags.HideAndDontSave;
            manager.LoadFromDisk();
            manager.EnsureDefaultEntries();
            manager.BuildSettingDescriptors();
            s_Instance = manager;
            return s_Instance;
        }

        private void LoadFromDisk()
        {
            try
            {
                if (File.Exists(k_SettingsAssetPath))
                {
                    string json = File.ReadAllText(k_SettingsAssetPath);
                    if (!string.IsNullOrWhiteSpace(json))
                        EditorJsonUtility.FromJsonOverwrite(json, this);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Failed to load Mobile Notifications settings: " + ex.Message);
            }
        }

        internal void SaveSettings()
        {
            EnsureDefaultEntries();
            try
            {
                string dir = Path.GetDirectoryName(k_SettingsAssetPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                string json = EditorJsonUtility.ToJson(this, true);
                File.WriteAllText(k_SettingsAssetPath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Failed to save Mobile Notifications settings: " + ex.Message);
            }
        }

        private void EnsureDefaultEntries()
        {
            if (DrawableResources == null)
                DrawableResources = new List<DrawableResourceData>();

            var android = AndroidValues;
            if (!android.TryGetValue(k_AndroidRescheduleKey, out _))
                android.SetBool(k_AndroidRescheduleKey, false);
            if (!android.TryGetValue(k_AndroidExactSchedulingKey, out _))
                android.SetInt(k_AndroidExactSchedulingKey, 0);
            if (!android.TryGetValue(k_AndroidUseCustomActivityKey, out _))
                android.SetBool(k_AndroidUseCustomActivityKey, false);
            if (!android.TryGetValue(k_AndroidCustomActivityStringKey, out _))
                android.SetValue(k_AndroidCustomActivityStringKey, k_DefaultAndroidActivity);

            var ios = iOSValues;
            if (!ios.TryGetValue(k_iOSRequestAuthOnLaunchKey, out _))
                ios.SetBool(k_iOSRequestAuthOnLaunchKey, true);
            if (!ios.TryGetValue(k_iOSDefaultAuthOptionsKey, out _))
                ios.SetInt(k_iOSDefaultAuthOptionsKey, k_DefaultiOSAuthOptions);
            if (!ios.TryGetValue(k_iOSAddRemoteCapabilityKey, out _))
                ios.SetBool(k_iOSAddRemoteCapabilityKey, false);
            if (!ios.TryGetValue(k_iOSRequestRemoteOnLaunchKey, out _))
                ios.SetBool(k_iOSRequestRemoteOnLaunchKey, false);
            if (!ios.TryGetValue(k_iOSRemoteFgPresentationKey, out _))
                ios.SetInt(k_iOSRemoteFgPresentationKey, k_DefaultiOSRemoteFgPresentation);
            if (!ios.TryGetValue(k_iOSUseApsReleaseKey, out _))
                ios.SetBool(k_iOSUseApsReleaseKey, false);
            if (!ios.TryGetValue(k_iOSUseLocationTriggerKey, out _))
                ios.SetBool(k_iOSUseLocationTriggerKey, false);
            if (!ios.TryGetValue(k_iOSAddTimeSensitiveKey, out _))
                ios.SetBool(k_iOSAddTimeSensitiveKey, false);
        }

        private void BuildSettingDescriptors()
        {
            AndroidNotificationSettings = new List<NotificationSetting>
            {
                new NotificationSetting(
                    k_AndroidRescheduleKey,
                    "Reschedule Notifications on Device Restart",
                    "Automatically reschedule notifications after the Android device restarts.",
                    AndroidValues.GetBool(k_AndroidRescheduleKey, false)),
                new NotificationSetting(
                    k_AndroidExactSchedulingKey,
                    "Exact Scheduling Option",
                    "Configures exact alarm scheduling and related Android permissions.",
                    (AndroidExactSchedulingOption)AndroidValues.GetInt(k_AndroidExactSchedulingKey, 0)),
                new NotificationSetting(
                    k_AndroidUseCustomActivityKey,
                    "Use Custom Activity",
                    "Override the Android activity launched when tapping a notification.",
                    AndroidValues.GetBool(k_AndroidUseCustomActivityKey, false)),
                new NotificationSetting(
                    k_AndroidCustomActivityStringKey,
                    "Custom Activity Name",
                    "Fully qualified class name of the custom Android notification activity.",
                    AndroidValues.GetString(k_AndroidCustomActivityStringKey, k_DefaultAndroidActivity),
                    new[] { k_AndroidUseCustomActivityKey }),
            };

            iOSNotificationSettings = new List<NotificationSetting>
            {
                new NotificationSetting(
                    k_iOSRequestAuthOnLaunchKey,
                    "Request Authorization on App Launch",
                    "Request notification permissions automatically when the iOS application launches.",
                    iOSValues.GetBool(k_iOSRequestAuthOnLaunchKey, true)),
                new NotificationSetting(
                    k_iOSDefaultAuthOptionsKey,
                    "Default Authorization Options",
                    "Default iOS notification authorization flags requested on app launch.",
                    (AuthorizationOption)iOSValues.GetInt(k_iOSDefaultAuthOptionsKey, k_DefaultiOSAuthOptions)),
                new NotificationSetting(
                    k_iOSAddRemoteCapabilityKey,
                    "Enable Push Notifications",
                    "Adds the remote-notification background mode and APS entitlement to the Xcode project.",
                    iOSValues.GetBool(k_iOSAddRemoteCapabilityKey, false)),
                new NotificationSetting(
                    k_iOSRequestRemoteOnLaunchKey,
                    "Register for Push Notifications on App Launch",
                    "Register for remote APNs notifications automatically on launch.",
                    iOSValues.GetBool(k_iOSRequestRemoteOnLaunchKey, false),
                    new[] { k_iOSAddRemoteCapabilityKey }),
                new NotificationSetting(
                    k_iOSRemoteFgPresentationKey,
                    "Remote Notification Foreground Presentation",
                    "Presentation options for remote notifications arriving in the foreground.",
                    (PresentationOption)iOSValues.GetInt(k_iOSRemoteFgPresentationKey, k_DefaultiOSRemoteFgPresentation)),
                new NotificationSetting(
                    k_iOSUseApsReleaseKey,
                    "Use APS Release Environment",
                    "Use the production APS environment entitlement instead of development.",
                    iOSValues.GetBool(k_iOSUseApsReleaseKey, false),
                    new[] { k_iOSAddRemoteCapabilityKey }),
                new NotificationSetting(
                    k_iOSUseLocationTriggerKey,
                    "Include CoreLocation Framework",
                    "Links CoreLocation.framework to support iOS location notification triggers.",
                    iOSValues.GetBool(k_iOSUseLocationTriggerKey, false)),
                new NotificationSetting(
                    k_iOSAddTimeSensitiveKey,
                    "Add Time Sensitive Entitlement",
                    "Adds the com.apple.developer.usernotifications.time-sensitive entitlement.",
                    iOSValues.GetBool(k_iOSAddTimeSensitiveKey, false)),
            };
        }
    }
}
