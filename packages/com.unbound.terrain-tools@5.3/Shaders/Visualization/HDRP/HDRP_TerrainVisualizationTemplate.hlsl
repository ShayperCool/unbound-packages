#ifndef HDRP_TERRAIN_VISUALIZATION_TEMPLATE_HLSL
#define HDRP_TERRAIN_VISUALIZATION_TEMPLATE_HLSL
#include "Packages/com.unity.terrain-tools/Shaders/Visualization/HDRP/HDRP_TerrainVisualizationData.hlsl"

float4 EvaluateHDRPTerrainVisualization(float2 uv, float3 posWS, float3 posOS)
{
    float4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * _Color;
#if defined(_HEATMAP)
    float hMin = _HeatmapData.x;
    float hMax = max(_HeatmapData.y, hMin + 1e-4);
    float hVal = posWS.y;
    #if defined(LOCAL_SPACE)
        hVal = posOS.y;
    #endif
    float t = saturate((hVal - hMin) / (hMax - hMin));
    col = SAMPLE_TEXTURE2D(_HeatmapGradient, sampler_HeatmapGradient, float2(t, 0.5));
#elif defined(_SPLATMAP_PREVIEW)
    col = SAMPLE_TEXTURE2D(_SplatmapTex, sampler_SplatmapTex, uv);
#endif
    return col;
}
#endif
