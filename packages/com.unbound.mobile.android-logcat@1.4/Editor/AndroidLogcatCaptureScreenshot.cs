// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.IO;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatCaptureScreenshot
    {
        internal class CaptureResult : IAndroidLogcatTaskResult
        {
            internal bool Success;
            internal string FilePath;
            internal byte[] PngBytes;
            internal string Error;
        }

        private const string kRemoteScreenshotPath = "/sdcard/unbound_logcat_screenshot.png";

        private readonly AndroidLogcatRuntimeBase m_Runtime;
        private bool m_CaptureInProgress;

        internal event Action<CaptureResult> ScreenshotCaptured;

        internal bool CaptureInProgress => m_CaptureInProgress;

        internal AndroidLogcatCaptureScreenshot(AndroidLogcatRuntimeBase runtime)
        {
            m_Runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
        }

        internal void CaptureAsync(IAndroidLogcatDevice device, bool synchronous = false)
        {
            if (m_CaptureInProgress || device == null || device.State != IAndroidLogcatDevice.DeviceState.Connected)
                return;

            if (!m_Runtime.IsInitialized || !m_Runtime.Dispatcher.IsRunning)
                return;

            m_CaptureInProgress = true;
            var localPath = AndroidLogcatUtilities.GetTemporaryPath(device, "screenshot", ".png");

            m_Runtime.Dispatcher.Schedule(
                new AndroidLogcatTaskInput<IAndroidLogcatDevice, string> { data1 = device, data2 = localPath },
                ExecuteCapture,
                res =>
                {
                    m_CaptureInProgress = false;
                    ScreenshotCaptured?.Invoke(res as CaptureResult);
                },
                synchronous);
        }

        private IAndroidLogcatTaskResult ExecuteCapture(IAndroidLogcatTaskInput input)
        {
            var typed = (AndroidLogcatTaskInput<IAndroidLogcatDevice, string>)input;
            var device = typed.data1;
            var localPath = typed.data2;
            var adb = AndroidBridge.ADB.GetInstance();
            if (adb == null || device == null)
            {
                return new CaptureResult
                {
                    Success = false,
                    Error = "ADB or device is unavailable."
                };
            }

            try
            {
                var parentDir = Path.GetDirectoryName(localPath);
                if (!string.IsNullOrEmpty(parentDir) && !Directory.Exists(parentDir))
                    Directory.CreateDirectory(parentDir);

                if (File.Exists(localPath))
                    File.Delete(localPath);

                adb.Run(
                    new[] { "-s", device.Id, "shell", "screencap", "-p", kRemoteScreenshotPath },
                    $"Failed to capture screenshot on '{device.Id}'");

                adb.Run(
                    new[] { "-s", device.Id, "pull", kRemoteScreenshotPath, localPath },
                    $"Failed to pull screenshot from '{device.Id}'");

                adb.Run(
                    new[] { "-s", device.Id, "shell", "rm", "-f", kRemoteScreenshotPath },
                    "Failed to remove temporary device screenshot");

                if (!File.Exists(localPath))
                {
                    return new CaptureResult
                    {
                        Success = false,
                        FilePath = localPath,
                        Error = "Screenshot file was not produced by device."
                    };
                }

                var bytes = File.ReadAllBytes(localPath);
                return new CaptureResult
                {
                    Success = bytes.Length > 0,
                    FilePath = localPath,
                    PngBytes = bytes,
                    Error = bytes.Length > 0 ? string.Empty : "Captured screenshot file is empty."
                };
            }
            catch (Exception ex)
            {
                return new CaptureResult
                {
                    Success = false,
                    FilePath = localPath,
                    Error = ex.Message
                };
            }
        }

        internal static Texture2D LoadTexture(byte[] pngBytes, Texture2D existingTexture = null)
        {
            if (pngBytes == null || pngBytes.Length == 0)
                return null;

            var tex = existingTexture != null ? existingTexture : new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            if (!tex.LoadImage(pngBytes))
            {
                if (existingTexture == null)
                    UnityEngine.Object.DestroyImmediate(tex);
                return null;
            }

            return tex;
        }
    }
}
