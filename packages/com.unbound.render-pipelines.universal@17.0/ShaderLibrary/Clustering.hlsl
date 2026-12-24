// MIT License - Clean-room Unbound Universal RP Forward+ clustering helpers.
#ifndef UNBOUND_URP_CLUSTERING_INCLUDED
#define UNBOUND_URP_CLUSTERING_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

#ifndef URP_FP_ZBIN_COUNT
    #define URP_FP_ZBIN_COUNT 1024u
#endif
#ifndef URP_FP_WORDS_PER_TILE
    #define URP_FP_WORDS_PER_TILE 4u
#endif

CBUFFER_START(urp_ClusterData)
    float4 urp_ZBinParams;        // x: scale, y: offset, z: zBinCount, w: wordsPerZBin
    float4 urp_TileParams;        // xy: tileScale, zw: tileCountXY
    float4 urp_ClusterParams;     // x: lightCount, y: reflProbeCount, z: tileWords, w: maxZBin
CBUFFER_END

#if defined(USE_STRUCTURED_BUFFER_FOR_LIGHT_DATA)
    StructuredBuffer<uint> urp_ZBinBuffer;
    StructuredBuffer<uint> urp_TileBuffer;
#else
    CBUFFER_START(urp_ZBinBuffer)
        float4 urp_ZBins[256];
    CBUFFER_END
    CBUFFER_START(urp_TileBuffer)
        float4 urp_Tiles[256];
    CBUFFER_END
#endif

struct ClusterIterator
{
    uint tileOffset;
    uint zBinOffset;
    uint tileMask;
    uint entityIndexNextMax;
};

uint URP_ZBinIndex(float3 positionWS)
{
    float viewZ = max(0.0, -TransformWorldToView(positionWS).z);
    float rawBin = viewZ * urp_ZBinParams.x + urp_ZBinParams.y;
    uint maxBin = max((uint)urp_ZBinParams.z, 1u) - 1u;
    return (uint)clamp(rawBin, 0.0, (float)maxBin);
}

uint URP_TileIndex(float2 normalizedScreenSpaceUV)
{
    uint2 tileCount = max((uint2)urp_TileParams.zw, uint2(1u, 1u));
    uint2 tileCoord = min((uint2)(saturate(normalizedScreenSpaceUV) * (float2)tileCount), tileCount - 1u);
    return tileCoord.y * tileCount.x + tileCoord.x;
}

uint URP_ReadClusterWord(uint offset)
{
#if defined(USE_STRUCTURED_BUFFER_FOR_LIGHT_DATA)
    return urp_TileBuffer[offset];
#else
    uint vecIdx = min(offset >> 2u, 255u);
    uint comp = offset & 3u;
    return asuint(urp_Tiles[vecIdx][comp]);
#endif
}

ClusterIterator ClusterInit(float2 normalizedScreenSpaceUV, float3 positionWS, int headerIndex)
{
    ClusterIterator state;
    uint wordsPerTile = max((uint)urp_ClusterParams.z, 1u);
    uint tileIdx = URP_TileIndex(normalizedScreenSpaceUV);
    state.tileOffset = tileIdx * wordsPerTile;
    state.zBinOffset = URP_ZBinIndex(positionWS);
    uint count = (headerIndex == 0)
        ? min((uint)urp_ClusterParams.x, (uint)MAX_VISIBLE_LIGHTS)
        : min((uint)urp_ClusterParams.y, 16u);
    if (count == 0u && headerIndex == 0)
        count = min((uint)_AdditionalLightsCount.y, (uint)MAX_VISIBLE_LIGHTS);
    state.tileMask = URP_ReadClusterWord(state.tileOffset);
    state.entityIndexNextMax = (count << 16u);
    return state;
}

bool ClusterNext(inout ClusterIterator it, out uint entityIndex)
{
    uint nextIdx = it.entityIndexNextMax & 0xFFFFu;
    uint maxIdx = it.entityIndexNextMax >> 16u;
    if (nextIdx >= maxIdx)
    {
        entityIndex = 0u;
        return false;
    }
    entityIndex = nextIdx;
    it.entityIndexNextMax = ((nextIdx + 1u) & 0xFFFFu) | (maxIdx << 16u);
    return true;
}

#endif
