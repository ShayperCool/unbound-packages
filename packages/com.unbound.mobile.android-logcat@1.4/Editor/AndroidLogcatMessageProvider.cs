// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Diagnostics;
using System.Text;

namespace Unity.Android.Logcat
{
    internal abstract class AndroidLogcatMessageProviderBase
    {
        protected AndroidBridge.ADB m_ADB;
        protected Priority m_Priority;
        protected int m_PackageID;
        protected string m_LogPrintFormat;
        protected IAndroidLogcatDevice m_Device;
        protected Action<string> m_LogCallbackAction;

        protected AndroidLogcatMessageProviderBase(
            AndroidBridge.ADB adb,
            Priority priority,
            int packageId,
            string logPrintFormat,
            IAndroidLogcatDevice device,
            Action<string> logCallbackAction)
        {
            m_ADB = adb;
            m_Priority = priority;
            m_PackageID = packageId;
            m_LogPrintFormat = logPrintFormat;
            m_Device = device;
            m_LogCallbackAction = logCallbackAction;
        }

        public abstract void Start();
        public abstract void Stop();
        public abstract void Kill();
        public abstract bool HasExited { get; }
    }

    internal class AndroidLogcatMessageProvider : AndroidLogcatMessageProviderBase
    {
        private Process m_Process;
        private readonly object m_Lock = new object();

        internal AndroidLogcatMessageProvider(
            AndroidBridge.ADB adb,
            Priority priority,
            int packageId,
            string logPrintFormat,
            IAndroidLogcatDevice device,
            Action<string> logCallbackAction)
            : base(adb, priority, packageId, logPrintFormat, device, logCallbackAction)
        {
        }

        public override bool HasExited
        {
            get
            {
                lock (m_Lock)
                {
                    if (m_Process == null)
                        return true;
                    try
                    {
                        return m_Process.HasExited;
                    }
                    catch (InvalidOperationException)
                    {
                        return true;
                    }
                }
            }
        }

        internal string BuildArguments()
        {
            var sb = new StringBuilder();
            if (m_Device != null && !string.IsNullOrEmpty(m_Device.Id))
                sb.Append("-s \"").Append(m_Device.Id).Append("\" ");

            sb.Append("logcat -v ").Append(string.IsNullOrEmpty(m_LogPrintFormat) ? "year" : m_LogPrintFormat);

            if (m_PackageID > 0)
                sb.Append(" --pid=").Append(m_PackageID);

            sb.Append(" *:").Append(PriorityToFilterChar(m_Priority));
            return sb.ToString();
        }

        private static char PriorityToFilterChar(Priority priority)
        {
            switch (priority)
            {
                case Priority.Verbose: return 'V';
                case Priority.Debug: return 'D';
                case Priority.Info: return 'I';
                case Priority.Warn: return 'W';
                case Priority.Error: return 'E';
                case Priority.Fatal: return 'F';
                default: return 'V';
            }
        }

        public override void Start()
        {
            lock (m_Lock)
            {
                if (m_Process != null)
                    KillUnlocked();

                var adbPath = m_ADB != null ? m_ADB.GetADBPath() : string.Empty;
                if (string.IsNullOrEmpty(adbPath))
                {
                    AndroidLogcatInternalLog.Log("Cannot start logcat message provider: ADB path is empty.");
                    return;
                }

                var args = BuildArguments();
                AndroidLogcatInternalLog.Log($"Starting logcat: {adbPath} {args}");
                m_Process = Shell.StartStreamingProcess(adbPath, args, OnOutputDataReceived, OnErrorDataReceived);
            }
        }

        public override void Stop()
        {
            Kill();
        }

        public override void Kill()
        {
            lock (m_Lock)
            {
                KillUnlocked();
            }
        }

        private void KillUnlocked()
        {
            if (m_Process == null)
                return;

            try
            {
                m_Process.OutputDataReceived -= OnOutputDataReceived;
                m_Process.ErrorDataReceived -= OnErrorDataReceived;
                if (!m_Process.HasExited)
                    m_Process.Kill();
            }
            catch (Exception ex)
            {
                AndroidLogcatInternalLog.Log($"Error stopping logcat process: {ex.Message}");
            }
            finally
            {
                m_Process.Dispose();
                m_Process = null;
            }
        }

        private void OnOutputDataReceived(object sender, DataReceivedEventArgs e)
        {
            if (e.Data != null)
                m_LogCallbackAction?.Invoke(e.Data);
        }

        private void OnErrorDataReceived(object sender, DataReceivedEventArgs e)
        {
            if (!string.IsNullOrEmpty(e.Data))
                AndroidLogcatInternalLog.Log($"adb logcat stderr: {e.Data}");
        }
    }
}
