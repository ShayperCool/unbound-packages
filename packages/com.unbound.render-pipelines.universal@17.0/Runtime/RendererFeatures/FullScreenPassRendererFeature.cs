using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace UnityEngine.Rendering.Universal
{
    public partial class FullScreenPassRendererFeature : ScriptableRendererFeature, ISerializationCallbackReceiver
    {
        public InjectionPoint injectionPoint = InjectionPoint.AfterRenderingPostProcessing;
        public bool fetchColorBuffer = true;
        public ScriptableRenderPassInput requirements = ScriptableRenderPassInput.None;
        public Material passMaterial;
        public int passIndex = 0;
        public bool bindDepthStencilAttachment = false;

        [SerializeField]
        private Version m_Version = Version.Latest;

        private FullScreenRenderPass m_FullScreenPass;

        public FullScreenPassRendererFeature() { }

        public override void Create()
        {
            if (m_FullScreenPass == null)
                m_FullScreenPass = new FullScreenRenderPass();
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!isActive || passMaterial == null || passMaterial.shader == null)
                return;
            if (passIndex < 0 || passIndex >= passMaterial.passCount)
                return;
            if (string.Equals(passMaterial.shader.name, "Hidden/InternalErrorShader", StringComparison.Ordinal))
                return;

            var camType = renderingData.cameraData.cameraType;
            if (camType == CameraType.Preview || camType == CameraType.Reflection)
                return;

            if (m_FullScreenPass == null)
                m_FullScreenPass = new FullScreenRenderPass();

            m_FullScreenPass.renderPassEvent = (RenderPassEvent)injectionPoint;
            m_FullScreenPass.ConfigureInput(requirements);
            m_FullScreenPass.Setup(passMaterial, passIndex, fetchColorBuffer, bindDepthStencilAttachment);
            renderer.EnqueuePass(m_FullScreenPass);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && m_FullScreenPass != null)
            {
                m_FullScreenPass.Dispose();
                m_FullScreenPass = null;
            }
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize() { }
        void ISerializationCallbackReceiver.OnAfterDeserialize() { }

        private sealed class FullScreenRenderPass : ScriptableRenderPass, IDisposable
        {
            private static readonly int s_BlitTextureId = Shader.PropertyToID("_BlitTexture");
            private static readonly int s_BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");
            private static readonly int s_BlitMipLevelId = Shader.PropertyToID("_BlitMipLevel");
            private static readonly int s_BlitTextureSizeId = Shader.PropertyToID("_BlitTextureSize");
            private static readonly int s_FlipYId = Shader.PropertyToID("_FlipY");

            private Material m_Material;
            private int m_PassIndex;
            private bool m_FetchColorBuffer;
            private bool m_BindDepthStencil;
            private readonly MaterialPropertyBlock m_PropertyBlock = new MaterialPropertyBlock();
            private RenderTexture m_CopiedColorRT;
            private int m_CopiedW;
            private int m_CopiedH;
            private RenderTextureFormat m_CopiedFmt;

            public void Setup(Material mat, int passIndex, bool fetchColor, bool bindDepth)
            {
                m_Material = mat;
                m_PassIndex = passIndex;
                m_FetchColorBuffer = fetchColor;
                m_BindDepthStencil = bindDepth;
            }

            private RenderTexture EnsureCopyRT(int w, int h, bool hdr)
            {
                var fmt = hdr ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.ARGB32;
                if (m_CopiedColorRT != null && m_CopiedW == w && m_CopiedH == h && m_CopiedFmt == fmt && m_CopiedColorRT.IsCreated())
                    return m_CopiedColorRT;
                if (m_CopiedColorRT != null)
                {
                    m_CopiedColorRT.Release();
                    CoreUtils.Destroy(m_CopiedColorRT);
                }
                m_CopiedColorRT = new RenderTexture(w, h, 0, fmt)
                {
                    name = "_FullScreenPassColorCopy",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                m_CopiedColorRT.Create();
                m_CopiedW = w;
                m_CopiedH = h;
                m_CopiedFmt = fmt;
                return m_CopiedColorRT;
            }

            private sealed class PassData
            {
                public FullScreenRenderPass pass;
                public Camera camera;
                public ScriptableRenderer renderer;
                public int width;
                public int height;
                public bool isHdr;
            }

            private void ExecuteIntoCommandBuffer(
                CommandBuffer cmd,
                Camera cam,
                ScriptableRenderer renderer,
                int w,
                int h,
                bool isHdr)
            {
                if (cmd == null || m_Material == null || m_Material.shader == null || renderer == null || cam == null)
                    return;

                int passIdx = Mathf.Clamp(m_PassIndex, 0, Mathf.Max(0, m_Material.passCount - 1));
                RenderTargetIdentifier colorTarget = renderer.CurrentColorTarget;

                var scaleBias = new Vector4(1f, 1f, 0f, 0f);
                var texSize = new Vector4(w, h, 1f / w, 1f / h);
                m_PropertyBlock.Clear();
                m_PropertyBlock.SetVector(s_BlitScaleBiasId, scaleBias);
                m_PropertyBlock.SetFloat(s_BlitMipLevelId, 0f);
                m_PropertyBlock.SetVector(s_BlitTextureSizeId, texSize);

                cmd.SetGlobalVector(s_BlitScaleBiasId, scaleBias);
                cmd.SetGlobalFloat(s_BlitMipLevelId, 0f);
                cmd.SetGlobalVector(s_BlitTextureSizeId, texSize);

                if (m_FetchColorBuffer)
                {
                    var copyRT = EnsureCopyRT(w, h, isHdr);
                    cmd.Blit(colorTarget, copyRT);
                    m_PropertyBlock.SetTexture(s_BlitTextureId, copyRT);
                    cmd.SetGlobalTexture(s_BlitTextureId, copyRT);
                }

                // Restore camera properties & View/Projection matrices after any internal Blit and refresh inverse VP / screen globals
                // so fullscreen depth-reconstructing ShaderGraph passes read exact UNITY_MATRIX_V & UNITY_MATRIX_I_VP.
                bool renderIntoTexture = colorTarget != BuiltinRenderTextureType.CameraTarget || cam.targetTexture != null;
                cmd.SetupCameraProperties(cam);
                UniversalRenderPipeline.UploadCameraFrameGlobals(cmd, cam, w, h, renderIntoTexture, (float)w / Mathf.Max(1, cam.pixelWidth));
                if (m_BindDepthStencil)
                {
                    RenderTargetIdentifier depthTarget = renderer.CurrentDepthTarget;
                    if (depthTarget == colorTarget)
                        cmd.SetRenderTarget(colorTarget);
                    else
                        cmd.SetRenderTarget(colorTarget, depthTarget);
                }
                else
                {
                    cmd.SetRenderTarget(colorTarget);
                }
                cmd.SetViewport(renderIntoTexture ? new Rect(0, 0, w, h) : cam.pixelRect);
                cmd.DrawProcedural(Matrix4x4.identity, m_Material, passIdx, MeshTopology.Triangles, 3, 1, m_PropertyBlock);
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                if (m_Material == null || m_Material.shader == null || renderGraph == null || frameData == null)
                    return;
                if (!frameData.Contains<UniversalCameraData>())
                    return;

                var camData = frameData.Get<UniversalCameraData>();
                var cam = camData.camera;
                var renderer = camData.renderer;
                if (cam == null || renderer == null)
                    return;

                var desc = camData.cameraTargetDescriptor;
                int w = Mathf.Max(1, desc.width > 0 ? desc.width : cam.pixelWidth);
                int h = Mathf.Max(1, desc.height > 0 ? desc.height : cam.pixelHeight);

                using (var builder = renderGraph.AddUnsafePass<PassData>("FullScreenPass", out var passData))
                {
                    passData.pass = this;
                    passData.camera = cam;
                    passData.renderer = renderer;
                    passData.width = w;
                    passData.height = h;
                    passData.isHdr = camData.isHdrEnabled;
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc(static (PassData data, UnsafeGraphContext ctx) =>
                    {
                        var cmd = CommandBufferHelpers.GetNativeCommandBuffer(ctx.cmd);
                        data.pass.ExecuteIntoCommandBuffer(cmd, data.camera, data.renderer, data.width, data.height, data.isHdr);
                    });
                }
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                if (m_Material == null || m_Material.shader == null)
                    return;
                var renderer = renderingData.cameraData.renderer;
                var cam = renderingData.cameraData.camera;
                if (renderer == null || cam == null)
                    return;

                var desc = renderingData.cameraData.cameraTargetDescriptor;
                int w = Mathf.Max(1, desc.width > 0 ? desc.width : cam.pixelWidth);
                int h = Mathf.Max(1, desc.height > 0 ? desc.height : cam.pixelHeight);

                var cmd = CommandBufferPool.Get("FullScreenPass");
                try
                {
                    context.SetupCameraProperties(cam);
                    ExecuteIntoCommandBuffer(cmd, cam, renderer, w, h, renderingData.cameraData.isHdrEnabled);
                    context.ExecuteCommandBuffer(cmd);
                    cmd.Clear();
                }
                finally
                {
                    CommandBufferPool.Release(cmd);
                }
            }

            public void Dispose()
            {
                if (m_CopiedColorRT != null) { m_CopiedColorRT.Release(); CoreUtils.Destroy(m_CopiedColorRT); m_CopiedColorRT = null; }
                m_CopiedW = 0;
                m_CopiedH = 0;
            }
        }

        public enum InjectionPoint
        {
            BeforeRenderingTransparents = 450,
            BeforeRenderingPostProcessing = 550,
            AfterRenderingPostProcessing = 600,
        }

        internal enum Version
        {
            Uninitialised = -1,
            Initial = 0,
            AddFetchColorBufferCheckbox = 1,
            Count = 2,
            Latest = 1,
        }
    }
}
