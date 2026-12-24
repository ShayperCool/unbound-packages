using System;

namespace UnityEngine.Rendering.PostProcessing
{
    [Serializable]
    sealed class ScalableAO : IAmbientOcclusionMethod
    {
        RenderTexture m_Result;
        PropertySheet m_PropertySheet;
        AmbientOcclusion m_Settings;

        readonly RenderTargetIdentifier[] m_MRT =
        {
            BuiltinRenderTextureType.GBuffer0,
            BuiltinRenderTextureType.CameraTarget
        };

        static readonly int[] s_SampleCounts = { 4, 6, 10, 8, 12 };
        static readonly int k_DepthTexelSize = Shader.PropertyToID("_DepthTexelSize");

        public ScalableAO(AmbientOcclusion settings)
        {
            m_Settings = settings;
        }

        public DepthTextureMode GetCameraFlags()
        {
            return DepthTextureMode.Depth | DepthTextureMode.DepthNormals;
        }

        static RenderTextureFormat GetAOFormat()
        {
            if (SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf))
                return RenderTextureFormat.ARGBHalf;
            return RenderTextureFormat.ARGB32;
        }

        void DoLazyInitialization(PostProcessRenderContext context)
        {
            m_PropertySheet = context.propertySheets.Get(context.resources.shaders.scalableAO);
            int w = Mathf.Max(1, context.width);
            int h = Mathf.Max(1, context.height);
            var fmt = GetAOFormat();

            if (m_Result == null || !m_Result.IsCreated() || m_Result.width != w || m_Result.height != h || m_Result.format != fmt)
            {
                RuntimeUtilities.Destroy(m_Result);
                m_Result = new RenderTexture(w, h, 0, fmt, RenderTextureReadWrite.Linear)
                {
                    hideFlags = HideFlags.DontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                m_Result.Create();
            }
        }

        static void SetProjectionUniforms(PropertySheet sheet, Camera camera)
        {
            if (camera == null)
            {
                sheet.properties.SetVector(ShaderIDs.UVToView, new Vector4(2f, 2f, -1f, -1f));
                sheet.properties.SetVector(ShaderIDs.AOProjInfo, new Vector4(0.3f, 1000f, 0.577f, 0f));
                return;
            }

            float near = camera.nearClipPlane;
            float far = camera.farClipPlane;
            float aspect = Mathf.Max(camera.aspect, 1e-4f);
            if (camera.orthographic)
            {
                float halfH = camera.orthographicSize;
                float halfW = halfH * aspect;
                sheet.properties.SetVector(ShaderIDs.UVToView, new Vector4(2f * halfW, 2f * halfH, -halfW, -halfH));
                sheet.properties.SetVector(ShaderIDs.AOProjInfo, new Vector4(near, far, halfH, 1f));
            }
            else
            {
                float tanHalfFov = Mathf.Tan(0.5f * camera.fieldOfView * Mathf.Deg2Rad);
                float tanHalfFovX = tanHalfFov * aspect;
                sheet.properties.SetVector(ShaderIDs.UVToView, new Vector4(2f * tanHalfFovX, 2f * tanHalfFov, -tanHalfFovX, -tanHalfFov));
                sheet.properties.SetVector(ShaderIDs.AOProjInfo, new Vector4(near, far, tanHalfFov, 0f));
            }
        }

        void Render(PostProcessRenderContext context, CommandBuffer cmd, int occlusionSource)
        {
            DoLazyInitialization(context);
            m_Settings.radius.value = Mathf.Max(m_Settings.radius.value, 1e-4f);

            bool downsampling = m_Settings.quality.value < AmbientOcclusionQuality.High;
            float px = m_Settings.intensity.value;
            float py = m_Settings.radius.value;
            float pz = downsampling ? 0.5f : 1f;
            float pw = s_SampleCounts[(int)m_Settings.quality.value];

            var sheet = m_PropertySheet;
            sheet.ClearKeywords();
            sheet.properties.SetVector(ShaderIDs.AOParams, new Vector4(px, py, pz, pw));
            sheet.properties.SetColor(ShaderIDs.AOColor, m_Settings.color.value);
            sheet.properties.SetVector(k_DepthTexelSize, new Vector4(1f / Mathf.Max(1, context.width), 1f / Mathf.Max(1, context.height), context.width, context.height));
            SetProjectionUniforms(sheet, context.camera);

            var fmt = GetAOFormat();
            int rtW = Mathf.Max(1, downsampling ? context.width / 2 : context.width);
            int rtH = Mathf.Max(1, downsampling ? context.height / 2 : context.height);
            cmd.GetTemporaryRT(ShaderIDs.OcclusionTexture1, rtW, rtH, 0, FilterMode.Bilinear, fmt, RenderTextureReadWrite.Linear);
            cmd.BlitFullscreenTriangle(BuiltinRenderTextureType.None, ShaderIDs.OcclusionTexture1, sheet, 0);

            cmd.GetTemporaryRT(ShaderIDs.OcclusionTexture2, context.width, context.height, 0, FilterMode.Bilinear, fmt, RenderTextureReadWrite.Linear);
            cmd.BlitFullscreenTriangle(ShaderIDs.OcclusionTexture1, ShaderIDs.OcclusionTexture2, sheet, 1);
            cmd.ReleaseTemporaryRT(ShaderIDs.OcclusionTexture1);

            cmd.BlitFullscreenTriangle(ShaderIDs.OcclusionTexture2, m_Result, sheet, 2);
            cmd.ReleaseTemporaryRT(ShaderIDs.OcclusionTexture2);
        }

        public void RenderAfterOpaque(PostProcessRenderContext context)
        {
            var cmd = context.command;
            cmd.BeginSample("Ambient Occlusion");
            Render(context, cmd, 0);
            cmd.SetGlobalTexture(ShaderIDs.SAOcclusionTexture, m_Result);
            cmd.BlitFullscreenTriangle(BuiltinRenderTextureType.None, context.destination, m_PropertySheet, 3, RenderBufferLoadAction.Load);
            cmd.EndSample("Ambient Occlusion");
        }

        public void RenderAmbientOnly(PostProcessRenderContext context)
        {
            var cmd = context.command;
            cmd.BeginSample("Ambient Occlusion Render");
            Render(context, cmd, 1);
            cmd.EndSample("Ambient Occlusion Render");
        }

        public void CompositeAmbientOnly(PostProcessRenderContext context)
        {
            var cmd = context.command;
            cmd.BeginSample("Ambient Occlusion Composite");
            cmd.SetGlobalTexture(ShaderIDs.SAOcclusionTexture, m_Result);
            cmd.BlitFullscreenTriangle(BuiltinRenderTextureType.None, m_MRT, BuiltinRenderTextureType.CameraTarget, m_PropertySheet, 4);
            cmd.EndSample("Ambient Occlusion Composite");
        }

        public void Release()
        {
            RuntimeUtilities.Destroy(m_Result);
            m_Result = null;
        }
    }
}
