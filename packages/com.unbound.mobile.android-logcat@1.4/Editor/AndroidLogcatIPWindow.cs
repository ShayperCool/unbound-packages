// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatIPWindow : EditorWindow
    {
        internal const string kLastIpPrefKey = "AndroidLogcatLastIp";
        internal const string kLastPortPrefKey = "AndroidLogcatLastPort";
        internal const string kDefaultPort = "5555";

        private static readonly Regex kIpRouteSrcRegex = new Regex(@"src\s+(?<ip>\d+\.\d+\.\d+\.\d+)", RegexOptions.Compiled);

        private AndroidLogcatRuntimeBase m_Runtime;
        private string m_Ip = string.Empty;
        private string m_Port = kDefaultPort;
        private string m_StatusMessage = string.Empty;
        private MessageType m_StatusType = MessageType.Info;
        private bool m_Enabled;
        private bool m_Busy;
        private Vector2 m_DeviceScroll;
        private readonly Dictionary<string, string> m_DeviceIps = new Dictionary<string, string>(StringComparer.Ordinal);

        internal static void ShowWindow(AndroidLogcatRuntimeBase runtime = null)
        {
            var win = GetWindow<AndroidLogcatIPWindow>(utility: true, title: "Other connection options", focus: true);
            win.minSize = new Vector2(420f, 260f);
            win.m_Runtime = runtime ?? AndroidLogcatManager.instance.Runtime;
            win.RefreshUsbDeviceIps();
            win.Show();
        }

        internal static string ParseIPAddress(string input)
        {
            if (string.IsNullOrEmpty(input))
                return null;

            var match = kIpRouteSrcRegex.Match(input);
            return match.Success ? match.Groups["ip"].Value : null;
        }

        private void OnEnable()
        {
            m_Enabled = true;
            m_Ip = EditorPrefs.GetString(kLastIpPrefKey, string.Empty);
            m_Port = EditorPrefs.GetString(kLastPortPrefKey, kDefaultPort);
            if (string.IsNullOrWhiteSpace(m_Port))
                m_Port = kDefaultPort;
        }

        private void OnDisable()
        {
            m_Enabled = false;
            EditorPrefs.SetString(kLastIpPrefKey, m_Ip ?? string.Empty);
            EditorPrefs.SetString(kLastPortPrefKey, string.IsNullOrWhiteSpace(m_Port) ? kDefaultPort : m_Port.Trim());
        }

        private void RefreshUsbDeviceIps()
        {
            var runtime = m_Runtime ?? AndroidLogcatManager.instance.Runtime;
            if (runtime == null || !runtime.IsInitialized)
                return;

            var adb = AndroidBridge.ADB.GetInstance();
            if (adb == null)
                return;

            foreach (var kv in runtime.DeviceQuery.Devices)
            {
                var dev = kv.Value;
                if (dev == null || dev.State != IAndroidLogcatDevice.DeviceState.Connected || dev.ConnectionType != IAndroidLogcatDevice.DeviceConnectionType.USB)
                    continue;

                var deviceId = dev.Id;
                runtime.Dispatcher.Schedule(
                    new AndroidLogcatTaskInput<string> { data = deviceId },
                    inp =>
                    {
                        try
                        {
                            var id = ((AndroidLogcatTaskInput<string>)inp).data;
                            var routeOut = adb.Run(new[] { "-s", id, "shell", "ip", "route" }, $"Failed to read ip route for '{id}'");
                            var ip = ParseIPAddress(routeOut);
                            return new AndroidLogcatConnectToDeviceResult { success = !string.IsNullOrEmpty(ip), message = ip ?? string.Empty };
                        }
                        catch (Exception ex)
                        {
                            AndroidLogcatInternalLog.Log($"Failed to detect device IP for '{deviceId}': {ex.Message}");
                            return new AndroidLogcatConnectToDeviceResult { success = false, message = string.Empty };
                        }
                    },
                    res =>
                    {
                        if (!m_Enabled || this == null)
                            return;

                        var r = res as AndroidLogcatConnectToDeviceResult;
                        if (r != null && r.success)
                        {
                            m_DeviceIps[deviceId] = r.message;
                            Repaint();
                        }
                    },
                    synchronous: false);
            }
        }

        private void OnGUI()
        {
            if (!AndroidBridge.AndroidExtensionsInstalled)
            {
                EditorGUILayout.HelpBox("Android Logcat requires Android support to be installed.", MessageType.Info);
                return;
            }

            var runtime = m_Runtime ?? AndroidLogcatManager.instance.Runtime;
            if (runtime == null || !runtime.IsInitialized)
            {
                EditorGUILayout.HelpBox("Android Logcat runtime is not initialized.", MessageType.Warning);
                return;
            }

            GUILayout.Label("Connect via TCP/IP", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            m_Ip = EditorGUILayout.TextField("IP Address", m_Ip);
            m_Port = EditorGUILayout.TextField("Port", m_Port);
            if (EditorGUI.EndChangeCheck())
            {
                EditorPrefs.SetString(kLastIpPrefKey, m_Ip ?? string.Empty);
                EditorPrefs.SetString(kLastPortPrefKey, m_Port ?? kDefaultPort);
            }

            using (new EditorGUI.DisabledScope(m_Busy || string.IsNullOrWhiteSpace(m_Ip)))
            {
                if (GUILayout.Button("Connect"))
                {
                    StartConnect(runtime, null, m_Ip, m_Port, setListeningPort: false);
                }
            }

            EditorGUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("USB Connected Devices", EditorStyles.boldLabel);
            if (GUILayout.Button("Refresh", GUILayout.Width(70f)))
            {
                runtime.DeviceQuery.UpdateConnectedDevicesList(synchronous: false);
                RefreshUsbDeviceIps();
            }
            GUILayout.EndHorizontal();

            m_DeviceScroll = EditorGUILayout.BeginScrollView(m_DeviceScroll, EditorStyles.helpBox, GUILayout.MinHeight(80f));
            bool anyUsb = false;
            foreach (var kv in runtime.DeviceQuery.Devices)
            {
                var dev = kv.Value;
                if (dev == null || dev.State != IAndroidLogcatDevice.DeviceState.Connected || dev.ConnectionType != IAndroidLogcatDevice.DeviceConnectionType.USB)
                    continue;

                anyUsb = true;
                m_DeviceIps.TryGetValue(dev.Id, out var detectedIp);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{dev.ShortDisplayName}  IP: {(string.IsNullOrEmpty(detectedIp) ? "(unknown)" : detectedIp)}");
                using (new EditorGUI.DisabledScope(m_Busy || string.IsNullOrEmpty(detectedIp)))
                {
                    if (GUILayout.Button("Connect Wi-Fi", GUILayout.Width(100f)))
                    {
                        m_Ip = detectedIp;
                        StartConnect(runtime, dev.Id, detectedIp, m_Port, setListeningPort: true);
                    }
                }
                GUILayout.EndHorizontal();
            }

            if (!anyUsb)
                GUILayout.Label("No connected USB devices detected.", EditorStyles.miniLabel);

            EditorGUILayout.EndScrollView();

            if (!string.IsNullOrEmpty(m_StatusMessage))
                EditorGUILayout.HelpBox(m_StatusMessage, m_StatusType);
        }

        private void StartConnect(AndroidLogcatRuntimeBase runtime, string deviceId, string ip, string port, bool setListeningPort)
        {
            var adb = AndroidBridge.ADB.GetInstance();
            if (adb == null)
            {
                m_StatusMessage = "ADB executable could not be located.";
                m_StatusType = MessageType.Error;
                return;
            }

            if (!runtime.Dispatcher.IsRunning)
            {
                m_StatusMessage = "Android Logcat dispatcher is not running.";
                m_StatusType = MessageType.Error;
                return;
            }

            m_Busy = true;
            m_StatusMessage = $"Connecting to {ip}:{port}...";
            m_StatusType = MessageType.Info;

            runtime.Dispatcher.Schedule(
                new AndroidLogcatConnectToDeviceInput
                {
                    adb = adb,
                    deviceId = deviceId,
                    ip = ip,
                    port = port,
                    setListeningPort = setListeningPort
                },
                AndroidLogcatConnectToDeviceTask.Execute,
                res =>
                {
                    m_Busy = false;
                    if (!m_Enabled || this == null)
                        return;

                    var result = res as AndroidLogcatConnectToDeviceResult;
                    if (result != null && result.success)
                    {
                        m_StatusMessage = string.IsNullOrEmpty(result.message) ? "Connected." : result.message;
                        m_StatusType = MessageType.Info;
                        if (runtime.IsInitialized)
                            runtime.DeviceQuery.UpdateConnectedDevicesList(synchronous: false);
                    }
                    else
                    {
                        m_StatusMessage = result != null && !string.IsNullOrEmpty(result.message)
                            ? result.message
                            : "Failed to connect to device.";
                        m_StatusType = MessageType.Error;
                    }
                    Repaint();
                },
                synchronous: false);
        }
    }
}
