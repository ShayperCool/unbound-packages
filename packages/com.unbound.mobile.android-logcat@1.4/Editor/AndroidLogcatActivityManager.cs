// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;

namespace Unity.Android.Logcat
{
    internal class IAndroidLogcatActivityManager
    {
        internal virtual string StartOrResumePackage(string packageName, string activityName = null)
        {
            return string.Empty;
        }

        internal virtual string StopPackage(string packageName)
        {
            return string.Empty;
        }

        internal virtual string StopProcess(string packageName)
        {
            return StopPackage(packageName);
        }

        internal virtual string CrashPackage(string packageName)
        {
            return string.Empty;
        }

        internal virtual string CrashProcess(int processId)
        {
            return string.Empty;
        }

        internal virtual string SendTrimMemory(int processId, AndroidLogcatSendTrimMemoryUsage usage)
        {
            return string.Empty;
        }
    }

    internal class AndroidLogcatActivityManager : IAndroidLogcatActivityManager
    {
        private readonly AndroidBridge.ADB m_ADB;
        private readonly string m_DeviceId;

        internal AndroidLogcatActivityManager(AndroidBridge.ADB adb, string deviceId)
        {
            m_ADB = adb;
            m_DeviceId = deviceId ?? string.Empty;
        }

        internal override string StartOrResumePackage(string packageName, string activityName = null)
        {
            if (m_ADB == null || string.IsNullOrEmpty(m_DeviceId) || string.IsNullOrEmpty(packageName))
                return string.Empty;

            if (string.IsNullOrEmpty(activityName))
            {
                return m_ADB.Run(
                    new[] { "-s", m_DeviceId, "shell", "monkey", "-p", packageName, "-c", "android.intent.category.LAUNCHER", "1" },
                    $"Failed to launch package '{packageName}'");
            }

            return m_ADB.Run(
                new[] { "-s", m_DeviceId, "shell", "am", "start", "-n", $"\"{packageName}/{activityName}\"" },
                $"Failed to start activity '{packageName}/{activityName}'");
        }

        internal override string StopPackage(string packageName)
        {
            if (m_ADB == null || string.IsNullOrEmpty(m_DeviceId) || string.IsNullOrEmpty(packageName))
                return string.Empty;

            return m_ADB.Run(
                new[] { "-s", m_DeviceId, "shell", "am", "force-stop", packageName },
                $"Failed to force-stop package '{packageName}'");
        }

        internal override string StopProcess(string packageName)
        {
            return StopPackage(packageName);
        }

        internal override string CrashPackage(string packageName)
        {
            if (m_ADB == null || string.IsNullOrEmpty(m_DeviceId) || string.IsNullOrEmpty(packageName))
                return string.Empty;

            return m_ADB.Run(
                new[] { "-s", m_DeviceId, "shell", "am", "crash", packageName },
                $"Failed to crash package '{packageName}'");
        }

        internal override string CrashProcess(int processId)
        {
            if (m_ADB == null || string.IsNullOrEmpty(m_DeviceId) || processId <= 0)
                return string.Empty;

            return m_ADB.Run(
                new[] { "-s", m_DeviceId, "shell", "am", "crash", processId.ToString() },
                $"Failed to crash process {processId}");
        }

        internal override string SendTrimMemory(int processId, AndroidLogcatSendTrimMemoryUsage usage)
        {
            if (m_ADB == null || string.IsNullOrEmpty(m_DeviceId) || processId <= 0 || string.IsNullOrEmpty(usage.Value))
                return string.Empty;

            return m_ADB.Run(
                new[] { "-s", m_DeviceId, "shell", "am", "send-trim-memory", processId.ToString(), usage.Value },
                $"Failed to send trim memory '{usage.Value}' to PID {processId}");
        }
    }
}
