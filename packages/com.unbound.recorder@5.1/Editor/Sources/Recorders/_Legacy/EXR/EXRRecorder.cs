// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace UnityEditor.Recorder.FrameCapturer
{
    [Obsolete("Legacy EXRRecorder is deprecated; use ImageRecorder instead.")]
    internal class EXRRecorder : BaseTextureRecorder<EXRRecorderSettings>
    {
        private RecordingSession m_Session;

        protected override TextureFormat ReadbackTextureFormat => TextureFormat.RGBAHalf;

        protected internal override bool BeginRecording(RecordingSession session)
        {
            m_Session = session;
            return base.BeginRecording(session);
        }

        protected override void WriteFrame(Texture2D t)
        {
            if (Settings == null || t == null) return;
            var bytes = ImageWriterHelper.EncodeTexture(t, ImageRecorderSettings.ImageRecorderOutputFormat.EXR, 100, CompressionUtility.EXRCompressionType.Zip);
            ImageWriterHelper.WriteBytesToFile(BuildFramePath(), bytes);
        }

        protected override void WriteFrame(AsyncGPUReadbackRequest r)
        {
            if (Settings == null || r.hasError) return;
            var raw = r.GetData<byte>();
            var bytes = ImageWriterHelper.EncodeRawBytes(raw, GraphicsFormat.R16G16B16A16_SFloat, (uint)r.width, (uint)r.height, ImageRecorderSettings.ImageRecorderOutputFormat.EXR, 100, CompressionUtility.EXRCompressionType.Zip);
            ImageWriterHelper.WriteBytesToFile(BuildFramePath(), bytes);
        }

        private string BuildFramePath()
        {
            if (m_Session == null) return Settings.FileNameGenerator.BuildAbsolutePath(null);
            int saved = m_Session.frameIndex;
            m_Session.frameIndex = ActiveReadbackFrameIndex;
            try { return Settings.FileNameGenerator.BuildAbsolutePath(m_Session); }
            finally { m_Session.frameIndex = saved; }
        }
    }
}
