// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using Unity.PerformanceTesting.Exceptions;
using Unity.PerformanceTesting.Measurements;

namespace Unity.PerformanceTesting
{
    public static class Measure
    {
        public static void Custom(SampleGroup sampleGroup, double value)
        {
            if (double.IsNaN(value))
                throw new PerformanceTestException("Trying to record value which is not a number (NaN).");

            if (sampleGroup == null)
                throw new PerformanceTestException("SampleGroup cannot be null.");

            var activeGroup = PerformanceTest.GetSampleGroup(sampleGroup.Name);
            if (activeGroup == null)
            {
                PerformanceTest.AddSampleGroup(sampleGroup);
                activeGroup = sampleGroup;
            }

            activeGroup.Samples.Add(value);
        }

        public static void Custom(string name, double value)
        {
            if (double.IsNaN(value))
                throw new PerformanceTestException("Trying to record value which is not a number (NaN).");

            var activeGroup = PerformanceTest.GetSampleGroup(name);
            if (activeGroup == null)
            {
                activeGroup = new SampleGroup(name);
                PerformanceTest.AddSampleGroup(activeGroup);
            }

            activeGroup.Samples.Add(value);
        }

        public static ScopeMeasurement Scope(string name = "Time")
        {
            return new ScopeMeasurement(name);
        }

        public static ScopeMeasurement Scope(SampleGroup sampleGroup)
        {
            return new ScopeMeasurement(sampleGroup);
        }

        public static MethodMeasurement Method(Action action)
        {
            return new MethodMeasurement(action);
        }

        public static FramesMeasurement Frames()
        {
            return new FramesMeasurement();
        }

        public static ProfilerMeasurement ProfilerMarkers(params string[] profilerMarkerLabels)
        {
            return new ProfilerMeasurement(profilerMarkerLabels);
        }

        public static ProfilerMeasurement ProfilerMarkers(params SampleGroup[] sampleGroups)
        {
            return new ProfilerMeasurement(sampleGroups);
        }
    }
}
