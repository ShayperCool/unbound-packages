// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Collections.Generic;
using Unity.Notifications.iOS;
using UnityEditor;
using UnityEngine;

namespace Unity.Notifications
{
    internal class NotificationSettingsProvider : SettingsProvider
    {
        public NotificationSettingsProvider(string path, SettingsScope scope = SettingsScope.Project)
            : base(path, scope)
        {
            keywords = new HashSet<string>
            {
                "Mobile",
                "Notifications",
                "Android",
                "iOS",
                "Push",
                "APNs",
            };
        }

        [SettingsProvider]
        public static SettingsProvider CreateNotificationSettingsProvider()
        {
            return new NotificationSettingsProvider("Project/Mobile Notifications", SettingsScope.Project);
        }

        public override void OnGUI(string searchContext)
        {
            var mgr = NotificationSettingsManager.Initialize();
            EditorGUILayout.Space();

            EditorGUI.BeginChangeCheck();
            int nextTab = GUILayout.Toolbar(mgr.ToolbarIndex, NotificationStyles.PlatformTabs);
            if (EditorGUI.EndChangeCheck() && nextTab != mgr.ToolbarIndex)
            {
                mgr.ToolbarIndex = nextTab;
                mgr.SaveSettings();
            }

            EditorGUILayout.Space();

            if (mgr.ToolbarIndex == 0)
                DrawiOSSettings();
            else
                DrawAndroidSettings(mgr);
        }

        private static void DrawiOSSettings()
        {
            bool reqAuth = EditorGUILayout.Toggle(
                "Request Authorization on App Launch",
                NotificationSettings.iOSSettings.RequestAuthorizationOnAppLaunch);
            if (reqAuth != NotificationSettings.iOSSettings.RequestAuthorizationOnAppLaunch)
                NotificationSettings.iOSSettings.RequestAuthorizationOnAppLaunch = reqAuth;

            var defAuth = (AuthorizationOption)EditorGUILayout.EnumFlagsField(
                "Default Authorization Options",
                NotificationSettings.iOSSettings.DefaultAuthorizationOptions);
            if (defAuth != NotificationSettings.iOSSettings.DefaultAuthorizationOptions)
                NotificationSettings.iOSSettings.DefaultAuthorizationOptions = defAuth;

            bool remoteCap = EditorGUILayout.Toggle(
                "Enable Push Notifications",
                NotificationSettings.iOSSettings.AddRemoteNotificationCapability);
            if (remoteCap != NotificationSettings.iOSSettings.AddRemoteNotificationCapability)
                NotificationSettings.iOSSettings.AddRemoteNotificationCapability = remoteCap;

            using (new EditorGUI.DisabledScope(!remoteCap))
            {
                bool reqRemote = EditorGUILayout.Toggle(
                    "Register for Push on Launch",
                    NotificationSettings.iOSSettings.NotificationRequestAuthorizationForRemoteNotificationsOnAppLaunch);
                if (reqRemote != NotificationSettings.iOSSettings.NotificationRequestAuthorizationForRemoteNotificationsOnAppLaunch)
                    NotificationSettings.iOSSettings.NotificationRequestAuthorizationForRemoteNotificationsOnAppLaunch = reqRemote;

                bool apsRelease = EditorGUILayout.Toggle(
                    "Use APS Release Environment",
                    NotificationSettings.iOSSettings.UseAPSReleaseEnvironment);
                if (apsRelease != NotificationSettings.iOSSettings.UseAPSReleaseEnvironment)
                    NotificationSettings.iOSSettings.UseAPSReleaseEnvironment = apsRelease;
            }

            var remoteFg = (PresentationOption)EditorGUILayout.EnumFlagsField(
                "Remote Foreground Presentation",
                NotificationSettings.iOSSettings.RemoteNotificationForegroundPresentationOptions);
            if (remoteFg != NotificationSettings.iOSSettings.RemoteNotificationForegroundPresentationOptions)
                NotificationSettings.iOSSettings.RemoteNotificationForegroundPresentationOptions = remoteFg;

            bool useLoc = EditorGUILayout.Toggle(
                "Include CoreLocation Framework",
                NotificationSettings.iOSSettings.UseLocationNotificationTrigger);
            if (useLoc != NotificationSettings.iOSSettings.UseLocationNotificationTrigger)
                NotificationSettings.iOSSettings.UseLocationNotificationTrigger = useLoc;

            bool timeSensitive = EditorGUILayout.Toggle(
                "Add Time Sensitive Entitlement",
                NotificationSettings.iOSSettings.AddTimeSensitiveEntitlement);
            if (timeSensitive != NotificationSettings.iOSSettings.AddTimeSensitiveEntitlement)
                NotificationSettings.iOSSettings.AddTimeSensitiveEntitlement = timeSensitive;
        }

        private static void DrawAndroidSettings(NotificationSettingsManager mgr)
        {
            bool reschedule = EditorGUILayout.Toggle(
                "Reschedule Notifications on Device Restart",
                NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart);
            if (reschedule != NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart)
                NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart = reschedule;

            var exactOpt = (AndroidExactSchedulingOption)EditorGUILayout.EnumFlagsField(
                "Exact Scheduling Option",
                NotificationSettings.AndroidSettings.ExactSchedulingOption);
            if (exactOpt != NotificationSettings.AndroidSettings.ExactSchedulingOption)
                NotificationSettings.AndroidSettings.ExactSchedulingOption = exactOpt;

            bool useCustom = EditorGUILayout.Toggle(
                "Use Custom Activity",
                NotificationSettings.AndroidSettings.UseCustomActivity);
            if (useCustom != NotificationSettings.AndroidSettings.UseCustomActivity)
                NotificationSettings.AndroidSettings.UseCustomActivity = useCustom;

            using (new EditorGUI.DisabledScope(!useCustom))
            {
                string customActivity = EditorGUILayout.TextField(
                    "Custom Activity Name",
                    NotificationSettings.AndroidSettings.CustomActivityString);
                if (customActivity != NotificationSettings.AndroidSettings.CustomActivityString)
                    NotificationSettings.AndroidSettings.CustomActivityString = customActivity;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(NotificationStyles.DrawableIconsHeader, EditorStyles.boldLabel);
            for (int i = 0; i < mgr.DrawableResources.Count; i++)
            {
                var item = mgr.DrawableResources[i];
                if (item == null)
                    continue;
                EditorGUILayout.BeginHorizontal();
                EditorGUI.BeginChangeCheck();
                string newId = EditorGUILayout.TextField(item.Id ?? string.Empty);
                var newType = (NotificationIconType)EditorGUILayout.EnumPopup(item.Type);
                var newAsset = (Texture2D)EditorGUILayout.ObjectField(item.Asset, typeof(Texture2D), false);
                if (EditorGUI.EndChangeCheck())
                {
                    item.Id = newId;
                    item.Type = newType;
                    item.Asset = newAsset;
                    mgr.SaveSettings();
                }
                if (GUILayout.Button("Remove", GUILayout.Width(64)))
                {
                    NotificationSettings.AndroidSettings.RemoveDrawableResource(i);
                    EditorGUILayout.EndHorizontal();
                    break;
                }
                EditorGUILayout.EndHorizontal();
            }

            if (GUILayout.Button("Add Icon", GUILayout.Width(96)))
            {
                NotificationSettings.AndroidSettings.AddDrawableResource(string.Empty, null, NotificationIconType.Small);
            }
        }
    }
}
