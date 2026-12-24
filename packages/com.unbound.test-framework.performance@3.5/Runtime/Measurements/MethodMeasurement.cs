// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Diagnostics;
using Unity.PerformanceTesting.Data;
using Unity.PerformanceTesting.Exceptions;
using Unity.PerformanceTesting.Runtime;
using Unity.PerformanceTesting.Statistics;
using Unity.Profiling;
using Debug = UnityEngine.Debug;

namespace Unity.PerformanceTesting.Measurements
{
    public class MethodMeasurement
    {
        private const int DynamicMinCount = 9;
        private const int DynamicMaxCount = 1000;
        private const int AutoProbeMeasurements = 9;
        private const double AutoProbeTargetMs = 100.0;
        private const int AutoProbeMaxIterations = 10000;
        private const double DefaultMaxRelativeError = 0.02;

        private const ProfilerRecorderOptions GcRecorderOptions =
            ProfilerRecorderOptions.WrapAroundWhenCapacityReached
            | ProfilerRecorderOptions.SumAllSamplesInFrame
            | ProfilerRecorderOptions.CollectOnlyOnCurrentThread;

        private static readonly double s_TicksToMilliseconds = 1000.0 / Stopwatch.Frequency;

        private readonly Action m_Action;
        private Action m_SetUp;
        private Action m_CleanUp;
        private SampleGroup m_SampleGroup = new SampleGroup("Time", SampleUnit.Millisecond, false);
        private SampleGroup m_GcSampleGroup = new SampleGroup("Time.GC()", SampleUnit.Undefined, false);
        private SampleGroup[] m_ProfilerSampleGroups;
        private int m_WarmupCount;
        private int m_MeasurementCount;
        private int m_IterationsPerMeasurement = 1;
        private bool m_MeasureGc;
        private bool m_DynamicMeasurementCount;
        private double m_MaxRelativeError = DefaultMaxRelativeError;
        private ConfidenceLevel m_ConfidenceLevel = ConfidenceLevel.L99;
        private OutlierMode m_OutlierMode = OutlierMode.Remove;

        public MethodMeasurement(Action action)
        {
            m_Action = action ?? throw new PerformanceTestException("Action to measure cannot be null.");
        }

        public MethodMeasurement SampleGroup(string name)
        {
            m_SampleGroup = new SampleGroup(name, SampleUnit.Millisecond, false);
            m_GcSampleGroup.Name = m_SampleGroup.Name + ".GC()";
            return this;
        }

        public MethodMeasurement SampleGroup(SampleGroup sampleGroup)
        {
            m_SampleGroup = sampleGroup ?? throw new PerformanceTestException("SampleGroup cannot be null.");
            m_GcSampleGroup.Name = m_SampleGroup.Name + ".GC()";
            return this;
        }

        public MethodMeasurement WarmupCount(int count)
        {
            m_WarmupCount = count;
            return this;
        }

        public MethodMeasurement MeasurementCount(int count)
        {
            m_MeasurementCount = count;
            return this;
        }

        public MethodMeasurement IterationsPerMeasurement(int count)
        {
            m_IterationsPerMeasurement = count;
            return this;
        }

        public MethodMeasurement DynamicMeasurementCount(OutlierMode outlierMode = OutlierMode.Remove)
        {
            return DynamicMeasurementCount(DefaultMaxRelativeError, ConfidenceLevel.L99, outlierMode);
        }

        public MethodMeasurement DynamicMeasurementCount(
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

        public MethodMeasurement GC()
        {
            m_MeasureGc = true;
            return this;
        }

        public MethodMeasurement SetUp(Action action)
        {
            m_SetUp = action;
            return this;
        }

        public MethodMeasurement CleanUp(Action action)
        {
            m_CleanUp = action;
            return this;
        }

        public MethodMeasurement ProfilerMarkers(params string[] profilerMarkerNames)
        {
            if (profilerMarkerNames == null || profilerMarkerNames.Length == 0)
                return this;

            m_ProfilerSampleGroups = new SampleGroup[profilerMarkerNames.Length];
            for (int i = 0; i < profilerMarkerNames.Length; i++)
                m_ProfilerSampleGroups[i] = new SampleGroup(profilerMarkerNames[i], SampleUnit.Nanosecond, false);

            return this;
        }

        public MethodMeasurement ProfilerMarkers(params SampleGroup[] sampleGroups)
        {
            if (sampleGroups == null || sampleGroups.Length == 0)
                return this;

            m_ProfilerSampleGroups = sampleGroups;
            return this;
        }

        public void Run()
        {
            bool useDynamic = m_DynamicMeasurementCount;
            int measurementCount = m_MeasurementCount;
            int warmupCount = m_WarmupCount;
            int iterations = Math.Max(1, m_IterationsPerMeasurement);

            if (useDynamic && measurementCount > 0)
            {
                Debug.LogWarning("DynamicMeasurementCount will be ignored because MeasurementCount is also specified.");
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
                return;

            bool isAutoProbe = !hasSettingsOverride && measurementCount <= 0 && !useDynamic;
            if (isAutoProbe && warmupCount > 0)
            {
                throw new PerformanceTestException(
                    "Please provide MeasurementCount or remove WarmupCount. WarmupCount is not supported in auto-probing mode.");
            }

            // Ensure PerformanceTest.Active exists and pre-register sample groups before timing.
            var activeTimeGroup = PerformanceTest.GetSampleGroup(m_SampleGroup.Name);
            if (activeTimeGroup == null)
            {
                PerformanceTest.AddSampleGroup(m_SampleGroup);
                activeTimeGroup = m_SampleGroup;
            }

            SampleGroup activeGcGroup = null;
            ProfilerRecorder gcRecorder = default;
            if (m_MeasureGc)
            {
                activeGcGroup = PerformanceTest.GetSampleGroup(m_GcSampleGroup.Name);
                if (activeGcGroup == null)
                {
                    PerformanceTest.AddSampleGroup(m_GcSampleGroup);
                    activeGcGroup = m_GcSampleGroup;
                }

                gcRecorder = new ProfilerRecorder(ProfilerCategory.Memory, "GC.Alloc", 1, GcRecorderOptions);
            }

            ProfilerMarkerMeasurement markerMeasurement = m_ProfilerSampleGroups != null && m_ProfilerSampleGroups.Length > 0
                ? new ProfilerMarkerMeasurement(m_ProfilerSampleGroups)
                : null;

            try
            {
                if (isAutoProbe)
                {
                    RunAutoProbe(activeTimeGroup, activeGcGroup, ref gcRecorder, markerMeasurement);
                }
                else if (useDynamic)
                {
                    RunWarmup(warmupCount, iterations);
                    while (!MeasurementsStatistics.SampleCountFulfillsRequirements(
                        activeTimeGroup.Samples,
                        DynamicMinCount,
                        DynamicMaxCount,
                        m_MaxRelativeError,
                        m_ConfidenceLevel,
                        m_OutlierMode))
                    {
                        ExecuteSingleMeasurement(
                            iterations,
                            divideTimeByIterations: false,
                            activeTimeGroup,
                            activeGcGroup,
                            ref gcRecorder,
                            markerMeasurement);
                    }
                }
                else
                {
                    if (activeTimeGroup.Samples.Capacity < activeTimeGroup.Samples.Count + measurementCount)
                        activeTimeGroup.Samples.Capacity = activeTimeGroup.Samples.Count + measurementCount;

                    if (activeGcGroup != null && activeGcGroup.Samples.Capacity < activeGcGroup.Samples.Count + measurementCount)
                        activeGcGroup.Samples.Capacity = activeGcGroup.Samples.Count + measurementCount;

                    RunWarmup(warmupCount, iterations);
                    for (int m = 0; m < measurementCount; m++)
                    {
                        ExecuteSingleMeasurement(
                            iterations,
                            divideTimeByIterations: false,
                            activeTimeGroup,
                            activeGcGroup,
                            ref gcRecorder,
                            markerMeasurement);
                    }
                }

                markerMeasurement?.StopAndRecord();
            }
            finally
            {
                markerMeasurement?.Dispose();
                if (m_MeasureGc && gcRecorder.Valid)
                    gcRecorder.Dispose();
            }
        }

        private void RunWarmup(int warmupCount, int iterations)
        {
            if (warmupCount <= 0)
                return;

            bool hasHooks = m_SetUp != null || m_CleanUp != null;
            for (int w = 0; w < warmupCount; w++)
            {
                if (!hasHooks)
                {
                    for (int i = 0; i < iterations; i++)
                        m_Action();
                }
                else
                {
                    for (int i = 0; i < iterations; i++)
                    {
                        m_SetUp?.Invoke();
                        m_Action();
                        m_CleanUp?.Invoke();
                    }
                }
            }
        }

        private void RunAutoProbe(
            SampleGroup activeTimeGroup,
            SampleGroup activeGcGroup,
            ref ProfilerRecorder gcRecorder,
            ProfilerMarkerMeasurement markerMeasurement)
        {
            int probeIterations = 1;
            int lastProbeIterations = 1;
            double elapsedMs = 0.0;

            while (probeIterations <= AutoProbeMaxIterations)
            {
                lastProbeIterations = probeIterations;
                elapsedMs = MeasureElapsedMillisecondsOnly(probeIterations);
                if (elapsedMs >= AutoProbeTargetMs)
                    break;
                probeIterations *= 4;
            }

            int clampedIterations;
            if (lastProbeIterations == 1 && elapsedMs >= AutoProbeTargetMs)
            {
                RunWarmup(2, 1);
                clampedIterations = 1;
            }
            else
            {
                int estimated = elapsedMs > 0.0
                    ? (int)(AutoProbeTargetMs * lastProbeIterations / elapsedMs)
                    : AutoProbeMaxIterations;
                clampedIterations = Math.Max(1, Math.Min(AutoProbeMaxIterations, estimated));
            }

            if (activeTimeGroup.Samples.Capacity < activeTimeGroup.Samples.Count + AutoProbeMeasurements)
                activeTimeGroup.Samples.Capacity = activeTimeGroup.Samples.Count + AutoProbeMeasurements;
            if (activeGcGroup != null && activeGcGroup.Samples.Capacity < activeGcGroup.Samples.Count + AutoProbeMeasurements)
                activeGcGroup.Samples.Capacity = activeGcGroup.Samples.Count + AutoProbeMeasurements;

            for (int m = 0; m < AutoProbeMeasurements; m++)
            {
                ExecuteSingleMeasurement(
                    clampedIterations,
                    divideTimeByIterations: true,
                    activeTimeGroup,
                    activeGcGroup,
                    ref gcRecorder,
                    markerMeasurement);
            }
        }

        private double MeasureElapsedMillisecondsOnly(int iterations)
        {
            if (m_SetUp == null && m_CleanUp == null)
            {
                long t0 = Stopwatch.GetTimestamp();
                for (int i = 0; i < iterations; i++)
                    m_Action();
                long t1 = Stopwatch.GetTimestamp();
                return (t1 - t0) * s_TicksToMilliseconds;
            }

            long totalTicks = 0;
            for (int i = 0; i < iterations; i++)
            {
                m_SetUp?.Invoke();
                long t0 = Stopwatch.GetTimestamp();
                m_Action();
                long t1 = Stopwatch.GetTimestamp();
                totalTicks += (t1 - t0);
                m_CleanUp?.Invoke();
            }

            return totalTicks * s_TicksToMilliseconds;
        }

        private void ExecuteSingleMeasurement(
            int iterations,
            bool divideTimeByIterations,
            SampleGroup activeTimeGroup,
            SampleGroup activeGcGroup,
            ref ProfilerRecorder gcRecorder,
            ProfilerMarkerMeasurement markerMeasurement)
        {
            double elapsedMs;
            long totalGcCalls = 0;
            bool trackGc = m_MeasureGc && gcRecorder.Valid;

            if (m_SetUp == null && m_CleanUp == null)
            {
                if (trackGc)
                {
                    gcRecorder.Reset();
                    gcRecorder.Start();
                }

                markerMeasurement?.Resume();
                long t0 = Stopwatch.GetTimestamp();
                for (int i = 0; i < iterations; i++)
                    m_Action();
                long t1 = Stopwatch.GetTimestamp();
                markerMeasurement?.Pause();

                if (trackGc)
                {
                    gcRecorder.Stop();
                    totalGcCalls = ReadGcAllocCount(ref gcRecorder);
                }

                elapsedMs = (t1 - t0) * s_TicksToMilliseconds;
            }
            else
            {
                long totalTicks = 0;
                for (int i = 0; i < iterations; i++)
                {
                    m_SetUp?.Invoke();

                    if (trackGc)
                    {
                        gcRecorder.Reset();
                        gcRecorder.Start();
                    }

                    markerMeasurement?.Resume();
                    long t0 = Stopwatch.GetTimestamp();
                    m_Action();
                    long t1 = Stopwatch.GetTimestamp();
                    markerMeasurement?.Pause();

                    if (trackGc)
                    {
                        gcRecorder.Stop();
                        totalGcCalls += ReadGcAllocCount(ref gcRecorder);
                    }

                    totalTicks += (t1 - t0);
                    m_CleanUp?.Invoke();
                }

                elapsedMs = totalTicks * s_TicksToMilliseconds;
            }

            double finalMs = divideTimeByIterations ? elapsedMs / iterations : elapsedMs;
            double converted = Utils.ConvertSample(SampleUnit.Millisecond, activeTimeGroup.Unit, finalMs);
            activeTimeGroup.Samples.Add(converted);

            if (activeGcGroup != null)
                activeGcGroup.Samples.Add((double)totalGcCalls / iterations);
        }

        private static long ReadGcAllocCount(ref ProfilerRecorder recorder)
        {
            int count = recorder.Count;
            if (count > 0)
            {
                long calls = 0;
                for (int i = 0; i < count; i++)
                    calls += recorder.GetSample(i).Count;
                return calls;
            }

            return 0;
        }
    }
}
