using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace UnityEngine.Rendering.Universal
{
    internal sealed class Renderer2D : ScriptableRenderer
    {
        internal override bool requiresHdrIntermediate => true;
        internal override PostProcessData PostProcessResources => m_Data != null ? m_Data.postProcessData : null;
        // The sorting layer blit samples the scene even on LDR cameras without post-processing.
        internal override bool NeedsSampledColor(bool screenTarget) =>
            (screenTarget && m_Data != null && m_Data.useCameraSortingLayerTexture) || base.NeedsSampledColor(screenTarget);

        private static readonly ShaderTagId s_Universal2DTag = new ShaderTagId("Universal2D");
        private static readonly ShaderTagId s_SrpDefaultUnlitTag = new ShaderTagId("SRPDefaultUnlit");
        private static readonly ShaderTagId s_NormalsRenderingTag = new ShaderTagId("NormalsRendering");

        private static readonly int[] s_ShapeLightTexIds = new[]
        {
            Shader.PropertyToID("_ShapeLightTexture0"),
            Shader.PropertyToID("_ShapeLightTexture1"),
            Shader.PropertyToID("_ShapeLightTexture2"),
            Shader.PropertyToID("_ShapeLightTexture3"),
        };
        private static readonly int[] s_ShapeLightBlendIds = new[]
        {
            Shader.PropertyToID("_ShapeLightBlendFactors0"),
            Shader.PropertyToID("_ShapeLightBlendFactors1"),
            Shader.PropertyToID("_ShapeLightBlendFactors2"),
            Shader.PropertyToID("_ShapeLightBlendFactors3"),
        };
        private static readonly int[] s_ShapeLightMaskFilterIds = new[]
        {
            Shader.PropertyToID("_ShapeLightMaskFilter0"),
            Shader.PropertyToID("_ShapeLightMaskFilter1"),
            Shader.PropertyToID("_ShapeLightMaskFilter2"),
            Shader.PropertyToID("_ShapeLightMaskFilter3"),
        };
        private static readonly int[] s_ShapeLightInvFilterIds = new[]
        {
            Shader.PropertyToID("_ShapeLightInvertedFilter0"),
            Shader.PropertyToID("_ShapeLightInvertedFilter1"),
            Shader.PropertyToID("_ShapeLightInvertedFilter2"),
            Shader.PropertyToID("_ShapeLightInvertedFilter3"),
        };
        private static readonly string[] s_UseShapeLightKeywords = new[]
        {
            "USE_SHAPE_LIGHT_TYPE_0",
            "USE_SHAPE_LIGHT_TYPE_1",
            "USE_SHAPE_LIGHT_TYPE_2",
            "USE_SHAPE_LIGHT_TYPE_3",
        };
        private static readonly int s_ShapeLightActiveMaskId = Shader.PropertyToID("_ShapeLightActiveMask");
        private static readonly int s_HdrEmulationScaleId = Shader.PropertyToID("_HDREmulationScale");
        private static readonly int s_InverseHdrEmulationScaleId = Shader.PropertyToID("_InverseHDREmulationScale");
        private static readonly int s_FalloffLookupId = Shader.PropertyToID("_FalloffLookup");
        private static readonly int s_NormalMapId = Shader.PropertyToID("_NormalMap");
        private static readonly int s_LightColorId = Shader.PropertyToID("_LightColor");
        private static readonly int s_LightPosId = Shader.PropertyToID("_LightPos");
        private static readonly int s_LightRadiiId = Shader.PropertyToID("_LightRadii");
        private static readonly int s_LightAnglesId = Shader.PropertyToID("_LightAngles");
        private static readonly int s_LightCookieTexId = Shader.PropertyToID("_LightCookieTex");
        private static readonly int s_LightCookieUVRectId = Shader.PropertyToID("_LightCookieUVRect");
        private static readonly int s_Light2DParamsId = Shader.PropertyToID("_Light2DParams");
        private static readonly int s_ShadowTexId = Shader.PropertyToID("_ShadowTex");
        private static readonly int s_SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int s_DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int s_MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int s_UnshadowUVRectId = Shader.PropertyToID("_UnshadowUVRect");
        private static readonly int s_UnshadowAlphaCutoffId = Shader.PropertyToID("_UnshadowAlphaCutoff");
        private static readonly int s_CameraSortingLayerTexId = Shader.PropertyToID("_CameraSortingLayerTexture");
        private static readonly int s_CameraSortingLayerTexelSizeId = Shader.PropertyToID("_CameraSortingLayerTexture_TexelSize");
        private static readonly int s_BlitTextureId = Shader.PropertyToID("_BlitTexture");
        private static readonly int s_BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");

        private const string k_UsePointLightCookies = "USE_POINT_LIGHT_COOKIES";
        private const string k_UseAdditiveBlending = "USE_ADDITIVE_BLENDING";
        private const string k_UseNormalMap = "USE_NORMAL_MAP";
        private const string k_LightQualityFast = "LIGHT_QUALITY_FAST";
        private const string k_UseShadowMap = "USE_SHADOW_MAP";
        private const string k_UseVolumetric = "USE_VOLUMETRIC";

        private static Texture2D s_FalloffLookupTex;
        private static Texture2D s_PointLookup;
        private static readonly int s_PointLookupId = Shader.PropertyToID("_LightLookup");

        // 17.0 2D lighting protocol §1.2. The center is texel (128,128),
        // and the outermost row and column close the positive rim.
        private static Texture2D PointLookup()
        {
            if (s_PointLookup != null) return s_PointLookup;
            const int n = 256;
            var format = SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf) ? TextureFormat.RGBAHalf
                : SystemInfo.SupportsTextureFormat(TextureFormat.RGBAFloat) ? TextureFormat.RGBAFloat : TextureFormat.RGBA32;
            var tex = new Texture2D(n, n, format, false, true)
            {
                name = "_LightLookup",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color[n * n];
            for (int y = 0; y < n; ++y)
            for (int x = 0; x < n; ++x)
            {
                var v = new Vector2(n / 2 - x, n / 2 - y);
                var dir = v.normalized;
                float radius = x == n - 1 || y == n - 1 ? 0 : Mathf.Clamp01(1f - v.magnitude * (2f / n));
                pixels[y * n + x] = new Color(radius, 1f - Mathf.Acos(dir.y) / Mathf.PI, dir.x, dir.y);
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            s_PointLookup = tex;
            return tex;
        }

        private static Texture2D EnsureFalloffLookupTexture()
        {
            if (s_FalloffLookupTex != null)
                return s_FalloffLookupTex;

            // Exact URP 17 _FalloffLookup: 2048x128 R8G8B8A8_SRGB, base = (y' + 64)/256, exponent = ln(1-base)/ln(base)
            const int width = 2048;
            const int height = 128;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false, linear: false)
            {
                name = "_FalloffLookup",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                double baseVal = (y + 64.0) / 256.0;
                double exponent = Math.Log(1.0 - baseVal) / Math.Log(baseVal);
                int rowOffset = y * width;
                for (int x = 0; x < width; x++)
                {
                    double t = x / (double)width;
                    double r = t <= 0.0 ? 0.0 : Math.Pow(t, exponent);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt((float)(r * 255.0)), 0, 255);
                    pixels[rowOffset + x] = new Color32(b, b, b, 255);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            s_FalloffLookupTex = tex;
            return tex;
        }

        private struct LayerBatch
        {
            public short lowerBound;
            public short upperBound;
            public int representativeLayerId;
            public int startLayerIndex;
            public int endLayerIndex;
        }

        private readonly Renderer2DData m_Data;
        private readonly RenderTexture[] m_LightTextures = new RenderTexture[4];
        private readonly RenderTargetIdentifier[] m_LightTargetIds = new RenderTargetIdentifier[4];
        private readonly RenderTargetIdentifier[][] m_PackedMrtTargetIds = new[]
        {
            new RenderTargetIdentifier[1],
            new RenderTargetIdentifier[2],
            new RenderTargetIdentifier[3],
            new RenderTargetIdentifier[4],
        };
        private readonly int[] m_ActiveBlendStyleIndices = new int[4];
        private int m_ActiveBlendStyleCount;
        private RenderTexture m_LightDepthRT;
        private RenderTexture m_ShadowMaskRT;
        private RenderTexture m_NormalMapRT;
        private readonly List<Light2D> m_VisibleLights = new List<Light2D>(16);
        private readonly List<Light2D> m_BatchLights = new List<Light2D>(16);
        private readonly List<LayerBatch> m_LayerBatches = new List<LayerBatch>(8);
        private SortingLayer[] m_CachedSortingLayers;
        private RenderTexture m_CameraSortingLayerRT;
        private int m_LightRTWidth;
        private int m_LightRTHeight;
        private int m_SortingRTWidth;
        private int m_SortingRTHeight;
        private FilterMode m_SortingRTFilterMode;
        private Material m_Light2DMat;
        private Material m_Shadow2DMat;
        private Material m_UnshadowGeoMat;
        private Material m_UnshadowSpriteMat;
        private Material m_CoreBlitMat;
        private Mesh m_QuadMesh;
        private Mesh m_ShadowQuadMesh;
        private Mesh m_UnshadowMesh;
        private Mesh m_ShapeLightMesh;
        private readonly List<Vector3> m_ShadowVerts = new List<Vector3>(64);
        private readonly List<int> m_ShadowIndices = new List<int>(96);
        private readonly List<Vector3> m_UnshadowVerts = new List<Vector3>(64);
        private readonly List<int> m_UnshadowIndices = new List<int>(96);
        private readonly List<Vector3> m_ShapeVerts = new List<Vector3>(64);
        private readonly List<Color> m_ShapeColors = new List<Color>(64);
        private readonly List<int> m_ShapeIndices = new List<int>(96);
        private readonly List<Vector2> m_Poly2D = new List<Vector2>(64);
        private readonly List<int> m_EarIdx = new List<int>(64);
        private readonly Vector3[] m_FallbackRectPath = new Vector3[4];
        private readonly Vector3[] m_ParametricPath = new Vector3[64];

        public Renderer2D(Renderer2DData data) : base(data)
        {
            m_Data = data;
        }

        public override void Setup(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            AddRenderPasses(ref renderingData);
        }

        private void EnsureLightResources(int camWidth, int camHeight)
        {
            if (m_Light2DMat == null)
            {
                var sh = Shader.Find("Hidden/Light2D");
                if (sh != null)
                    m_Light2DMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (m_Shadow2DMat == null)
            {
                var sh = Shader.Find("Hidden/ShadowProjected2D");
                if (sh != null)
                    m_Shadow2DMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (m_UnshadowGeoMat == null)
            {
                var sh = Shader.Find("Hidden/Shadow2DUnshadowGeometry");
                if (sh != null)
                    m_UnshadowGeoMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (m_UnshadowSpriteMat == null)
            {
                var sh = Shader.Find("Hidden/Shadow2DUnshadowSprite");
                if (sh != null)
                    m_UnshadowSpriteMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (m_CoreBlitMat == null)
            {
                var sh = Shader.Find("Hidden/Universal/CoreBlit");
                if (sh != null)
                    m_CoreBlitMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (m_QuadMesh == null)
            {
                m_QuadMesh = new Mesh { name = "URP2DLightQuad", hideFlags = HideFlags.HideAndDontSave };
                m_QuadMesh.vertices = new[]
                {
                    new Vector3(-1f, -1f, 0f),
                    new Vector3( 1f, -1f, 0f),
                    new Vector3( 1f,  1f, 0f),
                    new Vector3(-1f,  1f, 0f),
                };
                m_QuadMesh.uv = new[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(1f, 0f),
                    new Vector2(1f, 1f),
                    new Vector2(0f, 1f),
                };
                m_QuadMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            }
            if (m_ShadowQuadMesh == null)
            {
                m_ShadowQuadMesh = new Mesh { name = "URP2DShadowQuad", hideFlags = HideFlags.HideAndDontSave };
            }
            if (m_UnshadowMesh == null)
            {
                m_UnshadowMesh = new Mesh { name = "URP2DUnshadowGeo", hideFlags = HideFlags.HideAndDontSave };
            }
            if (m_ShapeLightMesh == null)
            {
                m_ShapeLightMesh = new Mesh { name = "URP2DShapeLight", hideFlags = HideFlags.HideAndDontSave };
            }

            float scale = m_Data != null ? m_Data.lightRenderTextureScale : 0.5f;
            int w = Mathf.Max(8, Mathf.RoundToInt(camWidth * scale));
            int h = Mathf.Max(8, Mathf.RoundToInt(camHeight * scale));
            if (m_LightTextures[0] == null || m_LightRTWidth != w || m_LightRTHeight != h)
            {
                ReleaseLightTextures();
                m_LightRTWidth = w;
                m_LightRTHeight = h;
                // Accumulate in the blendable HDR format. Rounding happens on each light draw.
                var lightDescriptor = UniversalRenderPipeline.MakeCameraTargetDescriptor(w, h, true);
                if (!SystemInfo.IsFormatSupported(lightDescriptor.graphicsFormat, GraphicsFormatUsage.Blend))
                    lightDescriptor.graphicsFormat = GraphicsFormat.R8G8B8A8_UNorm;
                for (int i = 0; i < 4; i++)
                {
                    m_LightTextures[i] = new RenderTexture(lightDescriptor)
                    {
                        filterMode = FilterMode.Bilinear,
                        wrapMode = TextureWrapMode.Clamp,
                        hideFlags = HideFlags.HideAndDontSave,
                    };
                    m_LightTextures[i].Create();
                    m_LightTargetIds[i] = new RenderTargetIdentifier(m_LightTextures[i]);
                }
                m_LightDepthRT = new RenderTexture(w, h, 16, RenderTextureFormat.Depth)
                {
                    name = "_Light2DDepth",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                m_LightDepthRT.Create();
                m_ShadowMaskRT = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32)
                {
                    name = "_ShadowMask2D",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                m_ShadowMaskRT.Create();
                m_NormalMapRT = new RenderTexture(lightDescriptor)
                {
                    name = "_NormalMap2D",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                m_NormalMapRT.Create();
            }
        }

        private RenderTexture EnsureSortingLayerTexture(RenderTextureDescriptor cameraDescriptor)
        {
            Downsampling downsampling = m_Data != null ? m_Data.cameraSortingLayerDownsamplingMethod : Downsampling.None;
            RenderTextureDescriptor desc = cameraDescriptor;
            desc.width = Mathf.Max(1, desc.width);
            desc.height = Mathf.Max(1, desc.height);
            CopyCameraSortingLayerPass.ConfigureDescriptor(downsampling, ref desc, out FilterMode filterMode);

            int w = desc.width;
            int h = desc.height;
            if (m_CameraSortingLayerRT != null
                && m_SortingRTWidth == w
                && m_SortingRTHeight == h
                && m_SortingRTFilterMode == filterMode
                && m_CameraSortingLayerRT.IsCreated())
                return m_CameraSortingLayerRT;

            if (m_CameraSortingLayerRT != null)
            {
                m_CameraSortingLayerRT.Release();
                CoreUtils.Destroy(m_CameraSortingLayerRT);
            }
            m_CameraSortingLayerRT = new RenderTexture(w, h, 0, RenderTextureFormat.DefaultHDR)
            {
                name = "_CameraSortingLayerTexture",
                antiAliasing = 1,
                filterMode = filterMode,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            m_CameraSortingLayerRT.Create();
            m_SortingRTWidth = w;
            m_SortingRTHeight = h;
            m_SortingRTFilterMode = filterMode;
            return m_CameraSortingLayerRT;
        }

        private void ReleaseLightTextures()
        {
            for (int i = 0; i < 4; i++)
            {
                if (m_LightTextures[i] != null)
                {
                    m_LightTextures[i].Release();
                    CoreUtils.Destroy(m_LightTextures[i]);
                    m_LightTextures[i] = null;
                }
            }
            if (m_LightDepthRT != null)
            {
                m_LightDepthRT.Release();
                CoreUtils.Destroy(m_LightDepthRT);
                m_LightDepthRT = null;
            }
            if (m_ShadowMaskRT != null)
            {
                m_ShadowMaskRT.Release();
                CoreUtils.Destroy(m_ShadowMaskRT);
                m_ShadowMaskRT = null;
            }
            if (m_NormalMapRT != null)
            {
                m_NormalMapRT.Release();
                CoreUtils.Destroy(m_NormalMapRT);
                m_NormalMapRT = null;
            }
            m_LightRTWidth = 0;
            m_LightRTHeight = 0;
        }

        private static bool LayerArrayContains(int[] layers, int layerId, bool emptyMeansAll)
        {
            if (layers == null) return true;
            if (layers.Length == 0) return emptyMeansAll;
            for (int i = 0; i < layers.Length; i++)
                if (layers[i] == layerId) return true;
            return false;
        }

        private static bool LightTargetsAnySortingLayer(Light2D light)
        {
            var layers = light.targetSortingLayers;
            if (layers == null) return true;
            return layers.Length > 0;
        }

        private static bool LightAffectsSortingLayer(Light2D light, int sortingLayerId)
        {
            return LayerArrayContains(light.targetSortingLayers, sortingLayerId, emptyMeansAll: false);
        }

        private static bool CasterAffectsSortingLayer(ShadowCaster2D caster, int sortingLayerId)
        {
            return LayerArrayContains(caster.applyToSortingLayers, sortingLayerId, emptyMeansAll: true);
        }

        private static void SetMaterialKeyword(Material mat, string keyword, bool enabled)
        {
            if (enabled)
                mat.EnableKeyword(keyword);
            else
                mat.DisableKeyword(keyword);
        }

        private static bool CasterSelfShadows(ShadowCaster2D caster)
        {
            return caster.selfShadows
                || caster.castingOption == ShadowCaster2D.ShadowCastingOptions.CastAndSelfShadow
                || caster.castingOption == ShadowCaster2D.ShadowCastingOptions.SelfShadow;
        }

        private static float Cross2D(Vector2 a, Vector2 b, Vector2 c)
        {
            return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        }

        private static bool PointInTriangle2D(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float c1 = Cross2D(a, b, p);
            float c2 = Cross2D(b, c, p);
            float c3 = Cross2D(c, a, p);
            return c1 >= -1e-6f && c2 >= -1e-6f && c3 >= -1e-6f;
        }

        /// <summary>
        /// Zero-allocation ear-clipping triangulator for simple convex or concave 2D polygons.
        /// Writes triangle vertex indices (offset by <paramref name="vertexOffset"/>) into <paramref name="outIndices"/>
        /// and returns the signed 2x area of the input polygon (> 0 for CCW, &lt; 0 for CW).
        /// </summary>
        private float TriangulatePolygonEarClipping(List<Vector2> poly, int vertexOffset, List<int> outIndices)
        {
            int n = poly.Count;
            if (n < 3) return 0f;

            float signedArea2 = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = poly[i];
                Vector2 p1 = poly[(i + 1) % n];
                signedArea2 += p0.x * p1.y - p1.x * p0.y;
            }

            if (n == 3)
            {
                outIndices.Add(vertexOffset);
                outIndices.Add(vertexOffset + 1);
                outIndices.Add(vertexOffset + 2);
                return signedArea2;
            }

            m_EarIdx.Clear();
            if (signedArea2 >= 0f)
            {
                for (int i = 0; i < n; i++) m_EarIdx.Add(i);
            }
            else
            {
                for (int i = n - 1; i >= 0; i--) m_EarIdx.Add(i);
            }

            int guard = n * n;
            while (m_EarIdx.Count > 3 && guard-- > 0)
            {
                int rem = m_EarIdx.Count;
                bool clipped = false;
                for (int i = 0; i < rem; i++)
                {
                    int prevIdx = m_EarIdx[(i + rem - 1) % rem];
                    int currIdx = m_EarIdx[i];
                    int nextIdx = m_EarIdx[(i + 1) % rem];

                    Vector2 a = poly[prevIdx];
                    Vector2 b = poly[currIdx];
                    Vector2 c = poly[nextIdx];

                    if (Cross2D(a, b, c) <= 1e-6f)
                        continue;

                    bool containsAny = false;
                    for (int j = 0; j < rem; j++)
                    {
                        int testIdx = m_EarIdx[j];
                        if (testIdx == prevIdx || testIdx == currIdx || testIdx == nextIdx)
                            continue;
                        if (PointInTriangle2D(poly[testIdx], a, b, c))
                        {
                            containsAny = true;
                            break;
                        }
                    }

                    if (!containsAny)
                    {
                        outIndices.Add(vertexOffset + prevIdx);
                        outIndices.Add(vertexOffset + currIdx);
                        outIndices.Add(vertexOffset + nextIdx);
                        m_EarIdx.RemoveAt(i);
                        clipped = true;
                        break;
                    }
                }

                if (!clipped)
                    break;
            }

            if (m_EarIdx.Count == 3)
            {
                outIndices.Add(vertexOffset + m_EarIdx[0]);
                outIndices.Add(vertexOffset + m_EarIdx[1]);
                outIndices.Add(vertexOffset + m_EarIdx[2]);
            }
            else if (m_EarIdx.Count > 3)
            {
                // Degenerate/collinear fallback so no vertices are dropped
                int v0 = m_EarIdx[0];
                for (int i = 1; i < m_EarIdx.Count - 1; i++)
                {
                    outIndices.Add(vertexOffset + v0);
                    outIndices.Add(vertexOffset + m_EarIdx[i]);
                    outIndices.Add(vertexOffset + m_EarIdx[i + 1]);
                }
            }

            return signedArea2;
        }

        private bool TryGetCasterPath(ShadowCaster2D caster, out Vector3[] path, out int count, out SpriteRenderer spriteRenderer)
        {
            spriteRenderer = null;
            if (caster.useRendererSilhouette)
                caster.TryGetComponent<SpriteRenderer>(out spriteRenderer);

            var explicitPath = caster.shapePath;
            if (explicitPath != null && explicitPath.Length >= 2)
            {
                path = explicitPath;
                count = explicitPath.Length;
                return true;
            }

            var shadowMesh = caster.mesh;
            if (shadowMesh != null)
            {
                Bounds mb = shadowMesh.bounds;
                if (mb.size.x > 1e-4f || mb.size.y > 1e-4f)
                {
                    m_FallbackRectPath[0] = new Vector3(mb.min.x, mb.min.y, 0f);
                    m_FallbackRectPath[1] = new Vector3(mb.max.x, mb.min.y, 0f);
                    m_FallbackRectPath[2] = new Vector3(mb.max.x, mb.max.y, 0f);
                    m_FallbackRectPath[3] = new Vector3(mb.min.x, mb.max.y, 0f);
                    path = m_FallbackRectPath;
                    count = 4;
                    return true;
                }
            }

            if (spriteRenderer != null && spriteRenderer.sprite != null)
            {
                Bounds b = spriteRenderer.sprite.bounds;
                m_FallbackRectPath[0] = new Vector3(b.min.x, b.min.y, 0f);
                m_FallbackRectPath[1] = new Vector3(b.max.x, b.min.y, 0f);
                m_FallbackRectPath[2] = new Vector3(b.max.x, b.max.y, 0f);
                m_FallbackRectPath[3] = new Vector3(b.min.x, b.max.y, 0f);
                path = m_FallbackRectPath;
                count = 4;
                return true;
            }

            path = null;
            count = 0;
            return false;
        }

        private bool RenderShadowMask2D(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            Light2D light,
            Vector3 lightPos,
            float outerRadius,
            Matrix4x4 viewMat,
            Matrix4x4 projMat,
            bool filterBySortingLayer,
            int sortingLayerId)
        {
            if (m_ShadowMaskRT == null || m_Shadow2DMat == null)
                return false;

            m_ShadowVerts.Clear();
            m_ShadowIndices.Clear();
            m_UnshadowVerts.Clear();
            m_UnshadowIndices.Clear();

            float extrudeDist = Mathf.Max(outerRadius * 2.5f, 4f);
            var casters = ShadowCaster2D.s_ActiveCasters;
            bool hasAnySpriteUnshadow = false;

            for (int c = 0; c < casters.Count; c++)
            {
                var caster = casters[c];
                if (caster == null || !caster.isActiveAndEnabled || !caster.castsShadows) continue;
                if (caster.castingOption == ShadowCaster2D.ShadowCastingOptions.NoShadow) continue;
                if (filterBySortingLayer && !CasterAffectsSortingLayer(caster, sortingLayerId)) continue;

                if (!TryGetCasterPath(caster, out var path, out int pathCount, out var sr))
                    continue;

                Matrix4x4 l2w = caster.transform.localToWorldMatrix;
                Vector3 cPos = caster.transform.position;
                float maxCasterRadius = 0f;
                for (int k = 0; k < pathCount; k++)
                {
                    Vector3 wp = l2w.MultiplyPoint3x4(path[k]);
                    float rx = wp.x - cPos.x;
                    float ry = wp.y - cPos.y;
                    float r = Mathf.Sqrt(rx * rx + ry * ry);
                    if (r > maxCasterRadius) maxCasterRadius = r;
                }
                float dx = cPos.x - lightPos.x;
                float dy = cPos.y - lightPos.y;
                float maxDist = outerRadius + maxCasterRadius + 4f;
                if (dx * dx + dy * dy > maxDist * maxDist)
                    continue;

                if (caster.castingOption != ShadowCaster2D.ShadowCastingOptions.SelfShadow)
                {
                    for (int e = 0; e < pathCount; e++)
                    {
                        Vector3 p0 = l2w.MultiplyPoint3x4(path[e]);
                        Vector3 p1 = l2w.MultiplyPoint3x4(path[(e + 1) % pathCount]);
                        Vector2 d0 = new Vector2(p0.x - lightPos.x, p0.y - lightPos.y);
                        Vector2 d1 = new Vector2(p1.x - lightPos.x, p1.y - lightPos.y);
                        float len0 = d0.magnitude;
                        float len1 = d1.magnitude;
                        if (len0 < 1e-4f || len1 < 1e-4f) continue;

                        Vector3 e0 = new Vector3(p0.x + (d0.x / len0) * extrudeDist, p0.y + (d0.y / len0) * extrudeDist, p0.z);
                        Vector3 e1 = new Vector3(p1.x + (d1.x / len1) * extrudeDist, p1.y + (d1.y / len1) * extrudeDist, p1.z);

                        int baseIdx = m_ShadowVerts.Count;
                        m_ShadowVerts.Add(p0);
                        m_ShadowVerts.Add(p1);
                        m_ShadowVerts.Add(e1);
                        m_ShadowVerts.Add(e0);
                        m_ShadowIndices.Add(baseIdx); m_ShadowIndices.Add(baseIdx + 2); m_ShadowIndices.Add(baseIdx + 1);
                        m_ShadowIndices.Add(baseIdx); m_ShadowIndices.Add(baseIdx + 3); m_ShadowIndices.Add(baseIdx + 2);
                    }
                }

                // Unshadow non-self-shadowing casters cleanly using ear-clipped geometry and/or exact sprite silhouette
                if (!CasterSelfShadows(caster))
                {
                    if (caster.useRendererSilhouette && sr != null && sr.sprite != null && sr.sprite.texture != null && m_UnshadowSpriteMat != null)
                    {
                        hasAnySpriteUnshadow = true;
                    }
                    else if (pathCount >= 3 && m_UnshadowGeoMat != null)
                    {
                        int baseV = m_UnshadowVerts.Count;
                        m_Poly2D.Clear();
                        for (int k = 0; k < pathCount; k++)
                        {
                            Vector3 wp = l2w.MultiplyPoint3x4(path[k]);
                            m_UnshadowVerts.Add(wp);
                            m_Poly2D.Add(new Vector2(wp.x, wp.y));
                        }
                        TriangulatePolygonEarClipping(m_Poly2D, baseV, m_UnshadowIndices);
                    }
                }
            }

            if (m_ShadowVerts.Count == 0)
                return false;

            // 1. Render projected shadow wedges into pooled m_ShadowMaskRT (cleared to 1.0 = unshadowed)
            cmd.SetRenderTarget(m_ShadowMaskRT);
            cmd.SetViewport(new Rect(0, 0, m_ShadowMaskRT.width, m_ShadowMaskRT.height));
            cmd.ClearRenderTarget(false, true, Color.white);
            cmd.SetViewProjectionMatrices(viewMat, projMat);

            m_ShadowQuadMesh.Clear(true);
            m_ShadowQuadMesh.SetVertices(m_ShadowVerts);
            m_ShadowQuadMesh.SetTriangles(m_ShadowIndices, 0, true);
            cmd.DrawMesh(m_ShadowQuadMesh, Matrix4x4.identity, m_Shadow2DMat, 0, 0);

            // 2. Unshadow non-self-shadowing caster polygons (Hidden/Shadow2DUnshadowGeometry)
            if (m_UnshadowVerts.Count >= 3 && m_UnshadowIndices.Count >= 3 && m_UnshadowGeoMat != null)
            {
                m_UnshadowMesh.Clear(true);
                m_UnshadowMesh.SetVertices(m_UnshadowVerts);
                m_UnshadowMesh.SetTriangles(m_UnshadowIndices, 0, true);
                cmd.DrawMesh(m_UnshadowMesh, Matrix4x4.identity, m_UnshadowGeoMat, 0, 0);
            }

            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            // 3. Unshadow non-self-shadowing sprite silhouettes with exact trimmed textureRect alignment
            if (hasAnySpriteUnshadow && m_UnshadowSpriteMat != null && m_QuadMesh != null)
            {
                for (int c = 0; c < casters.Count; c++)
                {
                    var caster = casters[c];
                    if (caster == null || !caster.isActiveAndEnabled || !caster.castsShadows || CasterSelfShadows(caster))
                        continue;
                    if (caster.castingOption == ShadowCaster2D.ShadowCastingOptions.NoShadow)
                        continue;
                    if (filterBySortingLayer && !CasterAffectsSortingLayer(caster, sortingLayerId))
                        continue;
                    if (!caster.useRendererSilhouette) continue;
                    if (!caster.TryGetComponent<SpriteRenderer>(out var sr) || sr.sprite == null || sr.sprite.texture == null)
                        continue;

                    var sp = sr.sprite;
                    var tex = sp.texture;
                    Bounds b = sp.bounds;
                    Vector3 lossy = caster.transform.lossyScale;
                    float spriteRadius = Mathf.Sqrt(b.extents.x * b.extents.x * lossy.x * lossy.x + b.extents.y * b.extents.y * lossy.y * lossy.y);
                    Vector3 cPos = caster.transform.position;
                    float dx = cPos.x - lightPos.x;
                    float dy = cPos.y - lightPos.y;
                    float maxDist = outerRadius + spriteRadius + 4f;
                    if (dx * dx + dy * dy > maxDist * maxDist)
                        continue;

                    Rect tr = sp.textureRect;
                    Vector4 uvRect = new Vector4(
                        tr.x / Mathf.Max(1, tex.width),
                        tr.y / Mathf.Max(1, tex.height),
                        tr.width / Mathf.Max(1, tex.width),
                        tr.height / Mathf.Max(1, tex.height));

                    Matrix4x4 model = ComputeSpriteLightQuadMatrix(caster.transform, sp, tr, sr.flipX, sr.flipY);

                    cmd.SetRenderTarget(m_ShadowMaskRT);
                    cmd.SetViewport(new Rect(0, 0, m_ShadowMaskRT.width, m_ShadowMaskRT.height));
                    cmd.SetViewProjectionMatrices(viewMat, projMat);
                    m_UnshadowSpriteMat.SetTexture(s_MainTexId, tex);
                    cmd.SetGlobalVector(s_UnshadowUVRectId, uvRect);
                    cmd.SetGlobalFloat(s_UnshadowAlphaCutoffId, caster.alphaCutoff);
                    cmd.DrawMesh(m_QuadMesh, model, m_UnshadowSpriteMat, 0, 0);
                    context.ExecuteCommandBuffer(cmd);
                    cmd.Clear();
                }
            }

            return true;
        }

        private bool BuildShapeLightMesh(Vector3[] path, int count, float falloffSize, Vector2 falloffOffset, bool roundCorners)
        {
            if (path == null || count < 3)
                return false;

            m_ShapeVerts.Clear();
            m_ShapeColors.Clear();
            m_ShapeIndices.Clear();
            m_Poly2D.Clear();

            for (int i = 0; i < count; i++)
            {
                // A repeated endpoint has no edge normal. Use one vertex
                // for both incident edges so the corner gets one complete arc.
                if (m_ShapeVerts.Count > 0 && path[i].Equals(m_ShapeVerts[m_ShapeVerts.Count - 1]))
                    continue;
                m_ShapeVerts.Add(path[i]);
                m_ShapeColors.Add(Color.white);
                m_Poly2D.Add(new Vector2(path[i].x, path[i].y));
            }

            count = m_ShapeVerts.Count;
            if (count > 1 && m_ShapeVerts[count - 1].Equals(m_ShapeVerts[0]))
            {
                --count;
                m_ShapeVerts.RemoveAt(count);
                m_ShapeColors.RemoveAt(count);
                m_Poly2D.RemoveAt(count);
            }
            if (count < 3) return false;

            // Triangulate the core before appending the offset boundary.
            float signedArea2 = TriangulatePolygonEarClipping(m_Poly2D, 0, m_ShapeIndices);
            if (m_ShapeIndices.Count < 3)
                return false;

            // The falloff is a constant-distance offset of the boundary.
            // A convex corner sweeps a circular arc. A miter there would
            // illuminate points farther than the requested falloff radius.
            if (falloffSize > 0.001f)
            {
                float winding = signedArea2 >= 0f ? 1f : -1f;
                int previousEnd = -1;
                for (int i = 0; i < count; ++i)
                {
                    int previous = (i + count - 1) % count;
                    Vector2 point = m_Poly2D[i];
                    Vector2 incoming = (point - m_Poly2D[previous]).normalized;
                    Vector2 outgoing = (m_Poly2D[(i + 1) % count] - point).normalized;
                    if (incoming == Vector2.zero) incoming = outgoing;
                    if (outgoing == Vector2.zero) outgoing = incoming;
                    Vector2 a = winding * new Vector2(incoming.y, -incoming.x);
                    Vector2 b = winding * new Vector2(outgoing.y, -outgoing.x);
                    float turn = winding * (a.x * b.y - a.y * b.x);

                    int start = m_ShapeVerts.Count;
                    if (roundCorners && turn > 0.0001f)
                    {
                        float angle = Mathf.Atan2(turn, Vector2.Dot(a, b));
                        // At most 15 degrees per chord (under 1% radial error).
                        int segments = Mathf.CeilToInt(angle * (12f / Mathf.PI));
                        AddRimPoint(m_ShapeVerts[i], a, falloffSize, falloffOffset);
                        for (int j = 1; j <= segments; ++j)
                        {
                            float phase = winding * angle * j / segments;
                            var normal = j == segments ? b : a * Mathf.Cos(phase)
                                + new Vector2(-a.y, a.x) * Mathf.Sin(phase);
                            AddRimPoint(m_ShapeVerts[i], normal, falloffSize, falloffOffset);
                            m_ShapeIndices.Add(i);
                            m_ShapeIndices.Add(start + j - 1);
                            m_ShapeIndices.Add(start + j);
                        }
                    }
                    else
                    {
                        Vector2 bisector = (a + b).normalized;
                        Vector2 offset = bisector == Vector2.zero ? b
                            : bisector / Mathf.Max(.4f, Vector2.Dot(bisector, b));
                        AddRimPoint(m_ShapeVerts[i], offset, falloffSize, falloffOffset);
                    }
                    if (i > 0) AddRimEdge(previous, i, previousEnd, start);
                    previousEnd = m_ShapeVerts.Count - 1;
                }
                AddRimEdge(count - 1, 0, previousEnd, count);
            }

            m_ShapeLightMesh.Clear(true);
            m_ShapeLightMesh.SetVertices(m_ShapeVerts);
            m_ShapeLightMesh.SetColors(m_ShapeColors);
            m_ShapeLightMesh.SetTriangles(m_ShapeIndices, 0, true);
            return true;
        }

        private void AddRimPoint(Vector3 p, Vector2 normal, float width, Vector2 offset)
        {
            m_ShapeVerts.Add(new Vector3(p.x + normal.x * width + offset.x,
                p.y + normal.y * width + offset.y, p.z));
            m_ShapeColors.Add(new Color(1, 1, 1, 0));
        }

        private void AddRimEdge(int a, int b, int outerA, int outerB)
        {
            m_ShapeIndices.Add(a); m_ShapeIndices.Add(outerA); m_ShapeIndices.Add(outerB);
            m_ShapeIndices.Add(a); m_ShapeIndices.Add(outerB); m_ShapeIndices.Add(b);
        }

        private float ComputeLightOuterRadius(Light2D l)
        {
            switch (l.lightType)
            {
                case Light2D.LightType.Point:
                    return Mathf.Max(0.001f, l.pointLightOuterRadius);
                case Light2D.LightType.Parametric:
                    return Mathf.Max(0.001f, l.shapeLightParametricRadius + l.shapeLightFalloffSize);
                case Light2D.LightType.Sprite:
                    if (l.lightCookieSprite != null)
                    {
                        var ext = l.lightCookieSprite.bounds.extents;
                        return Mathf.Max(0.1f, Mathf.Max(ext.x, ext.y));
                    }
                    return Mathf.Max(0.5f, l.pointLightOuterRadius);
                case Light2D.LightType.Freeform:
                {
                    float maxR = 0.5f;
                    var path = l.shapePath;
                    if (path != null)
                    {
                        for (int i = 0; i < path.Length; i++)
                        {
                            float r = Mathf.Sqrt(path[i].x * path[i].x + path[i].y * path[i].y);
                            if (r > maxR) maxR = r;
                        }
                    }
                    return maxR + l.shapeLightFalloffSize;
                }
                default:
                    return 1f;
            }
        }

        internal static void ApplyTransparencySortMode(Renderer2DData rendererData, Camera camera, ref SortingSettings sortingSettings)
        {
            var mode = rendererData != null ? rendererData.transparencySortMode : TransparencySortMode.Default;
            if (mode == TransparencySortMode.Default)
                mode = (camera != null && camera.orthographic) ? TransparencySortMode.Orthographic : TransparencySortMode.Perspective;

            switch (mode)
            {
                case TransparencySortMode.Perspective:
                    sortingSettings.distanceMetric = DistanceMetric.Perspective;
                    break;
                case TransparencySortMode.Orthographic:
                    sortingSettings.distanceMetric = DistanceMetric.Orthographic;
                    break;
                default:
                    sortingSettings.distanceMetric = DistanceMetric.CustomAxis;
                    sortingSettings.customAxis = rendererData != null ? rendererData.transparencySortAxis : new Vector3(0f, 0f, 1f);
                    break;
            }
        }

        // The cookie UVs span the trimmed region, while the pivot is relative to
        // the original sprite. Atlas coordinates never enter the local transform.
        internal static Matrix4x4 ComputeSpriteLightQuadMatrix(Transform owner, Sprite sprite, Rect rect,
            bool flipX = false, bool flipY = false)
        {
            Vector3 center, extent;
            float ppu = sprite.pixelsPerUnit;
            if (rect.width > 0 && rect.height > 0 && ppu > 0)
            {
                Vector2 half = rect.size * 0.5f;
                center = (sprite.textureRectOffset + half - sprite.pivot) / ppu;
                extent = half / ppu;
            }
            else
            {
                Bounds bounds = sprite.bounds;
                center = bounds.center;
                extent = bounds.extents;
            }
            if (flipX) { center.x = -center.x; extent.x = -extent.x; }
            if (flipY) { center.y = -center.y; extent.y = -extent.y; }
            extent.z = 1f;
            return owner.localToWorldMatrix * Matrix4x4.TRS(center, Quaternion.identity, extent);
        }

        private void DrawNonGlobalLight(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            Light2D l,
            RenderTargetIdentifier targetRT,
            Rect targetViewport,
            Matrix4x4 viewMat,
            Matrix4x4 projMat,
            float lightColorScale,
            bool volumetricPass,
            bool hasNormalMapRT,
            bool filterBySortingLayer,
            int sortingLayerId,
            RenderTargetIdentifier[] mrtTargets = null)
        {
            // SPEC_PROTOCOLS_ADDENDUM.md §1.2 & V7 §2.3:
            // Light2D uploads (intensity * color.a) * color.rgb without extra .linear conversion.
            // Zero-intensity AlphaBlend lights MUST NOT be culled (they write black with cookie alpha for contact shadows).
            Color c = l.color;
            float inten = Mathf.Max(0f, l.intensity) * Mathf.Clamp01(l.color.a);
            bool allowZeroIntensity = !volumetricPass && l.overlapOperation == Light2D.OverlapOperation.AlphaBlend;
            if (inten <= 0f && !allowZeroIntensity)
                return;

            // Never fall back to a circular point quad for empty Freeform or cookie-less Sprite lights
            if (l.lightType == Light2D.LightType.Freeform && (l.shapePath == null || l.shapePath.Length < 3))
                return;

            Sprite cookieSprite = l.lightCookieSprite;
            bool isSpriteLight = l.lightType == Light2D.LightType.Sprite;
            bool hasCookie = cookieSprite != null && cookieSprite.texture != null
                && (l.lightType == Light2D.LightType.Point || isSpriteLight);
            bool hasPointLightCookie = l.lightType == Light2D.LightType.Point
                && cookieSprite != null && cookieSprite.texture != null;
            if (isSpriteLight && !hasCookie)
                return;

            Vector3 pos = l.transform.position;
            float outerR = ComputeLightOuterRadius(l);
            float innerR = l.lightType == Light2D.LightType.Point
                ? Mathf.Clamp(l.pointLightInnerRadius, 0f, outerR)
                : 0f;

            // SPEC_PROTOCOLS_ADDENDUM_V7.md §2.4: volumetric draw only enables USE_SHADOW_MAP when shadowsEnabled && shadowIntensity > 0
            bool wantsShadows = l.shadowsEnabled && l.shadowIntensity > 0.001f
                && (!volumetricPass || (l.renderVolumetricShadows && l.shadowVolumeIntensity > 0.001f));
            bool hasShadowMask = false;
            if (wantsShadows && ShadowCaster2D.s_ActiveCasters.Count > 0)
            {
                hasShadowMask = RenderShadowMask2D(context, cmd, l, pos, outerR, viewMat, projMat, filterBySortingLayer, sortingLayerId);
            }

            // SPEC_PROTOCOLS_ADDENDUM_V7.md §2.3 & §2.4:
            // - Non-volumetric Additive: Blend One One + USE_ADDITIVE_BLENDING
            // - Non-volumetric AlphaBlend: Blend SrcAlpha OneMinusSrcAlpha (no USE_ADDITIVE_BLENDING)
            // - Volumetric Point: Blend One One
            // - Volumetric Non-Point (Freeform, Sprite, Parametric): Blend SrcAlpha One
            BlendMode srcBlend;
            BlendMode dstBlend;
            if (volumetricPass)
            {
                srcBlend = l.lightType == Light2D.LightType.Point ? BlendMode.One : BlendMode.SrcAlpha;
                dstBlend = BlendMode.One;
            }
            else if (l.overlapOperation == Light2D.OverlapOperation.Additive)
            {
                srcBlend = BlendMode.One;
                dstBlend = BlendMode.One;
            }
            else
            {
                srcBlend = BlendMode.SrcAlpha;
                dstBlend = BlendMode.OneMinusSrcAlpha;
            }
            bool useAdditiveKeyword = !volumetricPass && l.overlapOperation == Light2D.OverlapOperation.Additive;
            // SPEC_PROTOCOLS_ADDENDUM_V6.md §3.1: keep USE_NORMAL_MAP enabled on volumetric materials when normalMapQuality != Disabled;
            // fragment shader skips _NormalMap under #if !USE_VOLUMETRIC.
            bool useNormalMap = l.normalMapQuality != Light2D.NormalMapQuality.Disabled
                && (volumetricPass || (hasNormalMapRT && m_NormalMapRT != null));
            bool fastNormalQuality = useNormalMap && l.normalMapQuality == Light2D.NormalMapQuality.Fast;
            m_Light2DMat.SetFloat(s_SrcBlendId, (float)srcBlend);
            m_Light2DMat.SetFloat(s_DstBlendId, (float)dstBlend);
            SetMaterialKeyword(m_Light2DMat, k_UseAdditiveBlending, useAdditiveKeyword);
            SetMaterialKeyword(m_Light2DMat, k_UseShadowMap, hasShadowMask);
            SetMaterialKeyword(m_Light2DMat, k_UseVolumetric, volumetricPass);
            SetMaterialKeyword(m_Light2DMat, k_UseNormalMap, useNormalMap);
            SetMaterialKeyword(m_Light2DMat, k_LightQualityFast, fastNormalQuality);
            SetMaterialKeyword(m_Light2DMat, k_UsePointLightCookies, hasPointLightCookie);

            Rect cookieRect = hasCookie ? cookieSprite.textureRect : default;
            if (hasCookie)
            {
                var tex = cookieSprite.texture;
                Rect tr = cookieRect;
                m_Light2DMat.SetTexture(s_LightCookieTexId, tex);
                cmd.SetGlobalVector(s_LightCookieUVRectId, new Vector4(
                    tr.x / Mathf.Max(1, tex.width),
                    tr.y / Mathf.Max(1, tex.height),
                    tr.width / Mathf.Max(1, tex.width),
                    tr.height / Mathf.Max(1, tex.height)));
            }
            else
            {
                m_Light2DMat.SetTexture(s_LightCookieTexId, Texture2D.whiteTexture);
                cmd.SetGlobalVector(s_LightCookieUVRectId, new Vector4(0f, 0f, 1f, 1f));
            }

            m_Light2DMat.SetTexture(s_ShadowTexId, hasShadowMask ? (Texture)m_ShadowMaskRT : Texture2D.whiteTexture);
            m_Light2DMat.SetTexture(s_NormalMapId, (!volumetricPass && useNormalMap && m_NormalMapRT != null) ? (Texture)m_NormalMapRT : Texture2D.blackTexture);

            float shadowInt = volumetricPass ? l.shadowVolumeIntensity : l.shadowIntensity;
            float volOpacity = volumetricPass ? l.volumeIntensity : 1f;
            float colorGain = inten * lightColorScale;

            if (mrtTargets != null && mrtTargets.Length > 0 && m_LightDepthRT != null)
                cmd.SetRenderTarget(mrtTargets, m_LightDepthRT);
            else
                cmd.SetRenderTarget(targetRT);
            cmd.SetViewport(targetViewport);
            cmd.SetViewProjectionMatrices(viewMat, projMat);
            cmd.SetGlobalVector(s_LightColorId, new Vector4(c.r * colorGain, c.g * colorGain, c.b * colorGain, 1f));
            cmd.SetGlobalVector(s_LightPosId, new Vector4(pos.x, pos.y, pos.z, l.normalMapDistance));
            cmd.SetGlobalVector(s_LightRadiiId, new Vector4(innerR, outerR, Mathf.Max(0.001f, outerR - innerR), l.falloffIntensity));
            cmd.SetGlobalVector(s_Light2DParamsId, new Vector4(shadowInt, volOpacity, isSpriteLight ? 1f : 0f, l.normalMapDistance));

            if (l.lightType == Light2D.LightType.Freeform)
            {
                if (BuildShapeLightMesh(l.shapePath, l.shapePath.Length, l.shapeLightFalloffSize, l.shapeLightFalloffOffset, roundCorners: true))
                    cmd.DrawMesh(m_ShapeLightMesh, l.transform.localToWorldMatrix, m_Light2DMat, 0, 2);
            }
            else if (l.lightType == Light2D.LightType.Parametric)
            {
                int sides = Mathf.Clamp(l.shapeLightParametricSides, 3, m_ParametricPath.Length);
                float r = Mathf.Max(0.001f, l.shapeLightParametricRadius);
                float angleOff = l.shapeLightParametricAngleOffset * Mathf.Deg2Rad;
                for (int s = 0; s < sides; s++)
                {
                    float a = angleOff + (s * Mathf.PI * 2f) / sides;
                    m_ParametricPath[s] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
                }
                if (BuildShapeLightMesh(m_ParametricPath, sides, l.shapeLightFalloffSize, l.shapeLightFalloffOffset, roundCorners: false))
                    cmd.DrawMesh(m_ShapeLightMesh, l.transform.localToWorldMatrix, m_Light2DMat, 0, 2);
            }
            else
            {
                bool hasConeAngle = l.lightType == Light2D.LightType.Point;

                cmd.SetGlobalVector(s_LightAnglesId, new Vector4(
                    Mathf.Clamp(l.pointLightInnerAngle, 0f, 360f) * 0.5f * Mathf.Deg2Rad,
                    Mathf.Clamp(l.pointLightOuterAngle, 0f, 360f) * 0.5f * Mathf.Deg2Rad,
                    l.pointLightOuterAngle,
                    hasConeAngle ? 1f : 0f));

                Matrix4x4 model;
                if (isSpriteLight && hasCookie)
                {
                    model = ComputeSpriteLightQuadMatrix(l.transform, cookieSprite, cookieRect);
                }
                else
                {
                    model = Matrix4x4.TRS(pos, l.transform.rotation, new Vector3(outerR, outerR, 1f));
                }
                cmd.DrawMesh(m_QuadMesh, model, m_Light2DMat, 0, 1);
            }

            // Execute immediately so per-light keywords, cookies, shadows, and pooled meshes never alias across lights
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
        }

        private void CollectVisibleLights(Camera camera)
        {
            m_VisibleLights.Clear();
            int camMask = camera.cullingMask;
            var allLights = Light2D.s_ActiveLights;
            for (int i = 0; i < allLights.Count; i++)
            {
                var l = allLights[i];
                if (l == null || !l.isActiveAndEnabled) continue;
                if ((camMask & (1 << l.gameObject.layer)) == 0) continue;
                if (!LightTargetsAnySortingLayer(l)) continue;
                m_VisibleLights.Add(l);
            }

            // Sort visible lights by lightOrder ascending (stable insertion sort, 0 B alloc)
            for (int i = 1; i < m_VisibleLights.Count; i++)
            {
                var key = m_VisibleLights[i];
                int keyOrder = key.lightOrder;
                int j = i - 1;
                while (j >= 0 && m_VisibleLights[j].lightOrder > keyOrder)
                {
                    m_VisibleLights[j + 1] = m_VisibleLights[j];
                    j--;
                }
                m_VisibleLights[j + 1] = key;
            }
        }

        private bool HasSameLayerLightingSignature(int layerIdA, int layerIdB)
        {
            for (int i = 0; i < m_VisibleLights.Count; i++)
            {
                var l = m_VisibleLights[i];
                if (LightAffectsSortingLayer(l, layerIdA) != LightAffectsSortingLayer(l, layerIdB))
                    return false;
            }
            var casters = ShadowCaster2D.s_ActiveCasters;
            for (int i = 0; i < casters.Count; i++)
            {
                var c = casters[i];
                if (c == null || !c.isActiveAndEnabled || !c.castsShadows) continue;
                if (CasterAffectsSortingLayer(c, layerIdA) != CasterAffectsSortingLayer(c, layerIdB))
                    return false;
            }
            return true;
        }

        private int ResolveSortingLayerIndexById(int sortingLayerId)
        {
            if (m_CachedSortingLayers == null || m_CachedSortingLayers.Length == 0)
                return -1;
            for (int i = 0; i < m_CachedSortingLayers.Length; i++)
            {
                if (m_CachedSortingLayers[i].id == sortingLayerId)
                    return i;
            }
            return -1;
        }

        private void BuildLayerBatches(out int captureAfterLayerIdx)
        {
            m_LayerBatches.Clear();
            captureAfterLayerIdx = -1;
            if (m_CachedSortingLayers == null || m_CachedSortingLayers.Length == 0)
                m_CachedSortingLayers = SortingLayer.layers;

            if (m_Data != null && m_Data.useCameraSortingLayerTexture)
                captureAfterLayerIdx = ResolveSortingLayerIndexById(m_Data.cameraSortingLayerBoundsIndex);

            if (m_CachedSortingLayers == null || m_CachedSortingLayers.Length <= 1)
            {
                int repId = (m_CachedSortingLayers != null && m_CachedSortingLayers.Length == 1) ? m_CachedSortingLayers[0].id : 0;
                m_LayerBatches.Add(new LayerBatch
                {
                    lowerBound = short.MinValue,
                    upperBound = short.MaxValue,
                    representativeLayerId = repId,
                    startLayerIndex = 0,
                    endLayerIndex = 0,
                });
                return;
            }

            int layerCount = m_CachedSortingLayers.Length;
            int batchStart = 0;
            while (batchStart < layerCount)
            {
                int repId = m_CachedSortingLayers[batchStart].id;
                int batchEnd = batchStart;
                // Split right after captureAfterLayerIdx so _CameraSortingLayerTexture captures the exact configured sorting layer
                while (batchEnd + 1 < layerCount
                    && batchEnd != captureAfterLayerIdx
                    && HasSameLayerLightingSignature(repId, m_CachedSortingLayers[batchEnd + 1].id))
                {
                    batchEnd++;
                }

                short lower = batchStart == 0
                    ? short.MinValue
                    : (short)Mathf.Clamp(m_CachedSortingLayers[batchStart].value, short.MinValue, short.MaxValue);
                short upper = batchEnd == layerCount - 1
                    ? short.MaxValue
                    : (short)Mathf.Clamp(m_CachedSortingLayers[batchEnd].value, short.MinValue, short.MaxValue);

                m_LayerBatches.Add(new LayerBatch
                {
                    lowerBound = lower,
                    upperBound = upper,
                    representativeLayerId = repId,
                    startLayerIndex = batchStart,
                    endLayerIndex = batchEnd,
                });
                batchStart = batchEnd + 1;
            }
        }

        private int GetTopMostLitSortingLayerIndex(Light2D light)
        {
            if (m_CachedSortingLayers == null || m_CachedSortingLayers.Length == 0)
                return 0;
            int topIdx = -1;
            int topVal = int.MinValue;
            for (int i = 0; i < m_CachedSortingLayers.Length; i++)
            {
                if (LightAffectsSortingLayer(light, m_CachedSortingLayers[i].id) && m_CachedSortingLayers[i].value >= topVal)
                {
                    topVal = m_CachedSortingLayers[i].value;
                    topIdx = i;
                }
            }
            return topIdx >= 0 ? topIdx : m_CachedSortingLayers.Length - 1;
        }

        private void Render2DLightsForBatch(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            Camera camera,
            ref CullingResults cullResults,
            int rtW,
            int rtH,
            bool filterBySortingLayer,
            int sortingLayerId,
            SortingLayerRange? batchLayerRange)
        {
            m_BatchLights.Clear();
            bool anyNeedsNormals = false;
            for (int i = 0; i < m_VisibleLights.Count; i++)
            {
                var l = m_VisibleLights[i];
                if (!filterBySortingLayer || LightAffectsSortingLayer(l, sortingLayerId))
                {
                    m_BatchLights.Add(l);
                    if (l.lightType != Light2D.LightType.Global && l.normalMapQuality != Light2D.NormalMapQuality.Disabled)
                        anyNeedsNormals = true;
                }
            }

            EnsureLightResources(rtW, rtH);

            var falloffLookup = EnsureFalloffLookupTexture();
            cmd.SetGlobalTexture(s_FalloffLookupId, falloffLookup);
            cmd.SetGlobalTexture(s_PointLookupId, PointLookup());

            float hdrScale = m_Data != null && m_Data.hdrEmulationScale > 0f ? m_Data.hdrEmulationScale : 1f;
            float invHdrScale = 1f / hdrScale;
            cmd.SetGlobalFloat(s_HdrEmulationScaleId, hdrScale);
            cmd.SetGlobalFloat(s_InverseHdrEmulationScaleId, invHdrScale);

            // Render 2D NormalsRendering pass when any non-global light in this batch requests normal maps
            bool hasNormalMapRT = false;
            if (anyNeedsNormals && m_NormalMapRT != null)
            {
                context.SetupCameraProperties(camera);
                SetCurrentShaderTimeValues(cmd);
                cmd.SetRenderTarget(m_NormalMapRT);
                cmd.SetViewport(new Rect(0, 0, m_NormalMapRT.width, m_NormalMapRT.height));
                // SPEC_PROTOCOLS_ADDENDUM.md §1.2: clear _NormalMap to (0.5, 0.5, 0.5, 1.0) encoding world normal (0, 0, 0).
                cmd.ClearRenderTarget(false, true, new Color(0.5f, 0.5f, 0.5f, 1.0f));
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();

                var sortNorm = new SortingSettings(camera)
                {
                    criteria = SortingCriteria.CommonTransparent,
                };
                ApplyTransparencySortMode(m_Data, camera, ref sortNorm);
                var drawNorm = new DrawingSettings(s_NormalsRenderingTag, sortNorm) { enableInstancing = true };
                var filterNorm = new FilteringSettings(RenderQueueRange.all, camera.cullingMask);
                if (batchLayerRange.HasValue)
                    filterNorm.sortingLayerRange = batchLayerRange.Value;
                context.DrawRenderers(cullResults, ref drawNorm, ref filterNorm);
                cmd.SetGlobalTexture(s_NormalMapId, m_NormalMapRT);
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();
                hasNormalMapRT = true;
            }

            Vector4 activeMask = Vector4.zero;
            Matrix4x4 viewMat = camera.worldToCameraMatrix;
            Matrix4x4 projMat = camera.projectionMatrix;

            // SPEC_PROTOCOLS_ADDENDUM_V7.md §2.1:
            // Compact active blend styles into N packed MRT attachments SV_Target0..N-1.
            // DrawLight2DPass enables PACKED USE_SHAPE_LIGHT_TYPE_<packedIdx>;
            // DrawRenderer2DPass binds lightTextures[packedIdx] -> _ShapeLightTexture<blendStyleIndex>
            // and enables UNPACKED USE_SHAPE_LIGHT_TYPE_<blendStyleIndex>.
            var lightViewport = new Rect(0, 0, m_LightRTWidth, m_LightRTHeight);
            for (int k = 0; k < 4; k++)
                cmd.DisableShaderKeyword(s_UseShapeLightKeywords[k]);

            m_ActiveBlendStyleCount = 0;
            for (int styleIdx = 0; styleIdx < 4; styleIdx++)
            {
                bool hasLightForStyle = false;
                for (int i = 0; i < m_BatchLights.Count; i++)
                {
                    if (m_BatchLights[i].blendStyleIndex == styleIdx)
                    {
                        hasLightForStyle = true;
                        break;
                    }
                }

                Vector2 bf = (styleIdx == 0 || styleIdx == 2) ? new Vector2(1f, 0f) : new Vector2(0f, 1f);
                Vector4 maskFilter = Vector4.zero;
                Vector4 invFilter = Vector4.zero;
                if (m_Data != null && m_Data.lightBlendStyles != null && styleIdx < m_Data.lightBlendStyles.Length)
                {
                    var bs = m_Data.lightBlendStyles[styleIdx];
                    var factors = bs.blendFactors;
                    bf = new Vector2(factors.multiplicative, factors.additive);
                    bs.GetMaskFilters(out maskFilter, out invFilter);
                }
                cmd.SetGlobalVector(s_ShapeLightBlendIds[styleIdx], new Vector4(bf.x, bf.y, 0f, 0f));
                cmd.SetGlobalVector(s_ShapeLightMaskFilterIds[styleIdx], maskFilter);
                cmd.SetGlobalVector(s_ShapeLightInvFilterIds[styleIdx], invFilter);

                if (!hasLightForStyle)
                {
                    cmd.SetGlobalTexture(s_ShapeLightTexIds[styleIdx], Texture2D.blackTexture);
                    continue;
                }

                int packedIdx = m_ActiveBlendStyleCount++;
                m_ActiveBlendStyleIndices[packedIdx] = styleIdx;
                activeMask[styleIdx] = 1f;
                var lightRT = m_LightTextures[packedIdx];

                // Accumulate Global Light2D contributions directly into the RT clear color (SPEC_PROTOCOLS_ADDENDUM.md §1.1):
                // Global Light2D does NOT apply extra .linear conversion or hdrEmulationScale division.
                Color clearColor = Color.clear;
                for (int i = 0; i < m_BatchLights.Count; i++)
                {
                    var gl = m_BatchLights[i];
                    if (gl.blendStyleIndex == styleIdx && gl.lightType == Light2D.LightType.Global)
                    {
                        float inten = Mathf.Max(0f, gl.intensity);
                        if (inten > 0f)
                        {
                            Color gc = gl.color;
                            clearColor.r += gc.r * inten;
                            clearColor.g += gc.g * inten;
                            clearColor.b += gc.b * inten;
                            clearColor.a = 1f;
                        }
                    }
                }
                cmd.SetRenderTarget(lightRT);
                cmd.SetViewport(lightViewport);
                cmd.ClearRenderTarget(false, true, clearColor);
            }
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            // Render each active blend style's non-global lights into its PACKED MRT attachment SV_Target{packedIdx}
            if (m_Light2DMat != null && m_QuadMesh != null && m_ActiveBlendStyleCount > 0)
            {
                var mrtTargets = m_PackedMrtTargetIds[m_ActiveBlendStyleCount - 1];
                for (int packedIdx = 0; packedIdx < m_ActiveBlendStyleCount; packedIdx++)
                    mrtTargets[packedIdx] = m_LightTargetIds[packedIdx];

                for (int packedIdx = 0; packedIdx < m_ActiveBlendStyleCount; packedIdx++)
                {
                    int styleIdx = m_ActiveBlendStyleIndices[packedIdx];
                    bool hasNonGlobal = false;
                    for (int i = 0; i < m_BatchLights.Count; i++)
                    {
                        var l = m_BatchLights[i];
                        if (l.blendStyleIndex == styleIdx && l.lightType != Light2D.LightType.Global)
                        {
                            hasNonGlobal = true;
                            break;
                        }
                    }

                    if (hasNonGlobal)
                    {
                        cmd.EnableShaderKeyword(s_UseShapeLightKeywords[packedIdx]);
                        context.ExecuteCommandBuffer(cmd);
                        cmd.Clear();

                        var lightRTId = m_LightTargetIds[packedIdx];
                        for (int i = 0; i < m_BatchLights.Count; i++)
                        {
                            var l = m_BatchLights[i];
                            if (l.blendStyleIndex != styleIdx || l.lightType == Light2D.LightType.Global)
                                continue;
                            DrawNonGlobalLight(
                                context, cmd, l, lightRTId, lightViewport, viewMat, projMat,
                                lightColorScale: invHdrScale, volumetricPass: false,
                                hasNormalMapRT: hasNormalMapRT,
                                filterBySortingLayer: filterBySortingLayer, sortingLayerId: sortingLayerId,
                                mrtTargets: mrtTargets);
                        }

                        cmd.DisableShaderKeyword(s_UseShapeLightKeywords[packedIdx]);
                    }
                    cmd.SetGlobalTexture(s_ShapeLightTexIds[styleIdx], m_LightTextures[packedIdx]);
                    context.ExecuteCommandBuffer(cmd);
                    cmd.Clear();
                }
            }

            // Enable UNPACKED USE_SHAPE_LIGHT_TYPE_<blendStyleIndex> keywords for 2D sprite passes (CombinedShapeLightShared)
            if (m_ActiveBlendStyleCount == 0 && m_VisibleLights.Count > 0)
            {
                // Layer has no lights in a lit scene -> bind black texture on style 0 so unlit layers darken to black
                cmd.SetGlobalTexture(s_ShapeLightTexIds[0], Texture2D.blackTexture);
                cmd.EnableShaderKeyword(s_UseShapeLightKeywords[0]);
                for (int k = 1; k < 4; k++)
                    cmd.DisableShaderKeyword(s_UseShapeLightKeywords[k]);
                activeMask.x = 1f;
            }
            else
            {
                for (int styleIdx = 0; styleIdx < 4; styleIdx++)
                {
                    if (activeMask[styleIdx] > 0.5f)
                        cmd.EnableShaderKeyword(s_UseShapeLightKeywords[styleIdx]);
                    else
                        cmd.DisableShaderKeyword(s_UseShapeLightKeywords[styleIdx]);
                }
            }

            cmd.SetGlobalVector(s_ShapeLightActiveMaskId, activeMask);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
        }

        private void Render2DVolumetricLightsForBatch(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            Camera camera,
            RenderTargetIdentifier colorTarget,
            Rect viewport,
            bool filterBySortingLayer,
            int sortingLayerId,
            int batchEndLayerIndex,
            bool multiBatch)
        {
            if (m_Light2DMat == null || m_QuadMesh == null || m_BatchLights.Count == 0)
                return;

            // SPEC_PROTOCOLS_ADDENDUM_V6.md §3.2: disable USE_SHAPE_LIGHT_TYPE_0..3 before volumetric draws
            // so Hidden/Light2D routes via USE_DEFAULT_LIGHT_TYPE -> SV_Target0 (camera color attachment).
            for (int k = 0; k < 4; k++)
                cmd.DisableShaderKeyword(s_UseShapeLightKeywords[k]);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            float hdrScale = m_Data != null && m_Data.hdrEmulationScale > 0f ? m_Data.hdrEmulationScale : 1f;
            float invHdrScale = 1f / hdrScale;
            Matrix4x4 viewMat = camera.worldToCameraMatrix;
            Matrix4x4 projMat = camera.projectionMatrix;
            bool drewAny = false;
            for (int i = 0; i < m_BatchLights.Count; i++)
            {
                var l = m_BatchLights[i];
                if (l == null || l.lightType == Light2D.LightType.Global) continue;
                if (!l.volumetricEnabled || l.volumeIntensity <= 0.001f) continue;
                if (multiBatch && GetTopMostLitSortingLayerIndex(l) != batchEndLayerIndex) continue;
                DrawNonGlobalLight(
                    context, cmd, l, colorTarget, viewport, viewMat, projMat,
                    lightColorScale: 1f, volumetricPass: true,
                    hasNormalMapRT: false,
                    filterBySortingLayer: filterBySortingLayer, sortingLayerId: sortingLayerId);
                drewAny = true;
            }
            if (drewAny)
            {
                context.SetupCameraProperties(camera);
                SetCurrentShaderTimeValues(cmd);
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();
            }
        }

        internal override void PrepareCameraBeforeCull(Camera camera)
        {
            if (camera != null && camera.TryGetComponent<PixelPerfectCamera>(out var ppc) && ppc.isActiveAndEnabled)
                ppc.ApplyToCamera();
        }

        internal override void RenderCameraInternal(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            RenderGraph renderGraph,
            ContextContainer frameData,
            Camera camera,
            UniversalAdditionalCameraData camData,
            UniversalRenderPipelineAsset asset,
            ref CullingResults cullResults,
            RenderTargetIdentifier colorTarget,
            bool isOverlay,
            bool useIntermediate,
            bool useRenderGraph,
            bool deferPostPasses)
        {
            // Preserve passes enqueued in RenderPipelineManager.beginCameraRendering; cleared at end of camera render.

            if (camera.TryGetComponent<PixelPerfectCamera>(out var ppc) && ppc.isActiveAndEnabled)
                ppc.ApplyToCamera();

            var uRen = frameData.GetOrCreate<UniversalRenderingData>();
            uRen.cullResults = cullResults;
            var uCam = frameData.GetOrCreate<UniversalCameraData>();
            uCam.camera = camera;
            if (!isOverlay && uCam.baseCamera == null)
                uCam.baseCamera = camera;
            Camera sizeCam = (isOverlay && uCam.baseCamera != null) ? uCam.baseCamera : camera;
            uCam.cameraType = camera.cameraType;
            uCam.backgroundColor = camera.backgroundColor;
            uCam.targetTexture = sizeCam.targetTexture;
            uCam.isTargetFlipped = useIntermediate || sizeCam.targetTexture != null;
            uCam.worldSpaceCameraPos = camera.transform.position;
            uCam.renderType = isOverlay ? CameraRenderType.Overlay : CameraRenderType.Base;
            uCam.renderer = this;
            uCam.isHdrEnabled = asset != null && asset.supportsHDR && sizeCam.allowHDR;
            if (isOverlay)
                uCam.antialiasing = camData != null ? camData.antialiasing : AntialiasingMode.None;
            uCam.antialiasingQuality = camData != null ? camData.antialiasingQuality : AntialiasingQuality.High;
            uCam.isDitheringEnabled = camData != null && camData.dithering;
            uCam.isStopNaNEnabled = camData != null && camData.stopNaN;
            uCam.isDefaultViewport = sizeCam.rect == new Rect(0f, 0f, 1f, 1f);
            uCam.requiresDepthTexture = (camData != null && camData.requiresDepthTexture) || (asset != null && asset.supportsCameraDepthTexture);
            uCam.requiresOpaqueTexture = UniversalRenderPipeline.ResolveRequiresOpaqueTexture(camData, asset);
            uCam.volumeLayerMask = camData != null ? camData.volumeLayerMask : (LayerMask)1;
            uCam.volumeTrigger = (camData != null && camData.volumeTrigger != null) ? camData.volumeTrigger : camera.transform;
            uCam.resolveFinalTarget = !isOverlay;
            float effectiveScale = (useIntermediate && asset != null && sizeCam.cameraType == CameraType.Game && Mathf.Abs(1f - asset.renderScale) >= 0.05f)
                ? Mathf.Clamp(asset.renderScale, UniversalRenderPipeline.minRenderScale, UniversalRenderPipeline.maxRenderScale)
                : 1f;
            int rtW = Mathf.Max(1, Mathf.RoundToInt(sizeCam.pixelWidth * effectiveScale));
            int rtH = Mathf.Max(1, Mathf.RoundToInt(sizeCam.pixelHeight * effectiveScale));
            uCam.renderScale = effectiveScale;
            uCam.postProcessEnabled = uCam.postProcessEnabled || (camData != null && camData.renderPostProcessing);
            uCam.clearDepth = camData == null || camData.clearDepth;
            var renderingData = new RenderingData(frameData);

            AddRenderPasses(ref renderingData);
            SortPassesStable();

            // 1. Collect visible 2D lights & build minimal sorting-layer lighting batches
            CollectVisibleLights(camera);
            BuildLayerBatches(out int captureAfterLayerIdx);
            bool multiBatch = m_LayerBatches.Count > 1;
            bool hasSortingLayers = m_CachedSortingLayers != null && m_CachedSortingLayers.Length > 0;

            // Bind safe default _CameraSortingLayerTexture and deterministic shader time before draws
            SetCurrentShaderTimeValues(cmd);
            cmd.SetGlobalTexture(s_CameraSortingLayerTexId, Texture2D.blackTexture);
            cmd.SetGlobalVector(s_CameraSortingLayerTexelSizeId, new Vector4(1f / rtW, 1f / rtH, rtW, rtH));
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            // 2. Pre-opaque passes prior to camera clear
            ExecuteQueuedPassesInRange(context, cmd, renderGraph, frameData, ref renderingData, int.MinValue, (int)RenderPassEvent.BeforeRenderingOpaques, useRenderGraph);

            // 3. Bind camera target, viewport & clear BEFORE BeforeRenderingOpaques (preserve camera.pixelRect when not rendering into an intermediate RT)
            Rect viewport;
            if (isOverlay)
            {
                viewport = UniversalRenderPipeline.SetupOverlayCameraPropertiesAndGlobals(context, cmd, uCam.baseCamera, camera, useIntermediate, rtW, rtH);
            }
            else
            {
                viewport = (!useIntermediate && camera.targetTexture == null)
                    ? camera.pixelRect
                    : new Rect(0, 0, rtW, rtH);
                context.SetupCameraProperties(camera);
            }
            SetCurrentShaderTimeValues(cmd);
            BindCameraTarget(cmd);
            cmd.SetViewport(viewport);
            if (isOverlay)
            {
                if (camData == null || camData.clearDepth)
                    cmd.ClearRenderTarget(true, false, Color.clear);
            }
            else
            {
                bool clearDepth = camera.clearFlags != CameraClearFlags.Nothing;
                bool clearColor = camera.clearFlags == CameraClearFlags.SolidColor || camera.clearFlags == CameraClearFlags.Skybox;
                if (clearDepth || clearColor)
                {
                    Color bg = QualitySettings.activeColorSpace == ColorSpace.Linear ? camera.backgroundColor.linear : camera.backgroundColor;
                    cmd.ClearRenderTarget(clearDepth, clearColor, bg);
                }
            }
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            // 4. BeforeRenderingOpaques
            ExecuteQueuedPassesInRange(context, cmd, renderGraph, frameData, ref renderingData, (int)RenderPassEvent.BeforeRenderingOpaques, (int)RenderPassEvent.AfterRenderingOpaques, useRenderGraph);

            if (!multiBatch)
            {
                int repId = m_LayerBatches.Count > 0 ? m_LayerBatches[0].representativeLayerId : 0;
                int endIdx = m_LayerBatches.Count > 0 ? m_LayerBatches[0].endLayerIndex : 0;
                Render2DLightsForBatch(context, cmd, camera, ref cullResults, rtW, rtH, filterBySortingLayer: hasSortingLayers, sortingLayerId: repId, batchLayerRange: null);

                if (isOverlay)
                    UniversalRenderPipeline.SetupOverlayCameraPropertiesAndGlobals(context, cmd, uCam.baseCamera, camera, useIntermediate, rtW, rtH);
                else
                    context.SetupCameraProperties(camera);
                SetCurrentShaderTimeValues(cmd);
                BindCameraTarget(cmd);
                cmd.SetViewport(viewport);
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();

                // 5. Draw 2D Opaques (Universal2D & SRPDefaultUnlit ONLY - never UniversalForward!)
                var drawOpaque = Create2DDrawingSettings(camera, SortingCriteria.CommonOpaque);
                var filterOpaque = new FilteringSettings(RenderQueueRange.opaque, camera.cullingMask);
                context.DrawRenderers(cullResults, ref drawOpaque, ref filterOpaque);

                // Capture _CameraSortingLayerTexture when requested by Renderer2DData (e.g. 2D water reflections)
                if (m_Data != null && m_Data.useCameraSortingLayerTexture)
                    CaptureCameraSortingLayerTexture(context, cmd, colorTarget, uCam.cameraTargetDescriptor, viewport);

                // 6. AfterRenderingOpaques .. BeforeRenderingTransparents
                ExecuteQueuedPassesInRange(context, cmd, renderGraph, frameData, ref renderingData, (int)RenderPassEvent.AfterRenderingOpaques, (int)RenderPassEvent.AfterRenderingTransparents, useRenderGraph);

                // 7. Draw 2D Transparents (sprites, tilemaps, particle sprites)
                var drawTrans = Create2DDrawingSettings(camera, SortingCriteria.CommonTransparent);
                var filterTrans = new FilteringSettings(RenderQueueRange.transparent, camera.cullingMask);
                context.DrawRenderers(cullResults, ref drawTrans, ref filterTrans);

                // 7b. Additive 2D volumetric lights over lit scene
                Render2DVolumetricLightsForBatch(context, cmd, camera, colorTarget, viewport, filterBySortingLayer: hasSortingLayers, sortingLayerId: repId, batchEndLayerIndex: endIdx, multiBatch: false);
            }
            else
            {
                bool capturedSortingTex = false;
                bool wantsSortingTex = m_Data != null && m_Data.useCameraSortingLayerTexture;
                int captureAfterIdx = captureAfterLayerIdx >= 0 ? captureAfterLayerIdx : 0;

                for (int b = 0; b < m_LayerBatches.Count; b++)
                {
                    var batch = m_LayerBatches[b];
                    var layerRange = new SortingLayerRange(batch.lowerBound, batch.upperBound);
                    Render2DLightsForBatch(context, cmd, camera, ref cullResults, rtW, rtH, filterBySortingLayer: true, sortingLayerId: batch.representativeLayerId, batchLayerRange: layerRange);

                    if (isOverlay)
                        UniversalRenderPipeline.SetupOverlayCameraPropertiesAndGlobals(context, cmd, uCam.baseCamera, camera, useIntermediate, rtW, rtH);
                    else
                        context.SetupCameraProperties(camera);
                    SetCurrentShaderTimeValues(cmd);
                    BindCameraTarget(cmd);
                    cmd.SetViewport(viewport);
                    context.ExecuteCommandBuffer(cmd);
                    cmd.Clear();

                    var drawOpaque = Create2DDrawingSettings(camera, SortingCriteria.CommonOpaque);
                    var filterOpaque = new FilteringSettings(RenderQueueRange.opaque, camera.cullingMask)
                    {
                        sortingLayerRange = layerRange,
                    };
                    context.DrawRenderers(cullResults, ref drawOpaque, ref filterOpaque);

                    var drawTrans = Create2DDrawingSettings(camera, SortingCriteria.CommonTransparent);
                    var filterTrans = new FilteringSettings(RenderQueueRange.transparent, camera.cullingMask)
                    {
                        sortingLayerRange = layerRange,
                    };
                    context.DrawRenderers(cullResults, ref drawTrans, ref filterTrans);

                    Render2DVolumetricLightsForBatch(context, cmd, camera, colorTarget, viewport, filterBySortingLayer: true, sortingLayerId: batch.representativeLayerId, batchEndLayerIndex: batch.endLayerIndex, multiBatch: true);

                    if (wantsSortingTex && !capturedSortingTex && batch.endLayerIndex >= captureAfterIdx)
                    {
                        CaptureCameraSortingLayerTexture(context, cmd, colorTarget, uCam.cameraTargetDescriptor, viewport);
                        capturedSortingTex = true;
                    }
                }

                ExecuteQueuedPassesInRange(context, cmd, renderGraph, frameData, ref renderingData, (int)RenderPassEvent.AfterRenderingOpaques, (int)RenderPassEvent.AfterRenderingTransparents, useRenderGraph);
            }

            // Reset USE_SHAPE_LIGHT_TYPE_* global keywords after 2D sprite passes
            for (int k = 0; k < 4; k++)
                cmd.DisableShaderKeyword(s_UseShapeLightKeywords[k]);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            // 8. AfterRenderingTransparents .. BeforeRenderingPostProcessing
            ExecuteQueuedPassesInRange(context, cmd, renderGraph, frameData, ref renderingData, (int)RenderPassEvent.AfterRenderingTransparents, (int)RenderPassEvent.BeforeRenderingPostProcessing, useRenderGraph);

            if (!deferPostPasses)
            {
                ExecuteQueuedPassesInRange(context, cmd, renderGraph, frameData, ref renderingData, (int)RenderPassEvent.BeforeRenderingPostProcessing, int.MaxValue, useRenderGraph);
                ClearPasses();
            }
        }

        private void CaptureCameraSortingLayerTexture(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            RenderTargetIdentifier colorTarget,
            RenderTextureDescriptor descriptor,
            Rect viewport)
        {
            var sortRT = EnsureSortingLayerTexture(descriptor);
            if (m_CoreBlitMat != null)
            {
                cmd.SetRenderTarget(sortRT);
                cmd.SetViewport(new Rect(0, 0, sortRT.width, sortRT.height));
                cmd.SetGlobalTexture(s_BlitTextureId, colorTarget);
                cmd.SetGlobalVector(s_BlitScaleBiasId, new Vector4(1f, 1f, 0f, 0f));
                cmd.DrawProcedural(Matrix4x4.identity, m_CoreBlitMat, 0, MeshTopology.Triangles, 3);
            }
            else
            {
                cmd.Blit(colorTarget, sortRT);
            }
            cmd.SetGlobalTexture(s_CameraSortingLayerTexId, sortRT);
            cmd.SetGlobalVector(s_CameraSortingLayerTexelSizeId, new Vector4(1f / sortRT.width, 1f / sortRT.height, sortRT.width, sortRT.height));
            BindCameraTarget(cmd);
            cmd.SetViewport(viewport);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
        }

        private DrawingSettings Create2DDrawingSettings(Camera camera, SortingCriteria criteria)
        {
            var sort = new SortingSettings(camera) { criteria = criteria };
            ApplyTransparencySortMode(m_Data, camera, ref sort);
            var draw = new DrawingSettings(s_Universal2DTag, sort) { enableInstancing = true };
            draw.SetShaderPassName(1, s_SrpDefaultUnlitTag);
            return draw;
        }

        private void Draw2DBatch(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            Camera baseCam,
            Camera overlayCam,
            ref CullingResults overlayCull,
            RenderTargetIdentifier colorTarget,
            Rect viewport,
            bool useIntermediate,
            int scaledW,
            int scaledH,
            int rtW,
            int rtH,
            bool filterBySortingLayer,
            int sortingLayerId,
            int endLayerIndex,
            SortingLayerRange? layerRange,
            bool multiBatch,
            bool captureSortingTexAfterOpaque,
            RenderTextureDescriptor targetDescriptor)
        {
            Render2DLightsForBatch(context, cmd, overlayCam, ref overlayCull, rtW, rtH,
                filterBySortingLayer: filterBySortingLayer, sortingLayerId: sortingLayerId, batchLayerRange: layerRange);

            UniversalRenderPipeline.SetupOverlayCameraPropertiesAndGlobals(
                context, cmd, baseCam, overlayCam, useIntermediate, scaledW, scaledH);
            SetCurrentShaderTimeValues(cmd);
            BindCameraTarget(cmd);
            cmd.SetViewport(viewport);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            var drawOpaque = Create2DDrawingSettings(overlayCam, SortingCriteria.CommonOpaque);
            var filterOpaque = new FilteringSettings(RenderQueueRange.opaque, overlayCam.cullingMask);
            if (layerRange.HasValue)
                filterOpaque.sortingLayerRange = layerRange.Value;
            context.DrawRenderers(overlayCull, ref drawOpaque, ref filterOpaque);

            if (captureSortingTexAfterOpaque)
                CaptureCameraSortingLayerTexture(context, cmd, colorTarget, targetDescriptor, viewport);

            var drawTrans = Create2DDrawingSettings(overlayCam, SortingCriteria.CommonTransparent);
            var filterTrans = new FilteringSettings(RenderQueueRange.transparent, overlayCam.cullingMask);
            if (layerRange.HasValue)
                filterTrans.sortingLayerRange = layerRange.Value;
            context.DrawRenderers(overlayCull, ref drawTrans, ref filterTrans);

            Render2DVolumetricLightsForBatch(context, cmd, overlayCam, colorTarget, viewport,
                filterBySortingLayer: filterBySortingLayer, sortingLayerId: sortingLayerId, batchEndLayerIndex: endLayerIndex, multiBatch: multiBatch);
        }

        internal override void RenderOverlaySameRenderer(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            ContextContainer overlayFrameData,
            Camera baseCam,
            Camera overlayCam,
            UniversalAdditionalCameraData overlayData,
            UniversalRenderPipelineAsset asset,
            ref CullingResults overlayCull,
            RenderTargetIdentifier colorTarget,
            bool useIntermediate,
            int scaledW,
            int scaledH)
        {
            if (overlayCam.TryGetComponent<PixelPerfectCamera>(out var ppc) && ppc.isActiveAndEnabled)
                ppc.ApplyToCamera();

            CollectVisibleLights(overlayCam);
            BuildLayerBatches(out int captureAfterLayerIdx);
            bool multiBatch = m_LayerBatches.Count > 1;
            bool hasSortingLayers = m_CachedSortingLayers != null && m_CachedSortingLayers.Length > 0;
            bool wantsSortingTex = m_Data != null && m_Data.useCameraSortingLayerTexture;

            int baseW = baseCam != null ? Mathf.Max(1, baseCam.pixelWidth) : Mathf.Max(1, overlayCam.pixelWidth);
            int baseH = baseCam != null ? Mathf.Max(1, baseCam.pixelHeight) : Mathf.Max(1, overlayCam.pixelHeight);
            int rtW = (useIntermediate && scaledW > 0) ? scaledW : baseW;
            int rtH = (useIntermediate && scaledH > 0) ? scaledH : baseH;
            var targetDescriptor = overlayFrameData != null && overlayFrameData.Contains<UniversalCameraData>()
                ? overlayFrameData.Get<UniversalCameraData>().cameraTargetDescriptor
                : new RenderTextureDescriptor(rtW, rtH);
            if (targetDescriptor.width <= 0 || targetDescriptor.height <= 0)
                targetDescriptor = new RenderTextureDescriptor(rtW, rtH);

            Rect viewport = UniversalRenderPipeline.SetupOverlayCameraPropertiesAndGlobals(
                context, cmd, baseCam, overlayCam, useIntermediate, scaledW, scaledH);
            SetCurrentShaderTimeValues(cmd);
            BindCameraTarget(cmd);
            cmd.SetViewport(viewport);
            if (overlayData == null || overlayData.clearDepth)
                cmd.ClearRenderTarget(true, false, Color.clear);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            try
            {
                if (!multiBatch)
                {
                    int repId = m_LayerBatches.Count > 0 ? m_LayerBatches[0].representativeLayerId : 0;
                    int endIdx = m_LayerBatches.Count > 0 ? m_LayerBatches[0].endLayerIndex : 0;
                    Draw2DBatch(context, cmd, baseCam, overlayCam, ref overlayCull, colorTarget, viewport,
                        useIntermediate, scaledW, scaledH, rtW, rtH,
                        filterBySortingLayer: hasSortingLayers, sortingLayerId: repId, endLayerIndex: endIdx,
                        layerRange: null, multiBatch: false, captureSortingTexAfterOpaque: wantsSortingTex,
                        targetDescriptor: targetDescriptor);
                }
                else
                {
                    bool capturedSortingTex = false;
                    int captureAfterIdx = captureAfterLayerIdx >= 0 ? captureAfterLayerIdx : 0;
                    for (int b = 0; b < m_LayerBatches.Count; b++)
                    {
                        var batch = m_LayerBatches[b];
                        var layerRange = new SortingLayerRange(batch.lowerBound, batch.upperBound);
                        Draw2DBatch(context, cmd, baseCam, overlayCam, ref overlayCull, colorTarget, viewport,
                            useIntermediate, scaledW, scaledH, rtW, rtH,
                            filterBySortingLayer: true, sortingLayerId: batch.representativeLayerId, endLayerIndex: batch.endLayerIndex,
                            layerRange: layerRange, multiBatch: true, captureSortingTexAfterOpaque: false,
                            targetDescriptor: targetDescriptor);

                        if (wantsSortingTex && !capturedSortingTex && batch.endLayerIndex >= captureAfterIdx)
                        {
                            CaptureCameraSortingLayerTexture(context, cmd, colorTarget, targetDescriptor, viewport);
                            capturedSortingTex = true;
                        }
                    }
                }
            }
            finally
            {
                for (int k = 0; k < 4; k++)
                    cmd.DisableShaderKeyword(s_UseShapeLightKeywords[k]);
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing) return;
            ReleaseLightTextures();
            if (m_CameraSortingLayerRT != null) { m_CameraSortingLayerRT.Release(); CoreUtils.Destroy(m_CameraSortingLayerRT); m_CameraSortingLayerRT = null; }
            if (m_Light2DMat != null) { CoreUtils.Destroy(m_Light2DMat); m_Light2DMat = null; }
            if (m_Shadow2DMat != null) { CoreUtils.Destroy(m_Shadow2DMat); m_Shadow2DMat = null; }
            if (m_UnshadowGeoMat != null) { CoreUtils.Destroy(m_UnshadowGeoMat); m_UnshadowGeoMat = null; }
            if (m_UnshadowSpriteMat != null) { CoreUtils.Destroy(m_UnshadowSpriteMat); m_UnshadowSpriteMat = null; }
            if (m_CoreBlitMat != null) { CoreUtils.Destroy(m_CoreBlitMat); m_CoreBlitMat = null; }
            if (m_QuadMesh != null) { CoreUtils.Destroy(m_QuadMesh); m_QuadMesh = null; }
            if (m_ShadowQuadMesh != null) { CoreUtils.Destroy(m_ShadowQuadMesh); m_ShadowQuadMesh = null; }
            if (m_UnshadowMesh != null) { CoreUtils.Destroy(m_UnshadowMesh); m_UnshadowMesh = null; }
            if (m_ShapeLightMesh != null) { CoreUtils.Destroy(m_ShapeLightMesh); m_ShapeLightMesh = null; }
        }
    }
}
