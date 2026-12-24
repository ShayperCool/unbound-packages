// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Unity.PerformanceTesting.Measurements
{
    public struct ProfilerMeasurement : IDisposable
    {
        private readonly GameObject m_RecorderObject;
        private readonly ProfilerMeasurementBehaviour m_Behaviour;
        private readonly int m_TrackingId;

        public ProfilerMeasurement(string[] profilerMarkers)
            : this(BuildSampleGroups(profilerMarkers))
        {
        }

        public ProfilerMeasurement(SampleGroup[] sampleGroups)
        {
            if (sampleGroups == null || sampleGroups.Length == 0)
            {
                m_RecorderObject = null;
                m_Behaviour = null;
                m_TrackingId = 0;
                return;
            }

            m_RecorderObject = new GameObject("Recorder");
            m_RecorderObject.hideFlags = HideFlags.HideAndDontSave;
            if (Application.isPlaying)
                Object.DontDestroyOnLoad(m_RecorderObject);

            m_Behaviour = m_RecorderObject.AddComponent<ProfilerMeasurementBehaviour>();
            m_Behaviour.Initialize(sampleGroups);
            m_TrackingId = PerformanceTest.RegisterRecorderObject(PerformanceTest.TrackedKind.ProfilerMarkers, m_RecorderObject);
        }

        public void Dispose()
        {
            if (m_TrackingId == 0)
                return;

            if (!PerformanceTest.UnregisterTracked(m_TrackingId))
                return;

            if (m_Behaviour != null)
                m_Behaviour.StopAndDispose();

            if (m_RecorderObject != null)
                Object.DestroyImmediate(m_RecorderObject);
        }

        private static SampleGroup[] BuildSampleGroups(string[] profilerMarkers)
        {
            if (profilerMarkers == null || profilerMarkers.Length == 0)
                return null;

            var groups = new SampleGroup[profilerMarkers.Length];
            for (int i = 0; i < profilerMarkers.Length; i++)
                groups[i] = new SampleGroup(profilerMarkers[i], SampleUnit.Nanosecond, false);

            return groups;
        }
    }
}
