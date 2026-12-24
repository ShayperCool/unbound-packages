using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    internal sealed class ReflectionProbeManager : IDisposable
    {
        internal const int MaxVisibleReflectionProbes = 16;
        // A 128-pixel source face covers a quarter of the equator. The
        // measured 17.0 atlas uses 512-pixel octahedral tiles for these probes.
        private const int ProbeTile = 512;
        private const int MaxPackedTiles = 8;
        private const int CompactTile = 256;
        private int m_TileSize;
        private int m_PeakProbeCount;
        private const int MaxMipLevels = 7; // Perceptual roughness spans mip indices 0 through 6.

        private static readonly int s_AtlasId = Shader.PropertyToID("urp_ReflProbes_Atlas");
        private static readonly int s_BoxMaxId = Shader.PropertyToID("urp_ReflProbes_BoxMax");
        private static readonly int s_BoxMinId = Shader.PropertyToID("urp_ReflProbes_BoxMin");
        private static readonly int s_ProbePosId = Shader.PropertyToID("urp_ReflProbes_ProbePosition");
        private static readonly int s_MipScaleOffsetId = Shader.PropertyToID("urp_ReflProbes_MipScaleOffset");
        private static readonly int s_TileTexelId = Shader.PropertyToID("urp_ReflProbes_TileTexel");
        private static readonly int s_CountId = Shader.PropertyToID("urp_ReflProbes_Count");

        private static readonly int s_BlitCubeTexId = Shader.PropertyToID("_BlitCubeTexture");
        private static readonly int s_BlitMipLevelId = Shader.PropertyToID("_BlitMipLevel");
        private static readonly int s_BlitDecodeInstrId = Shader.PropertyToID("_BlitDecodeInstructions");
        private static readonly int s_BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");
        private const string k_KwBlitDecodeHdr = "BLIT_DECODE_HDR";

        private RenderTexture m_AtlasRT;
        private Material m_CoreBlitDecodeHdrMat;
        private int m_CubeToOctPassIndex = -1;

        private readonly Vector4[] m_BoxMax = new Vector4[MaxVisibleReflectionProbes];
        private readonly Vector4[] m_BoxMin = new Vector4[MaxVisibleReflectionProbes];
        private readonly Vector4[] m_ProbePos = new Vector4[MaxVisibleReflectionProbes];
        private readonly Vector4[] m_MipScaleOffset = new Vector4[MaxVisibleReflectionProbes];
        private readonly int[] m_CachedTextureIds = new int[MaxVisibleReflectionProbes];
        private readonly Vector4[] m_CachedHdrData = new Vector4[MaxVisibleReflectionProbes];

        internal RenderTexture AtlasTexture => m_AtlasRT;
        internal int LastProbeCount { get; private set; }
        internal int LastBlitCount { get; private set; }
        internal int TotalBlitCount { get; private set; }
        internal bool LastUsedDecodeHdr { get; private set; }

        private bool EnsureResources(int visibleCount)
        {
            if (m_CoreBlitDecodeHdrMat == null)
            {
                var sh = Shader.Find("Hidden/Universal/CoreBlit");
                if (sh != null)
                {
                    m_CoreBlitDecodeHdrMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                    m_CoreBlitDecodeHdrMat.EnableKeyword(k_KwBlitDecodeHdr);
                    m_CubeToOctPassIndex = m_CoreBlitDecodeHdrMat.FindPass("BilinearCubeToOctahedralPadding");
                    if (m_CubeToOctPassIndex < 0)
                        m_CubeToOctPassIndex = 19;
                }
            }
            if (m_CoreBlitDecodeHdrMat == null)
                return false;

            // Grow on demand. Keep the original 1024² RGBAHalf storage budget
            // even with sixteen probes, and avoid reallocating as cameras alternate.
            const GraphicsFormat packed = GraphicsFormat.B10G11R11_UFloatPack32;
            bool usePacked = SystemInfo.IsFormatSupported(packed, GraphicsFormatUsage.Blend);
            var format = usePacked ? packed : GraphicsFormat.R16G16B16A16_SFloat;
            int limit = usePacked ? MaxPackedTiles : MaxVisibleReflectionProbes;
            int side = usePacked ? ProbeTile : CompactTile;
            int capacity = Mathf.NextPowerOfTwo(Mathf.Min(visibleCount, limit));
            int columns = capacity <= 1 ? 1 : capacity <= 4 ? 2 : 4;
            int width = columns * side;
            int height = capacity / columns * side;
            // Do not invalidate every cached slot when alternating between cameras.
            m_PeakProbeCount = Mathf.Max(m_PeakProbeCount, visibleCount);
            int tile = usePacked && m_PeakProbeCount <= MaxPackedTiles ? ProbeTile : CompactTile;
            if (m_AtlasRT == null || m_AtlasRT.width < width || m_AtlasRT.height < height || !m_AtlasRT.IsCreated())
            {
                if (m_AtlasRT != null)
                {
                    m_AtlasRT.Release();
                    CoreUtils.Destroy(m_AtlasRT);
                }
                var desc = new RenderTextureDescriptor(width, height, format, GraphicsFormat.None)
                {
                    useMipMap = true,
                    autoGenerateMips = false,
                    mipCount = MaxMipLevels,
                };
                m_AtlasRT = new RenderTexture(desc)
                {
                    name = "urp_ReflProbes_Atlas",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                m_AtlasRT.Create();
                m_TileSize = 0;
            }
            if (m_TileSize != tile)
            {
                m_TileSize = tile;
                for (int i = 0; i < MaxVisibleReflectionProbes; i++)
                {
                    m_CachedTextureIds[i] = 0;
                    m_CachedHdrData[i] = Vector4.zero;
                }
            }
            return true;
        }

        internal void UpdateGpuData(CommandBuffer cmd, ref CullingResults cullResults)
        {
            LastBlitCount = 0;
            LastUsedDecodeHdr = false;
            var probes = cullResults.visibleReflectionProbes;
            if (!probes.IsCreated || probes.Length == 0 || !EnsureResources(probes.Length))
            {
                LastProbeCount = 0;
                cmd.SetGlobalTexture(s_AtlasId, m_AtlasRT != null ? (Texture)m_AtlasRT : Texture2D.blackTexture);
                cmd.SetGlobalFloat(s_CountId, 0f);
                return;
            }

            int count = 0;
            int columns = m_AtlasRT.width / m_TileSize;
            float invCols = (float)m_TileSize / m_AtlasRT.width;
            float invRows = (float)m_TileSize / m_AtlasRT.height;

            for (int i = 0; i < probes.Length && count < MaxVisibleReflectionProbes; i++)
            {
                var probe = probes[i];
                var tex = probe.texture;
                if (tex == null)
                    continue;

                int slot = count;
                int col = slot % columns;
                int row = slot / columns;

                int texId = tex.GetInstanceID();
                Vector4 hdrData = probe.hdrData;
                if (m_CachedTextureIds[slot] != texId || m_CachedHdrData[slot] != hdrData)
                {
                    LastUsedDecodeHdr = true;
                    Material blitMat = m_CoreBlitDecodeHdrMat;

                    cmd.SetGlobalTexture(s_BlitCubeTexId, tex);
                    cmd.SetGlobalVector(s_BlitDecodeInstrId, hdrData);

                    int srcMipCount = Mathf.Clamp(tex.mipmapCount, 1, MaxMipLevels);
                    for (int mip = 0; mip < MaxMipLevels; mip++)
                    {
                        int mipTile = Mathf.Max(1, m_TileSize >> mip);
                        int tx = col * mipTile;
                        int ty = row * mipTile;
                        // The one-texel border mirrors the neighboring side of
                        // the octahedron at every mip. Map only the interior to [0,1].
                        float border = 1f / (mipTile - 2);
                        float scale = 1f + 2f * border;
                        cmd.SetGlobalVector(s_BlitScaleBiasId, new Vector4(scale, scale, -border, -border));
                        cmd.SetRenderTarget(m_AtlasRT, mip);
                        cmd.SetViewport(new Rect(tx, ty, mipTile, mipTile));
                        cmd.SetGlobalFloat(s_BlitMipLevelId, Mathf.Min(mip, srcMipCount - 1));
                        cmd.DrawProcedural(Matrix4x4.identity, blitMat, m_CubeToOctPassIndex, MeshTopology.Triangles, 3, 1);
                    }

                    m_CachedTextureIds[slot] = texId;
                    m_CachedHdrData[slot] = hdrData;
                    LastBlitCount++;
                    TotalBlitCount++;
                }

                Bounds bounds = probe.bounds;
                Vector3 center = probe.localToWorldMatrix.GetColumn(3);
                m_BoxMax[slot] = new Vector4(bounds.max.x, bounds.max.y, bounds.max.z, Mathf.Max(0.0001f, probe.blendDistance));
                m_BoxMin[slot] = new Vector4(bounds.min.x, bounds.min.y, bounds.min.z, probe.importance);
                m_ProbePos[slot] = new Vector4(center.x, center.y, center.z, probe.isBoxProjection ? 1f : 0f);
                m_MipScaleOffset[slot] = new Vector4(invCols, invRows, col * invCols, row * invRows);
                count++;
            }

            if (LastBlitCount > 0)
                cmd.SetGlobalVector(s_BlitScaleBiasId, new Vector4(1f, 1f, 0f, 0f));
            LastProbeCount = count;
            cmd.SetGlobalTexture(s_AtlasId, m_AtlasRT);
            cmd.SetGlobalFloat(s_TileTexelId, 1f / m_TileSize);
            cmd.SetGlobalVectorArray(s_BoxMaxId, m_BoxMax);
            cmd.SetGlobalVectorArray(s_BoxMinId, m_BoxMin);
            cmd.SetGlobalVectorArray(s_ProbePosId, m_ProbePos);
            cmd.SetGlobalVectorArray(s_MipScaleOffsetId, m_MipScaleOffset);
            cmd.SetGlobalFloat(s_CountId, (float)count);
        }

        public void Dispose()
        {
            if (m_AtlasRT != null)
            {
                m_AtlasRT.Release();
                CoreUtils.Destroy(m_AtlasRT);
                m_AtlasRT = null;
            }
            if (m_CoreBlitDecodeHdrMat != null)
            {
                CoreUtils.Destroy(m_CoreBlitDecodeHdrMat);
                m_CoreBlitDecodeHdrMat = null;
            }
            LastProbeCount = 0;
            LastBlitCount = 0;
        }
    }
}
