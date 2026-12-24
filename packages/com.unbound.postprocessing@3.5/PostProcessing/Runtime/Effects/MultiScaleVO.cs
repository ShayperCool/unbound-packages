using System;

namespace UnityEngine.Rendering.PostProcessing
{
    [Serializable]
    sealed class MultiScaleVO : IAmbientOcclusionMethod
    {
        AmbientOcclusion m_Settings;
        RenderTexture m_AmbientOnlyAO;
        RenderTexture m_Depth0;
        RenderTexture m_Depth1;
        RenderTexture m_Depth2;
        RenderTexture m_Depth3;
        RenderTexture m_Depth4;
        RenderTexture m_AO1;
        RenderTexture m_AO2;
        RenderTexture m_AO3;
        RenderTexture m_AO4;
        RenderTexture m_AO3Merged;
        RenderTexture m_AO2Merged;
        RenderTexture m_AO1Merged;

        PostProcessResources m_Resources;
        PropertySheetFactory m_PropertySheets;

        readonly RenderTargetIdentifier[] m_MRT =
        {
            BuiltinRenderTextureType.GBuffer0,
            BuiltinRenderTextureType.CameraTarget
        };

        static readonly int k_SourceDepth = Shader.PropertyToID("_SourceDepth");
        static readonly int k_DepthTex = Shader.PropertyToID("_DepthTex");
        static readonly int k_Result = Shader.PropertyToID("_Result");
        static readonly int k_DstSize = Shader.PropertyToID("_DstSize");
        static readonly int k_TexSize = Shader.PropertyToID("_TexSize");
        static readonly int k_MSVOParams = Shader.PropertyToID("_MSVOParams");
        static readonly int k_LoResAO = Shader.PropertyToID("_LoResAO");
        static readonly int k_HiResAO = Shader.PropertyToID("_HiResAO");
        static readonly int k_LoResDepth = Shader.PropertyToID("_LoResDepth");
        static readonly int k_HiResDepth = Shader.PropertyToID("_HiResDepth");
        static readonly int k_HiResSize = Shader.PropertyToID("_HiResSize");
        static readonly int k_UpsampleParams = Shader.PropertyToID("_UpsampleParams");

        public MultiScaleVO(AmbientOcclusion settings)
        {
            m_Settings = settings;
        }

        public DepthTextureMode GetCameraFlags()
        {
            return DepthTextureMode.Depth;
        }

        static void EnsureRT(ref RenderTexture rt, int width, int height, RenderTextureFormat format, bool randomWrite, FilterMode filter)
        {
            width = Mathf.Max(1, width);
            height = Mathf.Max(1, height);
            if (rt == null || !rt.IsCreated() || rt.width != width || rt.height != height || rt.format != format || rt.enableRandomWrite != randomWrite)
            {
                RuntimeUtilities.Destroy(rt);
                rt = new RenderTexture(width, height, 0, format, RenderTextureReadWrite.Linear)
                {
                    hideFlags = HideFlags.DontSave,
                    filterMode = filter,
                    wrapMode = TextureWrapMode.Clamp,
                    enableRandomWrite = randomWrite
                };
                rt.Create();
            }
        }

        void CheckTextures(int width, int height)
        {
            int w1 = Mathf.Max(1, (width + 1) / 2);
            int h1 = Mathf.Max(1, (height + 1) / 2);
            int w2 = Mathf.Max(1, (w1 + 1) / 2);
            int h2 = Mathf.Max(1, (h1 + 1) / 2);
            int w3 = Mathf.Max(1, (w2 + 1) / 2);
            int h3 = Mathf.Max(1, (h2 + 1) / 2);
            int w4 = Mathf.Max(1, (w3 + 1) / 2);
            int h4 = Mathf.Max(1, (h3 + 1) / 2);

            EnsureRT(ref m_AmbientOnlyAO, width, height, RenderTextureFormat.R8, true, FilterMode.Bilinear);
            EnsureRT(ref m_Depth0, width, height, RenderTextureFormat.RFloat, false, FilterMode.Point);
            EnsureRT(ref m_Depth1, w1, h1, RenderTextureFormat.RFloat, true, FilterMode.Point);
            EnsureRT(ref m_Depth2, w2, h2, RenderTextureFormat.RFloat, true, FilterMode.Point);
            EnsureRT(ref m_Depth3, w3, h3, RenderTextureFormat.RFloat, true, FilterMode.Point);
            EnsureRT(ref m_Depth4, w4, h4, RenderTextureFormat.RFloat, true, FilterMode.Point);

            EnsureRT(ref m_AO1, w1, h1, RenderTextureFormat.RHalf, true, FilterMode.Bilinear);
            EnsureRT(ref m_AO2, w2, h2, RenderTextureFormat.RHalf, true, FilterMode.Bilinear);
            EnsureRT(ref m_AO3, w3, h3, RenderTextureFormat.RHalf, true, FilterMode.Bilinear);
            EnsureRT(ref m_AO4, w4, h4, RenderTextureFormat.RHalf, true, FilterMode.Bilinear);
            EnsureRT(ref m_AO3Merged, w3, h3, RenderTextureFormat.RHalf, true, FilterMode.Bilinear);
            EnsureRT(ref m_AO2Merged, w2, h2, RenderTextureFormat.RHalf, true, FilterMode.Bilinear);
            EnsureRT(ref m_AO1Merged, w1, h1, RenderTextureFormat.RHalf, true, FilterMode.Bilinear);
        }

        static void ComputeProjectionVectors(Camera camera, out Vector4 uvToView, out Vector4 projInfo)
        {
            float near = camera.nearClipPlane;
            float far = camera.farClipPlane;
            float aspect = Mathf.Max(camera.aspect, 1e-4f);
            if (camera.orthographic)
            {
                float halfH = camera.orthographicSize;
                float halfW = halfH * aspect;
                uvToView = new Vector4(2f * halfW, 2f * halfH, -halfW, -halfH);
                projInfo = new Vector4(near, far, halfH, 1f);
            }
            else
            {
                float tanHalfFov = Mathf.Tan(0.5f * camera.fieldOfView * Mathf.Deg2Rad);
                float tanHalfFovX = tanHalfFov * aspect;
                uvToView = new Vector4(2f * tanHalfFovX, 2f * tanHalfFov, -tanHalfFovX, -tanHalfFov);
                projInfo = new Vector4(near, far, tanHalfFov, 0f);
            }
        }

        public void GenerateAOMap(CommandBuffer cmd, Camera camera, RenderTargetIdentifier destination, RenderTargetIdentifier? depthMap, bool invert, bool isMSAA)
        {
            if (cmd == null || camera == null)
                return;

            var cs = m_Resources != null ? m_Resources.computeShaders : null;
            var shaders = m_Resources != null ? m_Resources.shaders : null;
            if (!SystemInfo.supportsComputeShaders
                || cs == null || shaders == null || shaders.multiScaleAO == null
                || cs.multiScaleAODownsample1 == null || cs.multiScaleAODownsample2 == null
                || cs.multiScaleAORender == null || cs.multiScaleAOUpsample == null
                || m_PropertySheets == null)
            {
                cmd.SetRenderTarget(destination);
                cmd.ClearRenderTarget(false, true, invert ? Color.black : Color.white);
                return;
            }

            int width = Mathf.Max(1, camera.pixelWidth);
            int height = Mathf.Max(1, camera.pixelHeight);
            CheckTextures(width, height);

            ComputeProjectionVectors(camera, out var uvToView, out var projInfo);

            // Step 0: Linearize full-resolution camera depth into m_Depth0
            var sheet = m_PropertySheets.Get(shaders.multiScaleAO);
            sheet.properties.SetVector(ShaderIDs.AOProjInfo, projInfo);
            cmd.BlitFullscreenTriangle(BuiltinRenderTextureType.None, m_Depth0, sheet, 2);

            // Step 1: Build 3-level depth pyramid (1/2, 1/4, 1/8)
            var ds1 = cs.multiScaleAODownsample1;
            int kDs1 = ds1.FindKernel("MultiScaleVODownsample1");
            cmd.SetComputeTextureParam(ds1, kDs1, k_SourceDepth, m_Depth0);
            cmd.SetComputeTextureParam(ds1, kDs1, k_Result, m_Depth1);
            cmd.SetComputeVectorParam(ds1, k_DstSize, new Vector4(m_Depth1.width, m_Depth1.height, m_Depth0.width, m_Depth0.height));
            cmd.DispatchCompute(ds1, kDs1, Mathf.CeilToInt(m_Depth1.width / 8f), Mathf.CeilToInt(m_Depth1.height / 8f), 1);

            var ds2 = cs.multiScaleAODownsample2;
            int kDs2 = ds2.FindKernel("MultiScaleVODownsample2");
            cmd.SetComputeTextureParam(ds2, kDs2, k_SourceDepth, m_Depth1);
            cmd.SetComputeTextureParam(ds2, kDs2, k_Result, m_Depth2);
            cmd.SetComputeVectorParam(ds2, k_DstSize, new Vector4(m_Depth2.width, m_Depth2.height, m_Depth1.width, m_Depth1.height));
            cmd.DispatchCompute(ds2, kDs2, Mathf.CeilToInt(m_Depth2.width / 8f), Mathf.CeilToInt(m_Depth2.height / 8f), 1);

            cmd.SetComputeTextureParam(ds2, kDs2, k_SourceDepth, m_Depth2);
            cmd.SetComputeTextureParam(ds2, kDs2, k_Result, m_Depth3);
            cmd.SetComputeVectorParam(ds2, k_DstSize, new Vector4(m_Depth3.width, m_Depth3.height, m_Depth2.width, m_Depth2.height));
            cmd.DispatchCompute(ds2, kDs2, Mathf.CeilToInt(m_Depth3.width / 8f), Mathf.CeilToInt(m_Depth3.height / 8f), 1);

            cmd.SetComputeTextureParam(ds2, kDs2, k_SourceDepth, m_Depth3);
            cmd.SetComputeTextureParam(ds2, kDs2, k_Result, m_Depth4);
            cmd.SetComputeVectorParam(ds2, k_DstSize, new Vector4(m_Depth4.width, m_Depth4.height, m_Depth3.width, m_Depth3.height));
            cmd.DispatchCompute(ds2, kDs2, Mathf.CeilToInt(m_Depth4.width / 8f), Mathf.CeilToInt(m_Depth4.height / 8f), 1);

            // Step 2: Render raw single-scale MiniEngine volumetric obscurance at each mip scale (1/2, 1/4, 1/8, 1/16)
            var renderCs = cs.multiScaleAORender;
            int kRender = renderCs.FindKernel("MultiScaleVORender");
            float noiseFilterTol = m_Settings != null ? m_Settings.noiseFilterTolerance.value : 0f;
            float noiseFilter = Mathf.Pow(10f, Mathf.Clamp(noiseFilterTol, -8f, 0f)) * 0.02f;
            float thickness = m_Settings != null ? m_Settings.thicknessModifier.value : 1f;
            float zBias = m_Settings != null ? m_Settings.zBias.value : 0.0001f;

            cmd.SetComputeVectorParam(renderCs, ShaderIDs.UVToView, uvToView);
            cmd.SetComputeVectorParam(renderCs, ShaderIDs.AOProjInfo, projInfo);

            DispatchScaleAO(cmd, renderCs, kRender, m_Depth1, m_AO1, noiseFilter, thickness, zBias, 1f);
            DispatchScaleAO(cmd, renderCs, kRender, m_Depth2, m_AO2, noiseFilter, thickness, zBias, 2f);
            DispatchScaleAO(cmd, renderCs, kRender, m_Depth3, m_AO3, noiseFilter, thickness, zBias, 4f);
            DispatchScaleAO(cmd, renderCs, kRender, m_Depth4, m_AO4, noiseFilter, thickness, zBias, 8f);

            // Step 3: MiniEngine 3x3 bilateral blur + 4-tap bilateral upsample & non-destructive multi-scale combine
            var upCs = cs.multiScaleAOUpsample;
            int kUp = upCs.FindKernel("MultiScaleVOUpsample");
            float blurTolExp = m_Settings != null ? m_Settings.blurTolerance.value : -4.6f;
            float upTolExp = m_Settings != null ? m_Settings.upsampleTolerance.value : -12f;
            float blurTol = Mathf.Clamp(Mathf.Pow(10f, blurTolExp * 0.5f), 1e-4f, 0.05f);
            float upTol = Mathf.Clamp(Mathf.Pow(10f, upTolExp * 0.25f), 1e-4f, 0.02f);

            DispatchUpsample(cmd, upCs, kUp, m_AO4, m_AO3, m_Depth4, m_Depth3, m_AO3Merged, blurTol, upTol, true, 0.55f);
            DispatchUpsample(cmd, upCs, kUp, m_AO3Merged, m_AO2, m_Depth3, m_Depth2, m_AO2Merged, blurTol, upTol, true, 0.50f);
            DispatchUpsample(cmd, upCs, kUp, m_AO2Merged, m_AO1, m_Depth2, m_Depth1, m_AO1Merged, blurTol, upTol, true, 0.45f);
            DispatchUpsample(cmd, upCs, kUp, m_AO1Merged, m_AO1Merged, m_Depth1, m_Depth0, destination, width, height, blurTol, upTol, false, 1.0f);
        }

        static void DispatchScaleAO(CommandBuffer cmd, ComputeShader cs, int kernel, RenderTexture depthTex, RenderTexture outAO, float intensity, float thickness, float zBias, float scale)
        {
            cmd.SetComputeTextureParam(cs, kernel, k_DepthTex, depthTex);
            cmd.SetComputeTextureParam(cs, kernel, k_Result, outAO);
            cmd.SetComputeVectorParam(cs, k_TexSize, new Vector4(depthTex.width, depthTex.height, 1f / depthTex.width, 1f / depthTex.height));
            cmd.SetComputeVectorParam(cs, k_MSVOParams, new Vector4(intensity, thickness, zBias, scale));
            cmd.DispatchCompute(cs, kernel, Mathf.CeilToInt(depthTex.width / 8f), Mathf.CeilToInt(depthTex.height / 8f), 1);
        }

        static void DispatchUpsample(CommandBuffer cmd, ComputeShader cs, int kernel,
            RenderTexture loAO, RenderTexture hiAO, RenderTexture loDepth, RenderTexture hiDepth, RenderTexture dst,
            float blend, float sensitivity, bool hasHiAO, float blurW)
        {
            DispatchUpsample(cmd, cs, kernel, loAO, hiAO, loDepth, hiDepth, dst, dst.width, dst.height, blend, sensitivity, hasHiAO, blurW);
        }

        static void DispatchUpsample(CommandBuffer cmd, ComputeShader cs, int kernel,
            RenderTexture loAO, RenderTexture hiAO, RenderTexture loDepth, RenderTexture hiDepth, RenderTargetIdentifier dst,
            int dstWidth, int dstHeight, float blend, float sensitivity, bool hasHiAO, float blurW)
        {
            cmd.SetComputeTextureParam(cs, kernel, k_LoResAO, loAO);
            cmd.SetComputeTextureParam(cs, kernel, k_HiResAO, hiAO);
            cmd.SetComputeTextureParam(cs, kernel, k_LoResDepth, loDepth);
            cmd.SetComputeTextureParam(cs, kernel, k_HiResDepth, hiDepth);
            cmd.SetComputeTextureParam(cs, kernel, k_Result, dst);
            cmd.SetComputeVectorParam(cs, k_HiResSize, new Vector4(dstWidth, dstHeight, loAO.width, loAO.height));
            cmd.SetComputeVectorParam(cs, k_UpsampleParams, new Vector4(blend, sensitivity, hasHiAO ? 1f : 0f, blurW));
            cmd.DispatchCompute(cs, kernel, Mathf.CeilToInt(dstWidth / 8f), Mathf.CeilToInt(dstHeight / 8f), 1);
        }

        public void RenderAfterOpaque(PostProcessRenderContext context)
        {
            m_Resources = context.resources;
            m_PropertySheets = context.propertySheets;
            var cmd = context.command;
            cmd.BeginSample("Ambient Occlusion");
            CheckTextures(context.width, context.height);
            GenerateAOMap(cmd, context.camera, m_AmbientOnlyAO, null, false, false);

            var sheet = context.propertySheets.Get(context.resources.shaders.multiScaleAO);
            sheet.ClearKeywords();
            sheet.properties.SetColor(ShaderIDs.AOColor, m_Settings.color.value);
            sheet.properties.SetVector(ShaderIDs.AOParams, new Vector4(m_Settings.intensity.value, 0f, 0f, 0f));
            sheet.properties.SetTexture(ShaderIDs.MSVOcclusionTexture, m_AmbientOnlyAO);
            cmd.BlitFullscreenTriangle(BuiltinRenderTextureType.None, context.destination, sheet, 0, RenderBufferLoadAction.Load);
            cmd.EndSample("Ambient Occlusion");
        }

        public void RenderAmbientOnly(PostProcessRenderContext context)
        {
            m_Resources = context.resources;
            m_PropertySheets = context.propertySheets;
            var cmd = context.command;
            cmd.BeginSample("Ambient Occlusion Render");
            CheckTextures(context.width, context.height);
            GenerateAOMap(cmd, context.camera, m_AmbientOnlyAO, null, false, false);
            cmd.EndSample("Ambient Occlusion Render");
        }

        public void CompositeAmbientOnly(PostProcessRenderContext context)
        {
            var cmd = context.command;
            cmd.BeginSample("Ambient Occlusion Composite");
            var sheet = context.propertySheets.Get(context.resources.shaders.multiScaleAO);
            sheet.ClearKeywords();
            sheet.properties.SetColor(ShaderIDs.AOColor, m_Settings.color.value);
            sheet.properties.SetVector(ShaderIDs.AOParams, new Vector4(m_Settings.intensity.value, 0f, 0f, 0f));
            sheet.properties.SetTexture(ShaderIDs.MSVOcclusionTexture, m_AmbientOnlyAO);
            cmd.BlitFullscreenTriangle(BuiltinRenderTextureType.None, m_MRT, BuiltinRenderTextureType.CameraTarget, sheet, 1);
            cmd.EndSample("Ambient Occlusion Composite");
        }

        public void Release()
        {
            RuntimeUtilities.Destroy(m_AmbientOnlyAO); m_AmbientOnlyAO = null;
            RuntimeUtilities.Destroy(m_Depth0); m_Depth0 = null;
            RuntimeUtilities.Destroy(m_Depth1); m_Depth1 = null;
            RuntimeUtilities.Destroy(m_Depth2); m_Depth2 = null;
            RuntimeUtilities.Destroy(m_Depth3); m_Depth3 = null;
            RuntimeUtilities.Destroy(m_Depth4); m_Depth4 = null;
            RuntimeUtilities.Destroy(m_AO1); m_AO1 = null;
            RuntimeUtilities.Destroy(m_AO2); m_AO2 = null;
            RuntimeUtilities.Destroy(m_AO3); m_AO3 = null;
            RuntimeUtilities.Destroy(m_AO4); m_AO4 = null;
            RuntimeUtilities.Destroy(m_AO3Merged); m_AO3Merged = null;
            RuntimeUtilities.Destroy(m_AO2Merged); m_AO2Merged = null;
            RuntimeUtilities.Destroy(m_AO1Merged); m_AO1Merged = null;
        }
    }
}
