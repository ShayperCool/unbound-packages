// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEditor.Recorder.Input
{
    internal class Camera360Input : BaseRenderTextureInput
    {
        private RenderTexture m_CubemapLeft;
        private RenderTexture m_CubemapRight;
        private RenderTexture m_EquirectTemp;
        private TextureFlipper m_Flipper;

        protected internal override void BeginRecording(RecordingSession session)
        {
            base.BeginRecording(session);
            var s = settings as Camera360InputSettings;
            OutputWidth = s != null ? Mathf.Max(1, s.OutputWidth) : 1024;
            OutputHeight = s != null ? Mathf.Max(1, s.OutputHeight) : 2048;
            int cubeSize = s != null ? Mathf.NextPowerOfTwo(Mathf.Max(16, s.MapSize)) : 1024;

            m_CubemapLeft = CreateCubemapTarget(cubeSize);
            if (s != null && s.RenderStereo)
                m_CubemapRight = CreateCubemapTarget(cubeSize);

            m_EquirectTemp = new RenderTexture(OutputWidth, OutputHeight, 0, RenderTextureFormat.ARGB32)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            m_EquirectTemp.Create();

            OutputRenderTexture = new RenderTexture(OutputWidth, OutputHeight, 0, RenderTextureFormat.ARGB32)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            OutputRenderTexture.Create();

            m_Flipper = new TextureFlipper();
        }

        protected internal override void NewFrameReady(RecordingSession session)
        {
            base.NewFrameReady(session);
            var s = settings as Camera360InputSettings;
            if (s == null || OutputRenderTexture == null || m_CubemapLeft == null)
                return;

            var cam = CameraCapture.FindCamera(s.Source, s.CameraTag);
            if (cam == null)
                return;

            float prevSep = cam.stereoSeparation;
            try
            {
                cam.stereoSeparation = s.StereoSeparation;
                if (s.RenderStereo && m_CubemapRight != null)
                {
                    cam.RenderToCubemap(m_CubemapLeft, 63, Camera.MonoOrStereoscopicEye.Left);
                    cam.RenderToCubemap(m_CubemapRight, 63, Camera.MonoOrStereoscopicEye.Right);
                    m_CubemapLeft.ConvertToEquirect(m_EquirectTemp, Camera.MonoOrStereoscopicEye.Left);
                    m_CubemapRight.ConvertToEquirect(m_EquirectTemp, Camera.MonoOrStereoscopicEye.Right);
                }
                else
                {
                    cam.RenderToCubemap(m_CubemapLeft, 63, Camera.MonoOrStereoscopicEye.Mono);
                    m_CubemapLeft.ConvertToEquirect(m_EquirectTemp, Camera.MonoOrStereoscopicEye.Mono);
                }
            }
            finally
            {
                cam.stereoSeparation = prevSep;
            }

            if (s.FlipFinalOutput && m_Flipper != null)
            {
                var flipped = m_Flipper.Flip(m_EquirectTemp);
                Graphics.Blit(flipped, OutputRenderTexture);
            }
            else
            {
                Graphics.Blit(m_EquirectTemp, OutputRenderTexture);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ReleaseTarget(ref m_CubemapLeft);
                ReleaseTarget(ref m_CubemapRight);
                ReleaseTarget(ref m_EquirectTemp);
                m_Flipper?.Dispose();
                m_Flipper = null;
            }
            base.Dispose(disposing);
        }

        private static RenderTexture CreateCubemapTarget(int size)
        {
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32)
            {
                dimension = TextureDimension.Cube,
                hideFlags = HideFlags.HideAndDontSave
            };
            rt.Create();
            return rt;
        }

        private static void ReleaseTarget(ref RenderTexture rt)
        {
            if (rt != null)
            {
                rt.Release();
                UnityHelpers.Destroy(rt);
                rt = null;
            }
        }
    }
}
