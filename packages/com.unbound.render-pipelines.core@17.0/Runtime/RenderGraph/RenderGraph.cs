// Clean-room RenderGraph RendererList creation, defaultResources, and resource metadata queries.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.RendererUtils;

namespace UnityEngine.Rendering.RenderGraphModule
{
    public partial class RenderGraph
    {
        public static readonly int kMaxMRTCount = 8;
        private static readonly List<RenderGraph> s_RegisteredGraphs = new List<RenderGraph>(4);
        private readonly RenderGraphDefaultResources m_DefaultResources = new RenderGraphDefaultResources();

        public RenderGraphDefaultResources defaultResources => m_DefaultResources;
        public static bool isRenderGraphViewerActive => false;

        public void BeginProfilingSampler(ProfilingSampler sampler, string file = "", int line = 0) { }
        public void EndProfilingSampler(ProfilingSampler sampler, string file = "", int line = 0) { }

        public RendererListHandle CreateGizmoRendererList(in Camera camera, in GizmoSubset gizmoSubset)
        {
            var rl = m_CurrentParams.scriptableRenderContext.CreateGizmoRendererList(camera, gizmoSubset);
            return AllocRendererList(rl);
        }

        public RendererListHandle CreateRendererList(in RendererListParams desc)
        {
            var p = desc;
            var rl = m_CurrentParams.scriptableRenderContext.CreateRendererList(ref p);
            return AllocRendererList(rl);
        }

        public RendererListHandle CreateRendererList(in RendererListDesc desc)
        {
            var rl = m_CurrentParams.scriptableRenderContext.CreateRendererList(desc);
            return AllocRendererList(rl);
        }

        public RendererListHandle CreateShadowRendererList(ref ShadowDrawingSettings shadowDrawingSettings)
        {
            var rl = m_CurrentParams.scriptableRenderContext.CreateShadowRendererList(ref shadowDrawingSettings);
            return AllocRendererList(rl);
        }

        public RendererListHandle CreateSkyboxRendererList(in Camera camera)
        {
            var rl = m_CurrentParams.scriptableRenderContext.CreateSkyboxRendererList(camera);
            return AllocRendererList(rl);
        }

        public RendererListHandle CreateSkyboxRendererList(in Camera camera, Matrix4x4 projectionMatrix, Matrix4x4 viewMatrix)
        {
            var rl = m_CurrentParams.scriptableRenderContext.CreateSkyboxRendererList(camera, projectionMatrix, viewMatrix);
            return AllocRendererList(rl);
        }

        public RendererListHandle CreateSkyboxRendererList(in Camera camera, Matrix4x4 projectionMatrixL, Matrix4x4 viewMatrixL, Matrix4x4 projectionMatrixR, Matrix4x4 viewMatrixR)
        {
            var rl = m_CurrentParams.scriptableRenderContext.CreateSkyboxRendererList(camera, projectionMatrixL, viewMatrixL, projectionMatrixR, viewMatrixR);
            return AllocRendererList(rl);
        }

        public RendererListHandle CreateUIOverlayRendererList(in Camera camera)
        {
            var rl = m_CurrentParams.scriptableRenderContext.CreateUIOverlayRendererList(camera);
            return AllocRendererList(rl);
        }

        public RendererListHandle CreateUIOverlayRendererList(in Camera camera, in UISubset uiSubset)
        {
            var rl = m_CurrentParams.scriptableRenderContext.CreateUIOverlayRendererList(camera, uiSubset);
            return AllocRendererList(rl);
        }

        public RendererListHandle CreateWireOverlayRendererList(in Camera camera)
        {
            var rl = m_CurrentParams.scriptableRenderContext.CreateWireOverlayRendererList(camera);
            return AllocRendererList(rl);
        }

        public BufferDesc GetBufferDesc(in BufferHandle graphicsBuffer)
        {
            return GetBufferDescInternal(graphicsBuffer.m_Index);
        }

        public static List<RenderGraph> GetRegisteredRenderGraphs() => s_RegisteredGraphs;

        public RenderTargetInfo GetRenderTargetInfo(TextureHandle texture)
        {
            return GetRenderTargetInfoInternal(texture.m_Index);
        }

        public TextureDesc GetTextureDesc(TextureHandle texture)
        {
            return GetTextureDescInternal(texture.m_Index);
        }

        public RayTracingAccelerationStructureHandle ImportRayTracingAccelerationStructure(in RayTracingAccelerationStructure accelStruct, string name = default) => default;
        public void RefreshSharedTextureDesc(TextureHandle handle, in TextureDesc desc) { }

        public void RegisterDebug(DebugUI.Panel panel = default)
        {
            if (!s_RegisteredGraphs.Contains(this))
                s_RegisteredGraphs.Add(this);
        }

        public void UnRegisterDebug()
        {
            s_RegisteredGraphs.Remove(this);
        }
    }
}
