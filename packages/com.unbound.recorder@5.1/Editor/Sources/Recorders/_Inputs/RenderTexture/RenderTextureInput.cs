// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    internal class RenderTextureInput : BaseRenderTextureInput
    {
        private Material m_CopyMaterial;

        protected internal override void BeginRecording(RecordingSession session)
        {
            base.BeginRecording(session);
            var s = settings as RenderTextureInputSettings;
            if (s == null || s.RenderTexture == null)
                return;

            OutputWidth = s.RenderTexture.width;
            OutputHeight = s.RenderTexture.height;

            var desc = s.RenderTexture.descriptor;
            desc.depthBufferBits = 0;
            desc.msaaSamples = 1;
            OutputRenderTexture = new RenderTexture(desc) { hideFlags = HideFlags.HideAndDontSave };
            OutputRenderTexture.Create();

            var shader = Shader.Find("Hidden/RenderTextureCopy");
            if (shader != null)
                m_CopyMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        protected internal override void NewFrameReady(RecordingSession session)
        {
            base.NewFrameReady(session);
            var s = settings as RenderTextureInputSettings;
            if (s == null || s.RenderTexture == null || OutputRenderTexture == null)
                return;

            if (m_CopyMaterial != null && s.FlipFinalOutput)
            {
                m_CopyMaterial.EnableKeyword("VERTICAL_FLIP");
                m_CopyMaterial.DisableKeyword("SRGB_CONVERSION");
                m_CopyMaterial.DisableKeyword("LINEAR_CONVERSION");
                Graphics.Blit(s.RenderTexture, OutputRenderTexture, m_CopyMaterial);
            }
            else
            {
                Graphics.Blit(s.RenderTexture, OutputRenderTexture);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && m_CopyMaterial != null)
            {
                UnityHelpers.Destroy(m_CopyMaterial);
                m_CopyMaterial = null;
            }
            base.Dispose(disposing);
        }
    }
}
