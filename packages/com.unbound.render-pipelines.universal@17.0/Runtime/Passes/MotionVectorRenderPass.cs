using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    internal sealed class MotionVectorRenderPass : ScriptableRenderPass, IDisposable
    {
        private static readonly ShaderTagId s_MotionVectorsTag = new ShaderTagId("MotionVectors");
        private static readonly int s_MotionVectorTexId = Shader.PropertyToID("_MotionVectorTexture");
        private static readonly int s_PrevViewProjId = Shader.PropertyToID("_PrevViewProjMatrix");
        private static readonly int s_NonJitteredViewProjId = Shader.PropertyToID("_NonJitteredViewProjMatrix");
        private static readonly int s_MotionInvViewProjId = Shader.PropertyToID("_MotionInvViewProj");
        private static readonly int s_MotionReversedZId = Shader.PropertyToID("_MotionReversedZ");

        private RenderTexture m_MotionVectorRT;
        private int m_Width;
        private int m_Height;
        private Material m_CameraMotionMat;

        internal RenderTexture MotionVectorTexture => m_MotionVectorRT;

        public MotionVectorRenderPass()
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        }

        private bool EnsureResources(int w, int h)
        {
            if (m_CameraMotionMat == null)
            {
                var sh = Shader.Find("Hidden/Universal Render Pipeline/CameraMotionVectors");
                if (sh != null)
                    m_CameraMotionMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (m_CameraMotionMat == null)
                return false;

            int rw = Mathf.Max(8, w);
            int rh = Mathf.Max(8, h);
            if (m_MotionVectorRT == null || m_Width != rw || m_Height != rh || !m_MotionVectorRT.IsCreated())
            {
                if (m_MotionVectorRT != null)
                {
                    m_MotionVectorRT.Release();
                    CoreUtils.Destroy(m_MotionVectorRT);
                }
                var desc = new RenderTextureDescriptor(rw, rh, GraphicsFormat.R16G16_SFloat, GraphicsFormat.None)
                {
                    useMipMap = false,
                    autoGenerateMips = false,
                };
                m_MotionVectorRT = new RenderTexture(desc)
                {
                    name = "_MotionVectorTexture",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                m_MotionVectorRT.Create();
                m_Width = rw;
                m_Height = rh;
            }
            return true;
        }

        internal RenderTexture ExecuteMotionVectors(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            Camera camera,
            ref CullingResults cullResults,
            RenderTexture depthRT,
            Matrix4x4 nonJitteredProj,
            Matrix4x4 jitteredProj,
            ref Matrix4x4? previousViewProjection,
            int w,
            int h)
        {
            if (camera == null || depthRT == null || !EnsureResources(w, h))
                return null;

            Matrix4x4 viewMat = camera.worldToCameraMatrix;
            Matrix4x4 currNonJitteredVP = GL.GetGPUProjectionMatrix(nonJitteredProj, true) * viewMat;
            Matrix4x4 prevVP = previousViewProjection ?? currNonJitteredVP;

            // Depth buffer was rendered with jitteredProj; unproject with (jitteredProj * viewMat).inverse
            // so world-space reconstruction is free of sub-pixel jitter error before reprojecting with unjittered VP.
            Matrix4x4 invVP = (jitteredProj * viewMat).inverse;

            cmd.SetGlobalMatrix(s_NonJitteredViewProjId, currNonJitteredVP);
            cmd.SetGlobalMatrix(s_PrevViewProjId, prevVP);
            cmd.SetGlobalMatrix(s_MotionInvViewProjId, invVP);
            cmd.SetGlobalFloat(s_MotionReversedZId, SystemInfo.usesReversedZBuffer ? 1f : 0f);

            // 1. Camera fullscreen motion vectors
            cmd.SetRenderTarget(m_MotionVectorRT);
            cmd.SetViewport(new Rect(0, 0, m_Width, m_Height));
            cmd.ClearRenderTarget(false, true, Color.clear);
            cmd.Blit(depthRT, m_MotionVectorRT, m_CameraMotionMat, 0);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            // 2. Per-object MotionVectors pass (depth-tested against depthRT)
            context.SetupCameraProperties(camera);
            cmd.SetRenderTarget(m_MotionVectorRT.colorBuffer, depthRT.depthBuffer);
            cmd.SetViewport(new Rect(0, 0, m_Width, m_Height));
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            var sort = new SortingSettings(camera) { criteria = SortingCriteria.CommonOpaque };
            var draw = new DrawingSettings(s_MotionVectorsTag, sort)
            {
                enableInstancing = true,
                perObjectData = PerObjectData.MotionVectors,
            };
            var filter = new FilteringSettings(RenderQueueRange.opaque, camera.cullingMask);
            context.DrawRenderers(cullResults, ref draw, ref filter);

            cmd.SetGlobalTexture(s_MotionVectorTexId, m_MotionVectorRT);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            previousViewProjection = currNonJitteredVP;
            return m_MotionVectorRT;
        }

        public void Dispose()
        {
            if (m_MotionVectorRT != null)
            {
                m_MotionVectorRT.Release();
                CoreUtils.Destroy(m_MotionVectorRT);
                m_MotionVectorRT = null;
            }
            if (m_CameraMotionMat != null)
            {
                CoreUtils.Destroy(m_CameraMotionMat);
                m_CameraMotionMat = null;
            }
            m_Width = 0;
            m_Height = 0;
        }
    }
}
