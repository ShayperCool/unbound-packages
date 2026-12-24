// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEditor.Media;
using UnityEditor.Recorder.Encoder;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.Recorder.FrameCapturer
{
    [Obsolete("Legacy WEBMRecorder is deprecated; use MovieRecorder instead.")]
    internal class WEBMRecorder : BaseTextureRecorder<WEBMRecorderSettings>
    {
        private CoreEncoder m_Encoder;

        protected override TextureFormat ReadbackTextureFormat => TextureFormat.RGB24;

        protected internal override bool BeginRecording(RecordingSession session)
        {
            if (!base.BeginRecording(session))
                return false;

            var rtInput = FindRenderTextureInput();
            int w = rtInput != null && rtInput.OutputWidth > 0 ? rtInput.OutputWidth : 640;
            int h = rtInput != null && rtInput.OutputHeight > 0 ? rtInput.OutputHeight : 480;
            var coreSettings = new CoreEncoderSettings { Codec = CoreEncoderSettings.OutputCodec.WEBM };
            var ctx = new RecordingContext
            {
                width = w,
                height = h,
                doCaptureAlpha = false,
                doCaptureAudio = false,
                fps = new MediaRational(Mathf.Max(1, Mathf.RoundToInt(Settings.FrameRate * 1000.0f)), 1000),
                frameRateMode = Settings.FrameRatePlayback,
                path = Settings.FileNameGenerator.BuildAbsolutePath(session)
            };

            m_Encoder = new CoreEncoder();
            m_Encoder.OpenStream(coreSettings, ctx);
            return true;
        }

        protected override void WriteFrame(Texture2D t)
        {
            if (m_Encoder == null || t == null) return;
            var time = new MediaTime((long)Math.Round(Math.Max(0.0, ActiveReadbackRecorderTime) * 1000000.0), 1u, 1000000u);
            m_Encoder.AddVideoFrame(t.GetRawTextureData<byte>(), time);
        }

        protected override void WriteFrame(AsyncGPUReadbackRequest r)
        {
            if (m_Encoder == null || r.hasError) return;
            var raw = r.GetData<byte>();
            if (raw.IsCreated && raw.Length > 0)
            {
                var time = new MediaTime((long)Math.Round(Math.Max(0.0, ActiveReadbackRecorderTime) * 1000000.0), 1u, 1000000u);
                m_Encoder.AddVideoFrame(raw, time);
            }
        }

        protected override void DisposeEncoder()
        {
            m_Encoder?.CloseStream();
            m_Encoder = null;
        }
    }
}
