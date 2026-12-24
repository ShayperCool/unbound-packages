// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using Unity.Collections;
using UnityEditor.Media;
using UnityEngine;

namespace UnityEditor.Recorder.Encoder
{
    internal class ProResEncoder : IEncoder
    {
        private ProResWrapper m_Wrapper;

        public IEncoder.VideoInputPath GetVideoInputPath => IEncoder.VideoInputPath.GPUBuffer;

        public void OpenStream(IEncoderSettings settings, RecordingContext ctx)
        {
            var proRes = settings as ProResEncoderSettings ?? new ProResEncoderSettings();
            m_Wrapper = new ProResWrapper(
                ctx.path,
                ctx.width,
                ctx.height,
                ctx.fps.numerator,
                ctx.fps.denominator,
                proRes.Format,
                ctx.doCaptureAlpha,
                ctx.doCaptureAudio);
        }

        public void AddVideoFrame(RenderTexture frame, MediaTime time)
        {
            m_Wrapper?.AddVideoFrame(frame);
        }

        public void AddVideoFrame(NativeArray<byte> bytes, MediaTime time)
        {
            m_Wrapper?.AddVideoFrameBytes(bytes);
        }

        public void AddAudioFrame(NativeArray<float> samples)
        {
            m_Wrapper?.AddAudioSamples(samples);
        }

        public void CloseStream()
        {
            if (m_Wrapper != null)
            {
                m_Wrapper.Dispose();
                m_Wrapper = null;
            }
        }
    }
}
