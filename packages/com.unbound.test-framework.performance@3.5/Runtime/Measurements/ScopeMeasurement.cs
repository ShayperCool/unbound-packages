// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Diagnostics;
using Unity.PerformanceTesting.Exceptions;
using Unity.PerformanceTesting.Runtime;

namespace Unity.PerformanceTesting.Measurements
{
    public struct ScopeMeasurement : IDisposable
    {
        private static readonly double s_TicksToMilliseconds = 1000.0 / Stopwatch.Frequency;

        private readonly SampleGroup m_SampleGroup;
        private readonly long m_StartTimestamp;
        private readonly int m_TrackingId;

        public ScopeMeasurement(string name)
        {
            if (string.IsNullOrEmpty(name))
                throw new PerformanceTestException("SampleGroup name cannot be null or empty.");

            var existing = PerformanceTest.GetSampleGroup(name);
            if (existing == null)
            {
                existing = new SampleGroup(name);
                PerformanceTest.AddSampleGroup(existing);
            }

            m_SampleGroup = existing;
            m_StartTimestamp = Stopwatch.GetTimestamp();
            m_TrackingId = PerformanceTest.RegisterScope(m_SampleGroup, m_StartTimestamp);
        }

        public ScopeMeasurement(SampleGroup sampleGroup)
        {
            if (sampleGroup == null)
                throw new PerformanceTestException("SampleGroup cannot be null.");

            var existing = PerformanceTest.GetSampleGroup(sampleGroup.Name);
            if (existing == null)
            {
                PerformanceTest.AddSampleGroup(sampleGroup);
                existing = sampleGroup;
            }

            m_SampleGroup = existing;
            m_StartTimestamp = Stopwatch.GetTimestamp();
            m_TrackingId = PerformanceTest.RegisterScope(m_SampleGroup, m_StartTimestamp);
        }

        public void Dispose()
        {
            long endTimestamp = Stopwatch.GetTimestamp();
            if (!PerformanceTest.UnregisterTracked(m_TrackingId))
                return;

            if (m_SampleGroup == null)
                return;

            double elapsedMs = (endTimestamp - m_StartTimestamp) * s_TicksToMilliseconds;
            double converted = Utils.ConvertSample(SampleUnit.Millisecond, m_SampleGroup.Unit, elapsedMs);
            Measure.Custom(m_SampleGroup, converted);
        }
    }
}
