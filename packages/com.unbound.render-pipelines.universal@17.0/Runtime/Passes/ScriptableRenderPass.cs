using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace UnityEngine.Rendering.Universal
{
    public abstract partial class ScriptableRenderPass : IRenderGraphRecorder
    {
        public static RTHandle k_CameraTarget = RTHandles.Alloc(BuiltinRenderTextureType.CameraTarget);

        private ClearFlag m_ClearFlag = ClearFlag.None;
        private Color m_ClearColor = Color.black;
        private RTHandle m_ColorAttachmentHandle;
        private RTHandle[] m_ColorAttachmentHandles;
        private RTHandle m_DepthAttachmentHandle;
        private RenderTargetIdentifier[] m_ColorAttachments;
        private RenderTargetIdentifier m_DepthAttachment;
        private RenderBufferStoreAction[] m_ColorStoreActions;
        private RenderBufferStoreAction m_DepthStoreAction = RenderBufferStoreAction.Store;
        private ScriptableRenderPassInput m_Input = ScriptableRenderPassInput.None;
        private string m_PassName;

        public RenderPassEvent renderPassEvent { get; set; } = RenderPassEvent.AfterRenderingOpaques;
        public bool requiresIntermediateTexture { get; set; }
        public ClearFlag clearFlag => m_ClearFlag;
        public Color clearColor => m_ClearColor;
        public RTHandle colorAttachmentHandle => m_ColorAttachmentHandle;
        public RTHandle[] colorAttachmentHandles => m_ColorAttachmentHandles;
        public RTHandle depthAttachmentHandle => m_DepthAttachmentHandle;
        public RenderTargetIdentifier[] colorAttachment => m_ColorAttachments;
        public RenderTargetIdentifier[] colorAttachments => m_ColorAttachments;
        public RenderTargetIdentifier depthAttachment => m_DepthAttachment;
        public RenderBufferStoreAction[] colorStoreActions => m_ColorStoreActions;
        public RenderBufferStoreAction depthStoreAction => m_DepthStoreAction;
        public ScriptableRenderPassInput input => m_Input;
        protected internal string passName => m_PassName ?? (m_PassName = GetType().Name);
        protected internal ProfilingSampler profilingSampler { get; set; }

        public ScriptableRenderPass()
        {
            renderPassEvent = RenderPassEvent.AfterRenderingOpaques;
        }

        public void ConfigureInput(ScriptableRenderPassInput passInput) => m_Input = passInput;

        public void ConfigureClear(ClearFlag clearFlag, Color clearColor)
        {
            m_ClearFlag = clearFlag;
            m_ClearColor = clearColor;
        }

        public void ConfigureColorStoreAction(RenderBufferStoreAction storeAction, uint attachmentIndex = 0u)
        {
            if (m_ColorStoreActions == null) m_ColorStoreActions = new RenderBufferStoreAction[8];
            if (attachmentIndex < (uint)m_ColorStoreActions.Length) m_ColorStoreActions[attachmentIndex] = storeAction;
        }

        public void ConfigureColorStoreActions(RenderBufferStoreAction[] storeActions) => m_ColorStoreActions = storeActions;
        public void ConfigureDepthStoreAction(RenderBufferStoreAction storeAction) => m_DepthStoreAction = storeAction;

        public void ConfigureTarget(RTHandle colorAttachment)
        {
            m_ColorAttachmentHandle = colorAttachment;
            m_DepthAttachmentHandle = null;
        }

        public void ConfigureTarget(RTHandle colorAttachment, RTHandle depthAttachment)
        {
            m_ColorAttachmentHandle = colorAttachment;
            m_DepthAttachmentHandle = depthAttachment;
        }

        public void ConfigureTarget(RTHandle[] colorAttachments)
        {
            m_ColorAttachmentHandles = colorAttachments;
            m_ColorAttachmentHandle = colorAttachments != null && colorAttachments.Length > 0 ? colorAttachments[0] : null;
        }

        public void ConfigureTarget(RTHandle[] colorAttachments, RTHandle depthAttachment)
        {
            ConfigureTarget(colorAttachments);
            m_DepthAttachmentHandle = depthAttachment;
        }

        public void ConfigureTarget(RenderTargetIdentifier colorAttachment)
        {
            if (m_ColorAttachments == null || m_ColorAttachments.Length != 1)
                m_ColorAttachments = new RenderTargetIdentifier[1];
            m_ColorAttachments[0] = colorAttachment;
        }

        public void ConfigureTarget(RenderTargetIdentifier colorAttachment, RenderTargetIdentifier depthAttachment)
        {
            ConfigureTarget(colorAttachment);
            m_DepthAttachment = depthAttachment;
        }

        public void ConfigureTarget(RenderTargetIdentifier[] colorAttachments) => m_ColorAttachments = colorAttachments;

        public void ConfigureTarget(RenderTargetIdentifier[] colorAttachments, RenderTargetIdentifier depthAttachment)
        {
            m_ColorAttachments = colorAttachments;
            m_DepthAttachment = depthAttachment;
        }

        public void ResetTarget()
        {
            m_ColorAttachmentHandle = null;
            m_ColorAttachmentHandles = null;
            m_DepthAttachmentHandle = null;
            m_ColorAttachments = null;
            m_DepthAttachment = default;
        }

        public void Blit(CommandBuffer cmd, RTHandle source, RTHandle destination, Material material = null, int passIndex = 0)
        {
            if (cmd == null) return;
            if (material != null) cmd.Blit(source, destination, material, passIndex);
            else cmd.Blit(source, destination);
        }

        public void Blit(CommandBuffer cmd, RenderTargetIdentifier source, RenderTargetIdentifier destination, Material material = null, int passIndex = 0)
        {
            if (cmd == null) return;
            if (material != null) cmd.Blit(source, destination, material, passIndex);
            else cmd.Blit(source, destination);
        }

        public void Blit(CommandBuffer cmd, ref RenderingData data, Material material, int passIndex = 0)
        {
            if (cmd == null || material == null) return;
            cmd.Blit(BuiltinRenderTextureType.CurrentActive, BuiltinRenderTextureType.CurrentActive, material, passIndex);
        }

        public void Blit(CommandBuffer cmd, ref RenderingData data, RTHandle source, Material material, int passIndex = 0)
        {
            if (cmd == null || material == null) return;
            cmd.Blit(source, BuiltinRenderTextureType.CurrentActive, material, passIndex);
        }

        public DrawingSettings CreateDrawingSettings(ShaderTagId shaderTagId, ref RenderingData renderingData, SortingCriteria sortingCriteria)
        {
            var sortingSettings = new SortingSettings(renderingData.cameraData.camera) { criteria = sortingCriteria };
            var ds = new DrawingSettings(shaderTagId, sortingSettings)
            {
                perObjectData = renderingData.perObjectData,
                mainLightIndex = renderingData.lightData.mainLightIndex,
                enableDynamicBatching = renderingData.supportsDynamicBatching,
                enableInstancing = true,
            };
            return ds;
        }

        public DrawingSettings CreateDrawingSettings(List<ShaderTagId> shaderTagIdList, ref RenderingData renderingData, SortingCriteria sortingCriteria)
        {
            var ds = CreateDrawingSettings(shaderTagIdList != null && shaderTagIdList.Count > 0 ? shaderTagIdList[0] : ShaderTagId.none, ref renderingData, sortingCriteria);
            if (shaderTagIdList != null)
            {
                for (int i = 1; i < shaderTagIdList.Count; i++)
                    ds.SetShaderPassName(i, shaderTagIdList[i]);
            }
            return ds;
        }

        public DrawingSettings CreateDrawingSettings(ShaderTagId shaderTagId, UniversalRenderingData renderingData, UniversalCameraData cameraData, UniversalLightData lightData, SortingCriteria sortingCriteria)
        {
            var sortingSettings = new SortingSettings(cameraData.camera) { criteria = sortingCriteria };
            return new DrawingSettings(shaderTagId, sortingSettings)
            {
                perObjectData = renderingData.perObjectData,
                mainLightIndex = lightData.mainLightIndex,
                enableDynamicBatching = renderingData.supportsDynamicBatching,
                enableInstancing = true,
            };
        }

        public DrawingSettings CreateDrawingSettings(List<ShaderTagId> shaderTagIdList, UniversalRenderingData renderingData, UniversalCameraData cameraData, UniversalLightData lightData, SortingCriteria sortingCriteria)
        {
            var ds = CreateDrawingSettings(shaderTagIdList != null && shaderTagIdList.Count > 0 ? shaderTagIdList[0] : ShaderTagId.none, renderingData, cameraData, lightData, sortingCriteria);
            if (shaderTagIdList != null)
            {
                for (int i = 1; i < shaderTagIdList.Count; i++)
                    ds.SetShaderPassName(i, shaderTagIdList[i]);
            }
            return ds;
        }

        public virtual void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData) { }
        public virtual void Configure(CommandBuffer cmd, RenderTextureDescriptor cameraTextureDescriptor) { }
        public virtual void Execute(ScriptableRenderContext context, ref RenderingData renderingData) { }
        public virtual void OnCameraCleanup(CommandBuffer cmd) { }
        public virtual void FrameCleanup(CommandBuffer cmd) { }
        public virtual void OnFinishCameraStackRendering(CommandBuffer cmd) { }
        public virtual void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData) { }

        public static bool operator <(ScriptableRenderPass lhs, ScriptableRenderPass rhs) => lhs.renderPassEvent < rhs.renderPassEvent;
        public static bool operator >(ScriptableRenderPass lhs, ScriptableRenderPass rhs) => lhs.renderPassEvent > rhs.renderPassEvent;
    }
}
