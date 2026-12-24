#ifndef URP_TERRAIN_VISUALIZATION_LIT_PASS_HLSL
#define URP_TERRAIN_VISUALIZATION_LIT_PASS_HLSL
#include "Packages/com.unity.terrain-tools/Shaders/Visualization/URP/URP_TerrainVisualizationInput.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    float3 positionOS : TEXCOORD2;
};

Varyings TerrainVisVert(Attributes IN)
{
    Varyings OUT;
    OUT.positionOS = IN.positionOS.xyz;
    OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
    OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
    OUT.uv = IN.uv;
    return OUT;
}

half4 TerrainVisFrag(Varyings IN) : SV_Target
{
    half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) * (half4)_Color;
#if defined(_HEATMAP)
    float hMin = _HeatmapData.x;
    float hMax = max(_HeatmapData.y, hMin + 1e-4);
    float hVal = IN.positionWS.y;
    #if defined(LOCAL_SPACE)
        hVal = IN.positionOS.y;
    #endif
    float t = saturate((hVal - hMin) / (hMax - hMin));
    col = SAMPLE_TEXTURE2D(_HeatmapGradient, sampler_HeatmapGradient, float2(t, 0.5));
#elif defined(_SPLATMAP_PREVIEW)
    col = SAMPLE_TEXTURE2D(_SplatmapTex, sampler_SplatmapTex, IN.uv);
#endif
    return col;
}
#endif
