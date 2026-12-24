// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;

namespace Unity.PerformanceTesting.Data
{
    [Serializable]
    internal class RunSettings
    {
        internal static RunSettings Instance;

        public int MeasurementCount = -1;
    }
}
