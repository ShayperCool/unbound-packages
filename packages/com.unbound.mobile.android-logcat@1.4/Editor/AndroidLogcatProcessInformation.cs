// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;

namespace Unity.Android.Logcat
{
    [Serializable]
    internal class ProcessInformation
    {
        public string deviceId;
        public string name;
        public int processId;
        public bool exited;

        internal string DisplayName => exited
            ? $"{name} ({processId}) [Exited]"
            : $"{name} ({processId})";

        internal bool IsAlive() => !exited && processId != 0;

        internal void SetExited()
        {
            exited = true;
        }

        internal void Reset()
        {
            deviceId = string.Empty;
            name = string.Empty;
            processId = 0;
            exited = false;
        }

        public override string ToString()
        {
            return DisplayName;
        }
    }
}
