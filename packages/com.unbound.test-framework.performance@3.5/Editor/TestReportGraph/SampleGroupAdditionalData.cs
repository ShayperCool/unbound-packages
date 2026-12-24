// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using Unity.PerformanceTesting.Statistics;
using DataSampleGroup = Unity.PerformanceTesting.Data.SampleGroup;

namespace Unity.PerformanceTesting.Editor
{
    internal class SampleGroupAdditionalData
    {
        public readonly DataSampleGroup SampleGroup;
        public readonly SamplePoint[] SortedPoints;
        public readonly double Q1;
        public readonly double Q3;
        public readonly double InterquartileRange;
        public readonly double LowerWhisker;
        public readonly double UpperWhisker;
        public readonly double DeviationRatio;

        public SampleGroupAdditionalData(DataSampleGroup sampleGroup)
        {
            SampleGroup = sampleGroup;
            int count = sampleGroup?.Samples != null ? sampleGroup.Samples.Count : 0;
            SortedPoints = new SamplePoint[count];

            if (count == 0)
            {
                DeviationRatio = 0.0;
                return;
            }

            var raw = new double[count];
            for (int i = 0; i < count; i++)
            {
                double val = sampleGroup.Samples[i];
                SortedPoints[i] = new SamplePoint(val, i);
                raw[i] = val;
            }

            Array.Sort(SortedPoints);
            Array.Sort(raw);

            Q1 = MeasurementsStatistics.ComputeQuartile(raw, count, 0.25);
            Q3 = MeasurementsStatistics.ComputeQuartile(raw, count, 0.75);
            InterquartileRange = Q3 - Q1;

            double lowFence = Q1 - 1.5 * InterquartileRange;
            double highFence = Q3 + 1.5 * InterquartileRange;

            LowerWhisker = raw[0];
            for (int i = 0; i < count; i++)
            {
                if (raw[i] >= lowFence)
                {
                    LowerWhisker = raw[i];
                    break;
                }
            }

            UpperWhisker = raw[count - 1];
            for (int i = count - 1; i >= 0; i--)
            {
                if (raw[i] <= highFence)
                {
                    UpperWhisker = raw[i];
                    break;
                }
            }

            double absMedian = Math.Abs(sampleGroup.Median);
            DeviationRatio = absMedian > 1e-12 ? sampleGroup.StandardDeviation / absMedian : 0.0;
        }
    }
}
