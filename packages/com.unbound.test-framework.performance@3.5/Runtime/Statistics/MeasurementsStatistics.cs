// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;

namespace Unity.PerformanceTesting.Statistics
{
    internal static class MeasurementsStatistics
    {
        private static double[] s_ScratchBuffer = new double[128];

        internal static void ResetStaticState()
        {
            s_ScratchBuffer = new double[128];
        }

        public static bool SampleCountFulfillsRequirements(
            List<double> samples,
            int minCount,
            int maxCount,
            double maxRelativeError,
            ConfidenceLevel confidenceLevel,
            OutlierMode outlierMode)
        {
            if (samples == null)
                return false;

            int count = samples.Count;
            if (count >= maxCount)
                return true;
            if (count < minCount)
                return false;

            ComputeFilteredMeanAndMarginOfError(
                samples,
                confidenceLevel,
                outlierMode,
                out double mean,
                out double marginOfError);

            if (double.IsNaN(marginOfError))
                return false;

            double absMean = Math.Abs(mean);
            if (absMean == 0.0)
                return marginOfError == 0.0;

            return marginOfError < maxRelativeError * absMean;
        }

        public static void ComputeFilteredMeanAndMarginOfError(
            List<double> samples,
            ConfidenceLevel confidenceLevel,
            OutlierMode outlierMode,
            out double mean,
            out double marginOfError)
        {
            int n = samples.Count;
            if (n == 0)
            {
                mean = double.NaN;
                marginOfError = double.NaN;
                return;
            }

            EnsureCapacity(n);
            samples.CopyTo(0, s_ScratchBuffer, 0, n);

            int start = 0;
            int end = n;

            if (outlierMode == OutlierMode.Remove && n >= 4)
            {
                Array.Sort(s_ScratchBuffer, 0, n);
                double q1 = ComputeQuartile(s_ScratchBuffer, n, 0.25);
                double q3 = ComputeQuartile(s_ScratchBuffer, n, 0.75);
                double iqr = q3 - q1;
                double lowerFence = q1 - 1.5 * iqr;
                double upperFence = q3 + 1.5 * iqr;

                while (start < n && s_ScratchBuffer[start] < lowerFence)
                    start++;
                while (end > start && s_ScratchBuffer[end - 1] > upperFence)
                    end--;
            }

            int m = end - start;
            if (m <= 0)
            {
                mean = double.NaN;
                marginOfError = double.NaN;
                return;
            }

            double sum = 0.0;
            for (int i = start; i < end; i++)
                sum += s_ScratchBuffer[i];
            mean = sum / m;

            if (m <= 2)
            {
                marginOfError = double.NaN;
                return;
            }

            double sumSq = 0.0;
            for (int i = start; i < end; i++)
            {
                double diff = s_ScratchBuffer[i] - mean;
                sumSq += diff * diff;
            }

            double sampleVariance = sumSq / (m - 1);
            double standardError = Math.Sqrt(sampleVariance / m);
            double criticalT = StudentDistributionHelper.InverseTwoTailedStudentT(
                confidenceLevel.GetAlpha(),
                m - 1);
            marginOfError = standardError * criticalT;
        }

        public static double ComputeQuartile(double[] sorted, int count, double p)
        {
            if (count == 0)
                return double.NaN;
            if (count == 1)
                return sorted[0];

            double pos = p * (count - 1);
            int low = (int)Math.Floor(pos);
            int high = (int)Math.Ceiling(pos);
            if (low == high)
                return sorted[low];

            double weight = pos - low;
            return sorted[low] + weight * (sorted[high] - sorted[low]);
        }

        private static void EnsureCapacity(int required)
        {
            if (s_ScratchBuffer.Length < required)
            {
                int next = s_ScratchBuffer.Length;
                while (next < required)
                    next *= 2;
                s_ScratchBuffer = new double[next];
            }
        }
    }
}
