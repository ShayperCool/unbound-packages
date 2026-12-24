// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using Unity.Collections;
using UnityEditor.Media;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.Recorder
{
    internal class MovieRecorder : BaseTextureRecorder<MovieRecorderSettings>
    {
        private IEncoder m_Encoder;
        private RecordingContext m_Context;
        private NativeArray<float> m_AudioScratch;
        private TextureFlipper m_Flipper;

        protected override TextureFormat ReadbackTextureFormat
        {
            get
            {
                if (Settings == null || Settings.EncoderSettings == null)
                    return TextureFormat.RGB24;

                bool hasAlpha = Settings.CaptureAlpha &&
                                Settings.ImageInputSettings != null &&
                                Settings.ImageInputSettings.SupportsTransparent;
                return Settings.EncoderSettings.GetTextureFormat(hasAlpha);
            }
        }

        protected internal override bool BeginRecording(RecordingSession session)
        {
            if (Settings == null || Settings.EncoderSettings == null)
                return false;

            if (Settings.ImageInputSettings != null)
            {
                Settings.ImageInputSettings.RecordTransparency =
                    Settings.CaptureAlpha && Settings.ImageInputSettings.SupportsTransparent;
            }

            if (!base.BeginRecording(session))
                return false;

            string outputPath = Settings.FileNameGenerator.BuildAbsolutePath(session);
            m_Context = Settings.BuildRecordingContext(outputPath);

            var rtInput = FindRenderTextureInput();
            if (rtInput != null)
            {
                if (rtInput.OutputWidth > 0) m_Context.width = rtInput.OutputWidth;
                if (rtInput.OutputHeight > 0) m_Context.height = rtInput.OutputHeight;
            }

            m_Encoder = EncoderTypeUtilities.CreateEncoder(Settings.EncoderSettings);
            if (m_Encoder == null)
            {
                ConsoleLogMessage("[Recorder] Failed to instantiate video encoder for " + Settings.EncoderSettings.GetType().Name, LogType.Error);
                return false;
            }

            m_Encoder.OpenStream(Settings.EncoderSettings, m_Context);
            m_Flipper = new TextureFlipper();
            return true;
        }

        protected internal override void RecordFrame(RecordingSession session)
        {
            if (m_Encoder == null)
                return;

            // Feed video frame
            if (m_Encoder.GetVideoInputPath == IEncoder.VideoInputPath.GPUBuffer)
            {
                var rtInput = FindRenderTextureInput();
                if (rtInput != null && rtInput.OutputRenderTexture != null)
                {
                    var rt = rtInput.OutputRenderTexture;
                    if (Settings.EncoderSettings.CoordinateConvention == EncoderCoordinateConvention.OriginIsTopLeft && m_Flipper != null)
                        rt = m_Flipper.Flip(rt);

                    var time = ToMediaTime(session != null ? session.recorderTime : 0.0);
                    m_Encoder.AddVideoFrame(rt, time);
                }
            }
            else
            {
                bool flipForTopLeft = Settings.EncoderSettings.CoordinateConvention == EncoderCoordinateConvention.OriginIsTopLeft;
                var rtInput = flipForTopLeft ? FindRenderTextureInput() : null;
                if (flipForTopLeft && rtInput != null && rtInput.OutputRenderTexture != null && m_Flipper != null)
                {
                    var origRt = rtInput.OutputRenderTexture;
                    rtInput.OutputRenderTexture = m_Flipper.Flip(origRt);
                    try
                    {
                        base.RecordFrame(session);
                    }
                    finally
                    {
                        rtInput.OutputRenderTexture = origRt;
                    }
                }
                else
                {
                    base.RecordFrame(session);
                }
            }

            // Feed audio frame if enabled
            if (m_Context.doCaptureAudio && m_Inputs != null)
            {
                for (int i = 0; i < m_Inputs.Count; i++)
                {
                    if (m_Inputs[i] is AudioInput audioInput)
                    {
                        int count = audioInput.GetBufferSize();
                        if (count > 0)
                        {
                            audioInput.GetBuffer(ref m_AudioScratch, out int written);
                            if (written > 0 && m_AudioScratch.IsCreated)
                                m_Encoder.AddAudioFrame(m_AudioScratch.GetSubArray(0, written));
                        }
                    }
                }
            }
        }

        protected override void WriteFrame(Texture2D t)
        {
            if (m_Encoder == null || t == null)
                return;

            var raw = t.GetRawTextureData<byte>();
            var time = ToMediaTime(ActiveReadbackRecorderTime);
            m_Encoder.AddVideoFrame(raw, time);
        }

        protected override void WriteFrame(AsyncGPUReadbackRequest r)
        {
            if (m_Encoder == null || r.hasError)
                return;

            var raw = r.GetData<byte>();
            if (!raw.IsCreated || raw.Length == 0)
                return;

            var time = ToMediaTime(ActiveReadbackRecorderTime);
            m_Encoder.AddVideoFrame(raw, time);
        }

        private static MediaTime ToMediaTime(double seconds)
        {
            long ticks = (long)Math.Round(Math.Max(0.0, seconds) * 1000000.0);
            return new MediaTime(ticks, 1u, 1000000u);
        }

        protected override void DisposeEncoder()
        {
            if (m_Encoder != null)
            {
                m_Encoder.CloseStream();
                m_Encoder = null;
            }
            if (m_AudioScratch.IsCreated)
                m_AudioScratch.Dispose();
            if (m_Flipper != null)
            {
                m_Flipper.Dispose();
                m_Flipper = null;
            }
        }
    }
}
