// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace UnityEditor.Recorder
{
    internal class ImageRecorder : BaseTextureRecorder<ImageRecorderSettings>
    {
        private RecordingSession m_Session;

        protected override TextureFormat ReadbackTextureFormat
        {
            get
            {
                if (Settings == null)
                    return TextureFormat.RGB24;

                if (Settings.OutputFormat == ImageRecorderSettings.ImageRecorderOutputFormat.EXR)
                    return TextureFormat.RGBAHalf;

                bool alpha = Settings.CaptureAlpha &&
                             Settings.imageInputSettings != null &&
                             Settings.imageInputSettings.SupportsTransparent;
                return alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24;
            }
        }

        protected internal override bool BeginRecording(RecordingSession session)
        {
            m_Session = session;
            if (Settings != null && Settings.imageInputSettings != null)
            {
                Settings.imageInputSettings.RecordTransparency =
                    Settings.CaptureAlpha && Settings.imageInputSettings.SupportsTransparent;
            }
            return base.BeginRecording(session);
        }

        protected override void WriteFrame(Texture2D t)
        {
            if (Settings == null || t == null)
                return;

            string path = BuildFrameOutputPath();
            byte[] encoded = ImageWriterHelper.EncodeTexture(
                t,
                Settings.OutputFormat,
                Settings.JpegQuality,
                Settings.EXRCompression);
            ImageWriterHelper.WriteBytesToFile(path, encoded);
        }

        protected override void WriteFrame(AsyncGPUReadbackRequest r)
        {
            if (Settings == null || r.hasError)
                return;

            var raw = r.GetData<byte>();
            if (!raw.IsCreated || raw.Length == 0)
                return;

            GraphicsFormat gfxFormat = GetGraphicsFormatForReadback(ReadbackTextureFormat);
            byte[] encoded = ImageWriterHelper.EncodeRawBytes(
                raw,
                gfxFormat,
                (uint)r.width,
                (uint)r.height,
                Settings.OutputFormat,
                Settings.JpegQuality,
                Settings.EXRCompression);

            string path = BuildFrameOutputPath();
            ImageWriterHelper.WriteBytesToFile(path, encoded);
        }

        private string BuildFrameOutputPath()
        {
            if (m_Session == null)
                return Settings.FileNameGenerator.BuildAbsolutePath(null);

            int savedFrameIndex = m_Session.frameIndex;
            m_Session.frameIndex = ActiveReadbackFrameIndex;
            try
            {
                return Settings.FileNameGenerator.BuildAbsolutePath(m_Session);
            }
            finally
            {
                m_Session.frameIndex = savedFrameIndex;
            }
        }

        private static GraphicsFormat GetGraphicsFormatForReadback(TextureFormat format)
        {
            switch (format)
            {
                case TextureFormat.RGB24:
                    return GraphicsFormat.R8G8B8_UNorm;
                case TextureFormat.RGBA32:
                    return GraphicsFormat.R8G8B8A8_UNorm;
                case TextureFormat.RGBAHalf:
                    return GraphicsFormat.R16G16B16A16_SFloat;
                case TextureFormat.RGBAFloat:
                    return GraphicsFormat.R32G32B32A32_SFloat;
                default:
                    return GraphicsFormat.R8G8B8A8_UNorm;
            }
        }
    }
}
