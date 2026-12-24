// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#if UNITY_IOS
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Unity.Notifications
{
    internal static class iOSNotificationPostProcessor
    {
        [PostProcessBuild(1)]
        public static void OnPostProcessBuild(BuildTarget target, string buildPath)
        {
            if (target != BuildTarget.iOS || string.IsNullOrEmpty(buildPath))
                return;

            string pbxPath = PBXProject.GetPBXProjectPath(buildPath);
            if (!File.Exists(pbxPath))
                return;

            var project = new PBXProject();
            project.ReadFromFile(pbxPath);

            string mainTarget = project.GetUnityMainTargetGuid();
            string frameworkTarget = project.GetUnityFrameworkTargetGuid();
            string targetGuid = !string.IsNullOrEmpty(frameworkTarget) ? frameworkTarget : mainTarget;

            project.AddFrameworkToProject(targetGuid, "UserNotifications.framework", false);

            if (NotificationSettings.iOSSettings.UseLocationNotificationTrigger)
            {
                project.AddFrameworkToProject(targetGuid, "CoreLocation.framework", false);
                SetPreprocessorMacro(buildPath, "UNITY_USES_LOCATION", "1");
            }

            bool addRemote = NotificationSettings.iOSSettings.AddRemoteNotificationCapability;
            bool addTimeSensitive = NotificationSettings.iOSSettings.AddTimeSensitiveEntitlement;

            if (addRemote)
            {
                SetPreprocessorMacro(buildPath, "UNITY_USES_REMOTE_NOTIFICATIONS", "1");
            }

            UpdateInfoPlist(buildPath, addRemote);

            if (addRemote || addTimeSensitive)
            {
                UpdateEntitlements(buildPath, project, mainTarget, addRemote, addTimeSensitive);
            }

            project.WriteToFile(pbxPath);
        }

        private static void UpdateInfoPlist(string buildPath, bool addRemote)
        {
            string plistPath = Path.Combine(buildPath, "Info.plist");
            if (!File.Exists(plistPath))
                return;

            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            var root = plist.root;

            root.SetBoolean(
                "UnboundNotificationRequestAuthOnLaunch",
                NotificationSettings.iOSSettings.RequestAuthorizationOnAppLaunch);
            root.SetInteger(
                "UnboundNotificationDefaultAuthOptions",
                (int)NotificationSettings.iOSSettings.DefaultAuthorizationOptions);
            root.SetBoolean(
                "UnboundNotificationRequestRemoteOnLaunch",
                NotificationSettings.iOSSettings.NotificationRequestAuthorizationForRemoteNotificationsOnAppLaunch);
            root.SetInteger(
                "UnboundNotificationRemoteFgPresentationOptions",
                (int)NotificationSettings.iOSSettings.RemoteNotificationForegroundPresentationOptions);

            if (addRemote)
            {
                var bgModes = root["UIBackgroundModes"]?.AsArray() ?? root.CreateArray("UIBackgroundModes");
                bool alreadyPresent = false;
                for (int i = 0; i < bgModes.values.Count; i++)
                {
                    if (bgModes.values[i].AsString() == "remote-notification")
                    {
                        alreadyPresent = true;
                        break;
                    }
                }
                if (!alreadyPresent)
                    bgModes.AddString("remote-notification");
            }

            plist.WriteToFile(plistPath);
        }

        private static void UpdateEntitlements(
            string buildPath,
            PBXProject project,
            string mainTarget,
            bool addRemote,
            bool addTimeSensitive)
        {
            string existingEnt = !string.IsNullOrEmpty(mainTarget)
                ? project.GetBuildPropertyForAnyConfig(mainTarget, "CODE_SIGN_ENTITLEMENTS")
                : null;

            bool creatingNew = string.IsNullOrEmpty(existingEnt);
            string entRelPath = creatingNew ? "UnboundNotifications.entitlements" : existingEnt.Trim('"');
            string entFullPath = Path.IsPathRooted(entRelPath)
                ? entRelPath
                : Path.Combine(buildPath, entRelPath);

            var entPlist = new PlistDocument();
            if (File.Exists(entFullPath))
                entPlist.ReadFromFile(entFullPath);

            if (addRemote)
            {
                string env = NotificationSettings.iOSSettings.UseAPSReleaseEnvironment
                    ? "production"
                    : "development";
                entPlist.root.SetString("aps-environment", env);
            }

            if (addTimeSensitive)
            {
                entPlist.root.SetBoolean("com.apple.developer.usernotifications.time-sensitive", true);
            }

            string entDir = Path.GetDirectoryName(entFullPath);
            if (!string.IsNullOrEmpty(entDir) && !Directory.Exists(entDir))
                Directory.CreateDirectory(entDir);
            entPlist.WriteToFile(entFullPath);

            if (creatingNew && !string.IsNullOrEmpty(mainTarget))
            {
                project.AddFile(entRelPath, entRelPath, PBXSourceTree.Source);
                project.SetBuildProperty(mainTarget, "CODE_SIGN_ENTITLEMENTS", entRelPath);
            }
        }

        private static void SetPreprocessorMacro(string buildPath, string macro, string value)
        {
            string headerPath = Path.Combine(buildPath, "Classes", "Preprocessor.h");
            if (!File.Exists(headerPath))
                return;

            string text = File.ReadAllText(headerPath);
            string pattern = @"#define\s+" + Regex.Escape(macro) + @"\s+\d+";
            string replacement = "#define " + macro + " " + value;
            string updated = Regex.IsMatch(text, pattern)
                ? Regex.Replace(text, pattern, replacement)
                : text + "\n" + replacement + "\n";
            File.WriteAllText(headerPath, updated);
        }
    }
}
#endif
