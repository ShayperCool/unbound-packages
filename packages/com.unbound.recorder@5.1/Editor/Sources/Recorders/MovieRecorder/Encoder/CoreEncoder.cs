// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using Unity.Collections;
using UnityEditor.Media;
using UnityEngine;

namespace UnityEditor.Recorder.Encoder
{
    internal class CoreEncoder : IEncoder
    {
        private MediaEncoder m_MediaEncoder;
        private int m_Width;
        private int m_Height;
        private TextureFormat m_TextureFormat;
        private int m_RowBytes;

        public IEncoder.VideoInputPath GetVideoInputPath => IEncoder.VideoInputPath.CPUBuffer;

        public void OpenStream(IEncoderSettings settings, RecordingContext ctx)
        {
            var core = settings as CoreEncoderSettings ?? new CoreEncoderSettings();
            m_Width = ctx.width;
            m_Height = ctx.height;
            m_TextureFormat = ((IEncoderSettings)core).GetTextureFormat(ctx.doCaptureAlpha);
            m_RowBytes = m_Width * (m_TextureFormat == TextureFormat.RGBA32 ? 4 : 3);

            var videoAttrs = new VideoTrackAttributes
            {
                frameRate = ctx.fps,
                width = (uint)ctx.width,
                height = (uint)ctx.height,
                includeAlpha = ctx.doCaptureAlpha && core.Codec == CoreEncoderSettings.OutputCodec.WEBM,
                bitRateMode = ToVideoBitrateMode(core.EncodingQuality)
            };

            if (ctx.doCaptureAudio)
            {
                var audioAttrs = new AudioTrackAttributes
                {
                    sampleRate = new MediaRational(AudioSettings.outputSampleRate, 1),
                    channelCount = (ushort)(AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2),
                    language = string.Empty
                };
                m_MediaEncoder = new MediaEncoder(ctx.path, videoAttrs, audioAttrs);
            }
            else
            {
                m_MediaEncoder = new MediaEncoder(ctx.path, videoAttrs);
            }
        }

        public void AddVideoFrame(NativeArray<byte> bytes, MediaTime time)
        {
            if (m_MediaEncoder == null || !bytes.IsCreated || bytes.Length == 0)
                return;

            m_MediaEncoder.AddFrame(m_Width, m_Height, m_RowBytes, m_TextureFormat, bytes, time);
        }

        public void AddAudioFrame(NativeArray<float> samples)
        {
            if (m_MediaEncoder == null || !samples.IsCreated || samples.Length == 0)
                return;

            m_MediaEncoder.AddSamples(samples);
        }

        public void CloseStream()
        {
            if (m_MediaEncoder != null)
            {
                m_MediaEncoder.Dispose();
                m_MediaEncoder = null;
            }
        }

        private static VideoBitrateMode ToVideoBitrateMode(CoreEncoderSettings.VideoEncodingQuality quality)
        {
            switch (quality)
            {
                case CoreEncoderSettings.VideoEncodingQuality.Low:
                    return VideoBitrateMode.Low;
                case CoreEncoderSettings.VideoEncodingQuality.Medium:
                    return VideoBitrateMode.Medium;
                default:
                    return VideoBitrateMode.High;
            }
        }
    }
}
