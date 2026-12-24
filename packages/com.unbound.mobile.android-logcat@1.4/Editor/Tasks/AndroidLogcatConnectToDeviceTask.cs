// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Threading;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatConnectToDeviceInput : IAndroidLogcatTaskInput
    {
        internal AndroidBridge.ADB adb;
        internal string deviceId;
        internal string ip;
        internal string port;
        internal bool setListeningPort;
    }

    internal class AndroidLogcatConnectToDeviceResult : IAndroidLogcatTaskResult
    {
        public bool success;
        public string message;
    }

    internal static class AndroidLogcatConnectToDeviceTask
    {
        private const int kTcpIpWaitMs = 3000;

        internal static IAndroidLogcatTaskResult Execute(IAndroidLogcatTaskInput input)
        {
            var data = input as AndroidLogcatConnectToDeviceInput;
            if (data == null || data.adb == null)
            {
                return new AndroidLogcatConnectToDeviceResult
                {
                    success = false,
                    message = "ADB instance is unavailable."
                };
            }

            var port = string.IsNullOrWhiteSpace(data.port) ? "5555" : data.port.Trim();
            var ip = data.ip != null ? data.ip.Trim() : string.Empty;
            if (string.IsNullOrEmpty(ip))
            {
                return new AndroidLogcatConnectToDeviceResult
                {
                    success = false,
                    message = "IP address is empty."
                };
            }

            try
            {
                if (data.setListeningPort && !string.IsNullOrEmpty(data.deviceId))
                {
                    var tcpOut = data.adb.Run(
                        new[] { "-s", data.deviceId, "tcpip", port },
                        $"Failed to enable tcpip on port {port}");
                    AndroidLogcatInternalLog.Log($"adb tcpip {port}: {tcpOut}");
                    Thread.Sleep(kTcpIpWaitMs);
                }

                var endpoint = $"{ip}:{port}";
                var output = data.adb.Run(new[] { "connect", endpoint }, $"Failed to connect to {endpoint}") ?? string.Empty;
                var trimmed = output.Trim();

                bool failed =
                    trimmed.StartsWith("Unable to connect to ", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.StartsWith("failed to connect", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.StartsWith("cannot connect to ", StringComparison.OrdinalIgnoreCase);

                return new AndroidLogcatConnectToDeviceResult
                {
                    success = !failed,
                    message = trimmed
                };
            }
            catch (Exception ex)
            {
                AndroidLogcatInternalLog.Log($"Failed to connect to device {ip}:{port}: {ex.Message}");
                return new AndroidLogcatConnectToDeviceResult
                {
                    success = false,
                    message = ex.Message
                };
            }
        }
    }
}
