using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    internal sealed class UniversalPostProcessExecutor : IDisposable
    {
        private const int MaxBloomMips = 16;
        private const int InternalLutSize = 32;

        private static readonly int s_BloomParamsId = Shader.PropertyToID("_Bloom_Params");
        private static readonly int s_BloomTintId = Shader.PropertyToID("_Bloom_Tint");
        private static readonly int s_BloomTexId = Shader.PropertyToID("_Bloom_Texture");
        private static readonly int s_BloomLowMipTexId = Shader.PropertyToID("_SourceTexLowMip");
        private static readonly int s_BloomTexelSizeId = Shader.PropertyToID("_BloomTexelSize");
        private static readonly int s_BloomTexTexelSizeId = Shader.PropertyToID("_Bloom_Texture_TexelSize");
        private static readonly int s_LensDirtTexId = Shader.PropertyToID("_LensDirt_Texture");
        private static readonly int s_LensDirtParamsId = Shader.PropertyToID("_LensDirt_Params");
        private static readonly int s_LensDirtIntensityId = Shader.PropertyToID("_LensDirt_Intensity");

        private static readonly int s_LutParamsId = Shader.PropertyToID("_Lut_Params");
        private static readonly int s_InternalLutId = Shader.PropertyToID("_InternalLut");
        private static readonly int s_InternalGradingLutId = Shader.PropertyToID("_InternalGradingLut");
        private static readonly int s_InternalLutParamsId = Shader.PropertyToID("_InternalLut_Params");

        private static readonly int s_ColorAdjParamsId = Shader.PropertyToID("_ColorAdjustmentsParams");
        private static readonly int s_ColorFilterId = Shader.PropertyToID("_ColorFilter");
        private static readonly int s_VignetteParams1Id = Shader.PropertyToID("_Vignette_Params1");
        private static readonly int s_VignetteParams2Id = Shader.PropertyToID("_Vignette_Params2");
        private static readonly int s_ChromaticParamsId = Shader.PropertyToID("_ChromaticAberration_Params");
        private static readonly int s_ColorBalanceId = Shader.PropertyToID("_ColorBalance");
        private static readonly int s_LiftId = Shader.PropertyToID("_Lift");
        private static readonly int s_GammaId = Shader.PropertyToID("_Gamma");
        private static readonly int s_GainId = Shader.PropertyToID("_Gain");
        private static readonly int s_ShadowsId = Shader.PropertyToID("_Shadows");
        private static readonly int s_MidtonesId = Shader.PropertyToID("_Midtones");
        private static readonly int s_HighlightsId = Shader.PropertyToID("_Highlights");
        private static readonly int s_ShaHiLimitsId = Shader.PropertyToID("_ShaHiLimits");
        private static readonly int s_SplitShadowsId = Shader.PropertyToID("_SplitToningShadows");
        private static readonly int s_SplitHighlightsId = Shader.PropertyToID("_SplitToningHighlights");
        private static readonly int s_ChannelMixerRedId = Shader.PropertyToID("_ChannelMixerRed");
        private static readonly int s_ChannelMixerGreenId = Shader.PropertyToID("_ChannelMixerGreen");
        private static readonly int s_ChannelMixerBlueId = Shader.PropertyToID("_ChannelMixerBlue");
        private static readonly int s_FilmGrainParamsId = Shader.PropertyToID("_FilmGrain_Params");
        private static readonly int s_LensDistortionParamsId = Shader.PropertyToID("_LensDistortion_Params");
        private static readonly int s_LensDistortionCenterId = Shader.PropertyToID("_LensDistortion_Center");
        private static readonly int s_PaniniParamsId = Shader.PropertyToID("_Params");

        // Exact URP 17 UberPost local keywords (NO _VIGNETTE, NO _LDR_GRADING — SPEC_PROTOCOLS_ADDENDUM.md §3.1)
        private const string k_KwDistortion = "_DISTORTION";
        private const string k_KwChromaticAberration = "_CHROMATIC_ABERRATION";
        private const string k_KwBloomLQ = "_BLOOM_LQ";
        private const string k_KwBloomHQ = "_BLOOM_HQ";
        private const string k_KwBloomLQDirt = "_BLOOM_LQ_DIRT";
        private const string k_KwBloomHQDirt = "_BLOOM_HQ_DIRT";
        private const string k_KwHdrGrading = "_HDR_GRADING";
        private const string k_KwTonemapAces = "_TONEMAP_ACES";
        private const string k_KwTonemapNeutral = "_TONEMAP_NEUTRAL";
        private const string k_KwFilmGrain = "_FILM_GRAIN";
        private const string k_KwDithering = "_DITHERING";
        private const string k_KwFastSrgb = "_USE_FAST_SRGB_LINEAR_CONVERSION";
        private const string k_KwFxaa = "_FXAA";
        private const string k_KwPointSampling = "_POINT_SAMPLING";
        private const string k_KwRcas = "_RCAS";
        private const string k_KwPaniniGeneric = ShaderKeywordStrings.PaniniGeneric;
        private const string k_KwPaniniUnitDistance = ShaderKeywordStrings.PaniniUnitDistance;

        private Material m_UberPostMat;
        private Material m_FinalPostMat;
        private Material m_BloomMat;
        private Material m_PaniniMat;
        private int m_PaniniKeywordMode; // 0 = unset, 1 = _GENERIC, 2 = _UNIT_DISTANCE
        private Material m_LutBuilderHdrMat;
        private Texture2D m_DefaultCurve;
        private Material m_LutBuilderLdrMat;
        private RenderTexture m_InternalLutHdrRT;
        private RenderTexture m_InternalLutLdrRT;
        private RenderTexture m_PaniniOutRT;
        private RenderTexture m_OtherPaniniOutRT;
        private RenderTexture m_UberOutRT;
        private RenderTexture m_OtherUberOutRT;
        private int m_CachedLutSize;
        private readonly RenderTexture[] m_MipDown = new RenderTexture[MaxBloomMips];
        private readonly RenderTexture[] m_MipUp = new RenderTexture[MaxBloomMips];
        private int m_CachedWidth;
        private int m_CachedHeight;
        private int m_CachedDownres;
        private RenderTextureFormat m_CachedFormat;

        internal Material UberPostMaterialForDiagnostics => m_UberPostMat;
        internal Material BloomMaterialForDiagnostics => m_BloomMat;
        internal Material PaniniMaterialForDiagnostics => m_PaniniMat;

        public static bool HasActivePostProcess(VolumeStack stack, bool isSceneView = false)
        {
            if (stack == null) return false;
            if (!isSceneView)
            {
                var panini = stack.GetComponent<PaniniProjection>();
                if (panini != null && panini.active && panini.IsActive()) return true;
            }
            var bloom = stack.GetComponent<Bloom>();
            if (bloom != null && bloom.active && bloom.IsActive()) return true;
            var tone = stack.GetComponent<Tonemapping>();
            if (tone != null && tone.active && tone.IsActive()) return true;
            var vig = stack.GetComponent<Vignette>();
            if (vig != null && vig.active && vig.IsActive()) return true;
            var ca = stack.GetComponent<ColorAdjustments>();
            if (ca != null && ca.active && ca.IsActive()) return true;
            var chrom = stack.GetComponent<ChromaticAberration>();
            if (chrom != null && chrom.active && chrom.IsActive()) return true;
            var wb = stack.GetComponent<WhiteBalance>();
            if (wb != null && wb.active && wb.IsActive()) return true;
            var lgg = stack.GetComponent<LiftGammaGain>();
            if (lgg != null && lgg.active && lgg.IsActive()) return true;
            var smh = stack.GetComponent<ShadowsMidtonesHighlights>();
            if (smh != null && smh.active && smh.IsActive()) return true;
            var st = stack.GetComponent<SplitToning>();
            if (st != null && st.active && st.IsActive()) return true;
            var cm = stack.GetComponent<ChannelMixer>();
            if (cm != null && cm.active && cm.IsActive()) return true;
            var fg = stack.GetComponent<FilmGrain>();
            if (fg != null && fg.active && fg.IsActive()) return true;
            var ld = stack.GetComponent<LensDistortion>();
            if (ld != null && ld.active && ld.IsActive()) return true;
            return false;
        }

        private static void SetKeyword(Material mat, string kw, bool enabled)
        {
            if (enabled)
                mat.EnableKeyword(kw);
            else
                mat.DisableKeyword(kw);
        }

        private void EnsureMaterials(PostProcessData postProcessData = null)
        {
            if (m_UberPostMat == null)
            {
                var sh = Shader.Find("Hidden/Universal Render Pipeline/UberPost");
                if (sh != null)
                    m_UberPostMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (m_FinalPostMat == null)
            {
                var sh = Shader.Find("Hidden/Universal Render Pipeline/FinalPost");
                if (sh != null)
                    m_FinalPostMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (m_BloomMat == null)
            {
                var sh = Shader.Find("Hidden/Universal Render Pipeline/Bloom");
                if (sh != null)
                    m_BloomMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (m_PaniniMat == null)
            {
                Shader sh = null;
                if (postProcessData != null && postProcessData.shaders != null)
                    sh = postProcessData.shaders.paniniProjectionPS;
                if (sh == null)
                    sh = Shader.Find("Hidden/Universal Render Pipeline/PaniniProjection");
                if (sh != null)
                {
                    m_PaniniMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                    m_PaniniKeywordMode = 0;
                }
            }
            if (m_LutBuilderHdrMat == null)
            {
                var sh = Shader.Find("Hidden/Universal Render Pipeline/LutBuilderHdr");
                if (sh != null)
                {
                    m_LutBuilderHdrMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                    // The default master and channel curves share a linear ramp
                    // with the last sample at (N-1)/N. Filter on the device to
                    // preserve the backend's interpolation precision.
                    const int samples = 128;
                    m_DefaultCurve = new Texture2D(samples, 1, TextureFormat.RHalf, false, true)
                    {
                        wrapMode = TextureWrapMode.Clamp,
                        filterMode = FilterMode.Bilinear,
                        hideFlags = HideFlags.HideAndDontSave,
                    };
                    for (int i = 0; i < samples; ++i)
                        m_DefaultCurve.SetPixel(i, 0, new Color(i / (float)samples, 0, 0));
                    m_DefaultCurve.Apply(false, true);
                    m_LutBuilderHdrMat.SetTexture("_DefaultCurve", m_DefaultCurve);
                    m_LutBuilderHdrMat.SetFloat("_DefaultCurveHalfTexel", 0.5f / samples);
                }
            }
            if (m_LutBuilderLdrMat == null)
            {
                var sh = Shader.Find("Hidden/Universal Render Pipeline/LutBuilderLdr");
                if (sh != null)
                    m_LutBuilderLdrMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }
        }

        private RenderTexture EnsureInternalLut(bool useHdrLut, int lutSize)
        {
            int size = Mathf.Clamp(lutSize, 16, 65);
            if (m_CachedLutSize != size)
            {
                if (m_InternalLutHdrRT != null) { m_InternalLutHdrRT.Release(); CoreUtils.Destroy(m_InternalLutHdrRT); m_InternalLutHdrRT = null; }
                if (m_InternalLutLdrRT != null) { m_InternalLutLdrRT.Release(); CoreUtils.Destroy(m_InternalLutLdrRT); m_InternalLutLdrRT = null; }
                m_CachedLutSize = size;
            }

            ref RenderTexture slot = ref (useHdrLut ? ref m_InternalLutHdrRT : ref m_InternalLutLdrRT);
            if (slot != null && slot.IsCreated())
                return slot;

            if (slot != null)
            {
                slot.Release();
                CoreUtils.Destroy(slot);
            }
            int lutW = size * size;
            int lutH = size;
            slot = new RenderTexture(
                lutW,
                lutH,
                0,
                useHdrLut ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Linear)
            {
                name = useHdrLut ? "_InternalGradingLutHdr" : "_InternalGradingLutLdr",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false,
                autoGenerateMips = false,
                hideFlags = HideFlags.HideAndDontSave,
            };
            slot.Create();
            return slot;
        }

        // Exact CIE Standard Illuminant D chromaticity shift + CAT02 Von Kries LMS (SPEC_V8_3D §2.2.2)
        internal static Vector3 ComputeColorBalanceLMSCoeffs(float temperature, float tint)
        {
            float t1 = temperature / 65f;
            float t2 = tint / 65f;
            float x = 0.31271f - t1 * (t1 < 0f ? 0.1f : 0.05f);
            float y = (2.87f * x - 3.0f * x * x - 0.27509507f) + t2 * 0.05f;
            float Y = 1f;
            float X = x * Y / Mathf.Max(y, 1e-5f);
            float Z = (1f - x - y) * Y / Mathf.Max(y, 1e-5f);

            float l = 0.7328f * X + 0.4296f * Y - 0.1624f * Z;
            float m = -0.7036f * X + 1.6975f * Y + 0.0061f * Z;
            float s = 0.0030f * X + 0.0136f * Y + 0.9834f * Z;

            return new Vector3(
                0.949237f / Mathf.Max(l, 1e-5f),
                1.03542f / Mathf.Max(m, 1e-5f),
                1.08728f / Mathf.Max(s, 1e-5f));
        }

        internal static int ComputeBloomMipCount(int width, int height, BloomDownscaleMode downscale, int maxIterations, int skipIterations, bool skipIterationsOverridden)
        {
            int downres = downscale == BloomDownscaleMode.Quarter ? 2 : 1;
            int tw = Mathf.Max(1, width >> downres);
            int th = Mathf.Max(1, height >> downres);
            int maxSize = Mathf.Max(tw, th);
            int iterations = Mathf.FloorToInt(Mathf.Log(Mathf.Max(2, maxSize), 2f) - 1f);
            if (skipIterationsOverridden)
                iterations -= Mathf.Max(0, skipIterations);
            int cap = Mathf.Clamp(maxIterations, 1, MaxBloomMips);
            return Mathf.Clamp(iterations, 1, cap);
        }

        private int EnsureBloomPyramid(int width, int height, int downres, int mipCount, RenderTextureFormat format)
        {
            int tw = Mathf.Max(1, width >> downres);
            int th = Mathf.Max(1, height >> downres);
            mipCount = Mathf.Clamp(mipCount, 1, MaxBloomMips);

            if (m_CachedWidth != width || m_CachedHeight != height || m_CachedDownres != downres || m_CachedFormat != format)
            {
                ReleaseBloomMips();
                m_CachedWidth = width;
                m_CachedHeight = height;
                m_CachedDownres = downres;
                m_CachedFormat = format;
            }

            int w = tw;
            int h = th;
            for (int i = 0; i < mipCount; i++)
            {
                if (m_MipDown[i] == null || !m_MipDown[i].IsCreated())
                {
                    m_MipDown[i] = new RenderTexture(w, h, 0, format)
                    {
                        filterMode = FilterMode.Bilinear,
                        wrapMode = TextureWrapMode.Clamp,
                        hideFlags = HideFlags.HideAndDontSave,
                    };
                    m_MipDown[i].Create();
                }
                if (m_MipUp[i] == null || !m_MipUp[i].IsCreated())
                {
                    m_MipUp[i] = new RenderTexture(w, h, 0, format)
                    {
                        filterMode = FilterMode.Bilinear,
                        wrapMode = TextureWrapMode.Clamp,
                        hideFlags = HideFlags.HideAndDontSave,
                    };
                    m_MipUp[i].Create();
                }
                w = Mathf.Max(1, w >> 1);
                h = Mathf.Max(1, h >> 1);
            }
            return mipCount;
        }

        internal static Vector2 CalcPaniniViewExtents(float fieldOfView, int width, int height)
        {
            if (!float.IsFinite(fieldOfView))
                fieldOfView = 60f;
            float fovY = Mathf.Clamp(fieldOfView, 1f, 179f) * Mathf.Deg2Rad;
            float aspect = (float)Mathf.Max(1, width) / Mathf.Max(1, height);
            float viewExtY = Mathf.Tan(0.5f * fovY);
            float viewExtX = aspect * viewExtY;
            return new Vector2(viewExtX, viewExtY);
        }

        internal static Vector2 CalcPaniniCropExtents(Vector2 viewExtents, float d)
        {
            float viewDist = 1f + d;
            float projHyp = Mathf.Sqrt(viewExtents.x * viewExtents.x + 1f);
            float cylDistMinusD = 1f / projHyp;
            float cylDist = cylDistMinusD + d;
            Vector2 cylPos = viewExtents * cylDistMinusD;
            return cylPos * (viewDist / cylDist);
        }

        private RenderTexture EnsurePaniniOutRT(int w, int h, RenderTextureFormat fmt)
        {
            w = Mathf.Max(1, w);
            h = Mathf.Max(1, h);
            if (m_PaniniOutRT != null && m_PaniniOutRT.format != fmt)
                (m_PaniniOutRT, m_OtherPaniniOutRT) = (m_OtherPaniniOutRT, m_PaniniOutRT);
            if (m_PaniniOutRT != null && m_PaniniOutRT.width == w && m_PaniniOutRT.height == h
                && m_PaniniOutRT.format == fmt && m_PaniniOutRT.IsCreated())
                return m_PaniniOutRT;
            if (m_PaniniOutRT != null)
            {
                m_PaniniOutRT.Release();
                CoreUtils.Destroy(m_PaniniOutRT);
            }
            m_PaniniOutRT = new RenderTexture(w, h, 0, fmt)
            {
                name = "_URPPaniniProjectionOut",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            m_PaniniOutRT.Create();
            return m_PaniniOutRT;
        }

        private RenderTexture EnsureUberOutRT(int w, int h, RenderTextureFormat fmt)
        {
            if (m_UberOutRT != null && m_UberOutRT.format != fmt)
                (m_UberOutRT, m_OtherUberOutRT) = (m_OtherUberOutRT, m_UberOutRT);
            if (m_UberOutRT != null && m_UberOutRT.width == w && m_UberOutRT.height == h
                && m_UberOutRT.format == fmt && m_UberOutRT.IsCreated())
                return m_UberOutRT;
            if (m_UberOutRT != null)
            {
                m_UberOutRT.Release();
                CoreUtils.Destroy(m_UberOutRT);
            }
            m_UberOutRT = new RenderTexture(w, h, 0, fmt)
            {
                name = "_URPUberPostOut",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            m_UberOutRT.Create();
            return m_UberOutRT;
        }

        public void Execute(
            CommandBuffer cmd,
            RenderTexture sourceRT,
            RenderTargetIdentifier destTarget,
            VolumeStack stack,
            int width,
            int height,
            int targetWidth,
            int targetHeight,
            bool useHdr,
            ColorGradingMode gradingMode = ColorGradingMode.HighDynamicRange,
            int lutSize = InternalLutSize,
            bool dithering = false,
            bool useFastSrgb = false,
            AntialiasingMode antialiasing = AntialiasingMode.None,
            UpscalingFilterSelection upscalingFilter = UpscalingFilterSelection.Auto,
            bool preserveAlpha = false,
            float fieldOfView = 60f,
            bool isSceneView = false,
            PostProcessData postProcessData = null)
        {
            EnsureMaterials(postProcessData);
            if (m_UberPostMat == null)
            {
                cmd.Blit(sourceRT, destTarget);
                return;
            }

            // Clear all UberPost keywords at the start of every draw so stale keywords never persist (SPEC_PROTOCOLS_ADDENDUM.md §3.1)
            m_UberPostMat.shaderKeywords = null;

            // 0. Panini Projection (pre-Bloom / pre-UberPost in camera color precision, skipped for SceneView)
            RenderTexture activeSource = sourceRT;
            var panini = !isSceneView ? stack?.GetComponent<PaniniProjection>() : null;
            bool paniniActive = panini != null && panini.active && panini.IsActive() && m_PaniniMat != null;
            if (paniniActive)
            {
                float rawD = panini.distance.value;
                float paniniD = float.IsFinite(rawD) ? Mathf.Clamp01(rawD) : 0f;
                if (paniniD > 0f)
                {
                    float rawCrop = panini.cropToFit.value;
                    float cropToFit = float.IsFinite(rawCrop) ? Mathf.Clamp01(rawCrop) : 0f;
                    Vector2 viewExtents = CalcPaniniViewExtents(fieldOfView, width, height);
                    Vector2 cropExtents = CalcPaniniCropExtents(viewExtents, paniniD);
                    float scaleX = viewExtents.x > 1e-6f ? cropExtents.x / viewExtents.x : 1f;
                    float scaleY = viewExtents.y > 1e-6f ? cropExtents.y / viewExtents.y : 1f;
                    float scaleF = Mathf.Min(scaleX, scaleY);
                    float paniniS = Mathf.Lerp(1f, Mathf.Clamp01(scaleF), cropToFit);

                    bool useGeneric = 1f - Mathf.Abs(paniniD) > float.Epsilon;
                    int desiredMode = useGeneric ? 1 : 2;
                    if (m_PaniniKeywordMode != desiredMode)
                    {
                        SetKeyword(m_PaniniMat, k_KwPaniniGeneric, useGeneric);
                        SetKeyword(m_PaniniMat, k_KwPaniniUnitDistance, !useGeneric);
                        m_PaniniKeywordMode = desiredMode;
                    }
                    m_PaniniMat.SetVector(s_PaniniParamsId, new Vector4(viewExtents.x, viewExtents.y, paniniD, paniniS));

                    var paniniOut = EnsurePaniniOutRT(width, height, sourceRT.format);
                    cmd.Blit(sourceRT, paniniOut, m_PaniniMat, 0);
                    activeSource = paniniOut;
                }
            }

            // 1. Bloom pyramid (if active)
            var bloom = stack?.GetComponent<Bloom>();
            bool bloomActive = bloom != null && bloom.active && bloom.IsActive() && bloom.intensity.value > 0f && m_BloomMat != null;
            bool bloomHq = bloomActive && bloom.highQualityFiltering.value;
            bool bloomDirt = bloomActive && bloom.dirtIntensity.value > 0f;
            Texture bloomTex = Texture2D.blackTexture;
            int bloomTexW = 1, bloomTexH = 1;

            if (bloomActive)
            {
                // Each downsample and upsample is stored before the next filter.
                // Keep sub-byte highlights across the pyramid even for LDR cameras.
                var rtFormat = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float)
                    ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.ARGBHalf;
                int downres = bloom.downscale.value == BloomDownscaleMode.Quarter ? 2 : 1;
                int requestedMips = ComputeBloomMipCount(
                    width,
                    height,
                    bloom.downscale.value,
                    bloom.maxIterations.value,
                    bloom.skipIterations.value,
                    bloom.skipIterations.overrideState);
                int mipCount = EnsureBloomPyramid(width, height, downres, requestedMips, rtFormat);
                float scatter = Mathf.Lerp(0.05f, 0.95f, Mathf.Clamp01(bloom.scatter.value));
                float threshold = Mathf.GammaToLinearSpace(Mathf.Max(0f, bloom.threshold.value));
                float knee = threshold * 0.5f;

                float clampMax = Mathf.Max(0.01f, bloom.clamp.value);
                SetKeyword(m_BloomMat, k_KwBloomHQ, bloomHq);
                m_BloomMat.SetVector(s_BloomParamsId, new Vector4(threshold, knee, clampMax, scatter));

                // Pass 0: Prefilter (activeSource -> MipDown[0])
                cmd.SetGlobalVector(s_BloomTexelSizeId, new Vector4(1f / Mathf.Max(1, width), 1f / Mathf.Max(1, height), width, height));
                cmd.Blit(activeSource, m_MipDown[0], m_BloomMat, 0);

                // Pass 1 (H 9-tap Gaussian) + Pass 2 (V 5-tap bilinear-equivalent Gaussian):
                // MipDown[i-1] -> MipUp[i] (Pass 1) -> MipDown[i] (Pass 2)
                for (int i = 1; i < mipCount; i++)
                {
                    var prev = m_MipDown[i - 1];
                    var midH = m_MipUp[i];
                    var dstV = m_MipDown[i];
                    cmd.SetGlobalVector(s_BloomTexelSizeId, new Vector4(1f / Mathf.Max(1, prev.width), 1f / Mathf.Max(1, prev.height), prev.width, prev.height));
                    cmd.Blit(prev, midH, m_BloomMat, 1);

                    cmd.SetGlobalVector(s_BloomTexelSizeId, new Vector4(1f / Mathf.Max(1, midH.width), 1f / Mathf.Max(1, midH.height), midH.width, midH.height));
                    cmd.Blit(midH, dstV, m_BloomMat, 2);
                }

                // Pass 3: Upsample (MipDown[i] + lastUp -> MipUp[i])
                RenderTexture lastUp = m_MipDown[mipCount - 1];
                for (int i = mipCount - 2; i >= 0; i--)
                {
                    var high = m_MipDown[i];
                    var dst = m_MipUp[i];
                    cmd.SetGlobalTexture(s_BloomLowMipTexId, lastUp);
                    cmd.SetGlobalVector(s_BloomTexelSizeId, new Vector4(1f / Mathf.Max(1, lastUp.width), 1f / Mathf.Max(1, lastUp.height), lastUp.width, lastUp.height));
                    cmd.Blit(high, dst, m_BloomMat, 3);
                    lastUp = dst;
                }

                bloomTex = lastUp;
                bloomTexW = lastUp.width;
                bloomTexH = lastUp.height;

                // Luminance-normalized linear Bloom tint (SPEC_PROTOCOLS_ADDENDUM.md §3.2)
                Color rawTint = bloom.tint.value.linear;
                float luma = 0.2126729f * rawTint.r + 0.7151522f * rawTint.g + 0.0721750f * rawTint.b;
                Color tint = luma > 1e-5f ? new Color(rawTint.r / luma, rawTint.g / luma, rawTint.b / luma, 1f) : Color.white;
                m_UberPostMat.SetVector(s_BloomParamsId, new Vector4(bloom.intensity.value, scatter, threshold, 1f));
                m_UberPostMat.SetColor(s_BloomTintId, tint);
            }
            else
            {
                m_UberPostMat.SetVector(s_BloomParamsId, Vector4.zero);
                m_UberPostMat.SetColor(s_BloomTintId, Color.white);
            }

            m_UberPostMat.SetTexture(s_BloomTexId, bloomTex);
            m_UberPostMat.SetVector(s_BloomTexTexelSizeId, new Vector4(1f / Mathf.Max(1, bloomTexW), 1f / Mathf.Max(1, bloomTexH), bloomTexW, bloomTexH));
            if (bloomDirt)
            {
                Texture dirtTex = bloom.dirtTexture.value != null ? bloom.dirtTexture.value : Texture2D.blackTexture;
                float screenAspect = (float)width / Mathf.Max(1, height);
                float dirtAspect = (float)Mathf.Max(1, dirtTex.width) / Mathf.Max(1, dirtTex.height);
                Vector4 dirtScaleOffset = new Vector4(1f, 1f, 0f, 0f);
                if (dirtAspect > screenAspect)
                {
                    dirtScaleOffset.x = screenAspect / dirtAspect;
                    dirtScaleOffset.z = (1f - dirtScaleOffset.x) * 0.5f;
                }
                else if (screenAspect > dirtAspect)
                {
                    dirtScaleOffset.y = dirtAspect / screenAspect;
                    dirtScaleOffset.w = (1f - dirtScaleOffset.y) * 0.5f;
                }
                m_UberPostMat.SetTexture(s_LensDirtTexId, dirtTex);
                m_UberPostMat.SetVector(s_LensDirtParamsId, dirtScaleOffset);
                m_UberPostMat.SetFloat(s_LensDirtIntensityId, bloom.dirtIntensity.value);
            }
            else
            {
                m_UberPostMat.SetTexture(s_LensDirtTexId, Texture2D.blackTexture);
                m_UberPostMat.SetVector(s_LensDirtParamsId, new Vector4(1f, 1f, 0f, 0f));
                m_UberPostMat.SetFloat(s_LensDirtIntensityId, 0f);
            }
            if (bloomActive)
            {
                if (bloomHq)
                    m_UberPostMat.EnableKeyword(bloomDirt ? k_KwBloomHQDirt : k_KwBloomHQ);
                else
                    m_UberPostMat.EnableKeyword(bloomDirt ? k_KwBloomLQDirt : k_KwBloomLQ);
            }

            // 2. Gather Color Grading & Tonemapping parameters
            var ca = stack?.GetComponent<ColorAdjustments>();
            bool caActive = ca != null && ca.active && ca.IsActive();
            float postExposureMult = 1f;
            Vector4 colorAdjParams;
            Color colorFilter;
            bool caNeedsLut = false;
            if (caActive)
            {
                postExposureMult = Mathf.Pow(2f, ca.postExposure.value);
                float contrast = ca.contrast.value * 0.01f + 1f;
                float hueShift = ca.hueShift.value / 360f;
                float sat = ca.saturation.value * 0.01f + 1f;
                colorAdjParams = new Vector4(1f, contrast, hueShift, sat);
                colorFilter = ca.colorFilter.value.linear;
                caNeedsLut = Mathf.Abs(ca.contrast.value) > 1e-4f
                    || Mathf.Abs(ca.hueShift.value) > 1e-4f
                    || Mathf.Abs(ca.saturation.value) > 1e-4f
                    || colorFilter != Color.white;
            }
            else
            {
                colorAdjParams = new Vector4(1f, 1f, 0f, 1f);
                colorFilter = Color.white;
            }

            var wb = stack?.GetComponent<WhiteBalance>();
            bool wbActive = wb != null && wb.active && wb.IsActive();
            Vector3 lmsBalance = wbActive
                ? ComputeColorBalanceLMSCoeffs(wb.temperature.value, wb.tint.value)
                : Vector3.one;
            Vector4 colorBalance = new Vector4(lmsBalance.x, lmsBalance.y, lmsBalance.z, 0f);

            var smh = stack?.GetComponent<ShadowsMidtonesHighlights>();
            bool smhActive = smh != null && smh.active && smh.IsActive();
            Vector4 shadowsVal, midtonesVal, highlightsVal, shaHiLimits;
            if (smhActive)
            {
                (shadowsVal, midtonesVal, highlightsVal) = ColorUtils.PrepareShadowsMidtonesHighlights(
                    smh.shadows.value, smh.midtones.value, smh.highlights.value);
                shaHiLimits = new Vector4(smh.shadowsStart.value, smh.shadowsEnd.value, smh.highlightsStart.value, smh.highlightsEnd.value);
            }
            else
            {
                var neutralSmh = new Vector4(1f, 1f, 1f, 0f);
                shadowsVal = neutralSmh;
                midtonesVal = neutralSmh;
                highlightsVal = neutralSmh;
                shaHiLimits = new Vector4(0f, 0.3f, 0.55f, 1f);
            }

            var lgg = stack?.GetComponent<LiftGammaGain>();
            bool lggActive = lgg != null && lgg.active && lgg.IsActive();
            Vector4 liftVal, gammaVal, gainVal;
            if (lggActive)
            {
                (liftVal, gammaVal, gainVal) = ColorUtils.PrepareLiftGammaGain(
                    lgg.lift.value, lgg.gamma.value, lgg.gain.value);
            }
            else
            {
                liftVal = Vector4.zero;
                gammaVal = new Vector4(1f, 1f, 1f, 0f);
                gainVal = new Vector4(1f, 1f, 1f, 0f);
            }

            var st = stack?.GetComponent<SplitToning>();
            bool stActive = st != null && st.active && st.IsActive();
            Vector4 splitShadows, splitHighlights;
            if (stActive)
            {
                (splitShadows, splitHighlights) = ColorUtils.PrepareSplitToning(
                    st.shadows.value, st.highlights.value, st.balance.value);
            }
            else
            {
                splitShadows = new Vector4(0.5f, 0.5f, 0.5f, 0f);
                splitHighlights = new Vector4(0.5f, 0.5f, 0.5f, 0f);
            }

            var cm = stack?.GetComponent<ChannelMixer>();
            bool cmActive = cm != null && cm.active && cm.IsActive();
            Vector4 cmRed, cmGreen, cmBlue;
            if (cmActive)
            {
                cmRed = new Vector4(cm.redOutRedIn.value * 0.01f, cm.redOutGreenIn.value * 0.01f, cm.redOutBlueIn.value * 0.01f, 0f);
                cmGreen = new Vector4(cm.greenOutRedIn.value * 0.01f, cm.greenOutGreenIn.value * 0.01f, cm.greenOutBlueIn.value * 0.01f, 0f);
                cmBlue = new Vector4(cm.blueOutRedIn.value * 0.01f, cm.blueOutGreenIn.value * 0.01f, cm.blueOutBlueIn.value * 0.01f, 0f);
            }
            else
            {
                cmRed = new Vector4(1f, 0f, 0f, 0f);
                cmGreen = new Vector4(0f, 1f, 0f, 0f);
                cmBlue = new Vector4(0f, 0f, 1f, 0f);
            }

            var tone = stack?.GetComponent<Tonemapping>();
            TonemappingMode tmMode = (tone != null && tone.active && tone.IsActive()) ? tone.mode.value : TonemappingMode.None;
            bool acesActive = tmMode == TonemappingMode.ACES;
            bool neutralActive = tmMode == TonemappingMode.Neutral;

            // 3. Exact URP 17 Grading / Tonemap mutex (SPEC_PROTOCOLS_ADDENDUM.md §3.1, V6 §3.3):
            // - HDR mode: bake LutBuilderHdr (with tonemap) and enable ONLY _HDR_GRADING on UberPost.
            // - LDR mode: NEVER enable _HDR_GRADING; enable _TONEMAP_ACES or _TONEMAP_NEUTRAL on UberPost;
            //             always bake LutBuilderLdr into _InternalGradingLut (R8G8B8A8_UNorm) so 2D/LDR
            //             post-processing always populates and samples the LDR LUT cleanly.
            bool useHdrGradingLut = stack != null && useHdr && gradingMode == ColorGradingMode.HighDynamicRange && m_LutBuilderHdrMat != null;
            bool useLdrGradingLut = stack != null && !useHdrGradingLut && m_LutBuilderLdrMat != null;

            if (useHdrGradingLut || useLdrGradingLut)
            {
                Material activeLutMat = useHdrGradingLut ? m_LutBuilderHdrMat : m_LutBuilderLdrMat;
                int effectiveLutSize = Mathf.Clamp(lutSize > 0 ? lutSize : InternalLutSize, 16, 65);
                var lutRT = EnsureInternalLut(useHdrGradingLut, effectiveLutSize);
                float lutSizeF = effectiveLutSize;
                activeLutMat.SetVector(s_LutParamsId, new Vector4(lutSizeF, 0.5f / (lutSizeF * lutSizeF), 0.5f / lutSizeF, lutSizeF / (lutSizeF - 1f)));
                activeLutMat.SetVector(s_ColorAdjParamsId, colorAdjParams);
                activeLutMat.SetColor(s_ColorFilterId, colorFilter);
                activeLutMat.SetVector(s_ColorBalanceId, colorBalance);
                activeLutMat.SetVector(s_LiftId, liftVal);
                activeLutMat.SetVector(s_GammaId, gammaVal);
                activeLutMat.SetVector(s_GainId, gainVal);
                activeLutMat.SetVector(s_ShadowsId, shadowsVal);
                activeLutMat.SetVector(s_MidtonesId, midtonesVal);
                activeLutMat.SetVector(s_HighlightsId, highlightsVal);
                activeLutMat.SetVector(s_ShaHiLimitsId, shaHiLimits);
                activeLutMat.SetVector(s_SplitShadowsId, splitShadows);
                activeLutMat.SetVector(s_SplitHighlightsId, splitHighlights);
                activeLutMat.SetVector(s_ChannelMixerRedId, cmRed);
                activeLutMat.SetVector(s_ChannelMixerGreenId, cmGreen);
                activeLutMat.SetVector(s_ChannelMixerBlueId, cmBlue);
                if (useHdrGradingLut)
                {
                    SetKeyword(activeLutMat, k_KwTonemapAces, acesActive);
                    SetKeyword(activeLutMat, k_KwTonemapNeutral, neutralActive);
                }

                cmd.Blit(Texture2D.blackTexture, lutRT, activeLutMat, 0);
                cmd.SetGlobalTexture(s_InternalGradingLutId, lutRT);
                m_UberPostMat.SetTexture(s_InternalLutId, lutRT);
                m_UberPostMat.SetVector(s_InternalLutParamsId, new Vector4(1f / lutRT.width, 1f / lutRT.height, lutSizeF - 1f, postExposureMult));
            }
            else
            {
                m_UberPostMat.SetTexture(s_InternalLutId, Texture2D.blackTexture);
                // z = 0 signals UberPost LDR branch to skip LUT sampling while preserving postExposure in w
                m_UberPostMat.SetVector(s_InternalLutParamsId, new Vector4(0f, 0f, 0f, postExposureMult));
            }

            if (useHdrGradingLut)
            {
                m_UberPostMat.EnableKeyword(k_KwHdrGrading);
            }
            else if (acesActive)
            {
                m_UberPostMat.EnableKeyword(k_KwTonemapAces);
            }
            else if (neutralActive)
            {
                m_UberPostMat.EnableKeyword(k_KwTonemapNeutral);
            }

            // 4. Vignette — NO _VIGNETTE keyword! Dynamic uniform branch on _Vignette_Params2.z > 0 (SPEC_PROTOCOLS_ADDENDUM.md §3.1-3.2)
            // Vignette color is uploaded directly in sRGB WITHOUT .linear conversion.
            var vig = stack?.GetComponent<Vignette>();
            bool vigActive = vig != null && vig.active && vig.IsActive() && vig.intensity.value > 1e-4f;
            if (vigActive)
            {
                Color c = vig.color.value;
                float roundness = vig.rounded.value ? ((float)width / Mathf.Max(1, height)) : 1f;
                float intensity = vig.intensity.value * 3f;
                float smoothness = Mathf.Max(0.01f, vig.smoothness.value) * 5f;
                m_UberPostMat.SetVector(s_VignetteParams1Id, new Vector4(c.r, c.g, c.b, roundness));
                m_UberPostMat.SetVector(s_VignetteParams2Id, new Vector4(vig.center.value.x, vig.center.value.y, intensity, smoothness));
            }
            else
            {
                m_UberPostMat.SetVector(s_VignetteParams1Id, new Vector4(0f, 0f, 0f, 1f));
                m_UberPostMat.SetVector(s_VignetteParams2Id, new Vector4(0.5f, 0.5f, 0f, 1f));
            }

            // 5. Chromatic Aberration
            var chrom = stack?.GetComponent<ChromaticAberration>();
            bool chromActive = chrom != null && chrom.active && chrom.IsActive() && chrom.intensity.value > 1e-4f;
            if (chromActive)
                m_UberPostMat.EnableKeyword(k_KwChromaticAberration);
            m_UberPostMat.SetFloat(s_ChromaticParamsId, chromActive ? chrom.intensity.value * 0.05f : 0f);

            bool needsUpscale = width != targetWidth || height != targetHeight;
            bool needsFxaa = antialiasing == AntialiasingMode.FastApproximateAntialiasing;
            if (needsUpscale && upscalingFilter == UpscalingFilterSelection.Auto)
            {
                // The automatic nearest-neighbor path requires one exact
                // integer magnification factor on both axes (17.0, §5.1).
                bool integral = width > 0 && height > 0 && targetWidth > width &&
                    targetWidth % width == 0 && targetHeight % height == 0 &&
                    targetWidth / width == targetHeight / height;
                upscalingFilter = integral ? UpscalingFilterSelection.Point : UpscalingFilterSelection.Linear;
            }
            // Linear reconstruction samples camera color at the destination
            // pixels before grading. A second pass would filter graded values.
            bool separateUpscale = needsUpscale && upscalingFilter != UpscalingFilterSelection.Linear;
            // STP resolves before grading, but the graded result is still stored
            // in a camera-format attachment before final output conversion.
            bool temporalResolve = upscalingFilter == UpscalingFilterSelection.STP
                && antialiasing == AntialiasingMode.TemporalAntiAliasing;
            bool requireFinalPost = (separateUpscale || needsFxaa || temporalResolve) && m_FinalPostMat != null;

            // 6. FilmGrain & LensDistortion (defer FilmGrain and Dithering to FinalPost when requireFinalPost is active — V6 §5.4.3)
            var fg = stack?.GetComponent<FilmGrain>();
            bool fgActive = fg != null && fg.active && fg.IsActive() && fg.intensity.value > 1e-4f;
            Vector4 fgParams = fgActive ? new Vector4(fg.intensity.value, fg.response.value, 0f, 0f) : Vector4.zero;
            if (fgActive && !requireFinalPost)
                m_UberPostMat.EnableKeyword(k_KwFilmGrain);
            m_UberPostMat.SetVector(s_FilmGrainParamsId, fgParams);

            var ld = stack?.GetComponent<LensDistortion>();
            bool ldActive = ld != null && ld.active && ld.IsActive() && Mathf.Abs(ld.intensity.value) > 1e-4f;
            if (ldActive)
            {
                m_UberPostMat.EnableKeyword(k_KwDistortion);
                float intensity = Mathf.Clamp(ld.intensity.value, -1f, 1f);
                float amount = 1.6f * Mathf.Max(Mathf.Abs(intensity * 100f), 1f);
                float theta = Mathf.Deg2Rad * Mathf.Min(160f, amount);
                float sigma = 2f * Mathf.Tan(0.5f * theta);
                float invScale = 1f / Mathf.Max(0.01f, ld.scale.value);
                m_UberPostMat.SetVector(s_LensDistortionParamsId, new Vector4(theta, sigma, invScale, intensity));
                m_UberPostMat.SetVector(s_LensDistortionCenterId, new Vector4(
                    2f * ld.center.value.x - 1f, 2f * ld.center.value.y - 1f,
                    Mathf.Max(1e-4f, ld.xMultiplier.value), Mathf.Max(1e-4f, ld.yMultiplier.value)));
            }
            else
            {
                m_UberPostMat.SetVector(s_LensDistortionParamsId, new Vector4(0f, 1f, 1f, 0f));
                m_UberPostMat.SetVector(s_LensDistortionCenterId, new Vector4(0.5f, 0.5f, 1f, 1f));
            }

            if (dithering && !requireFinalPost)
                m_UberPostMat.EnableKeyword(k_KwDithering);
            if (useFastSrgb)
                m_UberPostMat.EnableKeyword(k_KwFastSrgb);

            if (requireFinalPost)
            {
                // The final pass reads the camera's precision, including packed HDR.
                // Promoting it to DefaultHDR changes the rounding before filtering.
                var uberOut = EnsureUberOutRT(width, height, activeSource.format);
                cmd.Blit(activeSource, uberOut, m_UberPostMat, 0);

                m_FinalPostMat.shaderKeywords = null;
                if (preserveAlpha)
                    m_FinalPostMat.EnableKeyword("_ENABLE_ALPHA_OUTPUT");
                if (needsUpscale && upscalingFilter == UpscalingFilterSelection.Point)
                    m_FinalPostMat.EnableKeyword(k_KwPointSampling);
                else if (needsUpscale && upscalingFilter == UpscalingFilterSelection.FSR)
                    m_FinalPostMat.EnableKeyword(k_KwRcas);
                if (needsFxaa)
                    m_FinalPostMat.EnableKeyword(k_KwFxaa);
                if (fgActive)
                    m_FinalPostMat.EnableKeyword(k_KwFilmGrain);
                if (dithering)
                    m_FinalPostMat.EnableKeyword(k_KwDithering);
                m_FinalPostMat.SetVector(s_FilmGrainParamsId, fgParams);
                cmd.Blit(uberOut, destTarget, m_FinalPostMat, 0);
            }
            else
            {
                // Final UberPost composite blit
                cmd.Blit(activeSource, destTarget, m_UberPostMat, 0);
            }
        }

        private void ReleaseBloomMips()
        {
            for (int i = 0; i < MaxBloomMips; i++)
            {
                if (m_MipDown[i] != null) { m_MipDown[i].Release(); CoreUtils.Destroy(m_MipDown[i]); m_MipDown[i] = null; }
                if (m_MipUp[i] != null) { m_MipUp[i].Release(); CoreUtils.Destroy(m_MipUp[i]); m_MipUp[i] = null; }
            }
            m_CachedWidth = 0;
            m_CachedHeight = 0;
            m_CachedDownres = 0;
        }

        public void Dispose()
        {
            ReleaseBloomMips();
            if (m_InternalLutHdrRT != null) { m_InternalLutHdrRT.Release(); CoreUtils.Destroy(m_InternalLutHdrRT); m_InternalLutHdrRT = null; }
            if (m_InternalLutLdrRT != null) { m_InternalLutLdrRT.Release(); CoreUtils.Destroy(m_InternalLutLdrRT); m_InternalLutLdrRT = null; }
            if (m_PaniniOutRT != null) { m_PaniniOutRT.Release(); CoreUtils.Destroy(m_PaniniOutRT); m_PaniniOutRT = null; }
            if (m_OtherPaniniOutRT != null) { m_OtherPaniniOutRT.Release(); CoreUtils.Destroy(m_OtherPaniniOutRT); m_OtherPaniniOutRT = null; }
            if (m_UberOutRT != null) { m_UberOutRT.Release(); CoreUtils.Destroy(m_UberOutRT); m_UberOutRT = null; }
            if (m_OtherUberOutRT != null) { m_OtherUberOutRT.Release(); CoreUtils.Destroy(m_OtherUberOutRT); m_OtherUberOutRT = null; }
            m_CachedLutSize = 0;
            if (m_BloomMat != null) { CoreUtils.Destroy(m_BloomMat); m_BloomMat = null; }
            if (m_PaniniMat != null) { CoreUtils.Destroy(m_PaniniMat); m_PaniniMat = null; }
            m_PaniniKeywordMode = 0;
            if (m_DefaultCurve != null) { CoreUtils.Destroy(m_DefaultCurve); m_DefaultCurve = null; }
            if (m_LutBuilderHdrMat != null) { CoreUtils.Destroy(m_LutBuilderHdrMat); m_LutBuilderHdrMat = null; }
            if (m_LutBuilderLdrMat != null) { CoreUtils.Destroy(m_LutBuilderLdrMat); m_LutBuilderLdrMat = null; }
            if (m_UberPostMat != null) { CoreUtils.Destroy(m_UberPostMat); m_UberPostMat = null; }
            if (m_FinalPostMat != null) { CoreUtils.Destroy(m_FinalPostMat); m_FinalPostMat = null; }
        }
    }
}
