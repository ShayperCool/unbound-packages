// MIT License - Clean-room Unbound Universal RP Decal DBuffer sampling and blending.
#ifndef UNBOUND_URP_DBUFFER_INCLUDED
#define UNBOUND_URP_DBUFFER_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Input.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"

TEXTURE2D(_DBufferTexture0); SAMPLER(sampler_DBufferTexture0);
TEXTURE2D(_DBufferTexture1); SAMPLER(sampler_DBufferTexture1);
TEXTURE2D(_DBufferTexture2); SAMPLER(sampler_DBufferTexture2);

struct DecalSurfaceData
{
    half4 baseColor;  // rgb: premultiplied decal albedo, a: inverse opacity (1 - alpha)
    half4 normalWS;   // rgb: blended world normal, a: inverse opacity
    half metallic;
    half occlusion;
    half smoothness;
    half MAOSAlpha;   // inverse opacity for metallic/occlusion/smoothness
};

DecalSurfaceData FetchDBuffer(float2 normalizedScreenSpaceUV)
{
    DecalSurfaceData decalData;
    decalData.baseColor = half4(0.0h, 0.0h, 0.0h, 1.0h);
    decalData.normalWS = half4(0.0h, 0.0h, 0.0h, 1.0h);
    decalData.metallic = 0.0h;
    decalData.occlusion = 1.0h;
    decalData.smoothness = 0.0h;
    decalData.MAOSAlpha = 1.0h;

#if defined(_DBUFFER_MRT1) || defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
    decalData.baseColor = (half4)SAMPLE_TEXTURE2D(_DBufferTexture0, sampler_DBufferTexture0, normalizedScreenSpaceUV);
#endif
#if defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
    half4 rawNormal = (half4)SAMPLE_TEXTURE2D(_DBufferTexture1, sampler_DBufferTexture1, normalizedScreenSpaceUV);
    decalData.normalWS = half4(rawNormal.xyz * 2.0h - 1.0h, rawNormal.a);
#endif
#if defined(_DBUFFER_MRT3)
    half4 maos = (half4)SAMPLE_TEXTURE2D(_DBufferTexture2, sampler_DBufferTexture2, normalizedScreenSpaceUV);
    decalData.metallic = maos.r;
    decalData.occlusion = maos.g;
    decalData.smoothness = maos.b;
    decalData.MAOSAlpha = maos.a;
#endif
    return decalData;
}

void ApplyDecalToBaseColor(float4 positionCS, inout half3 baseColor)
{
#if defined(_DBUFFER_MRT1) || defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
    DecalSurfaceData decal = FetchDBuffer(GetNormalizedScreenSpaceUV(positionCS));
    baseColor = baseColor * decal.baseColor.a + decal.baseColor.rgb;
#endif
}

void ApplyDecalToBaseColorAndNormal(float4 positionCS, inout half3 baseColor, inout half3 normalWS)
{
#if defined(_DBUFFER_MRT1) || defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
    DecalSurfaceData decal = FetchDBuffer(GetNormalizedScreenSpaceUV(positionCS));
    baseColor = baseColor * decal.baseColor.a + decal.baseColor.rgb;
    #if defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
        normalWS = (half3)SafeNormalize(normalWS * decal.normalWS.a + decal.normalWS.rgb);
    #endif
#endif
}

void ApplyDecalToSurfaceDataNoNormal(float4 positionCS, inout SurfaceData surfaceData)
{
#if defined(_DBUFFER_MRT1) || defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
    DecalSurfaceData decal = FetchDBuffer(GetNormalizedScreenSpaceUV(positionCS));
    surfaceData.albedo = surfaceData.albedo * decal.baseColor.a + decal.baseColor.rgb;
    #if defined(_DBUFFER_MRT3)
        surfaceData.metallic = surfaceData.metallic * decal.MAOSAlpha + decal.metallic;
        surfaceData.occlusion = surfaceData.occlusion * decal.MAOSAlpha + decal.occlusion;
        surfaceData.smoothness = surfaceData.smoothness * decal.MAOSAlpha + decal.smoothness;
    #endif
#endif
}

void ApplyDecalToSurfaceData(float4 positionCS, inout SurfaceData surfaceData, inout InputData inputData)
{
#if defined(_DBUFFER_MRT1) || defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
    DecalSurfaceData decal = FetchDBuffer(GetNormalizedScreenSpaceUV(positionCS));
    surfaceData.albedo = surfaceData.albedo * decal.baseColor.a + decal.baseColor.rgb;
    #if defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
        inputData.normalWS = SafeNormalize(inputData.normalWS * decal.normalWS.a + decal.normalWS.rgb);
    #endif
    #if defined(_DBUFFER_MRT3)
        surfaceData.metallic = surfaceData.metallic * decal.MAOSAlpha + decal.metallic;
        surfaceData.occlusion = surfaceData.occlusion * decal.MAOSAlpha + decal.occlusion;
        surfaceData.smoothness = surfaceData.smoothness * decal.MAOSAlpha + decal.smoothness;
    #endif
#endif
}

#endif
