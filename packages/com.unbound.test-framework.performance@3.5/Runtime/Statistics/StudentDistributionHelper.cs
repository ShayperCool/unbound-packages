// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;

namespace Unity.PerformanceTesting.Statistics
{
    internal static class StudentDistributionHelper
    {
        /// <summary>
        /// Computes the two-tailed critical value t_{1 - alpha/2, df} using G. W. Hill's
        /// Algorithm 396 (1970) approximation for Student's t-distribution quantiles.
        /// </summary>
        public static double InverseTwoTailedStudentT(double alpha, int degreesOfFreedom)
        {
            if (degreesOfFreedom <= 0 || alpha <= 0.0 || alpha >= 1.0)
                return double.NaN;

            if (degreesOfFreedom == 1)
                return 1.0 / Math.Tan(Math.PI * 0.5 * alpha);

            if (degreesOfFreedom == 2)
                return Math.Sqrt(2.0 / (alpha * (2.0 - alpha)) - 2.0);

            const double halfPi = Math.PI * 0.5;
            double df = degreesOfFreedom;
            double a = 1.0 / (df - 0.5);
            double b = 48.0 / (a * a);
            double c = ((20700.0 * a / b - 98.0) * a - 16.0) * a + 96.36;
            double d = ((94.5 / (b + c) - 3.0) / b + 1.0) * Math.Sqrt(a * halfPi) * df;
            double x = d * alpha;
            double y = Math.Pow(x, 2.0 / df);

            if (y > 0.05 + a)
            {
                double z = NormalDistributionHelper.InverseStandardNormal(1.0 - alpha * 0.5);
                y = z * z;
                if (degreesOfFreedom < 5)
                    c += 0.3 * (df - 4.5) * (z + 0.6);

                c = (((0.05 * d * z - 5.0) * z - 7.0) * z - 2.0) * z + b + c;
                y = (((((0.4 * y + 6.3) * y + 36.0) * y + 94.5) / c - y - 3.0) / b + 1.0) * z;
                y = a * y * y;
                y = y > 0.002 ? Math.Exp(y) - 1.0 : 0.5 * y * y + y;
            }
            else
            {
                y = ((1.0 / (((df + 6.0) / (df * y) - 0.089 * d - 0.822) * (df + 2.0) * 3.0)
                    + 0.5 / (df + 4.0)) * y - 1.0) * (df + 1.0) / (df + 2.0) + 1.0 / y;
            }

            return Math.Sqrt(df * y);
        }
    }
}
