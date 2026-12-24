// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System.Collections.Generic;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace UnityEditor.Recorder
{
    internal class AOVRecorder : GenericRecorder<AOVRecorderSettings>
    {
        private PostProcessor m_PostProcessor;
        private Texture2D m_ReadbackTexture;

        protected internal override bool BeginRecording(RecordingSession session)
        {
            if (!base.BeginRecording(session))
                return false;

            m_PostProcessor = new PostProcessor();
            return true;
        }

        protected internal override void RecordFrame(RecordingSession ctx)
        {
            if (Settings == null || m_Inputs == null || m_Inputs.Count == 0)
                return;

            var aovInput = m_Inputs[0] as AOVCameraDebugFrameworkInput;
            if (aovInput == null)
                return;

            var selection = Settings.GetAOVSelection();
            if (selection.Length == 0)
                return;

            bool isExr = Settings.OutputFormat == ImageRecorderSettings.ImageRecorderOutputFormat.EXR;
            bool convertToSrgb = !isExr && QualitySettings.activeColorSpace == ColorSpace.Linear;
            TextureFormat readFormat = isExr ? TextureFormat.RGBAHalf : TextureFormat.RGBA32;

            if (isExr && Settings.IsMultiPartEXR && selection.Length > 1)
            {
                var parts = new List<(string partName, int width, int height, byte[] rgbaHalfBytes)>(selection.Length);
                for (int i = 0; i < selection.Length; i++)
                {
                    var aov = selection[i];
                    var rt = aovInput.GetAovTexture(aov);
                    if (rt == null)
                        continue;

                    var processed = m_PostProcessor != null
                        ? m_PostProcessor.Process(rt, convertToSrgb: false, dropAlpha: false, flipY: false)
                        : rt;

                    EnsureReadbackTexture(processed.width, processed.height, TextureFormat.RGBAHalf);
                    using (new RenderTextureActiveGuard(processed))
                    {
                        m_ReadbackTexture.ReadPixels(new Rect(0, 0, processed.width, processed.height), 0, 0, false);
                        m_ReadbackTexture.Apply(false, false);
                    }

                    var raw = m_ReadbackTexture.GetRawTextureData<byte>();
                    parts.Add((aov.ToString(), processed.width, processed.height, raw.ToArray()));
                }

                if (parts.Count > 0)
                {
                    Settings.ActiveAovWildcardValue = "multiAOV";
                    try
                    {
                        string outPath = Settings.FileNameGenerator.BuildAbsolutePath(ctx);
                        ImageWriterHelper.WriteMultiPartExr(outPath, parts);
                    }
                    finally
                    {
                        Settings.ActiveAovWildcardValue = null;
                    }
                }
                return;
            }

            for (int i = 0; i < selection.Length; i++)
            {
                var aov = selection[i];
                var rt = aovInput.GetAovTexture(aov);
                if (rt == null)
                    continue;

                var processed = m_PostProcessor != null
                    ? m_PostProcessor.Process(rt, convertToSrgb, dropAlpha: false, flipY: false)
                    : rt;

                EnsureReadbackTexture(processed.width, processed.height, readFormat);
                using (new RenderTextureActiveGuard(processed))
                {
                    m_ReadbackTexture.ReadPixels(new Rect(0, 0, processed.width, processed.height), 0, 0, false);
                    m_ReadbackTexture.Apply(false, false);
                }

                Settings.ActiveAovWildcardValue = aov.ToString();
                try
                {
                    string outPath = Settings.FileNameGenerator.BuildAbsolutePath(ctx);
                    byte[] bytes = ImageWriterHelper.EncodeTexture(m_ReadbackTexture, Settings.OutputFormat, 95, Settings.EXRCompression);
                    ImageWriterHelper.WriteBytesToFile(outPath, bytes);
                }
                finally
                {
                    Settings.ActiveAovWildcardValue = null;
                }
            }
        }

        protected internal override void EndRecording(RecordingSession session)
        {
            if (m_ReadbackTexture != null)
            {
                UnityHelpers.Destroy(m_ReadbackTexture);
                m_ReadbackTexture = null;
            }
            if (m_PostProcessor != null)
            {
                m_PostProcessor.Dispose();
                m_PostProcessor = null;
            }
            base.EndRecording(session);
        }

        private void EnsureReadbackTexture(int width, int height, TextureFormat format)
        {
            if (m_ReadbackTexture != null &&
                m_ReadbackTexture.width == width &&
                m_ReadbackTexture.height == height &&
                m_ReadbackTexture.format == format)
            {
                return;
            }

            if (m_ReadbackTexture != null)
                UnityHelpers.Destroy(m_ReadbackTexture);

            m_ReadbackTexture = new Texture2D(width, height, format, false, format == TextureFormat.RGBAHalf)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
        }
    }
}
