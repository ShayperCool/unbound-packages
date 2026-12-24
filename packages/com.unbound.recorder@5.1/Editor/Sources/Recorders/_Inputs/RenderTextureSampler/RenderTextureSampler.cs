// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder.Input
{
    internal class RenderTextureSampler : BaseRenderTextureInput
    {
        private RenderTexture m_SuperTarget;
        private RenderTexture m_AccumTarget;
        private RenderTexture m_AccumSwap;
        private Material m_SuperMaterial;
        private Material m_AccumMaterial;
        private Material m_NormalizeMaterial;

        protected internal override void BeginRecording(RecordingSession session)
        {
            base.BeginRecording(session);
            var s = settings as RenderTextureSamplerSettings;
            OutputWidth = s != null ? Mathf.Max(1, s.OutputWidth) : 1280;
            OutputHeight = s != null ? Mathf.Max(1, s.OutputHeight) : 720;
            int renderW = s != null ? Mathf.Max(1, s.RenderWidth) : OutputWidth;
            int renderH = s != null ? Mathf.Max(1, s.RenderHeight) : OutputHeight;

            var rtFormat = (s != null && s.ColorSpace == ColorSpace.Linear) ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32;
            m_SuperTarget = new RenderTexture(renderW, renderH, 24, rtFormat) { hideFlags = HideFlags.HideAndDontSave };
            m_SuperTarget.Create();

            m_AccumTarget = new RenderTexture(OutputWidth, OutputHeight, 0, RenderTextureFormat.ARGBHalf) { hideFlags = HideFlags.HideAndDontSave };
            m_AccumTarget.Create();

            m_AccumSwap = new RenderTexture(OutputWidth, OutputHeight, 0, RenderTextureFormat.ARGBHalf) { hideFlags = HideFlags.HideAndDontSave };
            m_AccumSwap.Create();

            OutputRenderTexture = new RenderTexture(OutputWidth, OutputHeight, 0, rtFormat) { hideFlags = HideFlags.HideAndDontSave };
            OutputRenderTexture.Create();

            var superShader = Shader.Find("Hidden/Volund/BS4SuperShader");
            if (superShader != null)
                m_SuperMaterial = new Material(superShader) { hideFlags = HideFlags.HideAndDontSave };

            var accumShader = Shader.Find("Hidden/BeautyShot/Accumulate");
            if (accumShader != null)
                m_AccumMaterial = new Material(accumShader) { hideFlags = HideFlags.HideAndDontSave };

            var normShader = Shader.Find("Hidden/BeautyShot/Normalize");
            if (normShader != null)
                m_NormalizeMaterial = new Material(normShader) { hideFlags = HideFlags.HideAndDontSave };
        }

        protected internal override void NewFrameReady(RecordingSession session)
        {
            base.NewFrameReady(session);
            var s = settings as RenderTextureSamplerSettings;
            if (s == null || OutputRenderTexture == null || m_SuperTarget == null)
                return;

            var cam = CameraCapture.FindCamera(s.source, s.CameraTag);
            if (cam == null)
                return;

            int samples = Mathf.Max(1, (int)s.SuperSampling);
            if (samples == 1 || m_AccumMaterial == null || m_NormalizeMaterial == null)
            {
                CameraCapture.RenderCameraToTarget(cam, m_SuperTarget, s.RecordTransparency);
                DownsampleToOutput(m_SuperTarget, OutputRenderTexture, s);
                return;
            }

            // Clear accumulation buffer
            using (new RenderTextureActiveGuard(m_AccumTarget))
            {
                GL.Clear(true, true, Color.clear);
            }

            Matrix4x4 origProj = cam.projectionMatrix;
            try
            {
                float weight = 1.0f / samples;
                for (int i = 0; i < samples; i++)
                {
                    Vector2 jitter = HammersleySequence.Sample(i, samples);
                    Matrix4x4 jittered = origProj;
                    jittered.m02 += (jitter.x * 2.0f) / m_SuperTarget.width;
                    jittered.m12 += (jitter.y * 2.0f) / m_SuperTarget.height;
                    cam.projectionMatrix = jittered;

                    CameraCapture.RenderCameraToTarget(cam, m_SuperTarget, s.RecordTransparency);

                    m_AccumMaterial.SetTexture("_PreviousTexture", m_AccumTarget);
                    m_AccumMaterial.SetFloat("_OfsX", 0.0f);
                    m_AccumMaterial.SetFloat("_OfsY", 0.0f);
                    m_AccumMaterial.SetFloat("_Width", 1.0f);
                    m_AccumMaterial.SetFloat("_Height", 1.0f);
                    m_AccumMaterial.SetFloat("_Scale", weight);
                    Graphics.Blit(m_SuperTarget, m_AccumSwap, m_AccumMaterial);

                    var tmp = m_AccumTarget;
                    m_AccumTarget = m_AccumSwap;
                    m_AccumSwap = tmp;
                }
            }
            finally
            {
                cam.projectionMatrix = origProj;
            }

            m_NormalizeMaterial.SetFloat("_NormalizationFactor", 1.0f);
            ConfigureKeywords(m_NormalizeMaterial, s);
            Graphics.Blit(m_AccumTarget, OutputRenderTexture, m_NormalizeMaterial);
        }

        private void DownsampleToOutput(RenderTexture src, RenderTexture dst, RenderTextureSamplerSettings s)
        {
            if (m_SuperMaterial != null)
            {
                m_SuperMaterial.SetFloat("_KernelCosPower", s.superKernelPower);
                m_SuperMaterial.SetFloat("_KernelScale", s.superKernelScale);
                m_SuperMaterial.SetVector("_Target_TexelSize", new Vector4(1.0f / dst.width, 1.0f / dst.height, dst.width, dst.height));
                ConfigureKeywords(m_SuperMaterial, s);
                Graphics.Blit(src, dst, m_SuperMaterial);
            }
            else
            {
                Graphics.Blit(src, dst);
            }
        }

        private static void ConfigureKeywords(Material mat, RenderTextureSamplerSettings s)
        {
            if (s.FlipFinalOutput)
                mat.EnableKeyword("VERTICAL_FLIP");
            else
                mat.DisableKeyword("VERTICAL_FLIP");

            mat.DisableKeyword("SRGB_CONVERSION");
            mat.DisableKeyword("LINEAR_CONVERSION");
            if (QualitySettings.activeColorSpace == ColorSpace.Linear && s.ColorSpace == ColorSpace.Gamma)
                mat.EnableKeyword("SRGB_CONVERSION");
            else if (QualitySettings.activeColorSpace == ColorSpace.Gamma && s.ColorSpace == ColorSpace.Linear)
                mat.EnableKeyword("LINEAR_CONVERSION");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ReleaseRT(ref m_SuperTarget);
                ReleaseRT(ref m_AccumTarget);
                ReleaseRT(ref m_AccumSwap);
                DestroyMat(ref m_SuperMaterial);
                DestroyMat(ref m_AccumMaterial);
                DestroyMat(ref m_NormalizeMaterial);
            }
            base.Dispose(disposing);
        }

        private static void ReleaseRT(ref RenderTexture rt)
        {
            if (rt != null)
            {
                rt.Release();
                UnityHelpers.Destroy(rt);
                rt = null;
            }
        }

        private static void DestroyMat(ref Material mat)
        {
            if (mat != null)
            {
                UnityHelpers.Destroy(mat);
                mat = null;
            }
        }
    }
}
