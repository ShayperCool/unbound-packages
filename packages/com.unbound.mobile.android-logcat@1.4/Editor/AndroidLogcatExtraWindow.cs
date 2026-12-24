// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;

namespace Unity.Android.Logcat
{
    internal enum ExtraWindow
    {
        Hidden = 0,
        Memory = 1,
        Input = 2
    }

    [Serializable]
    internal class ExtraWindowState
    {
        public ExtraWindow Type = ExtraWindow.Hidden;
        public float Height;
    }
}
