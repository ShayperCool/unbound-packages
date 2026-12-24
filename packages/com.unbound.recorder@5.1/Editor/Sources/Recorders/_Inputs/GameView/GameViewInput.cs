// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    internal class GameViewInput : BaseRenderTextureInput
    {
        private Material m_CopyMaterial;
        private RenderTexture m_CaptureBuffer;
        private bool m_FlipOutput;

        protected internal override void BeginRecording(RecordingSession session)
        {
            base.BeginRecording(session);
            var gvSettings = settings as GameViewInputSettings;
            if (gvSettings != null)
            {
                OutputWidth = Mathf.Max(1, gvSettings.OutputWidth);
                OutputHeight = Mathf.Max(1, gvSettings.OutputHeight);
                m_FlipOutput = gvSettings.FlipFinalOutput;
            }
            else
            {
                GameViewSize.GetGameRenderSize(out int w, out int h);
                OutputWidth = Mathf.Max(1, w);
                OutputHeight = Mathf.Max(1, h);
            }

            OutputRenderTexture = new RenderTexture(OutputWidth, OutputHeight, 0, RenderTextureFormat.ARGB32)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            OutputRenderTexture.Create();

            m_CaptureBuffer = new RenderTexture(OutputWidth, OutputHeight, 0, RenderTextureFormat.ARGB32)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            m_CaptureBuffer.Create();

            var shader = Shader.Find("Hidden/Recorder/Inputs/MakeOpaque");
            if (shader != null)
                m_CopyMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        protected internal override void NewFrameReady(RecordingSession session)
        {
            base.NewFrameReady(session);
            if (OutputRenderTexture == null)
                return;

            ScreenCapture.CaptureScreenshotIntoRenderTexture(m_CaptureBuffer);

            if (m_CopyMaterial != null)
            {
                if (m_FlipOutput)
                    m_CopyMaterial.EnableKeyword("VERTICAL_FLIP");
                else
                    m_CopyMaterial.DisableKeyword("VERTICAL_FLIP");
                Graphics.Blit(m_CaptureBuffer, OutputRenderTexture, m_CopyMaterial);
            }
            else
            {
                Graphics.Blit(m_CaptureBuffer, OutputRenderTexture);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (m_CaptureBuffer != null)
                {
                    m_CaptureBuffer.Release();
                    UnityHelpers.Destroy(m_CaptureBuffer);
                    m_CaptureBuffer = null;
                }
                if (m_CopyMaterial != null)
                {
                    UnityHelpers.Destroy(m_CopyMaterial);
                    m_CopyMaterial = null;
                }
            }
            base.Dispose(disposing);
        }
    }
}
