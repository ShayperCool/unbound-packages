// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    [Serializable]
    internal class AndroidLogcatMemoryViewerState
    {
        public float MemoryWindowWidth = 220f;
        public bool[] MemoryTypeEnabled;
        public MemoryGroup MemoryGroup = MemoryGroup.HeapAlloc;
        public bool AutoCapture = true;

        internal AndroidLogcatMemoryViewerState()
        {
            EnsureInitialized();
        }

        internal void EnsureInitialized()
        {
            int count = (int)MemoryType.TotalSwapPss + 1;
            if (MemoryTypeEnabled == null || MemoryTypeEnabled.Length != count)
            {
                MemoryTypeEnabled = new bool[count];
                for (int i = 0; i < count; i++)
                    MemoryTypeEnabled[i] = true;
            }
            MemoryWindowWidth = Mathf.Clamp(MemoryWindowWidth, AndroidLogcatMemoryViewer.kMinWindowWidth, AndroidLogcatMemoryViewer.kMaxWindowWidth);
        }
    }

    internal class AndroidLogcatMemoryViewer
    {
        internal const int kMaxEntries = 300;
        internal const int kMaxQueuedRequests = 3;
        internal const float kMinWindowWidth = 170f;
        internal const float kMaxWindowWidth = 500f;
        internal const float kMinSplitterHeight = 255f;
        internal const float kMaxSplitterHeight = 400f;

        private static readonly MemoryType[] kDisplayOrder =
        {
            MemoryType.Total,
            MemoryType.NativeHeap,
            MemoryType.JavaHeap,
            MemoryType.Code,
            MemoryType.Stack,
            MemoryType.Graphics,
            MemoryType.PrivateOther,
            MemoryType.System
        };

        private static readonly Color[] kSeriesColors =
        {
            new Color(0.95f, 0.95f, 0.95f, 1f),
            new Color(0.95f, 0.35f, 0.35f, 1f),
            new Color(0.35f, 0.85f, 0.45f, 1f),
            new Color(0.35f, 0.65f, 0.95f, 1f),
            new Color(0.95f, 0.80f, 0.25f, 1f),
            new Color(0.85f, 0.45f, 0.95f, 1f),
            new Color(0.30f, 0.85f, 0.85f, 1f),
            new Color(0.95f, 0.55f, 0.25f, 1f)
        };

        private class MemoryRequestResult : IAndroidLogcatTaskResult
        {
            internal ProcessInformation Process;
            internal string Output;
            internal bool ProcessNotFound;
        }

        private readonly AndroidLogcatRuntimeBase m_Runtime;
        private readonly AndroidMemoryStatistics[] m_RingBuffer;
        private readonly Splitter m_WidthSplitter;

        private int m_WriteIndex;
        private int m_SampleCount;
        private int m_PendingRequests;
        private DateTime m_LastRequestUtc = DateTime.MinValue;
        private Material m_LineMaterial;
        private string m_LastError = string.Empty;

        internal AndroidLogcatMemoryViewer(AndroidLogcatRuntimeBase runtime)
        {
            m_Runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
            m_RingBuffer = new AndroidMemoryStatistics[kMaxEntries];
            for (int i = 0; i < kMaxEntries; i++)
                m_RingBuffer[i] = new AndroidMemoryStatistics();

            m_WidthSplitter = new Splitter(Splitter.Orientation.Vertical, kMinWindowWidth, kMaxWindowWidth);
        }

        internal int SampleCount => m_SampleCount;

        internal void Clear()
        {
            for (int i = 0; i < kMaxEntries; i++)
                m_RingBuffer[i].Clear();
            m_WriteIndex = 0;
            m_SampleCount = 0;
            m_LastError = string.Empty;
        }

        internal void Update(IAndroidLogcatDevice device, ProcessInformation process)
        {
            if (m_Runtime == null || !m_Runtime.IsInitialized)
                return;

            var state = m_Runtime.UserSettings.MemoryViewerState;
            state.EnsureInitialized();

            if (!state.AutoCapture || device == null || device.State != IAndroidLogcatDevice.DeviceState.Connected)
                return;

            if (process == null || !process.IsAlive())
                return;

            var intervalMs = Math.Max(AndroidLogcatSettings.kMinMemoryRequestIntervalMS, m_Runtime.Settings.MemoryRequestIntervalMS);
            if ((DateTime.UtcNow - m_LastRequestUtc).TotalMilliseconds < intervalMs)
                return;

            QueueMemoryRequest(device, process);
        }

        internal void QueueMemoryRequest(IAndroidLogcatDevice device, ProcessInformation process)
        {
            if (device == null || process == null || !process.IsAlive())
                return;

            if (m_Runtime == null || !m_Runtime.IsInitialized || !m_Runtime.Dispatcher.IsRunning)
                return;

            if (m_PendingRequests >= kMaxQueuedRequests)
                return;

            m_PendingRequests++;
            m_LastRequestUtc = DateTime.UtcNow;

            m_Runtime.Dispatcher.Schedule(
                new AndroidLogcatTaskInput<IAndroidLogcatDevice, ProcessInformation> { data1 = device, data2 = process },
                ExecuteMeminfoQuery,
                IntegrateMeminfoResult,
                synchronous: false);
        }

        private IAndroidLogcatTaskResult ExecuteMeminfoQuery(IAndroidLogcatTaskInput input)
        {
            var typed = (AndroidLogcatTaskInput<IAndroidLogcatDevice, ProcessInformation>)input;
            try
            {
                var adb = AndroidBridge.ADB.GetInstance();
                if (adb == null || typed.data1 == null || typed.data2 == null)
                {
                    return new MemoryRequestResult
                    {
                        Process = typed.data2,
                        Output = string.Empty
                    };
                }

                var pidStr = typed.data2.processId.ToString(CultureInfo.InvariantCulture);
                var output = adb.Run(
                    new[] { "-s", typed.data1.Id, "shell", "dumpsys", "meminfo", pidStr },
                    $"Failed to query dumpsys meminfo for PID {pidStr}") ?? string.Empty;

                return new MemoryRequestResult
                {
                    Process = typed.data2,
                    Output = output,
                    ProcessNotFound = output.IndexOf("No process found for:", StringComparison.OrdinalIgnoreCase) >= 0
                };
            }
            catch (Exception ex)
            {
                AndroidLogcatInternalLog.Log($"Error querying dumpsys meminfo: {ex.Message}");
                return new MemoryRequestResult
                {
                    Process = typed.data2,
                    Output = string.Empty
                };
            }
        }

        private void IntegrateMeminfoResult(IAndroidLogcatTaskResult rawResult)
        {
            m_PendingRequests = Math.Max(0, m_PendingRequests - 1);

            var result = rawResult as MemoryRequestResult;
            if (result == null)
                return;

            if (result.ProcessNotFound)
            {
                result.Process?.SetExited();
                m_LastError = $"Process {result.Process?.DisplayName} has exited.";
                return;
            }

            if (string.IsNullOrWhiteSpace(result.Output))
                return;

            try
            {
                var slot = m_RingBuffer[m_WriteIndex];
                slot.Parse(result.Output);
                m_WriteIndex = (m_WriteIndex + 1) % kMaxEntries;
                if (m_SampleCount < kMaxEntries)
                    m_SampleCount++;
                m_LastError = string.Empty;
            }
            catch (Exception ex)
            {
                m_LastError = ex.Message;
                AndroidLogcatInternalLog.Log($"Failed to parse memory statistics: {ex.Message}");
            }
        }

        internal void OnGUI(Rect area, IAndroidLogcatDevice device, ProcessInformation process)
        {
            var state = m_Runtime.UserSettings.MemoryViewerState;
            state.EnsureInitialized();

            state.MemoryWindowWidth = Mathf.Clamp(state.MemoryWindowWidth, kMinWindowWidth, kMaxWindowWidth);
            float sidebarWidth = Mathf.Min(state.MemoryWindowWidth, Mathf.Max(kMinWindowWidth, area.width * 0.5f));

            var leftRect = new Rect(area.x, area.y, sidebarWidth, area.height);
            var splitterRect = new Rect(leftRect.xMax, area.y, 4f, area.height);
            var chartRect = new Rect(splitterRect.xMax, area.y, Mathf.Max(0f, area.width - sidebarWidth - 4f), area.height);

            m_WidthSplitter.OnGUI(splitterRect, ref state.MemoryWindowWidth);

            GUILayout.BeginArea(leftRect, EditorStyles.helpBox);
            DrawSidebar(state, device, process);
            GUILayout.EndArea();

            DrawChart(chartRect, state);
        }

        private void DrawSidebar(AndroidLogcatMemoryViewerState state, IAndroidLogcatDevice device, ProcessInformation process)
        {
            GUILayout.BeginHorizontal();
            state.MemoryGroup = (MemoryGroup)EditorGUILayout.EnumPopup(state.MemoryGroup);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            state.AutoCapture = GUILayout.Toggle(state.AutoCapture, "Auto", EditorStyles.miniButton, GUILayout.Width(50f));
            using (new EditorGUI.DisabledScope(device == null || process == null || !process.IsAlive()))
            {
                if (GUILayout.Button("Capture", EditorStyles.miniButton))
                    QueueMemoryRequest(device, process);
            }
            if (GUILayout.Button("Clear", EditorStyles.miniButton, GUILayout.Width(48f)))
                Clear();
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(m_LastError))
                EditorGUILayout.HelpBox(m_LastError, MessageType.Warning);

            var latest = m_SampleCount > 0 ? m_RingBuffer[(m_WriteIndex - 1 + kMaxEntries) % kMaxEntries] : null;
            for (int i = 0; i < kDisplayOrder.Length; i++)
            {
                var type = kDisplayOrder[i];
                int typeIdx = (int)type;
                GUILayout.BeginHorizontal();
                var prevColor = GUI.color;
                GUI.color = kSeriesColors[i % kSeriesColors.Length];
                state.MemoryTypeEnabled[typeIdx] = GUILayout.Toggle(state.MemoryTypeEnabled[typeIdx], type.ToString(), GUILayout.Width(100f));
                GUI.color = prevColor;

                ulong val = latest != null ? latest.GetValue(state.MemoryGroup, type) : 0UL;
                GUILayout.Label(UInt64ToSizeString(val), EditorStyles.miniLabel);
                GUILayout.EndHorizontal();
            }
        }

        private void DrawChart(Rect chartRect, AndroidLogcatMemoryViewerState state)
        {
            EditorGUI.DrawRect(chartRect, new Color(0.14f, 0.14f, 0.14f, 1f));

            if (m_SampleCount < 2 || chartRect.width < 10f || chartRect.height < 10f)
            {
                GUI.Label(chartRect, m_SampleCount == 0 ? "Waiting for memory samples..." : "Collecting samples...", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            ulong maxValue = 1UL;
            for (int s = 0; s < m_SampleCount; s++)
            {
                var sample = GetChronologicalSample(s);
                for (int i = 0; i < kDisplayOrder.Length; i++)
                {
                    var type = kDisplayOrder[i];
                    if (!state.MemoryTypeEnabled[(int)type])
                        continue;
                    var v = sample.GetValue(state.MemoryGroup, type);
                    if (v > maxValue)
                        maxValue = v;
                }
            }

            if (Event.current.type == EventType.Repaint)
            {
                EnsureLineMaterial();
                if (m_LineMaterial != null)
                {
                    GUI.BeginClip(chartRect);
                    m_LineMaterial.SetPass(0);
                    GL.PushMatrix();
                    GL.LoadPixelMatrix(0f, chartRect.width, chartRect.height, 0f);

                    float w = chartRect.width;
                    float h = chartRect.height - 16f;
                    float xStep = w / (kMaxEntries - 1);

                    for (int series = 0; series < kDisplayOrder.Length; series++)
                    {
                        var type = kDisplayOrder[series];
                        if (!state.MemoryTypeEnabled[(int)type])
                            continue;

                        GL.Begin(GL.LINE_STRIP);
                        GL.Color(kSeriesColors[series % kSeriesColors.Length]);
                        for (int s = 0; s < m_SampleCount; s++)
                        {
                            var sample = GetChronologicalSample(s);
                            float norm = (float)((double)sample.GetValue(state.MemoryGroup, type) / maxValue);
                            float px = s * xStep;
                            float py = chartRect.height - 8f - norm * h;
                            GL.Vertex3(px, py, 0f);
                        }
                        GL.End();
                    }

                    GL.PopMatrix();
                    GUI.EndClip();
                }
            }

            GUI.Label(new Rect(chartRect.x + 6f, chartRect.y + 4f, chartRect.width - 12f, 18f), $"Peak: {UInt64ToSizeString(maxValue)}", EditorStyles.miniLabel);
        }

        private AndroidMemoryStatistics GetChronologicalSample(int chronologicalIndex)
        {
            int start = m_SampleCount < kMaxEntries ? 0 : m_WriteIndex;
            int idx = (start + chronologicalIndex) % kMaxEntries;
            return m_RingBuffer[idx];
        }

        private void EnsureLineMaterial()
        {
            if (m_LineMaterial != null)
                return;

            try
            {
                m_LineMaterial = EditorGUIUtility.LoadRequired("SceneView/HandleLines.mat") as Material;
            }
            catch (Exception ex)
            {
                AndroidLogcatInternalLog.Log($"Unable to load HandleLines.mat for memory chart: {ex.Message}");
            }
        }

        internal static string UInt64ToSizeString(ulong value)
        {
            if (value == 0UL)
                return "0 Bytes";

            if (value < 1000UL)
                return $"{value} Bytes";

            double scaled;
            string unit;
            if (value < 1_000_000UL)
            {
                scaled = value / 1_000.0;
                unit = "KB";
            }
            else if (value < 1_000_000_000UL)
            {
                scaled = value / 1_000_000.0;
                unit = "MB";
            }
            else if (value < 1_000_000_000_000UL)
            {
                scaled = value / 1_000_000_000.0;
                unit = "GB";
            }
            else
            {
                scaled = value / 1_000_000_000_000.0;
                unit = "TB";
            }

            return string.Format(CultureInfo.InvariantCulture, "{0:0.##} {1}", scaled, unit);
        }
    }
}
