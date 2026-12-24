// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;

namespace Unity.PerformanceTesting.Editor
{
    internal struct SamplePoint : IComparable<SamplePoint>
    {
        public double sample;
        public int index;

        public SamplePoint(double sample, int index)
        {
            this.sample = sample;
            this.index = index;
        }

        public int CompareTo(SamplePoint other)
        {
            int cmp = sample.CompareTo(other.sample);
            return cmp != 0 ? cmp : index.CompareTo(other.index);
        }
    }
}
