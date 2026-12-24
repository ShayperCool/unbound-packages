// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

namespace Unity.PerformanceTesting.Statistics
{
    internal static class ConfidenceLevelExtensions
    {
        public static double GetConfidence(this ConfidenceLevel level)
        {
            switch (level)
            {
                case ConfidenceLevel.L90: return 0.90;
                case ConfidenceLevel.L95: return 0.95;
                case ConfidenceLevel.L99: return 0.99;
                case ConfidenceLevel.L999: return 0.999;
                default: return 0.99;
            }
        }

        public static double GetAlpha(this ConfidenceLevel level)
        {
            return 1.0 - level.GetConfidence();
        }
    }
}
