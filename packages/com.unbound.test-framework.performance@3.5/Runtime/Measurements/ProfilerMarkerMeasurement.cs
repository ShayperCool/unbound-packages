// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using Unity.PerformanceTesting.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace Unity.PerformanceTesting.Measurements
{
    internal sealed class ProfilerMarkerMeasurement : IDisposable
    {
        private const ProfilerRecorderOptions RecorderOptions =
            ProfilerRecorderOptions.WrapAroundWhenCapacityReached
            | ProfilerRecorderOptions.SumAllSamplesInFrame
            | ProfilerRecorderOptions.CollectOnlyOnCurrentThread;

        private readonly SampleGroup[] m_SampleGroups;
        private readonly ProfilerRecorder[] m_Recorders;
        private readonly bool[] m_Valid;
        private readonly long[] m_AccumulatedNs;
        private readonly long[] m_AccumulatedCalls;
        private bool m_Disposed;

        public ProfilerMarkerMeasurement(SampleGroup[] sampleGroups)
        {
            m_SampleGroups = sampleGroups;
            int count = sampleGroups != null ? sampleGroups.Length : 0;
            m_Recorders = new ProfilerRecorder[count];
            m_Valid = new bool[count];
            m_AccumulatedNs = new long[count];
            m_AccumulatedCalls = new long[count];

            for (int i = 0; i < count; i++)
            {
                var sg = sampleGroups[i];
                if (sg == null)
                    continue;

                var recorder = new ProfilerRecorder(sg.Name, 1, RecorderOptions);
                if (recorder.Valid)
                {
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

        public void Resume()
        {
            if (m_Disposed)
                return;

            for (int i = 0; i < m_Recorders.Length; i++)
            {
                if (m_Valid[i])
                    m_Recorders[i].Start();
            }
        }

        public void Pause()
        {
            if (m_Disposed)
                return;

            for (int i = 0; i < m_Recorders.Length; i++)
            {
                if (!m_Valid[i])
                    continue;

                var recorder = m_Recorders[i];
                recorder.Stop();
                DrainRecorder(ref recorder, i);
                recorder.Reset();
                m_Recorders[i] = recorder;
            }
        }

        public void StopAndRecord()
        {
            if (m_Disposed)
                return;

            for (int i = 0; i < m_Recorders.Length; i++)
            {
                if (!m_Valid[i])
                    continue;

                var recorder = m_Recorders[i];
                if (recorder.IsRunning)
                {
                    recorder.Stop();
                    DrainRecorder(ref recorder, i);
                    recorder.Reset();
                    m_Recorders[i] = recorder;
                }

                long calls = m_AccumulatedCalls[i];
                double avgNs = calls > 0 ? (double)m_AccumulatedNs[i] / calls : 0.0;
                var sg = m_SampleGroups[i];
                double converted = Utils.ConvertSample(SampleUnit.Nanosecond, sg.Unit, avgNs);
                Measure.Custom(sg, converted);
            }
        }

        private void DrainRecorder(ref ProfilerRecorder recorder, int index)
        {
            int sampleCount = recorder.Count;
            if (sampleCount > 0)
            {
                for (int s = 0; s < sampleCount; s++)
                {
                    var sample = recorder.GetSample(s);
                    if (sample.Count > 0)
                    {
                        m_AccumulatedNs[index] += sample.Value;
                        m_AccumulatedCalls[index] += sample.Count;
                    }
                    else if (sample.Value > 0)
                    {
                        m_AccumulatedNs[index] += sample.Value;
                        m_AccumulatedCalls[index] += 1;
                    }
                }
            }
            else if (recorder.CurrentValue > 0)
            {
                m_AccumulatedNs[index] += recorder.CurrentValue;
                m_AccumulatedCalls[index] += 1;
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;

            m_Disposed = true;
            for (int i = 0; i < m_Recorders.Length; i++)
            {
                if (m_Valid[i])
                {
                    m_Recorders[i].Dispose();
                    m_Valid[i] = false;
                }
            }
        }
    }
}
