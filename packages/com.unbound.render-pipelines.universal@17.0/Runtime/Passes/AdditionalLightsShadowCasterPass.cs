// Clean-room Unbound Universal RP (17.0) dynamic additional light shadow atlas packer & pass.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649
using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal.Internal
{
    internal struct ShadowAtlasTileRect
    {
        public int x;
        public int y;
        public int size;
    }

    internal sealed class DynamicPunctualShadowAtlasPacker
    {
        internal const int MaxSlices = 256;
        private const int MinTileSize = 16;

        private struct FreeSquare
        {
            public int x;
            public int y;
            public int size;
        }

        private readonly int[] m_RequestedRes = new int[MaxSlices];
        private readonly int[] m_WorkingRes = new int[MaxSlices];
        private readonly int[] m_SortedIndices = new int[MaxSlices];
        private readonly ShadowAtlasTileRect[] m_PlacedRects = new ShadowAtlasTileRect[MaxSlices];
        private readonly FreeSquare[] m_FreeStack = new FreeSquare[128];

        internal ShadowAtlasTileRect[] PlacedRects => m_PlacedRects;
        internal bool WasDownscaled { get; private set; }

        internal static int RoundDownPow2(int value, int minVal, int maxVal)
        {
            int clamped = Mathf.Clamp(value, minVal, maxVal);
            int p = minVal;
            while ((p << 1) <= clamped)
                p <<= 1;
            return p;
        }

        internal static int ResolveLightRequestedTileSize(UniversalRenderPipelineAsset asset, Light light,
            UniversalAdditionalLightData extra, int atlasRes)
        {
            int tier = extra != null ? extra.additionalLightsShadowResolutionTier
                : UniversalAdditionalLightData.AdditionalLightsShadowDefaultResolutionTier;

            int raw;
            if (asset != null)
            {
                if (tier == UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow)
                    raw = asset.additionalLightsShadowResolutionTierLow;
                else if (tier == UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium)
                    raw = asset.additionalLightsShadowResolutionTierMedium;
                else if (tier == UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh)
                    raw = asset.additionalLightsShadowResolutionTierHigh;
                else if (light != null && light.shadowCustomResolution > 0)
                    raw = light.shadowCustomResolution;
                else
                    raw = asset.additionalLightsShadowResolutionTierMedium;
            }
            else
            {
                raw = 512;
            }
            return RoundDownPow2(raw, MinTileSize, atlasRes);
        }

        internal void SetSliceRequest(int sliceIndex, int requestedTileSize)
        {
            if (sliceIndex >= 0 && sliceIndex < MaxSlices)
                m_RequestedRes[sliceIndex] = requestedTileSize;
        }

        /// <summary>
        /// Packs <paramref name="sliceCount"/> square power-of-two tiles into an
        /// <paramref name="atlasRes"/> x <paramref name="atlasRes"/> atlas with automatic
        /// resolution halving until all slices fit cleanly without overlap. Zero GC allocations.
        /// </summary>
        internal int Pack(int sliceCount, int atlasRes)
        {
            WasDownscaled = false;
            int count = Mathf.Clamp(sliceCount, 0, MaxSlices);
            if (count == 0)
                return 0;

            atlasRes = RoundDownPow2(atlasRes, MinTileSize, 4096);
            for (int i = 0; i < count; i++)
            {
                m_WorkingRes[i] = RoundDownPow2(m_RequestedRes[i], MinTileSize, atlasRes);
                m_SortedIndices[i] = i;
            }

            long atlasArea = (long)atlasRes * atlasRes;

            // Halve largest tile tier(s) until total area fits inside atlasArea.
            // Because all tiles and atlasRes are powers of two, sorted descending packing
            // succeeds iff sum(size_i^2) <= atlasRes^2.
            for (int iter = 0; iter < 12; iter++)
            {
                long totalArea = 0;
                int maxTile = MinTileSize;
                for (int i = 0; i < count; i++)
                {
                    int s = m_WorkingRes[i];
                    totalArea += (long)s * s;
                    if (s > maxTile) maxTile = s;
                }
                if (totalArea <= atlasArea)
                    break;
                if (maxTile <= MinTileSize)
                    break;

                WasDownscaled = true;
                for (int i = 0; i < count; i++)
                {
                    if (m_WorkingRes[i] == maxTile)
                        m_WorkingRes[i] = maxTile >> 1;
                }
            }

            // Stable insertion sort of m_SortedIndices by m_WorkingRes descending (0 B alloc)
            for (int i = 1; i < count; i++)
            {
                int keyIdx = m_SortedIndices[i];
                int keyRes = m_WorkingRes[keyIdx];
                int j = i - 1;
                while (j >= 0 && m_WorkingRes[m_SortedIndices[j]] < keyRes)
                {
                    m_SortedIndices[j + 1] = m_SortedIndices[j];
                    j--;
                }
                m_SortedIndices[j + 1] = keyIdx;
            }

            int stackCount = 1;
            m_FreeStack[0] = new FreeSquare { x = 0, y = 0, size = atlasRes };

            int placedCount = 0;
            for (int i = 0; i < count; i++)
            {
                int sliceIdx = m_SortedIndices[i];
                int needed = m_WorkingRes[sliceIdx];

                // Pick smallest free square with size >= needed
                int bestSlot = -1;
                int bestSize = int.MaxValue;
                for (int s = 0; s < stackCount; s++)
                {
                    int sz = m_FreeStack[s].size;
                    if (sz >= needed && sz < bestSize)
                    {
                        bestSize = sz;
                        bestSlot = s;
                        if (sz == needed)
                            break;
                    }
                }

                if (bestSlot < 0)
                {
                    m_PlacedRects[sliceIdx] = default;
                    continue;
                }

                FreeSquare sq = m_FreeStack[bestSlot];
                m_FreeStack[bestSlot] = m_FreeStack[--stackCount];

                while (sq.size > needed)
                {
                    int half = sq.size >> 1;
                    if (stackCount + 3 <= m_FreeStack.Length)
                    {
                        m_FreeStack[stackCount++] = new FreeSquare { x = sq.x + half, y = sq.y + half, size = half };
                        m_FreeStack[stackCount++] = new FreeSquare { x = sq.x, y = sq.y + half, size = half };
                        m_FreeStack[stackCount++] = new FreeSquare { x = sq.x + half, y = sq.y, size = half };
                    }
                    sq.size = half;
                }

                m_PlacedRects[sliceIdx] = new ShadowAtlasTileRect { x = sq.x, y = sq.y, size = needed };
                placedCount++;
            }

            return placedCount;
        }
    }

    public partial class AdditionalLightsShadowCasterPass : global::UnityEngine.Rendering.Universal.ScriptableRenderPass
    {
        public static int m_AdditionalShadowsBufferId = Shader.PropertyToID("_AdditionalLightsWorldToShadow");
        public static int m_AdditionalShadowsIndicesId = Shader.PropertyToID("_AdditionalShadowParams");

        private readonly int[] m_VisibleLightIndexToShadowLightIndex = new int[DynamicPunctualShadowAtlasPacker.MaxSlices];

        public AdditionalLightsShadowCasterPass(global::UnityEngine.Rendering.Universal.RenderPassEvent evt)
        {
            renderPassEvent = evt;
            for (int i = 0; i < m_VisibleLightIndexToShadowLightIndex.Length; i++)
                m_VisibleLightIndexToShadowLightIndex[i] = -1;
        }

        public override void Configure(global::UnityEngine.Rendering.CommandBuffer cmd, global::UnityEngine.RenderTextureDescriptor cameraTextureDescriptor) { }
        public void Dispose() { }
        public override void Execute(global::UnityEngine.Rendering.ScriptableRenderContext context, ref global::UnityEngine.Rendering.Universal.RenderingData renderingData) { }

        public int GetShadowLightIndexFromLightIndex(int visibleLightIndex)
        {
            if (visibleLightIndex < 0 || visibleLightIndex >= m_VisibleLightIndexToShadowLightIndex.Length)
                return -1;
            return m_VisibleLightIndexToShadowLightIndex[visibleLightIndex];
        }

        public bool Setup(ref global::UnityEngine.Rendering.Universal.RenderingData renderingData) => false;
        public bool Setup(global::UnityEngine.Rendering.Universal.UniversalRenderingData renderingData, global::UnityEngine.Rendering.Universal.UniversalCameraData cameraData, global::UnityEngine.Rendering.Universal.UniversalLightData lightData, global::UnityEngine.Rendering.Universal.UniversalShadowData shadowData) => false;
    }
}
