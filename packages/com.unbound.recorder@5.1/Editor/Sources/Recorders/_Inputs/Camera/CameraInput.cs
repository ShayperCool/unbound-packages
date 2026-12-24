// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    public class CameraInput : BaseRenderTextureInput
    {
        private Material m_CopyMaterial;
        private RenderTexture m_CameraRenderTarget;

        public CameraInput()
        {
        }

        protected Camera TargetCamera { get; set; }

        protected internal override void BeginRecording(RecordingSession session)
        {
            base.BeginRecording(session);
            var camSettings = settings as CameraInputSettings;
            OutputWidth = camSettings != null ? Mathf.Max(1, camSettings.OutputWidth) : 1280;
            OutputHeight = camSettings != null ? Mathf.Max(1, camSettings.OutputHeight) : 720;

            bool useHdr = session?.settings is ImageRecorderSettings img && img.CaptureHDR;
            var format = useHdr ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32;

            m_CameraRenderTarget = new RenderTexture(OutputWidth, OutputHeight, 24, format)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            m_CameraRenderTarget.Create();

            OutputRenderTexture = new RenderTexture(OutputWidth, OutputHeight, 0, format)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            OutputRenderTexture.Create();

            var shader = Shader.Find("Hidden/Recorder/Inputs/CameraInput/Copy");
            if (shader != null)
                m_CopyMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };

            ResolveTargetCamera();
        }

        protected internal override void NewFrameStarting(RecordingSession session)
        {
            base.NewFrameStarting(session);
            if (TargetCamera == null)
                ResolveTargetCamera();
        }

        protected internal override void NewFrameReady(RecordingSession session)
        {
            base.NewFrameReady(session);
            if (OutputRenderTexture == null || m_CameraRenderTarget == null)
                return;

            if (TargetCamera == null)
                ResolveTargetCamera();

            var camSettings = settings as CameraInputSettings;
            bool transparency = camSettings != null && camSettings.RecordTransparency;
            bool flip = camSettings != null && camSettings.FlipFinalOutput;

            if (TargetCamera != null)
                CameraCapture.RenderCameraToTarget(TargetCamera, m_CameraRenderTarget, transparency);

            if (m_CopyMaterial != null)
            {
                if (transparency)
                    m_CopyMaterial.EnableKeyword("TRANSPARENCY_ON");
                else
                    m_CopyMaterial.DisableKeyword("TRANSPARENCY_ON");

                if (flip)
                    m_CopyMaterial.EnableKeyword("VERTICAL_FLIP");
                else
                    m_CopyMaterial.DisableKeyword("VERTICAL_FLIP");

                Graphics.Blit(m_CameraRenderTarget, OutputRenderTexture, m_CopyMaterial);
            }
            else
            {
                Graphics.Blit(m_CameraRenderTarget, OutputRenderTexture);
            }
        }

        protected internal override void EndRecording(RecordingSession session)
        {
            ReleaseLocalResources();
            base.EndRecording(session);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ReleaseLocalResources();
            base.Dispose(disposing);
        }

        private void ResolveTargetCamera()
        {
            var camSettings = settings as CameraInputSettings;
            if (camSettings != null)
                TargetCamera = CameraCapture.FindCamera(camSettings.Source, camSettings.CameraTag);
        }

        private void ReleaseLocalResources()
        {
            if (m_CameraRenderTarget != null)
            {
                m_CameraRenderTarget.Release();
                UnityHelpers.Destroy(m_CameraRenderTarget);
                m_CameraRenderTarget = null;
            }
            if (m_CopyMaterial != null)
            {
                UnityHelpers.Destroy(m_CopyMaterial);
                m_CopyMaterial = null;
            }
            TargetCamera = null;
        }
    }
}
