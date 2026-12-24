// MIT License - Clean-room Unbound Universal RP Particles Lit input.
#ifndef UNBOUND_URP_PARTICLES_LIT_INPUT_INCLUDED
#define UNBOUND_URP_PARTICLES_LIT_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/Particles/ParticlesInput.hlsl"

TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);

half2 SampleParticleMetallicGloss(float2 uv, float3 blendUv, half albedoAlpha)
{
    half2 mg;
#if defined(_METALLICGLOSSMAP) || defined(_METALLICSPECGLOSSMAP)
    half4 sampleMG = BlendTexture(_MetallicGlossMap, sampler_MetallicGlossMap, uv, blendUv.xy, blendUv.z);
    mg.r = sampleMG.r;
    mg.g = sampleMG.a * _Smoothness;
#else
    mg.r = _Metallic;
    mg.g = _Smoothness;
#endif
    return mg;
}

void InitializeParticleLitSurfaceData(float2 uv, float3 blendUv, half4 particleColor, float4 projectedPosition, out SurfaceData outSurfaceData)
{
    half4 albedo = SampleParticleAlbedo(uv, blendUv, _BaseColor, particleColor, projectedPosition);
    half2 mg = SampleParticleMetallicGloss(uv, blendUv, albedo.a);

    outSurfaceData.albedo = albedo.rgb;
    outSurfaceData.alpha = albedo.a;
    outSurfaceData.metallic = mg.r;
    outSurfaceData.specular = half3(0.0h, 0.0h, 0.0h);
    outSurfaceData.smoothness = mg.g;
    outSurfaceData.normalTS = SampleParticleNormalTS(uv, blendUv, _BumpScale);
    outSurfaceData.occlusion = 1.0h;
    outSurfaceData.emission = SampleParticleEmission(uv, blendUv, _EmissionColor.rgb);
    outSurfaceData.clearCoatMask = 0.0h;
    outSurfaceData.clearCoatSmoothness = 0.0h;
}

#endif
