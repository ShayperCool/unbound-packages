// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Unity.PerformanceTesting.Exceptions;
using UnityEngine.Profiling;

namespace Unity.PerformanceTesting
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

        [NonSerialized]
        private Recorder m_Recorder;

        public SampleGroup(string name, SampleUnit unit = SampleUnit.Millisecond, bool increaseIsBetter = false)
        {
            if (string.IsNullOrEmpty(name))
                throw new PerformanceTestException("SampleGroup name cannot be null or empty.");

            Name = name;
            Unit = unit;
            IncreaseIsBetter = increaseIsBetter;
        }

        [Obsolete("GetRecorder is obsolete and will be removed in a future version. The recorder is automatically created by MethodMeasurement when needed.")]
        public Recorder GetRecorder()
        {
            if (m_Recorder == null)
                m_Recorder = Recorder.Get(Name);

            return m_Recorder;
        }

        public void OnDeserialization(object sender)
        {
            if (string.IsNullOrEmpty(Name))
                throw new PerformanceTestException("SampleGroup name cannot be null or empty.");
        }
    }
}
