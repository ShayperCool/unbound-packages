// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using Unity.Collections;
using UnityEditor.Media;
using UnityEngine;

namespace UnityEditor.Recorder.Encoder
{
    internal class GifEncoder : IEncoder
    {
        private GIFWrapper m_Wrapper;
        private int m_BytesPerPixel;
        private int m_DefaultDelayCs;
        private byte[] m_FrameCopyBuffer;

        public IEncoder.VideoInputPath GetVideoInputPath => IEncoder.VideoInputPath.CPUBuffer;

        public void OpenStream(IEncoderSettings settings, RecordingContext ctx)
        {
            var gif = settings as GifEncoderSettings ?? new GifEncoderSettings();
            m_BytesPerPixel = ctx.doCaptureAlpha ? 4 : 3;
            double fps = ctx.fps.denominator > 0 ? (double)ctx.fps.numerator / ctx.fps.denominator : 30.0;
            m_DefaultDelayCs = Math.Max(1, (int)Math.Round(100.0 / Math.Max(1.0, fps)));
            m_FrameCopyBuffer = new byte[ctx.width * ctx.height * m_BytesPerPixel];
            m_Wrapper = new GIFWrapper(ctx.path, ctx.width, ctx.height, gif.Loop, gif.Quality, ctx.doCaptureAlpha);
        }

        public void AddVideoFrame(NativeArray<byte> bytes, MediaTime time)
        {
            if (m_Wrapper == null || !bytes.IsCreated || bytes.Length == 0)
                return;

            if (m_FrameCopyBuffer == null || m_FrameCopyBuffer.Length < bytes.Length)
                m_FrameCopyBuffer = new byte[bytes.Length];

            NativeArray<byte>.Copy(bytes, m_FrameCopyBuffer, bytes.Length);
            // MovieRecorder already normalizes OriginIsTopLeft encoders via TextureFlipper before CPU readback.
            m_Wrapper.AddFrame(m_FrameCopyBuffer, m_BytesPerPixel, m_DefaultDelayCs, flipVertical: false);
        }

        public void CloseStream()
        {
            if (m_Wrapper != null)
            {
                m_Wrapper.Dispose();
                m_Wrapper = null;
            }
            m_FrameCopyBuffer = null;
        }
    }
}
