// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

namespace Unity.PerformanceTesting.Meters
{
    internal interface IStopWatch
    {
        double ElapsedMilliseconds { get; }
        long ElapsedTicks { get; }
        void Start();
        void Stop();
        void Reset();
        void Restart();
    }
}
