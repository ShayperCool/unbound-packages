// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Unity.PerformanceTesting.Exceptions;
using Unity.PerformanceTesting.Measurements;
using Unity.PerformanceTesting.Runtime;
using Unity.PerformanceTesting.Statistics;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Unity.PerformanceTesting
{
    [Serializable]
    public class PerformanceTest
    {
        private const string SparklineChars = "\u2581\u2582\u2583\u2584\u2585\u2586\u2587\u2588";

        internal enum TrackedKind
        {
            Scope = 0,
            FrameTimeScope = 1,
            ProfilerMarkers = 2
        }

        internal struct TrackedMeasurement
        {
            public int Id;
            public TrackedKind Kind;
            public SampleGroup SampleGroup;
            public long StartTimestamp;
            public GameObject RecorderObject;
        }

        public string Name;
        public string ClassName;
        public string MethodName;
        public string Version;
        public List<string> Categories = new List<string>();
        public List<SampleGroup> SampleGroups = new List<SampleGroup>();

        [NonSerialized]
        public double Threshold = -1.0;

        public static PerformanceTest Active { get; set; }

        public static event Action OnTestEnded;

        private static readonly List<TrackedMeasurement> s_TrackedMeasurements = new List<TrackedMeasurement>(16);
        private static int s_NextTrackingId = 1;
        private static double[] s_SortBuffer = new double[128];
        private static int[] s_HistogramBuckets = new int[10];
        internal static GameObject ActiveHelperObject;

        public PerformanceTest()
        {
            Active = this;
        }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticStateForFastEnterPlayMode()
        {
            s_TrackedMeasurements.Clear();
            s_NextTrackingId = 1;
            OnTestEnded = null;
            s_SortBuffer = new double[128];
            s_HistogramBuckets = new int[10];
            if (Active == null)
                ActiveHelperObject = null;
            PlayerCallbacks.Saved = false;
            Data.RunSettings.Instance = null;
            MeasurementsStatistics.ResetStaticState();
        }
#endif

        public static SampleGroup GetSampleGroup(string name)
        {
            var active = Active;
            if (active == null)
                throw new PerformanceTestException("No active performance test. Add [Performance] attribute to the test method.");

            var groups = active.SampleGroups;
            if (groups == null)
                return null;

            int count = groups.Count;
            for (int i = 0; i < count; i++)
            {
                var group = groups[i];
                if (group != null && string.Equals(group.Name, name, StringComparison.Ordinal))
                    return group;
            }

            return null;
        }

        public static void AddSampleGroup(SampleGroup sampleGroup)
        {
            var active = Active;
            if (active == null)
                throw new PerformanceTestException("No active performance test. Add [Performance] attribute to the test method.");

            if (active.SampleGroups == null)
                active.SampleGroups = new List<SampleGroup>();

            active.SampleGroups.Add(sampleGroup);
        }

        internal static int RegisterScope(SampleGroup sampleGroup, long startTimestamp)
        {
            int id = s_NextTrackingId++;
            s_TrackedMeasurements.Add(new TrackedMeasurement
            {
                Id = id,
                Kind = TrackedKind.Scope,
                SampleGroup = sampleGroup,
                StartTimestamp = startTimestamp
            });
            return id;
        }

        internal static int RegisterRecorderObject(TrackedKind kind, GameObject recorderObject)
        {
            int id = s_NextTrackingId++;
            s_TrackedMeasurements.Add(new TrackedMeasurement
            {
                Id = id,
                Kind = kind,
                RecorderObject = recorderObject
            });
            return id;
        }

        internal static bool UnregisterTracked(int id)
        {
            if (id <= 0)
                return false;

            // Search backwards because scopes are almost always LIFO.
            for (int i = s_TrackedMeasurements.Count - 1; i >= 0; i--)
            {
                if (s_TrackedMeasurements[i].Id == id)
                {
                    s_TrackedMeasurements.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        internal static void DisposeAllTracked()
        {
            while (s_TrackedMeasurements.Count > 0)
            {
                var entry = s_TrackedMeasurements[0];
                s_TrackedMeasurements.RemoveAt(0);

                try
                {
                    switch (entry.Kind)
                    {
                        case TrackedKind.Scope:
                            if (entry.SampleGroup != null && Active != null)
                            {
                                long endTs = Stopwatch.GetTimestamp();
                                double elapsedMs = (endTs - entry.StartTimestamp) * (1000.0 / Stopwatch.Frequency);
                                double converted = Utils.ConvertSample(SampleUnit.Millisecond, entry.SampleGroup.Unit, elapsedMs);
                                Measure.Custom(entry.SampleGroup, converted);
                            }
                            break;

                        case TrackedKind.FrameTimeScope:
                            if (entry.RecorderObject != null)
                                Object.DestroyImmediate(entry.RecorderObject);
                            break;

                        case TrackedKind.ProfilerMarkers:
                            if (entry.RecorderObject != null)
                            {
                                var behaviour = entry.RecorderObject.GetComponent<ProfilerMeasurementBehaviour>();
                                if (behaviour != null)
                                    behaviour.StopAndDispose();
                                Object.DestroyImmediate(entry.RecorderObject);
                            }
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to auto-dispose active performance measurement: {ex}");
                }
            }
        }

        internal static void InvokeOnTestEnded()
        {
            var handler = OnTestEnded;
            if (handler != null)
                handler.Invoke();
        }

        public void CalculateStatisticalValues()
        {
            if (SampleGroups == null)
                return;

            int groupCount = SampleGroups.Count;
            for (int g = 0; g < groupCount; g++)
            {
                var sg = SampleGroups[g];
                if (sg == null || sg.Samples == null)
                    continue;

                var samples = sg.Samples;
                int count = samples.Count;
                if (count < 2)
                {
                    // Indexing samples[0] matches Unity 3.5.0 contract: single sample sets all metrics,
                    // while 0-sample groups throw ArgumentOutOfRangeException.
                    double first = samples[0];
                    sg.Min = first;
                    sg.Max = first;
                    sg.Median = first;
                    sg.Average = first;
                    sg.Sum = first;
                    sg.StandardDeviation = 0.0;
                    continue;
                }

                EnsureSortBufferCapacity(count);
                samples.CopyTo(0, s_SortBuffer, 0, count);
                Array.Sort(s_SortBuffer, 0, count);

                sg.Min = s_SortBuffer[0];
                sg.Max = s_SortBuffer[count - 1];

                int mid = count >> 1;
                sg.Median = (count & 1) == 1
                    ? s_SortBuffer[mid]
                    : (s_SortBuffer[mid - 1] + s_SortBuffer[mid]) * 0.5;

                double sum = 0.0;
                for (int i = 0; i < count; i++)
                    sum += s_SortBuffer[i];

                sg.Sum = sum;
                double avg = sum / count;
                sg.Average = avg;

                double sumSq = 0.0;
                for (int i = 0; i < count; i++)
                {
                    double delta = s_SortBuffer[i] - avg;
                    sumSq += delta * delta;
                }

                sg.StandardDeviation = Math.Sqrt(sumSq / count);
            }
        }

        public override string ToString()
        {
            if (SampleGroups == null || SampleGroups.Count == 0)
                return string.Empty;

            var sb = new StringBuilder(256);
            for (int g = 0; g < SampleGroups.Count; g++)
            {
                var sg = SampleGroups[g];
                if (sg == null || sg.Samples == null)
                    continue;

                int count = sg.Samples.Count;
                if (count == 1)
                {
                    sb.AppendFormat(
                        CultureInfo.InvariantCulture,
                        "{0} {1:0.00} {2}\n",
                        sg.Name,
                        sg.Samples[0],
                        Utils.GetPluralUnitName(sg.Unit));
                    continue;
                }

                string shortUnit = Utils.GetShortUnitName(sg.Unit);
                sb.AppendFormat(CultureInfo.InvariantCulture, "{0} in {1}\n", sg.Name, Utils.GetPluralUnitName(sg.Unit));
                sb.AppendFormat(CultureInfo.InvariantCulture, "Min:\t{0:0.00} {1}\n", sg.Min, shortUnit);
                sb.AppendFormat(CultureInfo.InvariantCulture, "Median:\t{0:0.00} {1}\n", sg.Median, shortUnit);
                sb.AppendFormat(CultureInfo.InvariantCulture, "Max:\t{0:0.00} {1}\n", sg.Max, shortUnit);
                sb.AppendFormat(CultureInfo.InvariantCulture, "Avg:\t{0:0.00} {1}\n", sg.Average, shortUnit);
                sb.AppendFormat(CultureInfo.InvariantCulture, "StdDev:\t{0:0.00} {1}\n", sg.StandardDeviation, shortUnit);
                sb.AppendFormat(CultureInfo.InvariantCulture, "SampleCount:\t{0}\n", count);
                sb.AppendFormat(CultureInfo.InvariantCulture, "Sum:\t{0:0.00} {1}\n", sg.Sum, shortUnit);

                if (count > 0)
                {
                    sb.Append("First samples: ");
                    int previewCount = Math.Min(count, 100);
                    double range = sg.Max - sg.Min;
                    bool validRange = range > 0.0 && !double.IsInfinity(range) && !double.IsNaN(range);
                    for (int i = 0; i < previewCount; i++)
                    {
                        int level = 0;
                        if (validRange)
                        {
                            double norm = (sg.Samples[i] - sg.Min) / range;
                            if (norm < 0.0) norm = 0.0;
                            else if (norm > 1.0) norm = 1.0;
                            level = (int)(norm * (SparklineChars.Length - 1));
                        }
                        sb.Append(SparklineChars[level]);
                    }
                    sb.Append('\n');

                    if (count <= 512)
                    {
                        int bucketCount = Math.Min(10, count / 4);
                        if (bucketCount > 2)
                        {
                            Array.Clear(s_HistogramBuckets, 0, bucketCount);
                            if (validRange)
                            {
                                for (int i = 0; i < count; i++)
                                {
                                    double norm = (sg.Samples[i] - sg.Min) / range;
                                    int idx = (int)(norm * bucketCount);
                                    if (idx < 0) idx = 0;
                                    else if (idx >= bucketCount) idx = bucketCount - 1;
                                    s_HistogramBuckets[idx]++;
                                }
                            }
                            else
                            {
                                s_HistogramBuckets[0] = count;
                            }

                            int maxBucket = 0;
                            for (int b = 0; b < bucketCount; b++)
                            {
                                if (s_HistogramBuckets[b] > maxBucket)
                                    maxBucket = s_HistogramBuckets[b];
                            }

                            sb.Append("Histogram: ");
                            for (int b = 0; b < bucketCount; b++)
                            {
                                int level = maxBucket > 0
                                    ? (int)((double)s_HistogramBuckets[b] / maxBucket * (SparklineChars.Length - 1))
                                    : 0;
                                sb.Append(SparklineChars[level]);
                            }
                            sb.Append('\n');
                        }
                        else
                        {
                            sb.Append("(not enough samples for histogram)\n");
                        }
                    }
                }
            }

            return sb.ToString();
        }

        private static void EnsureSortBufferCapacity(int required)
        {
            if (s_SortBuffer.Length < required)
            {
                int next = s_SortBuffer.Length;
                while (next < required)
                    next *= 2;
                s_SortBuffer = new double[next];
            }
        }
    }
}
