#ifndef BLT_TERRAIN_VISUALIZATION_COMMON_CGINC
#define BLT_TERRAIN_VISUALIZATION_COMMON_CGINC

sampler2D _HeatmapGradient;
sampler2D _HeatHeightmap;
float4 _HeatmapData;
sampler2D _SplatmapTex;
fixed4 _Color;
sampler2D _MainTex;

fixed4 EvaluateTerrainVisualizationColor(float2 uv, float3 worldPos, float3 localPos)
{
    fixed4 col = tex2D(_MainTex, uv) * _Color;
#if defined(_HEATMAP)
    float hMin = _HeatmapData.x;
    float hMax = max(_HeatmapData.y, hMin + 1e-4);
    #if defined(WORLD_SPACE)
        float hVal = worldPos.y;
    #elif defined(LOCAL_SPACE)
        float hVal = localPos.y;
    #else
        float hVal = tex2D(_HeatHeightmap, uv).r * hMax;
    #endif
    float t = saturate((hVal - hMin) / (hMax - hMin));
    col = tex2D(_HeatmapGradient, float2(t, 0.5));
#elif defined(_SPLATMAP_PREVIEW)
    col = tex2D(_SplatmapTex, uv);
#endif
    return col;
}

#endif
