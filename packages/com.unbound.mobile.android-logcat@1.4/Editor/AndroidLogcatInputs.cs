// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    /// <summary>
    /// Extra bottom panel in the Console Window providing Android device key injection,
    /// text entry, process lifecycle controls (kill / POSIX signal / Activity Manager),
    /// and <c>am send-trim-memory</c> dispatch.
    /// </summary>
    internal class AndroidLogcatInputs
    {
        private readonly AndroidLogcatRuntimeBase m_Runtime;
        private Vector2 m_ScrollPosition;
        private int m_SelectedTrimMemoryIndex;

        internal AndroidLogcatInputs(AndroidLogcatRuntimeBase runtime)
        {
            m_Runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
        }

        internal void OnGUI(Rect area, IAndroidLogcatDevice device, ProcessInformation selectedProcess)
        {
            var settings = m_Runtime.UserSettings.DeviceInputSettings;
            var concreteDevice = device as AndroidLogcatDevice;
            bool connected = device != null && device.State == IAndroidLogcatDevice.DeviceState.Connected;

            GUILayout.BeginArea(area, EditorStyles.helpBox);
            m_ScrollPosition = EditorGUILayout.BeginScrollView(m_ScrollPosition);

            using (new EditorGUI.DisabledScope(!connected))
            {
                // Navigation & Media Key Injection
                GUILayout.Label("Device Keys", EditorStyles.boldLabel);
                GUILayout.BeginHorizontal();
                DrawKeyButton("Back", AndroidKeyCode.BACK, concreteDevice, settings.ShiftModifier);
                DrawKeyButton("Home", AndroidKeyCode.HOME, concreteDevice, settings.ShiftModifier);
                DrawKeyButton("Overview", AndroidKeyCode.APP_SWITCH, concreteDevice, settings.ShiftModifier);
                DrawKeyButton("Menu", AndroidKeyCode.MENU, concreteDevice, settings.ShiftModifier);
                DrawKeyButton("Enter", AndroidKeyCode.ENTER, concreteDevice, settings.ShiftModifier);
                DrawKeyButton("Power", AndroidKeyCode.POWER, concreteDevice, settings.ShiftModifier);
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                DrawKeyButton("Vol +", AndroidKeyCode.VOLUME_UP, concreteDevice, settings.ShiftModifier);
                DrawKeyButton("Vol -", AndroidKeyCode.VOLUME_DOWN, concreteDevice, settings.ShiftModifier);
                DrawKeyButton("Mute", AndroidKeyCode.VOLUME_MUTE, concreteDevice, settings.ShiftModifier);
                DrawKeyButton("Play/Pause", AndroidKeyCode.MEDIA_PLAY_PAUSE, concreteDevice, settings.ShiftModifier);
                DrawKeyButton("Prev", AndroidKeyCode.MEDIA_PREVIOUS, concreteDevice, settings.ShiftModifier);
                DrawKeyButton("Next", AndroidKeyCode.MEDIA_NEXT, concreteDevice, settings.ShiftModifier);
                settings.ShiftModifier = GUILayout.Toggle(settings.ShiftModifier, "Long Press", EditorStyles.miniButton, GUILayout.Width(80f));
                GUILayout.EndHorizontal();

                EditorGUILayout.Space(4f);

                // Text Input Injection
                GUILayout.Label("Text Input", EditorStyles.boldLabel);
                GUILayout.BeginHorizontal();
                settings.SendText = EditorGUILayout.TextField(settings.SendText ?? string.Empty);
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(settings.SendText) || concreteDevice == null))
                {
                    if (GUILayout.Button("Send Text", GUILayout.Width(85f)))
                    {
                        concreteDevice.SendTextAsync(m_Runtime.Dispatcher, settings.SendText);
                    }
                }
                GUILayout.EndHorizontal();

                EditorGUILayout.Space(4f);

                // Process Control & Memory Trim
                GUILayout.Label("Process Control", EditorStyles.boldLabel);
                var target = selectedProcess != null && selectedProcess.processId > 0
                    ? selectedProcess
                    : settings.TargetProcess;

                var targetLabel = (target != null && target.processId > 0)
                    ? target.DisplayName
                    : "No process selected";
                EditorGUILayout.LabelField("Target Process", targetLabel);

                GUILayout.BeginHorizontal();
                settings.PosixKillSignal = (PosixSignal)EditorGUILayout.EnumPopup("Signal", settings.PosixKillSignal);
                using (new EditorGUI.DisabledScope(concreteDevice == null || target == null || !target.IsAlive()))
                {
                    if (GUILayout.Button("Kill Process", GUILayout.Width(95f)))
                    {
                        var pkg = target.name;
                        var pid = target.processId;
                        var sig = settings.PosixKillSignal;
                        m_Runtime.Dispatcher.Schedule(
                            new AndroidLogcatTaskInput<string, int, PosixSignal> { data1 = pkg, data2 = pid, data3 = sig },
                            inp =>
                            {
                                var t = (AndroidLogcatTaskInput<string, int, PosixSignal>)inp;
                                var output = concreteDevice.KillProcess(t.data1, t.data2, t.data3);
                                if (!string.IsNullOrEmpty(output))
                                    AndroidLogcatInternalLog.Log($"KillProcess: {output}");
                                return null;
                            },
                            synchronous: false);
                    }
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                var trimLabels = GetTrimUsageLabels();
                m_SelectedTrimMemoryIndex = EditorGUILayout.Popup("Trim Memory", m_SelectedTrimMemoryIndex, trimLabels);
                using (new EditorGUI.DisabledScope(device == null || device.ActivityManager == null || target == null || !target.IsAlive()))
                {
                    if (GUILayout.Button("Send Trim", GUILayout.Width(95f)))
                    {
                        var pid = target.processId;
                        var usage = AndroidLogcatSendTrimMemoryUsage.All[Mathf.Clamp(m_SelectedTrimMemoryIndex, 0, AndroidLogcatSendTrimMemoryUsage.All.Length - 1)];
                        var am = device.ActivityManager;
                        m_Runtime.Dispatcher.Schedule(
                            new AndroidLogcatTaskInput<int, AndroidLogcatSendTrimMemoryUsage> { data1 = pid, data2 = usage },
                            inp =>
                            {
                                var t = (AndroidLogcatTaskInput<int, AndroidLogcatSendTrimMemoryUsage>)inp;
                                var output = am.SendTrimMemory(t.data1, t.data2);
                                if (!string.IsNullOrEmpty(output))
                                    AndroidLogcatInternalLog.Log($"SendTrimMemory: {output}");
                                return null;
                            },
                            synchronous: false);
                    }
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                using (new EditorGUI.DisabledScope(device == null || device.ActivityManager == null || target == null || string.IsNullOrEmpty(target.name)))
                {
                    if (GUILayout.Button("Start / Resume"))
                    {
                        var pkg = target.name;
                        var am = device.ActivityManager;
                        m_Runtime.Dispatcher.Schedule(
                            new AndroidLogcatTaskInput<string> { data = pkg },
                            inp => { am.StartOrResumePackage(((AndroidLogcatTaskInput<string>)inp).data); return null; },
                            synchronous: false);
                    }

                    if (GUILayout.Button("Force Stop"))
                    {
                        var pkg = target.name;
                        var am = device.ActivityManager;
                        m_Runtime.Dispatcher.Schedule(
                            new AndroidLogcatTaskInput<string> { data = pkg },
                            inp => { am.StopPackage(((AndroidLogcatTaskInput<string>)inp).data); return null; },
                            synchronous: false);
                    }

                    if (GUILayout.Button("Crash Process"))
                    {
                        var pid = target.processId;
                        var am = device.ActivityManager;
                        m_Runtime.Dispatcher.Schedule(
                            new AndroidLogcatTaskInput<int> { data = pid },
                            inp => { am.CrashProcess(((AndroidLogcatTaskInput<int>)inp).data); return null; },
                            synchronous: false);
                    }
                }
                GUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawKeyButton(string label, AndroidKeyCode keyCode, AndroidLogcatDevice device, bool longPress)
        {
            using (new EditorGUI.DisabledScope(device == null))
            {
                if (GUILayout.Button(label, EditorStyles.miniButton))
                    device.SendKeyAsync(m_Runtime.Dispatcher, keyCode, longPress);
            }
        }

        private static string[] s_TrimLabels;
        private static string[] GetTrimUsageLabels()
        {
            if (s_TrimLabels == null)
            {
                s_TrimLabels = new string[AndroidLogcatSendTrimMemoryUsage.All.Length];
                for (int i = 0; i < AndroidLogcatSendTrimMemoryUsage.All.Length; i++)
                    s_TrimLabels[i] = AndroidLogcatSendTrimMemoryUsage.All[i].Value;
            }
            return s_TrimLabels;
        }
    }
}
