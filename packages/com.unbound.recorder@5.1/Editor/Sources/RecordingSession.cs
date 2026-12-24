// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;

namespace UnityEditor.Recorder
{
    public class RecordingSession : IDisposable
    {
        public Recorder recorder;

        private RecorderSettings m_Settings;
        private int m_FrameIndex;
        private int m_SessionFrameCount;
        private float m_RecorderTime;
        private float m_ElapsedSessionTime;
        private DateTime m_SessionStartDate = DateTime.Now;
        private bool m_Disposed;

        public RecordingSession()
        {
        }

        internal RecordingSession(Recorder recorderInstance, RecorderSettings recorderSettings)
        {
            recorder = recorderInstance;
            m_Settings = recorderSettings;
            if (recorder != null)
                recorder.SettingsBase = recorderSettings;
        }

        public RecorderSettings settings
        {
            get => m_Settings ?? (recorder != null ? recorder.SettingsBase : null);
            internal set => m_Settings = value;
        }

        public int frameIndex
        {
            get => m_FrameIndex;
            internal set => m_FrameIndex = value;
        }

        public float recorderTime
        {
            get => m_RecorderTime;
            internal set => m_RecorderTime = value;
        }

        internal int SessionFrameCount
        {
            get => m_SessionFrameCount;
            set => m_SessionFrameCount = value;
        }

        internal float ElapsedSessionTime
        {
            get => m_ElapsedSessionTime;
            set => m_ElapsedSessionTime = value;
        }

        internal DateTime SessionStartDate
        {
            get => m_SessionStartDate;
            set => m_SessionStartDate = value;
        }

        internal bool SessionCreated()
        {
            m_SessionStartDate = DateTime.Now;
            m_FrameIndex = 0;
            m_SessionFrameCount = 0;
            m_RecorderTime = 0.0f;
            m_ElapsedSessionTime = 0.0f;

            if (recorder == null)
                return false;

            recorder.SessionCreated(this);
            return true;
        }

        internal bool BeginRecording()
        {
            if (recorder == null)
                return false;

            m_SessionStartDate = DateTime.Now;
            m_FrameIndex = 0;
            m_SessionFrameCount = 0;
            m_RecorderTime = 0.0f;
            m_ElapsedSessionTime = 0.0f;
            return recorder.BeginRecording(this);
        }

        internal void PrepareNewFrame()
        {
            if (recorder == null || !recorder.Recording)
                return;

            recorder.PrepareNewFrame(this);
        }

        internal void RecordFrame()
        {
            if (recorder == null || !recorder.Recording)
                return;

            var s = settings;
            float dt = (s != null && s.FrameRatePlayback == FrameRatePlayback.Constant && s.FrameRate > 0.0f)
                ? (1.0f / s.FrameRate)
                : Time.unscaledDeltaTime;

            if (!recorder.SkipFrame(this) && !recorder.SkipSubFrame(this))
            {
                recorder.SignalInputsOfStage(ERecordingSessionStage.NewFrameReady, this);
                recorder.RecordFrame(this);
                recorder.SignalInputsOfStage(ERecordingSessionStage.FrameDone, this);
                recorder.RecordedFramesCount++;
                m_FrameIndex++;
                m_RecorderTime += dt;
            }

            m_SessionFrameCount++;
            m_ElapsedSessionTime += dt;
        }

        internal bool HasReachedEndCondition()
        {
            var s = settings;
            if (s == null)
                return true;

            switch (s.RecordMode)
            {
                case RecordMode.SingleFrame:
                    return m_SessionFrameCount > s.StartFrame;
                case RecordMode.FrameInterval:
                    return m_SessionFrameCount > s.EndFrame;
                case RecordMode.TimeInterval:
                    return m_ElapsedSessionTime > s.EndTime;
                case RecordMode.Manual:
                default:
                    return false;
            }
        }

        internal void EndRecording()
        {
            if (recorder != null && recorder.Recording)
                recorder.EndRecording(this);
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;

            if (recorder != null)
            {
                if (recorder.Recording)
                    recorder.EndRecording(this);
                recorder.DisposeInputs();
                UnityHelpers.Destroy(recorder);
                recorder = null;
            }
        }
    }
}
