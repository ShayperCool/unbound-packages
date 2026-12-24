// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEditor.Animations;
using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    public class AnimationInput : RecorderInput
    {
        private float m_LastSnapshotTime;
        private bool m_HasTakenSnapshot;

        public AnimationInput()
        {
        }

        public GameObjectRecorder GameObjectRecorder { get; private set; }

        protected internal override void BeginRecording(RecordingSession session)
        {
            base.BeginRecording(session);
            m_HasTakenSnapshot = false;
            m_LastSnapshotTime = 0.0f;

            var animSettings = settings as AnimationInputSettings;
            if (animSettings == null || animSettings.gameObject == null)
                return;

            GameObjectRecorder = new GameObjectRecorder(animSettings.gameObject);
            var types = animSettings.ResolveBindingTypes();
            for (int i = 0; i < types.Count; i++)
            {
                GameObjectRecorder.BindComponentsOfType(animSettings.gameObject, types[i], animSettings.Recursive);
            }
        }

        protected internal override void NewFrameReady(RecordingSession session)
        {
            base.NewFrameReady(session);
            if (GameObjectRecorder == null)
                return;

            float dt = 0.0f;
            if (m_HasTakenSnapshot)
            {
                if (session != null && session.settings != null &&
                    session.settings.FrameRatePlayback == FrameRatePlayback.Constant &&
                    session.settings.FrameRate > 0.0f)
                {
                    dt = 1.0f / session.settings.FrameRate;
                }
                else
                {
                    float now = session != null ? session.recorderTime : Time.time;
                    dt = Mathf.Max(0.0001f, now - m_LastSnapshotTime);
                    m_LastSnapshotTime = now;
                }
            }
            else
            {
                m_LastSnapshotTime = session != null ? session.recorderTime : Time.time;
                m_HasTakenSnapshot = true;
            }

            GameObjectRecorder.TakeSnapshot(dt);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                GameObjectRecorder = null;
            base.Dispose(disposing);
        }
    }
}
