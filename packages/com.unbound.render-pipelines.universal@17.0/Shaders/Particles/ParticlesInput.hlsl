// MIT License - Clean-room Unbound Universal RP shared Particle shader inputs.
#ifndef UNBOUND_URP_PARTICLES_INPUT_INCLUDED
#define UNBOUND_URP_PARTICLES_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Particles.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half4 _BaseColorAddSubDiff;
    half4 _SpecColor;
    half4 _EmissionColor;
    half _Cutoff;
    half _Smoothness;
    half _Metallic;
    half _BumpScale;
    half _Surface;
    half _SoftParticlesEnabled;
    half _CameraFadingEnabled;
    float _SoftParticlesNearFadeDistance;
    float _SoftParticlesFarFadeDistance;
    float4 _SoftParticleFadeParams;
    float _CameraNearFadeDistance;
    float _CameraFarFadeDistance;
    float4 _CameraFadeParams;
    half _DistortionStrengthScaled;
    half _DistortionBlend;
CBUFFER_END

half4 SampleParticleAlbedo(float2 uv, float3 blendUv, half4 colorTint, half4 particleColor, float4 projectedPosition)
{
    half4 albedo = BlendTexture(_BaseMap, sampler_BaseMap, uv, blendUv.xy, blendUv.z);
    albedo = MixParticleColor(albedo * colorTint, particleColor, _BaseColorAddSubDiff);
#if defined(_SOFTPARTICLES_ON)
    if (_SoftParticleFadeParams.y > 0.0 && _SoftParticleFadeParams.y < 1e20)
    {
        float nearFade = _SoftParticleFadeParams.x;
        float farFade = nearFade + rcp(_SoftParticleFadeParams.y);
        albedo.a *= SoftParticles(nearFade, farFade, projectedPosition);
    }
    else if (_SoftParticlesEnabled > 0.5h)
    {
        albedo.a *= SoftParticles(_SoftParticlesNearFadeDistance, _SoftParticlesFarFadeDistance, projectedPosition);
    }
#endif
#if defined(_FADING_ON)
    if (_CameraFadeParams.y > 0.0 && _CameraFadeParams.y < 1e20)
    {
        float camNear = _CameraFadeParams.x;
        float camFar = camNear + rcp(_CameraFadeParams.y);
        albedo.a *= CameraFade(camNear, camFar, projectedPosition);
    }
    else if (_CameraFadingEnabled > 0.5h)
    {
        albedo.a *= CameraFade(_CameraNearFadeDistance, _CameraFarFadeDistance, projectedPosition);
    }
#endif
    AlphaDiscard(albedo.a, _Cutoff);
    return albedo;
}

half3 SampleParticleNormalTS(float2 uv, float3 blendUv, half bumpScale)
{
#if defined(_NORMALMAP)
    half4 packedNormal = BlendTexture(_BumpMap, sampler_BumpMap, uv, blendUv.xy, blendUv.z);
    return (half3)UnpackNormalScale(packedNormal, bumpScale);
#else
    return half3(0.0h, 0.0h, 1.0h);
#endif
}

half3 SampleParticleEmission(float2 uv, float3 blendUv, half3 emissionColor)
{
#if defined(_EMISSION)
    return BlendTexture(_EmissionMap, sampler_EmissionMap, uv, blendUv.xy, blendUv.z).rgb * emissionColor;
#else
    return half3(0.0h, 0.0h, 0.0h);
#endif
}

half3 ApplyParticleDistortion(float4 projectedPosition, half3 normalTS, half alpha, half3 baseRgb)
{
#if defined(_DISTORTION_ON)
    float2 screenUV = projectedPosition.xy / max(projectedPosition.w, FLT_EPS);
    float2 distortedUV = saturate(screenUV + (float2)normalTS.xy * (float)_DistortionStrengthScaled * (float)alpha);
    half3 bg = SampleSceneColor(distortedUV);
    return lerp(baseRgb, bg, saturate(_DistortionBlend));
#else
    return baseRgb;
#endif
}

#endif
