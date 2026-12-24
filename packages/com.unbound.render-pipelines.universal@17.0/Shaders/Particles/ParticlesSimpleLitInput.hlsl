// MIT License - Clean-room Unbound Universal RP Particles SimpleLit input.
#ifndef UNBOUND_URP_PARTICLES_SIMPLE_LIT_INPUT_INCLUDED
#define UNBOUND_URP_PARTICLES_SIMPLE_LIT_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/Particles/ParticlesInput.hlsl"

TEXTURE2D(_SpecGlossMap); SAMPLER(sampler_SpecGlossMap);

half4 SampleParticleSpecularSmoothness(float2 uv, float3 blendUv, half albedoAlpha)
{
    half4 specGloss = half4(_SpecColor.rgb, _Smoothness);
#if defined(_SPECGLOSSMAP)
    specGloss = BlendTexture(_SpecGlossMap, sampler_SpecGlossMap, uv, blendUv.xy, blendUv.z);
    specGloss.a *= _Smoothness;
#endif
    return specGloss;
}

void InitializeParticleSimpleLitSurfaceData(float2 uv, float3 blendUv, half4 particleColor, float4 projectedPosition, out SurfaceData outSurfaceData)
{
    half4 albedo = SampleParticleAlbedo(uv, blendUv, _BaseColor, particleColor, projectedPosition);
    half4 specGloss = SampleParticleSpecularSmoothness(uv, blendUv, albedo.a);

    outSurfaceData.albedo = albedo.rgb;
    outSurfaceData.alpha = albedo.a;
    outSurfaceData.metallic = 0.0h;
    outSurfaceData.specular = specGloss.rgb;
    outSurfaceData.smoothness = specGloss.a;
    outSurfaceData.normalTS = SampleParticleNormalTS(uv, blendUv, _BumpScale);
    outSurfaceData.occlusion = 1.0h;
    outSurfaceData.emission = SampleParticleEmission(uv, blendUv, _EmissionColor.rgb);
    outSurfaceData.clearCoatMask = 0.0h;
    outSurfaceData.clearCoatSmoothness = 0.0h;
}

#endif
