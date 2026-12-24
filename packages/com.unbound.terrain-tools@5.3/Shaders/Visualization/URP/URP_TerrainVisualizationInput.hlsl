#ifndef URP_TERRAIN_VISUALIZATION_INPUT_HLSL
#define URP_TERRAIN_VISUALIZATION_INPUT_HLSL

CBUFFER_START(UnityPerMaterial)
    float4 _HeatmapData;
    float4 _Color;
CBUFFER_END

TEXTURE2D(_MainTex);         SAMPLER(sampler_MainTex);
TEXTURE2D(_HeatmapGradient); SAMPLER(sampler_HeatmapGradient);
TEXTURE2D(_HeatHeightmap);   SAMPLER(sampler_HeatHeightmap);
TEXTURE2D(_SplatmapTex);     SAMPLER(sampler_SplatmapTex);

#endif
