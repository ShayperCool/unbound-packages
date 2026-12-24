// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Unity.PerformanceTesting.Exceptions;

namespace Unity.PerformanceTesting.Data
{
    [Serializable]
    public class SampleGroup : IDeserializationCallback
    {
        public string Name;
        public SampleUnit Unit;
        public bool IncreaseIsBetter;
        public List<double> Samples = new List<double>();
        public double Min;
        public double Max;
        public double Median;
        public double Average;
        public double StandardDeviation;
        public double Sum;

        public SampleGroup()
        {
        }

        public SampleGroup(string name, SampleUnit unit, bool increaseIsBetter)
        {
            if (string.IsNullOrEmpty(name))
                throw new PerformanceTestException("SampleGroup name cannot be null or empty.");

            Name = name;
            Unit = unit;
            IncreaseIsBetter = increaseIsBetter;
        }

        public void OnDeserialization(object sender)
        {
            if (string.IsNullOrEmpty(Name))
                throw new PerformanceTestException("SampleGroup name cannot be null or empty.");
        }
    }
}
