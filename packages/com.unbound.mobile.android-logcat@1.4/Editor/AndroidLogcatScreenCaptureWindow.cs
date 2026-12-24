// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatScreenCaptureWindow : EditorWindow
    {
        internal enum Mode
        {
            Screenshot = 0,
            Video = 1
        }

        private const string kSessionDeviceIdKey = "AndroidLogcatScreenCaptureWindow_DeviceId";

        private AndroidLogcatRuntimeBase m_Runtime;
        private AndroidLogcatDeviceSelection m_DeviceSelection;
        private IAndroidLogcatDevice m_SelectedDevice;
        private Texture2D m_ScreenshotTexture;
        private string m_ScreenshotFilePath = string.Empty;
        private string m_VideoFilePath = string.Empty;
        private AndroidLogcatVideoPlayer m_VideoPlayer;
        private string m_StatusMessage = string.Empty;
        private bool m_ShowVideoOptions;

        internal static void ShowWindow(AndroidLogcatRuntimeBase runtime = null, IAndroidLogcatDevice initialDevice = null)
        {
            var win = GetWindow<AndroidLogcatScreenCaptureWindow>("Device Screen Capture");
            win.minSize = new Vector2(460f, 360f);
            win.m_Runtime = runtime ?? AndroidLogcatManager.instance.Runtime;
            if (initialDevice != null)
                win.SetDevice(initialDevice);
            win.Show();
        }

        private void OnEnable()
        {
            var runtime = m_Runtime ?? AndroidLogcatManager.instance.Runtime;
            m_Runtime = runtime;
            if (runtime != null && runtime.IsInitialized)
            {
                m_DeviceSelection = new AndroidLogcatDeviceSelection(runtime, SetDevice, includeIpOption: true);
                runtime.CaptureScreenshot.ScreenshotCaptured += OnScreenshotCaptured;
                runtime.CaptureVideo.VideoCaptured += OnVideoCaptured;

                var savedId = SessionState.GetString(kSessionDeviceIdKey, string.Empty);
                if (!string.IsNullOrEmpty(savedId))
                    m_SelectedDevice = runtime.DeviceQuery.GetDevice(savedId);
                if (m_SelectedDevice == null)
                    m_SelectedDevice = runtime.DeviceQuery.SelectedDevice ?? runtime.DeviceQuery.FirstConnectedDevice;
            }
        }

        private void OnDisable()
        {
            if (m_Runtime != null && m_Runtime.IsInitialized)
            {
                m_Runtime.CaptureScreenshot.ScreenshotCaptured -= OnScreenshotCaptured;
                m_Runtime.CaptureVideo.VideoCaptured -= OnVideoCaptured;
            }

            if (m_ScreenshotTexture != null)
            {
                DestroyImmediate(m_ScreenshotTexture);
                m_ScreenshotTexture = null;
            }

            if (m_VideoPlayer != null)
            {
                m_VideoPlayer.Dispose();
                m_VideoPlayer = null;
            }
        }

        private void SetDevice(IAndroidLogcatDevice device)
        {
            m_SelectedDevice = device;
            SessionState.SetString(kSessionDeviceIdKey, device != null ? device.Id : string.Empty);
            Repaint();
        }

        private void OnScreenshotCaptured(AndroidLogcatCaptureScreenshot.CaptureResult result)
        {
            if (result == null || !result.Success)
            {
                m_StatusMessage = result != null ? result.Error : "Screenshot capture failed.";
                Repaint();
                return;
            }

            m_ScreenshotFilePath = result.FilePath;
            m_ScreenshotTexture = AndroidLogcatCaptureScreenshot.LoadTexture(result.PngBytes, m_ScreenshotTexture);
            m_StatusMessage = $"Captured screenshot ({m_ScreenshotTexture?.width}x{m_ScreenshotTexture?.height}).";
            Repaint();
        }

        private void OnVideoCaptured(AndroidLogcatCaptureVideo.RecordResult result)
        {
            if (result == null || !result.Success)
            {
                m_StatusMessage = result != null ? result.Error : "Video capture failed.";
                Repaint();
                return;
            }

            m_VideoFilePath = result.FilePath;
            if (m_VideoPlayer == null)
            {
                m_VideoPlayer = new AndroidLogcatVideoPlayer();
                m_VideoPlayer.FrameReady += Repaint;
            }
            m_VideoPlayer.Load(m_VideoFilePath);
            m_StatusMessage = $"Recorded video saved to temporary file.";
            Repaint();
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

            var captureSettings = runtime.UserSettings.CaptureSettings;
            var videoSettings = runtime.UserSettings.CaptureVideoSettings;
            bool connected = m_SelectedDevice != null && m_SelectedDevice.State == IAndroidLogcatDevice.DeviceState.Connected;

            GUILayout.BeginHorizontal(EditorStyles.toolbar);
            m_DeviceSelection?.OnGUI(m_SelectedDevice, GUILayout.Width(180f));
            captureSettings.Mode = (Mode)EditorGUILayout.EnumPopup(captureSettings.Mode, EditorStyles.toolbarPopup, GUILayout.Width(100f));

            if (captureSettings.Mode == Mode.Screenshot)
            {
                using (new EditorGUI.DisabledScope(!connected || runtime.CaptureScreenshot.CaptureInProgress))
                {
                    if (GUILayout.Button("Capture", EditorStyles.toolbarButton, GUILayout.Width(70f)))
                    {
                        m_StatusMessage = "Capturing screenshot...";
                        runtime.CaptureScreenshot.CaptureAsync(m_SelectedDevice);
                    }
                }

                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(m_ScreenshotFilePath) || !File.Exists(m_ScreenshotFilePath)))
                {
                    if (GUILayout.Button("Save...", EditorStyles.toolbarButton, GUILayout.Width(60f)))
                        SaveCapturedFile(captureSettings, Mode.Screenshot, m_ScreenshotFilePath, "png");
                }
            }
            else
            {
                if (!runtime.CaptureVideo.IsRecording)
                {
                    using (new EditorGUI.DisabledScope(!connected || runtime.CaptureVideo.IsPulling))
                    {
                        if (GUILayout.Button("Record", EditorStyles.toolbarButton, GUILayout.Width(70f)))
                        {
                            if (runtime.CaptureVideo.StartRecording(m_SelectedDevice, videoSettings))
                                m_StatusMessage = "Recording video...";
                        }
                    }
                }
                else
                {
                    if (GUILayout.Button("Stop", EditorStyles.toolbarButton, GUILayout.Width(70f)))
                    {
                        m_StatusMessage = "Stopping and pulling video...";
                        runtime.CaptureVideo.StopRecording();
                    }
                }

                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(m_VideoFilePath) || !File.Exists(m_VideoFilePath)))
                {
                    if (GUILayout.Button("Save...", EditorStyles.toolbarButton, GUILayout.Width(60f)))
                        SaveCapturedFile(captureSettings, Mode.Video, m_VideoFilePath, "mp4");
                }

                m_ShowVideoOptions = GUILayout.Toggle(m_ShowVideoOptions, "Options", EditorStyles.toolbarButton, GUILayout.Width(65f));
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            if (captureSettings.Mode == Mode.Video && m_ShowVideoOptions)
            {
                DrawVideoOptions(videoSettings);
            }

            var previewRect = GUILayoutUtility.GetRect(10f, 10f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            EditorGUI.DrawRect(previewRect, new Color(0.12f, 0.12f, 0.12f, 1f));

            Texture previewTex = captureSettings.Mode == Mode.Screenshot
                ? (Texture)m_ScreenshotTexture
                : m_VideoPlayer?.Texture;

            if (previewTex != null)
            {
                GUI.DrawTexture(previewRect, previewTex, ScaleMode.ScaleToFit);
            }
            else
            {
                var hint = captureSettings.Mode == Mode.Screenshot
                    ? "Click Capture to take a screenshot from the selected device."
                    : (runtime.CaptureVideo.IsRecording
                        ? $"Recording... ({runtime.CaptureVideo.Elapsed:mm\\:ss})"
                        : "Click Record to capture a video from the selected device.");
                GUI.Label(previewRect, hint, EditorStyles.centeredGreyMiniLabel);
            }

            if (captureSettings.Mode == Mode.Video && m_VideoPlayer != null && m_VideoPlayer.IsPrepared)
            {
                GUILayout.BeginHorizontal(EditorStyles.toolbar);
                if (GUILayout.Button(m_VideoPlayer.IsPlaying ? "Pause" : "Play", EditorStyles.toolbarButton, GUILayout.Width(55f)))
                {
                    if (m_VideoPlayer.IsPlaying)
                        m_VideoPlayer.Pause();
                    else
                        m_VideoPlayer.Play();
                }

                float curTime = (float)m_VideoPlayer.TimeSeconds;
                float len = (float)Math.Max(0.01, m_VideoPlayer.LengthSeconds);
                float nextTime = GUILayout.HorizontalSlider(curTime, 0f, len);
                if (!Mathf.Approximately(nextTime, curTime))
                    m_VideoPlayer.TimeSeconds = nextTime;
                GUILayout.Label($"{curTime:F1}s / {len:F1}s", EditorStyles.miniLabel, GUILayout.Width(95f));
                GUILayout.EndHorizontal();
            }

            if (!string.IsNullOrEmpty(m_StatusMessage))
            {
                GUILayout.BeginHorizontal(EditorStyles.toolbar);
                GUILayout.Label(m_StatusMessage, EditorStyles.miniLabel);
                GUILayout.EndHorizontal();
            }
        }

        private static void DrawVideoOptions(AndroidLogcatUserSettings.VideoSettings s)
        {
            GUILayout.BeginVertical(EditorStyles.helpBox);
            GUILayout.BeginHorizontal();
            s.TimeLimitEnabled = EditorGUILayout.ToggleLeft("Time Limit (s)", s.TimeLimitEnabled, GUILayout.Width(130f));
            using (new EditorGUI.DisabledScope(!s.TimeLimitEnabled))
                s.TimeLimit = (uint)Math.Max(1, EditorGUILayout.IntField((int)s.TimeLimit));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            s.VideoSizeEnabled = EditorGUILayout.ToggleLeft("Resolution", s.VideoSizeEnabled, GUILayout.Width(130f));
            using (new EditorGUI.DisabledScope(!s.VideoSizeEnabled))
            {
                s.VideoSizeX = (uint)Math.Max(64, EditorGUILayout.IntField((int)s.VideoSizeX));
                GUILayout.Label("x", GUILayout.Width(14f));
                s.VideoSizeY = (uint)Math.Max(64, EditorGUILayout.IntField((int)s.VideoSizeY));
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            s.BitRateEnabled = EditorGUILayout.ToggleLeft("Bitrate (kbps)", s.BitRateEnabled, GUILayout.Width(130f));
            using (new EditorGUI.DisabledScope(!s.BitRateEnabled))
                s.BitRateK = (ulong)Math.Max(100, EditorGUILayout.LongField((long)s.BitRateK));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            s.DisplayIdEnabled = EditorGUILayout.ToggleLeft("Display ID", s.DisplayIdEnabled, GUILayout.Width(130f));
            using (new EditorGUI.DisabledScope(!s.DisplayIdEnabled))
                s.DisplayId = EditorGUILayout.TextField(s.DisplayId ?? string.Empty);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        private void SaveCapturedFile(AndroidLogcatUserSettings.ScreenCaptureSettings settings, Mode mode, string sourcePath, string ext)
        {
            var defaultDir = settings.GetLastSaveLocation(mode);
            var defaultName = mode == Mode.Screenshot ? "AndroidScreenshot" : "AndroidRecording";
            var target = EditorUtility.SaveFilePanel($"Save {mode}", defaultDir, defaultName, ext);
            if (string.IsNullOrEmpty(target))
                return;

            try
            {
                File.Copy(sourcePath, target, overwrite: true);
                settings.SetLastSaveLocation(mode, Path.GetDirectoryName(target));
                m_StatusMessage = $"Saved to {target}";
            }
            catch (Exception ex)
            {
                m_StatusMessage = $"Save failed: {ex.Message}";
            }
        }
    }
}
