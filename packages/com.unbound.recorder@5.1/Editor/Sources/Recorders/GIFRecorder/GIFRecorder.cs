// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.Recorder
{
    [Obsolete("The GIFRecorder is deprecated")]
    internal class GIFRecorder : BaseTextureRecorder<GIFRecorderSettings>
    {
        private GIFWrapper m_Wrapper;
        private int m_DelayCs = 3;

        protected override TextureFormat ReadbackTextureFormat => TextureFormat.RGB24;

        protected internal override bool BeginRecording(RecordingSession session)
        {
            if (!base.BeginRecording(session))
                return false;

            var rtInput = FindRenderTextureInput();
            int w = rtInput != null && rtInput.OutputWidth > 0 ? rtInput.OutputWidth : 640;
            int h = rtInput != null && rtInput.OutputHeight > 0 ? rtInput.OutputHeight : 480;
            float fps = Settings.FrameRate > 0.0f ? Settings.FrameRate : 30.0f;
            m_DelayCs = Mathf.Max(1, Mathf.RoundToInt(100.0f / fps));

            string outPath = Settings.FileNameGenerator.BuildAbsolutePath(session);
            m_Wrapper = new GIFWrapper(outPath, w, h, loop: true, quality: 90, hasAlpha: false);
            return true;
        }

        protected override void WriteFrame(Texture2D t)
        {
            if (m_Wrapper == null || t == null)
                return;
            var raw = t.GetRawTextureData<byte>();
            m_Wrapper.AddFrame(raw.ToArray(), 3, m_DelayCs, flipVertical: true);
        }

        protected override void WriteFrame(AsyncGPUReadbackRequest r)
        {
            if (m_Wrapper == null || r.hasError)
                return;
            var raw = r.GetData<byte>();
            if (raw.IsCreated && raw.Length > 0)
                m_Wrapper.AddFrame(raw.ToArray(), 3, m_DelayCs, flipVertical: true);
        }

        protected override void DisposeEncoder()
        {
            if (m_Wrapper != null)
            {
                m_Wrapper.Dispose();
                m_Wrapper = null;
            }
        }
    }
}
