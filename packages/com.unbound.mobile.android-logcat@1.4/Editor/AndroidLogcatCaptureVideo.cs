// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatCaptureVideo
    {
        internal class RecordResult : IAndroidLogcatTaskResult
        {
            internal bool Success;
            internal string FilePath;
            internal string Error;
        }

        private const string kRemoteVideoPath = "/sdcard/unbound_logcat_recording.mp4";

        private readonly AndroidLogcatRuntimeBase m_Runtime;
        private readonly object m_ProcessLock = new object();

        private Process m_RecordingProcess;
        private IAndroidLogcatDevice m_RecordingDevice;
        private string m_LocalOutputPath = string.Empty;
        private DateTime m_RecordingStartUtc;
        private bool m_IsRecording;
        private bool m_IsPulling;

        internal event Action<RecordResult> VideoCaptured;

        internal bool IsRecording => m_IsRecording;
        internal bool IsPulling => m_IsPulling;
        internal TimeSpan Elapsed => m_IsRecording ? (DateTime.UtcNow - m_RecordingStartUtc) : TimeSpan.Zero;

        internal AndroidLogcatCaptureVideo(AndroidLogcatRuntimeBase runtime)
        {
            m_Runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
            m_Runtime.Closing += OnRuntimeClosing;
            m_Runtime.Update += OnRuntimeUpdate;
        }

        private void OnRuntimeUpdate()
        {
            if (!m_IsRecording)
                return;

            bool exitedNaturally = false;
            lock (m_ProcessLock)
            {
                if (m_RecordingProcess != null)
                {
                    try
                    {
                        exitedNaturally = m_RecordingProcess.HasExited;
                    }
                    catch (InvalidOperationException)
                    {
                        exitedNaturally = true;
                    }
                }
            }

            if (exitedNaturally)
            {
                StopRecording(synchronous: false);
            }
        }

        private void OnRuntimeClosing()
        {
            m_Runtime.Closing -= OnRuntimeClosing;
            m_Runtime.Update -= OnRuntimeUpdate;

            IAndroidLogcatDevice activeDevice;
            lock (m_ProcessLock)
            {
                activeDevice = m_RecordingDevice;
                m_IsRecording = false;
                m_IsPulling = false;
                m_RecordingDevice = null;

                if (m_RecordingProcess != null)
                {
                    try
                    {
                        if (!m_RecordingProcess.HasExited)
                            m_RecordingProcess.Kill();
                    }
                    catch (Exception ex)
                    {
                        AndroidLogcatInternalLog.Log($"Error terminating screenrecord process during shutdown: {ex.Message}");
                    }
                    finally
                    {
                        m_RecordingProcess.Dispose();
                        m_RecordingProcess = null;
                    }
                }
            }

            if (activeDevice != null && activeDevice.State == IAndroidLogcatDevice.DeviceState.Connected)
            {
                try
                {
                    var adb = AndroidBridge.ADB.GetInstance();
                    adb?.Run(
                        new[] { "-s", activeDevice.Id, "shell", "pkill", "-2", "screenrecord" },
                        "Failed to stop remote screenrecord during shutdown");
                }
                catch (Exception ex)
                {
                    AndroidLogcatInternalLog.Log($"Error stopping remote screenrecord during shutdown: {ex.Message}");
                }
            }
        }

        internal static string BuildScreenRecordArguments(string deviceId, AndroidLogcatUserSettings.VideoSettings settings, string remotePath)
        {
            var parts = new List<string> { "-s", $"\"{deviceId}\"", "shell", "screenrecord" };

            if (settings != null)
            {
                if (settings.TimeLimitEnabled && settings.TimeLimit > 0)
                {
                    parts.Add("--time-limit");
                    parts.Add(settings.TimeLimit.ToString(CultureInfo.InvariantCulture));
                }

                if (settings.VideoSizeEnabled && settings.VideoSizeX > 0 && settings.VideoSizeY > 0)
                {
                    parts.Add("--size");
                    parts.Add($"{settings.VideoSizeX}x{settings.VideoSizeY}");
                }

                if (settings.BitRateEnabled && settings.BitRateK > 0)
                {
                    parts.Add("--bit-rate");
                    parts.Add((settings.BitRateK * 1000UL).ToString(CultureInfo.InvariantCulture));
                }

                if (settings.DisplayIdEnabled && !string.IsNullOrWhiteSpace(settings.DisplayId))
                {
                    parts.Add("--display-id");
                    parts.Add(settings.DisplayId.Trim());
                }
            }

            parts.Add(remotePath);
            return string.Join(" ", parts);
        }

        internal bool StartRecording(IAndroidLogcatDevice device, AndroidLogcatUserSettings.VideoSettings settings)
        {
            if (m_IsRecording || m_IsPulling || device == null || device.State != IAndroidLogcatDevice.DeviceState.Connected)
                return false;

            var adb = AndroidBridge.ADB.GetInstance();
            var adbPath = adb != null ? adb.GetADBPath() : string.Empty;
            if (string.IsNullOrEmpty(adbPath))
            {
                AndroidLogcatInternalLog.Log("Cannot start screen recording: ADB path is unavailable.");
                return false;
            }

            m_LocalOutputPath = AndroidLogcatUtilities.GetTemporaryPath(device, "screenrecord", ".mp4");
            var args = BuildScreenRecordArguments(device.Id, settings, kRemoteVideoPath);

            lock (m_ProcessLock)
            {
                try
                {
                    m_RecordingDevice = device;
                    m_RecordingStartUtc = DateTime.UtcNow;
                    m_RecordingProcess = Shell.StartStreamingProcess(
                        adbPath,
                        args,
                        (_, e) => { if (!string.IsNullOrEmpty(e.Data)) AndroidLogcatInternalLog.Log($"screenrecord: {e.Data}"); },
                        (_, e) => { if (!string.IsNullOrEmpty(e.Data)) AndroidLogcatInternalLog.Log($"screenrecord stderr: {e.Data}"); });
                    m_IsRecording = true;
                    return true;
                }
                catch (Exception ex)
                {
                    AndroidLogcatInternalLog.Log($"Failed to start screenrecord: {ex.Message}");
                    m_RecordingProcess = null;
                    m_RecordingDevice = null;
                    m_IsRecording = false;
                    return false;
                }
            }
        }

        internal void StopRecording(bool synchronous = false)
        {
            if (!m_IsRecording)
                return;

            if (!m_Runtime.IsInitialized || !m_Runtime.Dispatcher.IsRunning)
            {
                OnRuntimeClosing();
                return;
            }

            m_IsRecording = false;
            m_IsPulling = true;

            var device = m_RecordingDevice;
            var outputPath = m_LocalOutputPath;

            m_Runtime.Dispatcher.Schedule(
                new AndroidLogcatTaskInput<IAndroidLogcatDevice, string> { data1 = device, data2 = outputPath },
                StopAndPullVideo,
                res =>
                {
                    m_IsPulling = false;
                    VideoCaptured?.Invoke(res as RecordResult);
                },
                synchronous);
        }

        private IAndroidLogcatTaskResult StopAndPullVideo(IAndroidLogcatTaskInput input)
        {
            var typed = (AndroidLogcatTaskInput<IAndroidLogcatDevice, string>)input;
            var device = typed.data1;
            var localPath = typed.data2;
            var adb = AndroidBridge.ADB.GetInstance();

            try
            {
                if (adb != null && device != null)
                {
                    // Send SIGINT to screenrecord on device so MP4 moov atom finalizes cleanly.
                    adb.Run(
                        new[] { "-s", device.Id, "shell", "pkill", "-2", "screenrecord" },
                        "Failed to signal screenrecord to stop");
                }

                lock (m_ProcessLock)
                {
                    if (m_RecordingProcess != null)
                    {
                        try
                        {
                            if (!m_RecordingProcess.WaitForExit(3000) && !m_RecordingProcess.HasExited)
                                m_RecordingProcess.Kill();
                        }
                        catch (Exception ex)
                        {
                            AndroidLogcatInternalLog.Log($"Error waiting for screenrecord exit: {ex.Message}");
                        }
                        finally
                        {
                            m_RecordingProcess.Dispose();
                            m_RecordingProcess = null;
                        }
                    }
                    m_RecordingDevice = null;
                }

                // Allow device filesystem to flush MP4 trailer before pulling.
                Thread.Sleep(500);

                if (adb == null || device == null)
                {
                    return new RecordResult
                    {
                        Success = false,
                        FilePath = localPath,
                        Error = "ADB or device unavailable."
                    };
                }

                var parentDir = Path.GetDirectoryName(localPath);
                if (!string.IsNullOrEmpty(parentDir) && !Directory.Exists(parentDir))
                    Directory.CreateDirectory(parentDir);

                if (File.Exists(localPath))
                    File.Delete(localPath);

                adb.Run(
                    new[] { "-s", device.Id, "pull", kRemoteVideoPath, localPath },
                    $"Failed to pull recorded video from '{device.Id}'");

                adb.Run(
                    new[] { "-s", device.Id, "shell", "rm", "-f", kRemoteVideoPath },
                    "Failed to remove temporary video recording from device");

                bool ok = File.Exists(localPath) && new FileInfo(localPath).Length > 0;
                return new RecordResult
                {
                    Success = ok,
                    FilePath = localPath,
                    Error = ok ? string.Empty : "Recorded video file is missing or empty."
                };
            }
            catch (Exception ex)
            {
                return new RecordResult
                {
                    Success = false,
                    FilePath = localPath,
                    Error = ex.Message
                };
            }
        }
    }
}
