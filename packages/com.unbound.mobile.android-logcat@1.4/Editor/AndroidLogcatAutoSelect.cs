// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;

namespace Unity.Android.Logcat
{
    internal class AutoSelect
    {
        internal enum State
        {
            Idle = 0,
            InProgress = 1
        }

        internal const double kPollIntervalMs = 1000.0;
        internal const double kTimeoutMs = 5000.0;

        private State m_State = State.Idle;
        private string m_DeviceId = string.Empty;
        private string m_PackageName = string.Empty;
        private DateTime m_StartTime;
        private DateTime m_LastTickTime;

        internal string DeviceId => m_DeviceId;
        internal string PackageName => m_PackageName;

        internal State GetState() => m_State;

        internal void Start(string deviceId, string packageName)
        {
            m_DeviceId = deviceId ?? string.Empty;
            m_PackageName = packageName ?? string.Empty;
            m_StartTime = DateTime.UtcNow;
            m_LastTickTime = DateTime.MinValue;
            m_State = State.InProgress;
        }

        internal void Finish()
        {
            m_State = State.Idle;
            m_DeviceId = string.Empty;
            m_PackageName = string.Empty;
            m_StartTime = DateTime.MinValue;
            m_LastTickTime = DateTime.MinValue;
        }

        internal bool ShouldTick()
        {
            if (m_State != State.InProgress)
                return false;

            var now = DateTime.UtcNow;
            if (m_LastTickTime == DateTime.MinValue || (now - m_LastTickTime).TotalMilliseconds >= kPollIntervalMs)
            {
                m_LastTickTime = now;
                return true;
            }

            return false;
        }

        internal double CheckTimeout()
        {
            if (m_State != State.InProgress)
                return -1.0;

            var elapsed = (DateTime.UtcNow - m_StartTime).TotalMilliseconds;
            if (elapsed >= kTimeoutMs)
            {
                Finish();
                return elapsed;
            }

            return -1.0;
        }
    }
}
