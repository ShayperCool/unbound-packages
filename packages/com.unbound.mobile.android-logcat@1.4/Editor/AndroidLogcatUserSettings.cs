// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Unity.Android.Logcat
{
    [Serializable]
    internal class AndroidLogcatUserSettings
    {
        [Serializable]
        internal class VideoSettings
        {
            [SerializeField]
            internal bool TimeLimitEnabled;

            [SerializeField]
            internal uint TimeLimit = 180;

            [SerializeField]
            internal bool VideoSizeEnabled;

            [SerializeField]
            internal uint VideoSizeX = 1280;

            [SerializeField]
            internal uint VideoSizeY = 720;

            [SerializeField]
            internal bool BitRateEnabled;

            [SerializeField]
            internal ulong BitRateK = 20000;

            [SerializeField]
            internal bool DisplayIdEnabled;

            [SerializeField]
            internal string DisplayId = string.Empty;

            internal void Reset()
            {
                TimeLimitEnabled = false;
                TimeLimit = 180;
                VideoSizeEnabled = false;
                VideoSizeX = 1280;
                VideoSizeY = 720;
                BitRateEnabled = false;
                BitRateK = 20000;
                DisplayIdEnabled = false;
                DisplayId = string.Empty;
            }
        }

        [Serializable]
        internal class ScreenCaptureSettings
        {
            [SerializeField]
            internal AndroidLogcatScreenCaptureWindow.Mode Mode = AndroidLogcatScreenCaptureWindow.Mode.Screenshot;

            [SerializeField]
            private string[] m_LastSaveLocation;

            internal ScreenCaptureSettings()
            {
                Reset();
            }

            internal void Reset()
            {
                Mode = AndroidLogcatScreenCaptureWindow.Mode.Screenshot;
                var count = Enum.GetValues(typeof(AndroidLogcatScreenCaptureWindow.Mode)).Length;
                var defaultDir = GetProjectRootDirectory();
                m_LastSaveLocation = new string[count];
                for (int i = 0; i < count; i++)
                    m_LastSaveLocation[i] = defaultDir;
            }

            internal void EnsureInitialized()
            {
                var count = Enum.GetValues(typeof(AndroidLogcatScreenCaptureWindow.Mode)).Length;
                if (m_LastSaveLocation == null || m_LastSaveLocation.Length != count)
                {
                    var old = m_LastSaveLocation;
                    var defaultDir = GetProjectRootDirectory();
                    m_LastSaveLocation = new string[count];
                    for (int i = 0; i < count; i++)
                    {
                        m_LastSaveLocation[i] = (old != null && i < old.Length && !string.IsNullOrEmpty(old[i]))
                            ? old[i]
                            : defaultDir;
                    }
                }
            }

            internal string GetLastSaveLocation(AndroidLogcatScreenCaptureWindow.Mode mode)
            {
                EnsureInitialized();
                int idx = (int)mode;
                if (idx < 0 || idx >= m_LastSaveLocation.Length)
                    return GetProjectRootDirectory();
                return m_LastSaveLocation[idx] ?? GetProjectRootDirectory();
            }

            internal void SetLastSaveLocation(AndroidLogcatScreenCaptureWindow.Mode mode, string path)
            {
                EnsureInitialized();
                int idx = (int)mode;
                if (idx >= 0 && idx < m_LastSaveLocation.Length)
                    m_LastSaveLocation[idx] = path ?? string.Empty;
            }

            private static string GetProjectRootDirectory()
            {
                return Paths.UnifyDirectorySeparator(Path.GetFullPath("."));
            }
        }

        [Serializable]
        internal class QueryLayoutSettings
        {
            [SerializeField]
            internal string LastLayoutSaveLocation = string.Empty;

            [SerializeField]
            internal string LastScreenshotSaveLocation = string.Empty;
        }

        [Serializable]
        internal class InputSettings
        {
            [SerializeField]
            internal bool ShiftModifier;

            [SerializeField]
            internal string SendText = string.Empty;

            [SerializeField]
            internal PosixSignal PosixKillSignal;

            [SerializeField]
            internal ProcessInformation TargetProcess = new ProcessInformation();
        }

        [SerializeField]
        private string m_SelectedDeviceId = string.Empty;

        [SerializeField]
        private ProcessInformation m_SelectedProcess;

        [SerializeField]
        private Priority m_SelectedPriority = Priority.Verbose;

        [SerializeField]
        private List<ProcessInformation> m_KnownProcessesForSerialization = new List<ProcessInformation>();

        [SerializeField]
        private AndroidLogcatTags m_Tags = new AndroidLogcatTags();

        [SerializeField]
        private ExtraWindowState m_ExtraWindowState = new ExtraWindowState();

        [SerializeField]
        private AndroidLogcatMemoryViewerState m_MemoryViewerState = new AndroidLogcatMemoryViewerState();

        [SerializeField]
        private FilterOptions m_FilterOptions = new FilterOptions();

        [SerializeField]
        private List<ReordableListItem> m_SymbolPaths = new List<ReordableListItem>();

        [SerializeField]
        private VideoSettings m_CaptureVideoSettings = new VideoSettings();

        [SerializeField]
        private ScreenCaptureSettings m_ScreenCaptureSettings = new ScreenCaptureSettings();

        [SerializeField]
        private QueryLayoutSettings m_QueryLayoutSettings = new QueryLayoutSettings();

        [SerializeField]
        private InputSettings m_InputSettings = new InputSettings();

        [SerializeField]
        private AutoScroll m_AutoScroll = AutoScroll.Auto;

        private readonly Dictionary<string, List<ProcessInformation>> m_KnownProcesses =
            new Dictionary<string, List<ProcessInformation>>(StringComparer.Ordinal);

        internal AndroidLogcatUserSettings()
        {
            Reset();
        }

        internal string LastSelectedDeviceId
        {
            get => m_SelectedDeviceId ?? string.Empty;
            set => m_SelectedDeviceId = value ?? string.Empty;
        }

        internal bool LastSelectedDeviceIdValid => !string.IsNullOrEmpty(m_SelectedDeviceId);

        internal ProcessInformation LastSelectedProcess
        {
            get => m_SelectedProcess;
            set => m_SelectedProcess = value;
        }

        internal bool SelectedPackageValid => m_SelectedProcess != null && m_SelectedProcess.processId > 0;

        internal Priority SelectedPriority
        {
            get => m_SelectedPriority;
            set => m_SelectedPriority = value;
        }

        internal AndroidLogcatTags Tags
        {
            get => m_Tags;
            set => m_Tags = value ?? new AndroidLogcatTags();
        }

        internal ExtraWindowState ExtraWindowState
        {
            get => m_ExtraWindowState;
            set => m_ExtraWindowState = value ?? new ExtraWindowState();
        }

        internal AndroidLogcatMemoryViewerState MemoryViewerState
        {
            get => m_MemoryViewerState;
            set => m_MemoryViewerState = value ?? new AndroidLogcatMemoryViewerState();
        }

        internal FilterOptions FilterOptions
        {
            get => m_FilterOptions;
            set => m_FilterOptions = value ?? new FilterOptions();
        }

        internal List<ReordableListItem> SymbolPaths
        {
            get => m_SymbolPaths;
            set => m_SymbolPaths = value ?? new List<ReordableListItem>();
        }

        internal AutoScroll AutoScroll
        {
            get => m_AutoScroll;
            set => m_AutoScroll = value;
        }

        internal VideoSettings CaptureVideoSettings => m_CaptureVideoSettings;
        internal ScreenCaptureSettings CaptureSettings => m_ScreenCaptureSettings;
        internal QueryLayoutSettings LayoutSettings => m_QueryLayoutSettings;
        internal InputSettings DeviceInputSettings => m_InputSettings;

        internal void Reset()
        {
            m_SelectedDeviceId = string.Empty;
            m_SelectedProcess = null;
            m_SelectedPriority = Priority.Verbose;
            m_KnownProcesses.Clear();
            m_KnownProcessesForSerialization = new List<ProcessInformation>();
            m_Tags = new AndroidLogcatTags();
            m_ExtraWindowState = new ExtraWindowState { Type = ExtraWindow.Hidden, Height = 0f };
            m_MemoryViewerState = new AndroidLogcatMemoryViewerState();
            m_FilterOptions = new FilterOptions();
            m_SymbolPaths = new List<ReordableListItem>();
            m_AutoScroll = AutoScroll.Auto;
            m_CaptureVideoSettings = new VideoSettings();
            m_CaptureVideoSettings.Reset();
            m_ScreenCaptureSettings = new ScreenCaptureSettings();
            m_ScreenCaptureSettings.Reset();
            m_QueryLayoutSettings = new QueryLayoutSettings();
            m_InputSettings = new InputSettings
            {
                SendText = string.Empty,
                TargetProcess = new ProcessInformation()
            };
        }

        internal ProcessInformation CreateProcessInformation(string name, int pid, IAndroidLogcatDevice device)
        {
            if (pid <= 0 || device == null || string.IsNullOrEmpty(device.Id))
                return null;

            if (!m_KnownProcesses.TryGetValue(device.Id, out var list))
            {
                list = new List<ProcessInformation>();
                m_KnownProcesses[device.Id] = list;
            }

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].processId == pid)
                    return list[i];
            }

            var info = new ProcessInformation
            {
                deviceId = device.Id,
                name = name ?? string.Empty,
                processId = pid,
                exited = false
            };

            list.Add(info);
            SyncKnownProcessesForSerialization();
            return info;
        }

        internal IReadOnlyList<ProcessInformation> GetKnownProcesses(IAndroidLogcatDevice device)
        {
            if (device == null || string.IsNullOrEmpty(device.Id))
                return Array.Empty<ProcessInformation>();

            return m_KnownProcesses.TryGetValue(device.Id, out var list)
                ? (IReadOnlyList<ProcessInformation>)list
                : Array.Empty<ProcessInformation>();
        }

        internal void CleanupDeadProcessesForDevice(IAndroidLogcatDevice device, int maxExitedPackagesToShow)
        {
            if (device == null || string.IsNullOrEmpty(device.Id))
                return;

            if (!m_KnownProcesses.TryGetValue(device.Id, out var list) || list.Count == 0)
                return;

            int cap = Math.Max(0, maxExitedPackagesToShow);
            int deadCount = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (!list[i].IsAlive())
                    deadCount++;
            }

            if (deadCount <= cap)
                return;

            int toRemove = deadCount - cap;
            for (int i = 0; i < list.Count && toRemove > 0; )
            {
                if (!list[i].IsAlive())
                {
                    list.RemoveAt(i);
                    toRemove--;
                }
                else
                {
                    i++;
                }
            }

            SyncKnownProcessesForSerialization();
        }

        private void SyncKnownProcessesForSerialization()
        {
            if (m_KnownProcessesForSerialization == null)
                m_KnownProcessesForSerialization = new List<ProcessInformation>();
            else
                m_KnownProcessesForSerialization.Clear();

            foreach (var kv in m_KnownProcesses)
            {
                var list = kv.Value;
                for (int i = 0; i < list.Count; i++)
                    m_KnownProcessesForSerialization.Add(list[i]);
            }
        }

        private void RebuildKnownProcessesFromSerialized()
        {
            m_KnownProcesses.Clear();
            if (m_KnownProcessesForSerialization == null)
            {
                m_KnownProcessesForSerialization = new List<ProcessInformation>();
                return;
            }

            for (int i = 0; i < m_KnownProcessesForSerialization.Count; i++)
            {
                var p = m_KnownProcessesForSerialization[i];
                if (p == null || string.IsNullOrEmpty(p.deviceId) || p.processId <= 0)
                    continue;

                if (!m_KnownProcesses.TryGetValue(p.deviceId, out var list))
                {
                    list = new List<ProcessInformation>();
                    m_KnownProcesses[p.deviceId] = list;
                }

                bool exists = false;
                for (int j = 0; j < list.Count; j++)
                {
                    if (list[j].processId == p.processId)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                    list.Add(p);
            }
        }

        internal static void Save(AndroidLogcatUserSettings settings, string filePath, AndroidLogcatRuntimeBase runtime)
        {
            if (settings == null)
                throw new NullReferenceException("settings");

            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentException("User settings path cannot be empty.", nameof(filePath));

            settings.SyncKnownProcessesForSerialization();

            var parentDir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(parentDir) && !Directory.Exists(parentDir))
                Directory.CreateDirectory(parentDir);

            var json = JsonUtility.ToJson(settings, true);
            File.WriteAllText(filePath, json);
        }

        internal static AndroidLogcatUserSettings Load(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                return null;

            var settings = new AndroidLogcatUserSettings();
            try
            {
                var json = File.ReadAllText(filePath);
                if (!string.IsNullOrEmpty(json))
                    JsonUtility.FromJsonOverwrite(json, settings);
            }
            catch (Exception ex)
            {
                AndroidLogcatInternalLog.Log($"Failed to deserialize AndroidLogcatUserSettings from '{filePath}': {ex.Message}");
                settings.Reset();
            }

            settings.ValidateAfterLoad();
            return settings;
        }

        private void ValidateAfterLoad()
        {
            if (m_Tags == null)
                m_Tags = new AndroidLogcatTags();
            if (m_ExtraWindowState == null)
                m_ExtraWindowState = new ExtraWindowState();
            if (m_MemoryViewerState == null)
                m_MemoryViewerState = new AndroidLogcatMemoryViewerState();
            if (m_FilterOptions == null)
                m_FilterOptions = new FilterOptions();
            if (m_SymbolPaths == null)
                m_SymbolPaths = new List<ReordableListItem>();
            if (m_CaptureVideoSettings == null)
                m_CaptureVideoSettings = new VideoSettings();
            if (m_ScreenCaptureSettings == null)
                m_ScreenCaptureSettings = new ScreenCaptureSettings();
            m_ScreenCaptureSettings.EnsureInitialized();
            if (m_QueryLayoutSettings == null)
                m_QueryLayoutSettings = new QueryLayoutSettings();
            if (m_InputSettings == null)
                m_InputSettings = new InputSettings();
            if (m_InputSettings.TargetProcess == null)
                m_InputSettings.TargetProcess = new ProcessInformation();
            RebuildKnownProcessesFromSerialized();
        }
    }
}
