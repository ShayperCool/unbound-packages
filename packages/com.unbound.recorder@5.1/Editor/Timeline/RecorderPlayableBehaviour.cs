// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Recorder;

namespace UnityEditor.Recorder.Timeline
{
    internal class RecorderPlayableBehaviour : PlayableBehaviour
    {
        private RecorderSettings m_Settings;
        private float m_FrameRate = 30.0f;
        private RecordingSession m_Session;
        private bool m_EndOfFrameHooked;
        private bool m_PendingEndOfFrameRecord;
        private bool m_SavedCaptureTiming;
        private float m_PrevCaptureDeltaTime;

        public void Initialize(RecorderSettings settings, float frameRate)
        {
            m_Settings = settings;
            m_FrameRate = frameRate > 0.0f ? frameRate : 30.0f;
        }

        public override void OnBehaviourPlay(Playable playable, FrameData info)
        {
            if (!Application.isPlaying || m_Settings == null || !m_Settings.Enabled)
                return;

            if (m_Session != null)
                return;

            m_Settings.RecordMode = RecordMode.Manual;
            m_Settings.FrameRatePlayback = FrameRatePlayback.Constant;
            m_Settings.CapFrameRate = true;
            m_Settings.FrameRate = m_FrameRate;

            var errors = new List<string>();
            m_Settings.GetErrors(errors);
            if (errors.Count > 0)
                return;

            var recorder = RecordersInventory.CreateRecorder(m_Settings);
            if (recorder == null)
                return;

            m_Session = new RecordingSession(recorder, m_Settings);
            if (!m_Session.SessionCreated())
            {
                m_Session.Dispose();
                m_Session = null;
                return;
            }

            m_PrevCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1.0f / m_FrameRate;
            m_SavedCaptureTiming = true;

            if (!m_Session.BeginRecording())
            {
                StopAndDisposeSession();
                return;
            }

            if (NeedsEndOfFrameCapture(recorder))
            {
                m_EndOfFrameHooked = true;
                SceneHook.RegisterFrameCallbacks(null, OnEndOfFrame);
            }
        }

        public override void PrepareFrame(Playable playable, FrameData info)
        {
            if (m_Session != null && m_Session.recorder != null && m_Session.recorder.Recording)
                m_Session.PrepareNewFrame();
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            if (m_Session == null || m_Session.recorder == null || !m_Session.recorder.Recording)
                return;

            if (m_EndOfFrameHooked)
                m_PendingEndOfFrameRecord = true;
            else
                m_Session.RecordFrame();
        }

        public override void OnBehaviourPause(Playable playable, FrameData info)
        {
            StopAndDisposeSession();
        }

        public override void OnGraphStop(Playable playable)
        {
            StopAndDisposeSession();
        }

        public override void OnPlayableDestroy(Playable playable)
        {
            StopAndDisposeSession();
        }

        private void OnEndOfFrame()
        {
            if (!m_PendingEndOfFrameRecord || m_Session == null || m_Session.recorder == null || !m_Session.recorder.Recording)
                return;

            m_PendingEndOfFrameRecord = false;
            m_Session.RecordFrame();
        }

        private void StopAndDisposeSession()
        {
            m_PendingEndOfFrameRecord = false;

            if (m_EndOfFrameHooked)
            {
                m_EndOfFrameHooked = false;
                SceneHook.UnregisterFrameCallbacks(null, OnEndOfFrame);
                SceneHook.CleanupSessionHostIfUnused();
            }

            if (m_Session != null)
            {
                m_Session.EndRecording();
                m_Session.Dispose();
                m_Session = null;
            }

            if (m_SavedCaptureTiming)
            {
                Time.captureDeltaTime = m_PrevCaptureDeltaTime;
                m_SavedCaptureTiming = false;
            }
        }

        private static bool NeedsEndOfFrameCapture(Recorder recorder)
        {
            return recorder != null && recorder.HasRenderTextureInput();
        }
    }
}
