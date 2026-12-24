#ifndef HDRP_TERRAIN_VISUALIZATION_DATA_HLSL
#define HDRP_TERRAIN_VISUALIZATION_DATA_HLSL

float4 _HeatmapData;
float4 _Color;
TEXTURE2D(_MainTex);         SAMPLER(sampler_MainTex);
TEXTURE2D(_HeatmapGradient); SAMPLER(sampler_HeatmapGradient);
TEXTURE2D(_HeatHeightmap);   SAMPLER(sampler_HeatHeightmap);
TEXTURE2D(_SplatmapTex);     SAMPLER(sampler_SplatmapTex);

#endif
