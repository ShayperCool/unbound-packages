// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using Unity.PerformanceTesting.Runtime;
using UnityEngine;

namespace Unity.PerformanceTesting.Measurements
{
    [AddComponentMenu("")]
    internal class FrameTimeMeasurement : MonoBehaviour
    {
        public SampleGroup SampleGroup;

        private void Update()
        {
            if (SampleGroup == null || PerformanceTest.Active == null)
                return;

            double elapsedMs = Time.unscaledDeltaTime * 1000.0;
            double converted = Utils.ConvertSample(SampleUnit.Millisecond, SampleGroup.Unit, elapsedMs);
            Measure.Custom(SampleGroup, converted);
        }
    }
}
