// MIT License - Clean-room Unbound Universal RP Terrain Detail Lit input.
#ifndef UNBOUND_URP_TERRAIN_DETAIL_LIT_INPUT_INCLUDED
#define UNBOUND_URP_TERRAIN_DETAIL_LIT_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST;
    half4 _BaseColor;
    half _Cutoff;
    half _Smoothness;
    half _Metallic;
CBUFFER_END

void InitializeTerrainDetailSurfaceData(float2 uv, half4 vertexColor, out SurfaceData outSurfaceData)
{
    half4 tex = (half4)SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
    half4 color = tex * vertexColor;
    AlphaDiscard(color.a, _Cutoff);

    outSurfaceData.albedo = color.rgb;
    outSurfaceData.alpha = color.a;
    outSurfaceData.metallic = _Metallic;
    outSurfaceData.specular = half3(0.0h, 0.0h, 0.0h);
    outSurfaceData.smoothness = _Smoothness;
    outSurfaceData.normalTS = half3(0.0h, 0.0h, 1.0h);
    outSurfaceData.occlusion = 1.0h;
    outSurfaceData.emission = half3(0.0h, 0.0h, 0.0h);
    outSurfaceData.clearCoatMask = 0.0h;
    outSurfaceData.clearCoatSmoothness = 0.0h;
}

#endif
