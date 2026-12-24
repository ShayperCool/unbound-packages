using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    internal sealed class ScreenSpaceAmbientOcclusionPass : ScriptableRenderPass
    {
        private static readonly int s_SsaoDepthTexId = Shader.PropertyToID("_SSAODepthTexture");
        private static readonly int s_CameraNormalsTexId = Shader.PropertyToID("_CameraNormalsTexture");
        private static readonly int s_SsaoParamsId = Shader.PropertyToID("_SSAOParams");
        private static readonly int s_SsaoCameraParamsId = Shader.PropertyToID("_SSAOCameraParams");
        private static readonly int s_SsaoProjParamsId = Shader.PropertyToID("_SSAOProjParams");
        private static readonly int s_SsaoTexelSizeId = Shader.PropertyToID("_SSAOTexelSize");
        private static readonly int s_SsaoDepthTexelSizeId = Shader.PropertyToID("_SSAODepthTexelSize");
        private static readonly int s_SsaoViewMatrixId = Shader.PropertyToID("_SSAOViewMatrix");
        private static readonly int s_ScreenSpaceOccTexId = Shader.PropertyToID("_ScreenSpaceOcclusionTexture");
        private static readonly int s_AmbientOccParamId = Shader.PropertyToID("_AmbientOcclusionParam");

        private const string k_KwBlueNoise = "_BLUE_NOISE";
        private const string k_KwInterleavedGradient = "_INTERLEAVED_GRADIENT";
        private const string k_KwSourceDepthNormals = "_SOURCE_DEPTH_NORMALS";
        private const string k_KwSourceDepthLow = "_SOURCE_DEPTH_LOW";
        private const string k_KwSourceDepthMedium = "_SOURCE_DEPTH_MEDIUM";
        private const string k_KwSourceDepthHigh = "_SOURCE_DEPTH_HIGH";
        private const string k_KwSampleLow = "_SAMPLE_COUNT_LOW";
        private const string k_KwSampleMedium = "_SAMPLE_COUNT_MEDIUM";
        private const string k_KwSampleHigh = "_SAMPLE_COUNT_HIGH";
        private const string k_KwOrtho = "_ORTHOGRAPHIC";

        private ScreenSpaceAmbientOcclusionSettings m_Settings;
        private Material m_Material;
        private RenderTexture m_AORT;
        private RenderTexture m_AOTemp1RT;
        private RenderTexture m_AOTemp2RT;
        private RenderTextureFormat m_TempFormat;
        private int m_Width;
        private int m_Height;
        private int m_FullWidth;
        private int m_FullHeight;

        public ScreenSpaceAmbientOcclusionPass()
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingOpaques;
        }

        internal bool RequiresNormals =>
            m_Settings != null && m_Settings.Source == ScreenSpaceAmbientOcclusionSettings.DepthSource.DepthNormals;

        internal bool AfterOpaque =>
            m_Settings != null && m_Settings.AfterOpaque;

        internal RenderTexture CurrentAOTexture => m_AORT;

        internal void Setup(ScreenSpaceAmbientOcclusionSettings settings)
        {
            m_Settings = settings;
            renderPassEvent = (settings != null && settings.AfterOpaque)
                ? RenderPassEvent.AfterRenderingOpaques
                : RenderPassEvent.BeforeRenderingOpaques;
            ConfigureInput(RequiresNormals
                ? (ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal)
                : ScriptableRenderPassInput.Depth);
        }

        private static RenderTexture CreateAORT(string name, int w, int h, RenderTextureFormat format = RenderTextureFormat.R8)
        {
            var rt = new RenderTexture(w, h, 0, format, RenderTextureReadWrite.Linear)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false,
                autoGenerateMips = false,
                hideFlags = HideFlags.HideAndDontSave,
            };
            rt.Create();
            return rt;
        }

        private void ReleaseRT(ref RenderTexture rt)
        {
            if (rt != null)
            {
                rt.Release();
                CoreUtils.Destroy(rt);
                rt = null;
            }
        }

        private void EnsureResources(int camW, int camH, bool downsample)
        {
            if (m_Material == null)
            {
                var sh = Shader.Find("Hidden/Universal Render Pipeline/ScreenSpaceAmbientOcclusion");
                if (sh != null)
                    m_Material = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }

            int fullW = Mathf.Max(8, camW);
            int fullH = Mathf.Max(8, camH);
            int w = Mathf.Max(8, downsample ? (fullW >> 1) : fullW);
            int h = Mathf.Max(8, downsample ? (fullH >> 1) : fullH);

            // Bilateral taps need the source normal, including when it came
            // from depth reconstruction instead of a camera normal texture.
            var format = m_Settings.BlurQuality == ScreenSpaceAmbientOcclusionSettings.BlurQualityOptions.High
                ? RenderTextureFormat.ARGB32 : RenderTextureFormat.R8;
            if (m_AOTemp1RT == null || m_AOTemp2RT == null || m_Width != w || m_Height != h
                || m_TempFormat != format || !m_AOTemp1RT.IsCreated() || !m_AOTemp2RT.IsCreated())
            {
                ReleaseRT(ref m_AOTemp1RT);
                ReleaseRT(ref m_AOTemp2RT);
                m_AOTemp1RT = CreateAORT("_SSAO_OcclusionTemp1", w, h, format);
                m_AOTemp2RT = CreateAORT("_SSAO_OcclusionTemp2", w, h, format);
                m_TempFormat = format;
                m_Width = w;
                m_Height = h;
            }

            if (m_AORT == null || m_FullWidth != fullW || m_FullHeight != fullH || !m_AORT.IsCreated())
            {
                ReleaseRT(ref m_AORT);
                m_AORT = CreateAORT("_ScreenSpaceOcclusionTexture", fullW, fullH);
                m_FullWidth = fullW;
                m_FullHeight = fullH;
            }
        }

        internal void ExecuteWithDepth(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            Camera camera,
            RenderTexture depthRT,
            int camW,
            int camH,
            RenderTexture normalsRT = null,
            bool octEncodedNormals = false)
        {
            if (m_Settings == null || m_Settings.Intensity <= 0.001f || depthRT == null || camera == null)
                return;

            EnsureResources(camW, camH, m_Settings.Downsample);
            if (m_Material == null || m_AORT == null || m_AOTemp1RT == null || m_AOTemp2RT == null)
                return;

            m_Material.shaderKeywords = null;
            if (m_Settings.AOMethod == ScreenSpaceAmbientOcclusionSettings.AOMethodOptions.InterleavedGradient)
                m_Material.EnableKeyword(k_KwInterleavedGradient);
            else
                m_Material.EnableKeyword(k_KwBlueNoise);

            bool hasNormals = normalsRT != null;
            if (hasNormals)
            {
                m_Material.EnableKeyword(k_KwSourceDepthNormals);
                cmd.SetGlobalTexture(s_CameraNormalsTexId, normalsRT);
            }
            else if (m_Settings.NormalSamples == ScreenSpaceAmbientOcclusionSettings.NormalQuality.Low)
                m_Material.EnableKeyword(k_KwSourceDepthLow);
            else if (m_Settings.NormalSamples == ScreenSpaceAmbientOcclusionSettings.NormalQuality.High)
                m_Material.EnableKeyword(k_KwSourceDepthHigh);
            else
                m_Material.EnableKeyword(k_KwSourceDepthMedium);

            if (m_Settings.Samples == ScreenSpaceAmbientOcclusionSettings.AOSampleOption.Low)
                m_Material.EnableKeyword(k_KwSampleLow);
            else if (m_Settings.Samples == ScreenSpaceAmbientOcclusionSettings.AOSampleOption.High)
                m_Material.EnableKeyword(k_KwSampleHigh);
            else
                m_Material.EnableKeyword(k_KwSampleMedium);

            if (camera.orthographic)
                m_Material.EnableKeyword(k_KwOrtho);

            Matrix4x4 proj = camera.projectionMatrix;
            float aspect = (float)Mathf.Max(1, camW) / Mathf.Max(1, camH);
            float halfY = Mathf.Abs(proj.m11) > 1e-4f
                ? (1f / Mathf.Abs(proj.m11))
                : (camera.orthographic
                    ? Mathf.Max(0.1f, camera.orthographicSize)
                    : Mathf.Tan(Mathf.Clamp(camera.fieldOfView, 1f, 175f) * 0.5f * Mathf.Deg2Rad));
            float halfX = Mathf.Abs(proj.m00) > 1e-4f
                ? (1f / Mathf.Abs(proj.m00))
                : (halfY * aspect);

            cmd.SetGlobalTexture(s_SsaoDepthTexId, depthRT);
            cmd.SetGlobalMatrix(s_SsaoViewMatrixId, camera.worldToCameraMatrix);
            cmd.SetGlobalVector(s_SsaoParamsId, new Vector4(
                Mathf.Clamp(m_Settings.Intensity, 0f, 4f),
                Mathf.Clamp(m_Settings.Radius, 0.01f, 4f) *
                    (m_Settings.AOMethod == ScreenSpaceAmbientOcclusionSettings.AOMethodOptions.BlueNoise ? 1.5f : 1f),
                Mathf.Max(0.1f, m_Settings.Falloff),
                SystemInfo.usesReversedZBuffer ? 1f : 0f));
            cmd.SetGlobalVector(s_SsaoCameraParamsId, new Vector4(
                Mathf.Max(0.01f, camera.nearClipPlane),
                Mathf.Max(camera.nearClipPlane + 0.1f, camera.farClipPlane),
                camera.orthographic ? 1f : 0f,
                halfY));
            cmd.SetGlobalVector(s_SsaoProjParamsId, new Vector4(
                halfX,
                halfY,
                hasNormals ? 1f : 0f,
                octEncodedNormals ? 1f : -1f));
            cmd.SetGlobalVector(s_SsaoDepthTexelSizeId, new Vector4(
                1f / Mathf.Max(1, depthRT.width),
                1f / Mathf.Max(1, depthRT.height),
                depthRT.width,
                depthRT.height));
            cmd.SetGlobalVector(s_SsaoTexelSizeId, new Vector4(1f / m_Width, 1f / m_Height, m_Width, m_Height));

            // Pass 0: SAO Occlusion into m_AOTemp1RT
            cmd.Blit(depthRT, m_AOTemp1RT, m_Material, 0);

            // Blur passes (no keywords on Passes 1-6)
            switch (m_Settings.BlurQuality)
            {
                case ScreenSpaceAmbientOcclusionSettings.BlurQualityOptions.Low:
                    // Pass 6: Kawase single-pass blur
                    cmd.Blit(m_AOTemp1RT, m_AORT, m_Material, 6);
                    break;
                case ScreenSpaceAmbientOcclusionSettings.BlurQualityOptions.Medium:
                    // Pass 4 + 5: Separable Gaussian with four bilinear fetches
                    cmd.Blit(m_AOTemp1RT, m_AOTemp2RT, m_Material, 4);
                    cmd.Blit(m_AOTemp2RT, m_AORT, m_Material, 5);
                    break;
                default:
                    // Pass 1 (H) + Pass 2 (V) + Pass 3 (Final resolve/upsample): Separable 5-tap Bilateral
                    cmd.Blit(m_AOTemp1RT, m_AOTemp2RT, m_Material, 1);
                    cmd.Blit(m_AOTemp2RT, m_AOTemp1RT, m_Material, 2);
                    cmd.Blit(m_AOTemp1RT, m_AORT, m_Material, 3);
                    break;
            }

            if (!m_Settings.AfterOpaque)
            {
                cmd.SetGlobalTexture(s_ScreenSpaceOccTexId, m_AORT);
                cmd.SetGlobalVector(s_AmbientOccParamId, new Vector4(1f, 0f, 0f, Mathf.Clamp01(m_Settings.DirectLightingStrength)));
                cmd.EnableShaderKeyword(ShaderKeywordStrings.ScreenSpaceOcclusion);
            }
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
        }

        internal void ExecuteAfterOpaqueComposite(ScriptableRenderContext context, CommandBuffer cmd, RenderTargetIdentifier colorTarget, Rect viewport)
        {
            if (m_Settings == null || !m_Settings.AfterOpaque || m_Material == null || m_AORT == null)
                return;
            cmd.SetRenderTarget(colorTarget);
            cmd.SetViewport(viewport);
            cmd.Blit(m_AORT, colorTarget, m_Material, 7);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
        }

        public void Dispose()
        {
            ReleaseRT(ref m_AORT);
            ReleaseRT(ref m_AOTemp1RT);
            ReleaseRT(ref m_AOTemp2RT);
            if (m_Material != null) { CoreUtils.Destroy(m_Material); m_Material = null; }
            m_Width = 0;
            m_Height = 0;
            m_FullWidth = 0;
            m_FullHeight = 0;
        }
    }
}
