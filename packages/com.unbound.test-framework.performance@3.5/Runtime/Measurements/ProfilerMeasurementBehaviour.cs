// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using Unity.PerformanceTesting.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace Unity.PerformanceTesting.Measurements
{
    [AddComponentMenu("")]
    internal class ProfilerMeasurementBehaviour : MonoBehaviour
    {
        private const ProfilerRecorderOptions FrameRecorderOptions =
            ProfilerRecorderOptions.WrapAroundWhenCapacityReached
            | ProfilerRecorderOptions.SumAllSamplesInFrame;

        private SampleGroup[] m_SampleGroups;
        private ProfilerRecorder[] m_Recorders;
        private bool[] m_Valid;
        private bool m_FirstFrameSkipped;
        private bool m_Disposed;

        public void Initialize(SampleGroup[] sampleGroups)
        {
            m_SampleGroups = sampleGroups;
            int count = sampleGroups != null ? sampleGroups.Length : 0;
            m_Recorders = new ProfilerRecorder[count];
            m_Valid = new bool[count];

            for (int i = 0; i < count; i++)
            {
                var sg = sampleGroups[i];
                if (sg == null)
                    continue;

                var recorder = new ProfilerRecorder(sg.Name, 1, FrameRecorderOptions);
                if (recorder.Valid)
                {
                    recorder.Start();
                    m_Recorders[i] = recorder;
                    m_Valid[i] = true;
                }
                else
                {
                    Debug.LogError($"Sample group '{sg.Name}' is an invalid marker and will not be recorded.");
                    recorder.Dispose();
                }
            }
        }

        private void Update()
        {
            if (m_Disposed || m_Recorders == null || PerformanceTest.Active == null)
                return;

            if (!m_FirstFrameSkipped)
            {
                m_FirstFrameSkipped = true;
                return;
            }

            RecordCurrentFrameSamples();
        }

        public void StopAndDispose()
        {
            if (m_Disposed)
                return;

            m_Disposed = true;
            if (m_Recorders == null)
                return;

            for (int i = 0; i < m_Recorders.Length; i++)
            {
                if (!m_Valid[i])
                    continue;

                var recorder = m_Recorders[i];
                recorder.Stop();

                if (m_FirstFrameSkipped && PerformanceTest.Active != null && recorder.Count > 0)
                {
                    var sg = m_SampleGroups[i];
                    double value = Utils.ConvertSample(SampleUnit.Nanosecond, sg.Unit, recorder.LastValue);
                    Measure.Custom(sg, value);
                }

                recorder.Dispose();
                m_Valid[i] = false;
            }
        }

        private void OnDestroy()
        {
            StopAndDispose();
        }

        private void RecordCurrentFrameSamples()
        {
            for (int i = 0; i < m_Recorders.Length; i++)
            {
                if (!m_Valid[i])
                    continue;

                var recorder = m_Recorders[i];
                if (recorder.Count > 0)
                {
                    var sg = m_SampleGroups[i];
                    double value = Utils.ConvertSample(SampleUnit.Nanosecond, sg.Unit, recorder.LastValue);
                    Measure.Custom(sg, value);
                }
            }
        }
    }
}
