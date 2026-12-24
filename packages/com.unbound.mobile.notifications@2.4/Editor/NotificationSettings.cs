// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using Unity.Notifications.iOS;
using UnityEngine;

namespace Unity.Notifications
{
    public class NotificationSettings
    {
        public static class AndroidSettings
        {
            public static bool RescheduleOnDeviceRestart
            {
                get => NotificationSettingsManager.Initialize().AndroidValues.GetBool(
                    NotificationSettingsManager.k_AndroidRescheduleKey, false);
                set
                {
                    var mgr = NotificationSettingsManager.Initialize();
                    mgr.AndroidValues.SetBool(NotificationSettingsManager.k_AndroidRescheduleKey, value);
                    mgr.SaveSettings();
                }
            }

            public static AndroidExactSchedulingOption ExactSchedulingOption
            {
                get => (AndroidExactSchedulingOption)NotificationSettingsManager.Initialize().AndroidValues.GetInt(
                    NotificationSettingsManager.k_AndroidExactSchedulingKey, 0);
                set
                {
                    var mgr = NotificationSettingsManager.Initialize();
                    mgr.AndroidValues.SetInt(NotificationSettingsManager.k_AndroidExactSchedulingKey, (int)value);
                    mgr.SaveSettings();
                }
            }

            public static bool UseCustomActivity
            {
                get => NotificationSettingsManager.Initialize().AndroidValues.GetBool(
                    NotificationSettingsManager.k_AndroidUseCustomActivityKey, false);
                set
                {
                    var mgr = NotificationSettingsManager.Initialize();
                    mgr.AndroidValues.SetBool(NotificationSettingsManager.k_AndroidUseCustomActivityKey, value);
                    mgr.SaveSettings();
                }
            }

            public static string CustomActivityString
            {
                get => NotificationSettingsManager.Initialize().AndroidValues.GetString(
                    NotificationSettingsManager.k_AndroidCustomActivityStringKey,
                    NotificationSettingsManager.k_DefaultAndroidActivity);
                set
                {
                    var mgr = NotificationSettingsManager.Initialize();
                    mgr.AndroidValues.SetValue(
                        NotificationSettingsManager.k_AndroidCustomActivityStringKey,
                        value ?? string.Empty);
                    mgr.SaveSettings();
                }
            }

            public static void AddDrawableResource(string id, Texture2D image, NotificationIconType type)
            {
                var mgr = NotificationSettingsManager.Initialize();
                mgr.DrawableResources.Add(new DrawableResourceData
                {
                    Id = id,
                    Asset = image,
                    Type = type,
                });
                mgr.SaveSettings();
            }

            public static void RemoveDrawableResource(string id)
            {
                var mgr = NotificationSettingsManager.Initialize();
                var list = mgr.DrawableResources;
                bool removed = false;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (list[i] != null && string.Equals(list[i].Id, id, StringComparison.Ordinal))
                    {
                        list.RemoveAt(i);
                        removed = true;
                    }
                }
                if (removed)
                    mgr.SaveSettings();
            }

            public static void RemoveDrawableResource(int index)
            {
                var mgr = NotificationSettingsManager.Initialize();
                var list = mgr.DrawableResources;
                if (index < 0 || index >= list.Count)
                    return;
                list.RemoveAt(index);
                mgr.SaveSettings();
            }

            public static void ClearDrawableResources()
            {
                var mgr = NotificationSettingsManager.Initialize();
                if (mgr.DrawableResources.Count > 0)
                {
                    mgr.DrawableResources.Clear();
                    mgr.SaveSettings();
                }
            }
        }

        public static class iOSSettings
        {
            private const AuthorizationOption k_DefaultAuthOptions =
                AuthorizationOption.Badge | AuthorizationOption.Sound | AuthorizationOption.Alert;

            public static bool RequestAuthorizationOnAppLaunch
            {
                get => NotificationSettingsManager.Initialize().iOSValues.GetBool(
                    NotificationSettingsManager.k_iOSRequestAuthOnLaunchKey, true);
                set
                {
                    var mgr = NotificationSettingsManager.Initialize();
                    mgr.iOSValues.SetBool(NotificationSettingsManager.k_iOSRequestAuthOnLaunchKey, value);
                    mgr.SaveSettings();
                }
            }

            public static AuthorizationOption DefaultAuthorizationOptions
            {
                get => (AuthorizationOption)NotificationSettingsManager.Initialize().iOSValues.GetInt(
                    NotificationSettingsManager.k_iOSDefaultAuthOptionsKey, (int)k_DefaultAuthOptions);
                set
                {
                    var mgr = NotificationSettingsManager.Initialize();
                    mgr.iOSValues.SetInt(NotificationSettingsManager.k_iOSDefaultAuthOptionsKey, (int)value);
                    mgr.SaveSettings();
                }
            }

            public static bool AddRemoteNotificationCapability
            {
                get => NotificationSettingsManager.Initialize().iOSValues.GetBool(
                    NotificationSettingsManager.k_iOSAddRemoteCapabilityKey, false);
                set
                {
                    var mgr = NotificationSettingsManager.Initialize();
                    mgr.iOSValues.SetBool(NotificationSettingsManager.k_iOSAddRemoteCapabilityKey, value);
                    mgr.SaveSettings();
                }
            }

            public static bool NotificationRequestAuthorizationForRemoteNotificationsOnAppLaunch
            {
                get => NotificationSettingsManager.Initialize().iOSValues.GetBool(
                    NotificationSettingsManager.k_iOSRequestRemoteOnLaunchKey, false);
                set
                {
                    var mgr = NotificationSettingsManager.Initialize();
                    mgr.iOSValues.SetBool(NotificationSettingsManager.k_iOSRequestRemoteOnLaunchKey, value);
                    mgr.SaveSettings();
                }
            }

            public static PresentationOption RemoteNotificationForegroundPresentationOptions
            {
                get => (PresentationOption)NotificationSettingsManager.Initialize().iOSValues.GetInt(
                    NotificationSettingsManager.k_iOSRemoteFgPresentationKey, -1);
                set
                {
                    var mgr = NotificationSettingsManager.Initialize();
                    mgr.iOSValues.SetInt(NotificationSettingsManager.k_iOSRemoteFgPresentationKey, (int)value);
                    mgr.SaveSettings();
                }
            }

            public static bool UseAPSReleaseEnvironment
            {
                get => NotificationSettingsManager.Initialize().iOSValues.GetBool(
                    NotificationSettingsManager.k_iOSUseApsReleaseKey, false);
                set
                {
                    var mgr = NotificationSettingsManager.Initialize();
                    mgr.iOSValues.SetBool(NotificationSettingsManager.k_iOSUseApsReleaseKey, value);
                    mgr.SaveSettings();
                }
            }

            public static bool UseLocationNotificationTrigger
            {
                get => NotificationSettingsManager.Initialize().iOSValues.GetBool(
                    NotificationSettingsManager.k_iOSUseLocationTriggerKey, false);
                set
                {
                    var mgr = NotificationSettingsManager.Initialize();
                    mgr.iOSValues.SetBool(NotificationSettingsManager.k_iOSUseLocationTriggerKey, value);
                    mgr.SaveSettings();
                }
            }

            public static bool AddTimeSensitiveEntitlement
            {
                get => NotificationSettingsManager.Initialize().iOSValues.GetBool(
                    NotificationSettingsManager.k_iOSAddTimeSensitiveKey, false);
                set
                {
                    var mgr = NotificationSettingsManager.Initialize();
                    mgr.iOSValues.SetBool(NotificationSettingsManager.k_iOSAddTimeSensitiveKey, value);
                    mgr.SaveSettings();
                }
            }
        }
    }
}
