// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.IO;
using UnityEditor;

namespace Unity.Android.Logcat
{
    internal abstract class AndroidLogcatRuntimeBase
    {
        private bool m_Initialized;
        private AndroidLogcatDispatcher m_Dispatcher;
        private AndroidLogcatSettings m_Settings;
        private AndroidLogcatUserSettings m_UserSettings;
        private AndroidTools m_Tools;
        private AndroidLogcatDeviceQueryBase m_DeviceQuery;
        private AndroidLogcatCaptureVideo m_CaptureVideo;
        private AndroidLogcatCaptureScreenshot m_CaptureScreenshot;
        private AndroidLogcatQueryLayout m_QueryLayout;

        internal event Action Update;
        internal event Action Closing;

        internal bool IsInitialized => m_Initialized;

        internal AndroidLogcatDispatcher Dispatcher => EnsureInitialized(m_Dispatcher);
        internal AndroidLogcatSettings Settings => EnsureInitialized(m_Settings);
        internal AndroidLogcatUserSettings UserSettings => EnsureInitialized(m_UserSettings);
        internal AndroidTools Tools => EnsureInitialized(m_Tools);
        internal AndroidLogcatDeviceQueryBase DeviceQuery => EnsureInitialized(m_DeviceQuery);
        internal AndroidLogcatCaptureVideo CaptureVideo => EnsureInitialized(m_CaptureVideo);
        internal AndroidLogcatCaptureScreenshot CaptureScreenshot => EnsureInitialized(m_CaptureScreenshot);
        internal AndroidLogcatQueryLayout QueryLayout => EnsureInitialized(m_QueryLayout);

        protected abstract string UserSettingsPath { get; }

        private T EnsureInitialized<T>(T value)
        {
            if (!m_Initialized)
                throw new Exception("Runtime is not initialized");
            return value;
        }

        internal virtual void Initialize()
        {
            if (m_Initialized)
                return;

            m_Dispatcher = new AndroidLogcatDispatcher(this);
            m_Dispatcher.Initialize();

            m_Settings = LoadEditorSettings() ?? new AndroidLogcatSettings();

            var settingsPath = UserSettingsPath;
            if (!string.IsNullOrEmpty(settingsPath))
            {
                var parentDir = Path.GetDirectoryName(settingsPath);
                if (!string.IsNullOrEmpty(parentDir) && !Directory.Exists(parentDir))
                    Directory.CreateDirectory(parentDir);
                m_UserSettings = AndroidLogcatUserSettings.Load(settingsPath);
            }

            if (m_UserSettings == null)
            {
                m_UserSettings = new AndroidLogcatUserSettings();
                m_UserSettings.Reset();
            }

            m_Tools = CreateAndroidTools();
            m_DeviceQuery = CreateDeviceQuery();
            m_CaptureVideo = CreateScreenRecorder();
            m_CaptureScreenshot = CreateScreenCapture();
            m_QueryLayout = CreateQueryLayout();

            m_Initialized = true;
        }

        internal virtual void Shutdown()
        {
            if (!m_Initialized)
                return;

            Closing?.Invoke();

            try
            {
                if (m_UserSettings != null && !string.IsNullOrEmpty(UserSettingsPath))
                    AndroidLogcatUserSettings.Save(m_UserSettings, UserSettingsPath, this);
            }
            catch (Exception ex)
            {
                AndroidLogcatInternalLog.Log($"Failed to save user settings during shutdown: {ex.Message}");
            }

            try
            {
                if (m_Settings != null)
                    SaveEditorSettings(m_Settings);
            }
            catch (Exception ex)
            {
                AndroidLogcatInternalLog.Log($"Failed to save editor settings during shutdown: {ex.Message}");
            }

            m_Initialized = false;

            var dispatcher = m_Dispatcher;
            m_Dispatcher = null;
            m_Settings = null;
            m_UserSettings = null;
            m_Tools = null;
            m_DeviceQuery = null;
            m_CaptureVideo = null;
            m_CaptureScreenshot = null;
            m_QueryLayout = null;

            dispatcher?.Shutdown();
            Update = null;
            Closing = null;
        }

        internal void OnUpdate()
        {
            Update?.Invoke();
        }

        public abstract AndroidLogcatMessageProviderBase CreateMessageProvider(
            AndroidBridge.ADB adb,
            Priority priority,
            int processId,
            string logPrintFormat,
            IAndroidLogcatDevice device,
            Action<string> logCallbackAction);

        protected abstract AndroidLogcatDeviceQueryBase CreateDeviceQuery();
        protected abstract AndroidLogcatSettings LoadEditorSettings();
        protected abstract AndroidTools CreateAndroidTools();
        protected abstract AndroidLogcatCaptureVideo CreateScreenRecorder();
        protected abstract AndroidLogcatCaptureScreenshot CreateScreenCapture();
        protected abstract AndroidLogcatQueryLayout CreateQueryLayout();
        protected abstract void SaveEditorSettings(AndroidLogcatSettings settings);
    }

    internal class AndroidLogcatRuntime : AndroidLogcatRuntimeBase
    {
        private readonly bool m_SubscribeToEditorUpdate;
        private bool m_EditorUpdateSubscribed;

        internal AndroidLogcatRuntime(bool subscribeToEditorUpdate = true)
        {
            m_SubscribeToEditorUpdate = subscribeToEditorUpdate;
        }

        protected override string UserSettingsPath => Path.Combine("UserSettings", "AndroidLogcatSettings.asset");

        internal override void Initialize()
        {
            base.Initialize();
            if (m_SubscribeToEditorUpdate && !m_EditorUpdateSubscribed)
            {
                EditorApplication.update += OnUpdate;
                m_EditorUpdateSubscribed = true;
            }
        }

        internal override void Shutdown()
        {
            if (m_EditorUpdateSubscribed)
            {
                EditorApplication.update -= OnUpdate;
                m_EditorUpdateSubscribed = false;
            }

            base.Shutdown();
        }

        public override AndroidLogcatMessageProviderBase CreateMessageProvider(
            AndroidBridge.ADB adb,
            Priority priority,
            int processId,
            string logPrintFormat,
            IAndroidLogcatDevice device,
            Action<string> logCallbackAction)
        {
            return new AndroidLogcatMessageProvider(adb, priority, processId, logPrintFormat, device, logCallbackAction);
        }

        protected override AndroidLogcatDeviceQueryBase CreateDeviceQuery() => new AndroidLogcatDeviceQuery(this);
        protected override AndroidLogcatSettings LoadEditorSettings() => AndroidLogcatSettings.Load();
        protected override AndroidTools CreateAndroidTools() => new AndroidTools();
        protected override AndroidLogcatCaptureVideo CreateScreenRecorder() => new AndroidLogcatCaptureVideo(this);
        protected override AndroidLogcatCaptureScreenshot CreateScreenCapture() => new AndroidLogcatCaptureScreenshot(this);
        protected override AndroidLogcatQueryLayout CreateQueryLayout() => new AndroidLogcatQueryLayout(this);
        protected override void SaveEditorSettings(AndroidLogcatSettings settings) => AndroidLogcatSettings.Save(settings);
    }
}
