// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections;
using System.Diagnostics;
using Unity.PerformanceTesting.Data;
using Unity.PerformanceTesting.Exceptions;
using Unity.PerformanceTesting.Statistics;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Unity.PerformanceTesting.Measurements
{
    public class FramesMeasurement
    {
        private const int DynamicMinCount = 7;
        private const int DynamicMaxCount = 1000;
        private const double DefaultMaxRelativeError = 0.02;

        private SampleGroup m_SampleGroup = new SampleGroup("FrameTime", SampleUnit.Millisecond, false);
        private SampleGroup[] m_ProfilerSampleGroups;
        private int m_WarmupCount = -1;
        private int m_MeasurementCount = -1;
        private bool m_RecordFrametime = true;
        private bool m_DynamicMeasurementCount;
        private double m_MaxRelativeError = DefaultMaxRelativeError;
        private ConfidenceLevel m_ConfidenceLevel = ConfidenceLevel.L99;
        private OutlierMode m_OutlierMode = OutlierMode.Remove;

        public FramesMeasurement()
        {
        }

        public FramesMeasurement SampleGroup(string name)
        {
            m_SampleGroup = new SampleGroup(name, SampleUnit.Millisecond, false);
            return this;
        }

        public FramesMeasurement SampleGroup(SampleGroup sampleGroup)
        {
            m_SampleGroup = sampleGroup ?? throw new PerformanceTestException("SampleGroup cannot be null.");
            return this;
        }

        public FramesMeasurement WarmupCount(int count)
        {
            m_WarmupCount = count;
            return this;
        }

        public FramesMeasurement MeasurementCount(int count)
        {
            m_MeasurementCount = count;
            return this;
        }

        public FramesMeasurement DontRecordFrametime()
        {
            m_RecordFrametime = false;
            return this;
        }

        public FramesMeasurement DynamicMeasurementCount(OutlierMode outlierMode = OutlierMode.Remove)
        {
            return DynamicMeasurementCount(DefaultMaxRelativeError, ConfidenceLevel.L99, outlierMode);
        }

        public FramesMeasurement DynamicMeasurementCount(
            double maxRelativeError,
            ConfidenceLevel confidenceLevel = ConfidenceLevel.L99,
            OutlierMode outlierMode = OutlierMode.Remove)
        {
            m_DynamicMeasurementCount = true;
            m_MaxRelativeError = maxRelativeError;
            m_ConfidenceLevel = confidenceLevel;
            m_OutlierMode = outlierMode;
            return this;
        }

        public FramesMeasurement ProfilerMarkers(params string[] profilerMarkerNames)
        {
            if (profilerMarkerNames == null || profilerMarkerNames.Length == 0)
                return this;

            m_ProfilerSampleGroups = new SampleGroup[profilerMarkerNames.Length];
            for (int i = 0; i < profilerMarkerNames.Length; i++)
                m_ProfilerSampleGroups[i] = new SampleGroup(profilerMarkerNames[i], SampleUnit.Nanosecond, false);

            return this;
        }

        public FramesMeasurement ProfilerMarkers(params SampleGroup[] sampleGroups)
        {
            if (sampleGroups == null || sampleGroups.Length == 0)
                return this;

            m_ProfilerSampleGroups = sampleGroups;
            return this;
        }

        public IEnumerator Run()
        {
            bool useDynamic = m_DynamicMeasurementCount;
            int measurementCount = m_MeasurementCount;
            int warmupCount = m_WarmupCount;

            if (useDynamic && (measurementCount > 0 || !m_RecordFrametime))
            {
                Debug.LogWarning("DynamicMeasurementCount will be ignored because MeasurementCount or DontRecordFrametime is also specified.");
                useDynamic = false;
            }

            bool hasSettingsOverride = false;
            if (RunSettings.Instance != null && RunSettings.Instance.MeasurementCount >= 0)
            {
                hasSettingsOverride = true;
                measurementCount = RunSettings.Instance.MeasurementCount;
                warmupCount = measurementCount > 0 ? measurementCount : 0;
                useDynamic = false;
            }

            if (hasSettingsOverride && measurementCount == 0)
                yield break;

            if (!hasSettingsOverride && warmupCount >= 0 && measurementCount <= 0 && !useDynamic)
            {
                Debug.LogError("Provide execution count or remove warmup count when calling Measure.Frames().");
                yield break;
            }

            int desiredFrameCount = measurementCount;

            if (warmupCount > 0)
            {
                for (int i = 0; i < warmupCount; i++)
                    yield return null;
            }
            else if (measurementCount <= 0 && !useDynamic)
            {
                // Auto-probe frame duration across 1, 4, 16, 64 frames until >= 80 ms.
                double probeElapsedMs = 0.0;
                int probeFrames = 0;
                int batch = 1;
                while (probeElapsedMs < 80.0 && batch <= 64)
                {
                    long t0 = Stopwatch.GetTimestamp();
                    for (int i = 0; i < batch; i++)
                        yield return null;
                    long t1 = Stopwatch.GetTimestamp();

                    double batchMs = (t1 - t0) * (1000.0 / Stopwatch.Frequency);
                    probeElapsedMs += batchMs;
                    probeFrames += batch;

                    if (batch == 1 && batchMs > 40.0)
                        break;

                    batch *= 4;
                }

                if (probeFrames == 1 && probeElapsedMs > 40.0)
                {
                    desiredFrameCount = DynamicMinCount;
                }
                else if (probeElapsedMs > 0.0)
                {
                    int estimated = (int)(500.0 * probeFrames / probeElapsedMs);
                    desiredFrameCount = Math.Min(120, Math.Max(DynamicMinCount, estimated));
                }
                else
                {
                    desiredFrameCount = 120;
                }
            }

            SampleGroup activeGroup = null;
            if (m_RecordFrametime)
            {
                activeGroup = PerformanceTest.GetSampleGroup(m_SampleGroup.Name);
                if (activeGroup == null)
                {
                    PerformanceTest.AddSampleGroup(m_SampleGroup);
                    activeGroup = m_SampleGroup;
                }

                if (!useDynamic && desiredFrameCount > 0 && activeGroup.Samples.Capacity < activeGroup.Samples.Count + desiredFrameCount)
                    activeGroup.Samples.Capacity = activeGroup.Samples.Count + desiredFrameCount;
            }

            using (Measure.ProfilerMarkers(m_ProfilerSampleGroups))
            {
                if (useDynamic)
                {
                    while (!MeasurementsStatistics.SampleCountFulfillsRequirements(
                        activeGroup.Samples,
                        DynamicMinCount,
                        DynamicMaxCount,
                        m_MaxRelativeError,
                        m_ConfidenceLevel,
                        m_OutlierMode))
                    {
                        using (Measure.Scope(activeGroup))
                        {
                            yield return null;
                        }
                    }
                }
                else
                {
                    for (int i = 0; i < desiredFrameCount; i++)
                    {
                        if (m_RecordFrametime)
                        {
                            using (Measure.Scope(activeGroup))
                            {
                                yield return null;
                            }
                        }
                        else
                        {
                            yield return null;
                        }
                    }
                }
            }

            if (!Application.isBatchMode && Application.isPlaying)
                yield return new WaitForEndOfFrame();
        }

        public ScopedFrameTimeMeasurement Scope(string name = "Time")
        {
            return new ScopedFrameTimeMeasurement(name);
        }

        public ScopedFrameTimeMeasurement Scope(SampleGroup sampleGroup)
        {
            return new ScopedFrameTimeMeasurement(sampleGroup);
        }

        public struct ScopedFrameTimeMeasurement : IDisposable
        {
            private readonly GameObject m_RecorderObject;
            private readonly int m_TrackingId;

            public ScopedFrameTimeMeasurement(string name)
                : this(new SampleGroup(name, SampleUnit.Millisecond, false))
            {
            }

            public ScopedFrameTimeMeasurement(SampleGroup sampleGroup)
            {
                if (sampleGroup == null)
                    throw new PerformanceTestException("SampleGroup cannot be null.");

                var active = PerformanceTest.GetSampleGroup(sampleGroup.Name);
                if (active == null)
                {
                    PerformanceTest.AddSampleGroup(sampleGroup);
                    active = sampleGroup;
                }

                m_RecorderObject = new GameObject("Recorder");
                if (Application.isPlaying)
                    Object.DontDestroyOnLoad(m_RecorderObject);

                var component = m_RecorderObject.AddComponent<FrameTimeMeasurement>();
                component.SampleGroup = active;
                m_TrackingId = PerformanceTest.RegisterRecorderObject(PerformanceTest.TrackedKind.FrameTimeScope, m_RecorderObject);
            }

            public void Dispose()
            {
                if (!PerformanceTest.UnregisterTracked(m_TrackingId))
                    return;

                if (m_RecorderObject != null)
                    Object.DestroyImmediate(m_RecorderObject);
            }
        }
    }
}
