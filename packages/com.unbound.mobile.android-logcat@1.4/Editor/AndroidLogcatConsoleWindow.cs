// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal partial class AndroidLogcatConsoleWindow : EditorWindow, IHasCustomMenu
    {
        internal enum Column
        {
            Icon = 0,
            Time = 1,
            Pid = 2,
            Tid = 3,
            Priority = 4,
            Tag = 5,
            Message = 6
        }

        private AndroidLogcatRuntimeBase m_Runtime;
        private AndroidLogcat m_Logcat;
        private AndroidLogcatDeviceSelection m_DeviceSelection;
        private AndroidLogcatStatusBar m_StatusBar;
        private AndroidLogcatMemoryViewer m_MemoryViewer;
        private AndroidLogcatInputs m_InputsViewer;
        private Splitter m_ExtraWindowSplitter;
        private readonly AutoSelect m_AutoSelect = new AutoSelect();

        private bool m_Enabled;
        private bool m_Paused;
        private bool m_NeedsScrollToEnd;

        [MenuItem("Window/Analysis/Android Logcat &6")]
        internal static void ShowWindow()
        {
            var win = GetWindow<AndroidLogcatConsoleWindow>("Android Logcat");
            win.minSize = new Vector2(640f, 320f);
            win.Show();
        }

        internal static AndroidLogcatConsoleWindow ShowWindowAndGetInstance()
        {
            var win = GetWindow<AndroidLogcatConsoleWindow>("Android Logcat");
            win.minSize = new Vector2(640f, 320f);
            win.Show();
            return win;
        }

        public void AddItemsToMenu(GenericMenu menu)
        {
            menu.AddItem(new GUIContent("Internal Log"), false, () => AndroidLogcatInternalLog.ShowLog(true));
        }

        internal void SetAutoSelect(string deviceId, string packageName)
        {
            m_AutoSelect.Start(deviceId, packageName);
            Repaint();
        }

        private void OnEnable()
        {
            m_Enabled = true;
            m_StatusBar = new AndroidLogcatStatusBar();
            m_ExtraWindowSplitter = new Splitter(
                Splitter.Orientation.Horizontal,
                AndroidLogcatMemoryViewer.kMinSplitterHeight,
                AndroidLogcatMemoryViewer.kMaxSplitterHeight);

            if (!AndroidBridge.AndroidExtensionsInstalled)
                return;

            m_Runtime = AndroidLogcatManager.instance.Runtime;
            if (m_Runtime == null || !m_Runtime.IsInitialized)
                return;

            m_DeviceSelection = new AndroidLogcatDeviceSelection(m_Runtime, OnDeviceSelectedFromUi, includeIpOption: true);
            m_MemoryViewer = new AndroidLogcatMemoryViewer(m_Runtime);
            m_InputsViewer = new AndroidLogcatInputs(m_Runtime);

            m_Runtime.Update += OnRuntimeUpdate;
            m_Runtime.DeviceQuery.DeviceSelected += OnDeviceSelected;
            m_Runtime.DeviceQuery.DevicesUpdated += OnDevicesUpdated;
            m_Runtime.UserSettings.Tags.TagSelectionChanged += OnTagSelectionChanged;
            m_Runtime.Settings.OnSettingsChanged += OnSettingsChanged;

            m_Runtime.DeviceQuery.UpdateConnectedDevicesList(synchronous: false);
        }

        private void OnDisable()
        {
            m_Enabled = false;
            StopLogcat();

            if (m_Runtime != null && m_Runtime.IsInitialized)
            {
                m_Runtime.Update -= OnRuntimeUpdate;
                m_Runtime.DeviceQuery.DeviceSelected -= OnDeviceSelected;
                m_Runtime.DeviceQuery.DevicesUpdated -= OnDevicesUpdated;
                m_Runtime.UserSettings.Tags.TagSelectionChanged -= OnTagSelectionChanged;
                m_Runtime.Settings.OnSettingsChanged -= OnSettingsChanged;
            }
        }

        private void OnRuntimeUpdate()
        {
            if (m_Runtime == null || !m_Runtime.IsInitialized)
                return;

            // 1.4.7 behavior: only poll for devices periodically when unfocused if a device is already selected,
            // or when this window has focus or AutoSelect is active.
            bool hasConnectedDevice = m_Runtime.DeviceQuery.SelectedDevice != null &&
                                      m_Runtime.DeviceQuery.SelectedDevice.State == IAndroidLogcatDevice.DeviceState.Connected;
            if (hasConnectedDevice || hasFocus || m_AutoSelect.GetState() == AutoSelect.State.InProgress)
            {
                m_Runtime.DeviceQuery.UpdateConnectedDevicesList(synchronous: false);
            }

            TickAutoSelect();

            if (m_Runtime.UserSettings.ExtraWindowState.Type == ExtraWindow.Memory && m_MemoryViewer != null)
            {
                m_MemoryViewer.Update(m_Runtime.DeviceQuery.SelectedDevice, m_Runtime.UserSettings.LastSelectedProcess);
            }
        }

        private void TickAutoSelect()
        {
            if (m_AutoSelect.GetState() != AutoSelect.State.InProgress)
                return;

            if (m_AutoSelect.CheckTimeout() >= 0.0)
            {
                AndroidLogcatInternalLog.Log("AutoSelect timed out waiting for launched Android application.");
                return;
            }

            if (!m_AutoSelect.ShouldTick())
                return;

            var targetDevice = !string.IsNullOrEmpty(m_AutoSelect.DeviceId)
                ? m_Runtime.DeviceQuery.GetDevice(m_AutoSelect.DeviceId)
                : m_Runtime.DeviceQuery.SelectedDevice ?? m_Runtime.DeviceQuery.FirstConnectedDevice;

            if (targetDevice == null || targetDevice.State != IAndroidLogcatDevice.DeviceState.Connected)
                return;

            if (m_Runtime.DeviceQuery.SelectedDevice != targetDevice)
                m_Runtime.DeviceQuery.SelectDevice(targetDevice);

            var targetPkg = !string.IsNullOrEmpty(m_AutoSelect.PackageName)
                ? m_AutoSelect.PackageName
                : PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);

            var adb = AndroidBridge.ADB.GetInstance();
            if (adb == null || string.IsNullOrEmpty(targetPkg))
                return;

            var deviceId = targetDevice.Id;
            m_Runtime.Dispatcher.Schedule(
                new AndroidLogcatTaskInput<string, string> { data1 = deviceId, data2 = targetPkg },
                inp =>
                {
                    var t = (AndroidLogcatTaskInput<string, string>)inp;
                    var psOut = adb.Run(new[] { "-s", t.data1, "shell", "ps" }, "Failed to query processes for AutoSelect");
                    int pid = AndroidLogcatUtilities.ParsePidInfo(t.data2, psOut);
                    return new AndroidLogcatConnectToDeviceResult
                    {
                        success = pid > 0,
                        message = pid.ToString(CultureInfo.InvariantCulture)
                    };
                },
                res =>
                {
                    if (!m_Enabled || this == null || m_Runtime == null || !m_Runtime.IsInitialized)
                        return;

                    var r = res as AndroidLogcatConnectToDeviceResult;
                    if (r != null && r.success && int.TryParse(r.message, NumberStyles.Integer, CultureInfo.InvariantCulture, out int pid) && pid > 0)
                    {
                        var proc = m_Runtime.UserSettings.CreateProcessInformation(targetPkg, pid, targetDevice);
                        m_Runtime.UserSettings.LastSelectedProcess = proc;
                        m_AutoSelect.Finish();
                        RestartLogcat();
                        Repaint();
                    }
                },
                synchronous: false);
        }

        private void OnDeviceSelectedFromUi(IAndroidLogcatDevice device)
        {
            if (m_Runtime != null && m_Runtime.IsInitialized)
                m_Runtime.DeviceQuery.SelectDevice(device);
        }

        private void OnDeviceSelected(IAndroidLogcatDevice device)
        {
            m_MemoryViewer?.Clear();
            RestartLogcat();
            Repaint();
        }

        private void OnDevicesUpdated()
        {
            if (m_Runtime == null || !m_Runtime.IsInitialized)
                return;

            if (m_Runtime.DeviceQuery.SelectedDevice == null)
            {
                IAndroidLogcatDevice candidate = null;
                if (m_Runtime.UserSettings.LastSelectedDeviceIdValid)
                {
                    var last = m_Runtime.DeviceQuery.GetDevice(m_Runtime.UserSettings.LastSelectedDeviceId);
                    if (last != null && last.State == IAndroidLogcatDevice.DeviceState.Connected)
                        candidate = last;
                }

                if (candidate == null)
                    candidate = m_Runtime.DeviceQuery.FirstConnectedDevice;

                if (candidate != null)
                    m_Runtime.DeviceQuery.SelectDevice(candidate);
            }

            Repaint();
        }

        private void OnTagSelectionChanged()
        {
            RestartLogcat();
            Repaint();
        }

        private void OnSettingsChanged(AndroidLogcatSettings settings)
        {
            Repaint();
        }

        private void StopLogcat()
        {
            if (m_Logcat != null)
            {
                m_Logcat.Connected -= OnLogcatConnected;
                m_Logcat.Disconnected -= OnLogcatDisconnected;
                m_Logcat.FilteredLogEntriesAdded -= OnFilteredEntriesAdded;
                m_Logcat.Stop();
            }
        }

        private void RestartLogcat()
        {
            StopLogcat();

            if (m_Runtime == null || !m_Runtime.IsInitialized)
                return;

            var device = m_Runtime.DeviceQuery.SelectedDevice;
            if (device == null || device.State != IAndroidLogcatDevice.DeviceState.Connected)
            {
                if (m_StatusBar != null)
                {
                    m_StatusBar.Connected = false;
                    m_StatusBar.Message = "No connected Android device selected.";
                }
                return;
            }

            var userSettings = m_Runtime.UserSettings;
            int pid = (userSettings.LastSelectedProcess != null &&
                       string.Equals(userSettings.LastSelectedProcess.deviceId, device.Id, StringComparison.Ordinal) &&
                       userSettings.LastSelectedProcess.processId > 0)
                ? userSettings.LastSelectedProcess.processId
                : 0;

            var adb = AndroidBridge.ADB.GetInstance();
            m_Logcat = new AndroidLogcat(
                m_Runtime,
                adb,
                device,
                pid,
                userSettings.SelectedPriority,
                userSettings.FilterOptions,
                userSettings.Tags.GetSelectedTags());

            m_Logcat.Connected += OnLogcatConnected;
            m_Logcat.Disconnected += OnLogcatDisconnected;
            m_Logcat.FilteredLogEntriesAdded += OnFilteredEntriesAdded;

            if (!m_Paused)
                m_Logcat.Start();
        }

        private void OnLogcatConnected(IAndroidLogcatDevice device)
        {
            if (m_StatusBar != null)
            {
                m_StatusBar.Connected = true;
                m_StatusBar.Message = device != null ? device.DisplayName : string.Empty;
            }
            Repaint();
        }

        private void OnLogcatDisconnected(IAndroidLogcatDevice device)
        {
            if (m_StatusBar != null)
            {
                m_StatusBar.Connected = false;
                m_StatusBar.Message = device != null ? $"Disconnected from {device.ShortDisplayName}" : "Disconnected";
            }
            Repaint();
        }

        private void OnFilteredEntriesAdded(IReadOnlyList<LogcatEntry> entries)
        {
            if (m_Runtime != null && m_Runtime.IsInitialized &&
                m_Runtime.UserSettings.AutoScroll != AutoScroll.Disabled)
            {
                m_NeedsScrollToEnd = true;
            }
            Repaint();
        }

        private void OnGUI()
        {
            if (!AndroidBridge.AndroidExtensionsInstalled)
            {
                EditorGUILayout.HelpBox("Android Logcat requires Android support to be installed.", MessageType.Info);
                return;
            }

            if (m_Runtime == null || !m_Runtime.IsInitialized)
            {
                EditorGUILayout.HelpBox("Android Logcat runtime is not initialized.", MessageType.Warning);
                return;
            }

            DrawMainToolbar();

            var extraState = m_Runtime.UserSettings.ExtraWindowState;
            bool showExtra = extraState.Type != ExtraWindow.Hidden;
            float toolbarHeight = EditorStyles.toolbar.fixedHeight;
            float statusHeight = EditorStyles.toolbar.fixedHeight;
            float remainingHeight = Mathf.Max(80f, position.height - toolbarHeight - statusHeight);

            float extraHeight = 0f;
            if (showExtra)
            {
                if (extraState.Height < AndroidLogcatMemoryViewer.kMinSplitterHeight)
                    extraState.Height = AndroidLogcatMemoryViewer.kMinSplitterHeight;
                extraState.Height = Mathf.Clamp(
                    extraState.Height,
                    AndroidLogcatMemoryViewer.kMinSplitterHeight,
                    Mathf.Min(AndroidLogcatMemoryViewer.kMaxSplitterHeight, remainingHeight * 0.6f));
                extraHeight = extraState.Height;
            }

            float messagesHeight = Mathf.Max(60f, remainingHeight - (showExtra ? extraHeight + 4f : 0f));
            var messagesArea = new Rect(0f, toolbarHeight, position.width, messagesHeight);
            DrawMessagesView(messagesArea);

            if (showExtra)
            {
                var splitterRect = new Rect(0f, messagesArea.yMax, position.width, 4f);
                m_ExtraWindowSplitter.OnGUI(splitterRect, ref extraState.Height, invertDelta: true);

                var extraRect = new Rect(0f, splitterRect.yMax, position.width, extraHeight);
                var device = m_Runtime.DeviceQuery.SelectedDevice;
                var proc = m_Runtime.UserSettings.LastSelectedProcess;
                if (extraState.Type == ExtraWindow.Memory)
                    m_MemoryViewer?.OnGUI(extraRect, device, proc);
                else if (extraState.Type == ExtraWindow.Input)
                    m_InputsViewer?.OnGUI(extraRect, device, proc);
            }

            GUILayout.BeginArea(new Rect(0f, position.height - statusHeight, position.width, statusHeight));
            m_StatusBar.OnGUI(
                m_Logcat != null ? m_Logcat.FilteredEntries.Count : 0,
                m_Logcat != null ? m_Logcat.RawEntries.Count : 0);
            GUILayout.EndArea();
        }

        private void DrawMainToolbar()
        {
            var userSettings = m_Runtime.UserSettings;
            var device = m_Runtime.DeviceQuery.SelectedDevice;

            GUILayout.BeginHorizontal(EditorStyles.toolbar);

            // 1. Device selector
            m_DeviceSelection?.OnGUI(device, GUILayout.Width(160f));

            // 2. Process selector
            var procLabel = (userSettings.LastSelectedProcess != null && userSettings.LastSelectedProcess.processId > 0)
                ? userSettings.LastSelectedProcess.DisplayName
                : "No Filter (All)";
            var procRect = GUILayoutUtility.GetRect(new GUIContent(procLabel), EditorStyles.toolbarDropDown, GUILayout.Width(135f));
            if (GUI.Button(procRect, procLabel, EditorStyles.toolbarDropDown))
                ShowProcessMenu(procRect, device);

            // 3. Priority selector
            EditorGUI.BeginChangeCheck();
            var nextPriority = (Priority)EditorGUILayout.EnumPopup(userSettings.SelectedPriority, EditorStyles.toolbarPopup, GUILayout.Width(72f));
            if (EditorGUI.EndChangeCheck())
            {
                userSettings.SelectedPriority = nextPriority;
                RestartLogcat();
            }

            // 4. Tag selector
            var tagSummary = userSettings.Tags.ToString();
            var tagLabel = string.IsNullOrEmpty(tagSummary) ? "No Tag Filter" : tagSummary;
            var tagRect = GUILayoutUtility.GetRect(new GUIContent(tagLabel), EditorStyles.toolbarDropDown, GUILayout.Width(110f));
            if (GUI.Button(tagRect, tagLabel, EditorStyles.toolbarDropDown))
                userSettings.Tags.ShowPopupMenu(tagRect);

            // 5. Filter text + Regex + MatchCase
            var activeFilter = m_Logcat != null ? (FilterOptions)m_Logcat.FilterOptions : userSettings.FilterOptions;
            var prevBg = GUI.backgroundColor;
            if (!activeFilter.IsValid)
                GUI.backgroundColor = new Color(1f, 0.45f, 0.45f, 1f);
            var nextFilterText = GUILayout.TextField(activeFilter.Filter, EditorStyles.toolbarSearchField, GUILayout.MinWidth(100f), GUILayout.ExpandWidth(true));
            GUI.backgroundColor = prevBg;
            if (!string.Equals(nextFilterText, activeFilter.Filter, StringComparison.Ordinal))
                activeFilter.Filter = nextFilterText ?? string.Empty;

            bool nextRegex = GUILayout.Toggle(activeFilter.UseRegularExpressions, new GUIContent(".*", "Use Regular Expressions"), EditorStyles.toolbarButton, GUILayout.Width(26f));
            if (nextRegex != activeFilter.UseRegularExpressions)
                activeFilter.UseRegularExpressions = nextRegex;

            bool nextMatchCase = GUILayout.Toggle(activeFilter.MatchCase, new GUIContent("Aa", "Match Case"), EditorStyles.toolbarButton, GUILayout.Width(26f));
            if (nextMatchCase != activeFilter.MatchCase)
                activeFilter.MatchCase = nextMatchCase;

            // 6. Auto-scroll cycle button
            var scrollIcon = userSettings.AutoScroll == AutoScroll.Disabled ? AndroidLogcatStyles.UpArrowIcon : AndroidLogcatStyles.DownArrowIcon;
            var scrollContent = scrollIcon != null
                ? new GUIContent(scrollIcon, $"Auto-Scroll: {userSettings.AutoScroll}")
                : new GUIContent(userSettings.AutoScroll.ToString(), "Toggle Auto-Scroll");
            if (GUILayout.Button(scrollContent, EditorStyles.toolbarButton, GUILayout.Width(28f)))
            {
                userSettings.AutoScroll = userSettings.AutoScroll == AutoScroll.Disabled
                    ? AutoScroll.Auto
                    : (userSettings.AutoScroll == AutoScroll.Auto ? AutoScroll.ScrollToEnd : AutoScroll.Disabled);
                if (userSettings.AutoScroll != AutoScroll.Disabled)
                    m_NeedsScrollToEnd = true;
            }

            // 7. Pause/Resume button
            var playIcon = m_Paused ? AndroidLogcatStyles.PlayOffIcon : AndroidLogcatStyles.PlayOnIcon;
            var playContent = playIcon != null
                ? new GUIContent(playIcon, m_Paused ? "Resume Logcat" : "Pause Logcat")
                : new GUIContent(m_Paused ? "Play" : "Pause");
            if (GUILayout.Button(playContent, EditorStyles.toolbarButton, GUILayout.Width(28f)))
            {
                m_Paused = !m_Paused;
                if (m_Paused)
                    m_Logcat?.Stop();
                else
                    RestartLogcat();
            }

            // 8. Clear button
            if (GUILayout.Button("Clear", EditorStyles.toolbarButton, GUILayout.Width(44f)))
            {
                if (m_Logcat != null)
                {
                    bool wasRunning = m_Logcat.IsConnected;
                    m_Logcat.Stop();
                    m_Logcat.Clear();
                    if (wasRunning && !m_Paused)
                        m_Logcat.Start();
                }
            }

            // 9. Tools menu
            var toolsRect = GUILayoutUtility.GetRect(new GUIContent("Tools"), EditorStyles.toolbarDropDown, GUILayout.Width(58f));
            if (GUI.Button(toolsRect, "Tools", EditorStyles.toolbarDropDown))
                ShowToolsMenu(toolsRect);

            GUILayout.EndHorizontal();
        }

        private void ShowProcessMenu(Rect rect, IAndroidLogcatDevice device)
        {
            var menu = new GenericMenu();
            var userSettings = m_Runtime.UserSettings;

            menu.AddItem(
                new GUIContent("No Filter"),
                userSettings.LastSelectedProcess == null || userSettings.LastSelectedProcess.processId <= 0,
                () =>
                {
                    userSettings.LastSelectedProcess = null;
                    RestartLogcat();
                });

            if (device != null && device.State == IAndroidLogcatDevice.DeviceState.Connected)
            {
                menu.AddItem(new GUIContent("Select Top Activity"), false, () => QueryTopActivity(device));
                menu.AddSeparator(string.Empty);

                userSettings.CleanupDeadProcessesForDevice(device, m_Runtime.Settings.MaxExitedPackagesToShow);
                var known = userSettings.GetKnownProcesses(device);
                for (int i = 0; i < known.Count; i++)
                {
                    var p = known[i];
                    bool isCurrent = userSettings.LastSelectedProcess != null && userSettings.LastSelectedProcess.processId == p.processId;
                    var captured = p;
                    menu.AddItem(new GUIContent(AndroidLogcatUtilities.FixSlashesForIMGUI(p.DisplayName)), isCurrent, () =>
                    {
                        userSettings.LastSelectedProcess = captured;
                        RestartLogcat();
                    });
                }
            }

            menu.DropDown(rect);
        }

        private void QueryTopActivity(IAndroidLogcatDevice device)
        {
            var adb = AndroidBridge.ADB.GetInstance();
            if (adb == null || device == null)
                return;

            var devId = device.Id;
            m_Runtime.Dispatcher.Schedule(
                new AndroidLogcatTaskInput<string> { data = devId },
                inp =>
                {
                    var id = ((AndroidLogcatTaskInput<string>)inp).data;
                    var output = adb.Run(new[] { "-s", id, "shell", "dumpsys", "activity", "processes" }, "Failed to query top activity");
                    int pid = AndroidLogcatUtilities.ParseTopActivityPackageInfo(output, out var pkg);
                    return new AndroidLogcatConnectToDeviceResult
                    {
                        success = pid > 0,
                        message = pid > 0 ? $"{pid}:{pkg}" : string.Empty
                    };
                },
                res =>
                {
                    if (!m_Enabled || this == null || m_Runtime == null || !m_Runtime.IsInitialized)
                        return;

                    var r = res as AndroidLogcatConnectToDeviceResult;
                    if (r != null && r.success)
                    {
                        int sep = r.message.IndexOf(':');
                        if (sep > 0 && int.TryParse(r.message.Substring(0, sep), NumberStyles.Integer, CultureInfo.InvariantCulture, out int pid))
                        {
                            var pkg = r.message.Substring(sep + 1);
                            m_Runtime.UserSettings.LastSelectedProcess = m_Runtime.UserSettings.CreateProcessInformation(pkg, pid, device);
                            RestartLogcat();
                            Repaint();
                        }
                    }
                },
                synchronous: false);
        }

        private void ShowToolsMenu(Rect rect)
        {
            var menu = new GenericMenu();
            var extraState = m_Runtime.UserSettings.ExtraWindowState;
            var device = m_Runtime.DeviceQuery.SelectedDevice;

            menu.AddItem(new GUIContent("Memory Window"), extraState.Type == ExtraWindow.Memory, () =>
            {
                extraState.Type = extraState.Type == ExtraWindow.Memory ? ExtraWindow.Hidden : ExtraWindow.Memory;
                Repaint();
            });

            menu.AddItem(new GUIContent("Inputs Window"), extraState.Type == ExtraWindow.Input, () =>
            {
                extraState.Type = extraState.Type == ExtraWindow.Input ? ExtraWindow.Hidden : ExtraWindow.Input;
                Repaint();
            });

            menu.AddSeparator(string.Empty);
            menu.AddItem(new GUIContent("Screen Capture"), false, () => AndroidLogcatScreenCaptureWindow.ShowWindow(m_Runtime, device));
            menu.AddItem(new GUIContent("Stacktrace Utility"), false, () => AndroidLogcatStacktraceWindow.ShowWindow(m_Runtime));
            menu.AddItem(new GUIContent("Layout Viewer"), false, () => AndroidLogcatLayoutViewerWindow.ShowWindow(m_Runtime, device));
            menu.AddSeparator(string.Empty);
            menu.AddItem(new GUIContent("Preferences..."), false, () => SettingsService.OpenUserPreferences("Preferences/Analysis/Android Logcat Settings"));
            menu.AddItem(new GUIContent("Project Settings..."), false, () => SettingsService.OpenProjectSettings("Project/Analysis/Android Logcat Settings"));

            menu.DropDown(rect);
        }
    }
}
