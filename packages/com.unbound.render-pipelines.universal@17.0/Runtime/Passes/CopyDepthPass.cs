// Clean-room Unbound Universal RP (17.0) CopyDepthPass supporting _OUTPUT_DEPTH and RenderGraph.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace UnityEngine.Rendering.Universal.Internal
{
    public partial class CopyDepthPass : global::UnityEngine.Rendering.Universal.ScriptableRenderPass
    {
        private static readonly int s_ZWriteId = Shader.PropertyToID("_ZWrite");
        private static readonly int s_ColorMaskId = Shader.PropertyToID("_ColorMask");
        private static readonly int s_CameraDepthAttachmentId = Shader.PropertyToID("_CameraDepthAttachment");
        private static readonly int s_CameraDepthTextureId = Shader.PropertyToID("_CameraDepthTexture");
        private const string k_KwOutputDepth = "_OUTPUT_DEPTH";

        private Shader m_CopyDepthShader;
        private Material m_CopyDepthColorMaterial;
        private Material m_CopyDepthToDepthMaterial;
        private bool m_CopyToDepth;
        private bool m_ShouldClear;
        private RTHandle m_Source;
        private RTHandle m_Destination;

        private sealed class CopyDepthPassData
        {
            public CopyDepthPass pass;
            public TextureHandle source;
            public TextureHandle destination;
            public bool copyToDepth;
            public bool bindAsCameraDepth;
        }

        internal bool CopyToDepth
        {
            get => m_CopyToDepth;
            set => m_CopyToDepth = value;
        }

        public CopyDepthPass(
            global::UnityEngine.Rendering.Universal.RenderPassEvent evt,
            global::UnityEngine.Shader copyDepthShader,
            bool shouldClear = false,
            bool copyToDepth = false,
            bool copyResolvedDepth = false,
            string customPassName = null)
        {
            renderPassEvent = evt;
            m_CopyDepthShader = copyDepthShader;
            m_ShouldClear = shouldClear;
            m_CopyToDepth = copyToDepth;
            if (copyDepthShader != null)
                InitMaterials(copyDepthShader);
        }

        private void InitMaterials(Shader sh)
        {
            if (m_CopyDepthColorMaterial == null)
            {
                m_CopyDepthColorMaterial = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                m_CopyDepthColorMaterial.DisableKeyword(k_KwOutputDepth);
                m_CopyDepthColorMaterial.SetFloat(s_ZWriteId, 0f);
                m_CopyDepthColorMaterial.SetFloat(s_ColorMaskId, 8f);
            }
            if (m_CopyDepthToDepthMaterial == null)
            {
                m_CopyDepthToDepthMaterial = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                m_CopyDepthToDepthMaterial.EnableKeyword(k_KwOutputDepth);
                m_CopyDepthToDepthMaterial.SetFloat(s_ZWriteId, 1f);
                m_CopyDepthToDepthMaterial.SetFloat(s_ColorMaskId, 0f);
            }
        }

        private bool EnsureMaterials()
        {
            if (m_CopyDepthColorMaterial == null || m_CopyDepthToDepthMaterial == null)
            {
                var sh = m_CopyDepthShader != null ? m_CopyDepthShader : Shader.Find("Hidden/Universal Render Pipeline/CopyDepth");
                if (sh != null)
                    InitMaterials(sh);
            }
            return m_CopyDepthColorMaterial != null && m_CopyDepthToDepthMaterial != null;
        }

        public void Dispose()
        {
            if (m_CopyDepthColorMaterial != null)
            {
                CoreUtils.Destroy(m_CopyDepthColorMaterial);
                m_CopyDepthColorMaterial = null;
            }
            if (m_CopyDepthToDepthMaterial != null)
            {
                CoreUtils.Destroy(m_CopyDepthToDepthMaterial);
                m_CopyDepthToDepthMaterial = null;
            }
        }

        internal void ExecuteCopy(CommandBuffer cmd, RenderTexture source, RenderTexture destination, bool copyToDepth)
        {
            if (source == null || destination == null || !EnsureMaterials())
                return;

            Material mat = copyToDepth ? m_CopyDepthToDepthMaterial : m_CopyDepthColorMaterial;
            cmd.SetGlobalTexture(s_CameraDepthAttachmentId, source);
            cmd.SetRenderTarget(destination);
            cmd.SetViewport(new Rect(0, 0, destination.width, destination.height));
            if (m_ShouldClear)
                cmd.ClearRenderTarget(copyToDepth, !copyToDepth, Color.black);
            cmd.Blit(source, destination, mat, 0);
        }

        public override void Execute(global::UnityEngine.Rendering.ScriptableRenderContext context, ref global::UnityEngine.Rendering.Universal.RenderingData renderingData)
        {
            if (m_Source?.rt == null || m_Destination?.rt == null)
                return;
            var cmd = CommandBufferPool.Get("CopyDepth");
            try
            {
                ExecuteCopy(cmd, m_Source.rt, m_Destination.rt, m_CopyToDepth);
                context.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                CommandBufferPool.Release(cmd);
            }
        }

        public override void OnCameraCleanup(global::UnityEngine.Rendering.CommandBuffer cmd) { }
        public override void OnCameraSetup(global::UnityEngine.Rendering.CommandBuffer cmd, ref global::UnityEngine.Rendering.Universal.RenderingData renderingData) { }

        public void Render(global::UnityEngine.Rendering.RenderGraphModule.RenderGraph renderGraph, global::UnityEngine.Rendering.ContextContainer frameData, global::UnityEngine.Rendering.RenderGraphModule.TextureHandle destination, global::UnityEngine.Rendering.RenderGraphModule.TextureHandle source, bool bindAsCameraDepth = false, string passName = "Copy Depth")
        {
            var resourceData = frameData != null && frameData.Contains<UniversalResourceData>() ? frameData.Get<UniversalResourceData>() : null;
            var cameraData = frameData != null && frameData.Contains<UniversalCameraData>() ? frameData.Get<UniversalCameraData>() : null;
            Render(renderGraph, destination, source, resourceData, cameraData, bindAsCameraDepth, passName);
        }

        public void Render(global::UnityEngine.Rendering.RenderGraphModule.RenderGraph renderGraph, global::UnityEngine.Rendering.RenderGraphModule.TextureHandle destination, global::UnityEngine.Rendering.RenderGraphModule.TextureHandle source, global::UnityEngine.Rendering.Universal.UniversalResourceData resourceData, global::UnityEngine.Rendering.Universal.UniversalCameraData cameraData, bool bindAsCameraDepth = false, string passName = "Copy Depth")
        {
            if (renderGraph == null || !source.IsValid() || !destination.IsValid())
                return;

            using (var builder = renderGraph.AddUnsafePass<CopyDepthPassData>(string.IsNullOrEmpty(passName) ? "Copy Depth" : passName, out var passData))
            {
                passData.pass = this;
                passData.source = source;
                passData.destination = destination;
                passData.copyToDepth = m_CopyToDepth;
                passData.bindAsCameraDepth = bindAsCameraDepth;

                builder.UseTexture(source, AccessFlags.Read);
                builder.UseTexture(destination, AccessFlags.Write);
                builder.AllowPassCulling(false);
                if (bindAsCameraDepth)
                    builder.SetGlobalTextureAfterPass(destination, s_CameraDepthTextureId);

                builder.SetRenderFunc(static (CopyDepthPassData data, UnsafeGraphContext ctx) =>
                {
                    var cmd = CommandBufferHelpers.GetNativeCommandBuffer(ctx.cmd);
                    RTHandle srcHandle = data.source;
                    RTHandle dstHandle = data.destination;
                    RenderTexture srcRt = srcHandle != null ? srcHandle.rt : null;
                    RenderTexture dstRt = dstHandle != null ? dstHandle.rt : null;
                    if (srcRt != null && dstRt != null)
                    {
                        data.pass.ExecuteCopy(cmd, srcRt, dstRt, data.copyToDepth);
                        if (data.bindAsCameraDepth)
                            cmd.SetGlobalTexture(s_CameraDepthTextureId, dstRt);
                    }
                });
            }
        }

        public void Setup(global::UnityEngine.Rendering.RTHandle source, global::UnityEngine.Rendering.RTHandle destination)
        {
            m_Source = source;
            m_Destination = destination;
        }
    }
}
