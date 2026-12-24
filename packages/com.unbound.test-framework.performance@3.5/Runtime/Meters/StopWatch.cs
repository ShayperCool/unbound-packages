// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System.Diagnostics;

namespace Unity.PerformanceTesting.Meters
{
    internal sealed class StopWatch : IStopWatch
    {
        private readonly Stopwatch m_Stopwatch = new Stopwatch();

        public double ElapsedMilliseconds => m_Stopwatch.Elapsed.TotalMilliseconds;
        public long ElapsedTicks => m_Stopwatch.ElapsedTicks;

        public void Start() => m_Stopwatch.Start();
        public void Stop() => m_Stopwatch.Stop();
        public void Reset() => m_Stopwatch.Reset();
        public void Restart() => m_Stopwatch.Restart();
    }
}
