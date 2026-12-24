// MIT License - Clean-room Unbound Universal RP Particles Unlit input.
#ifndef UNBOUND_URP_PARTICLES_UNLIT_INPUT_INCLUDED
#define UNBOUND_URP_PARTICLES_UNLIT_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/Particles/ParticlesInput.hlsl"

void InitializeParticleUnlitSurfaceData(float2 uv, float3 blendUv, half4 particleColor, float4 projectedPosition, out SurfaceData outSurfaceData)
{
    half4 albedo = SampleParticleAlbedo(uv, blendUv, _BaseColor, particleColor, projectedPosition);
    outSurfaceData.albedo = albedo.rgb;
    outSurfaceData.alpha = albedo.a;
    outSurfaceData.metallic = 0.0h;
    outSurfaceData.specular = half3(0.0h, 0.0h, 0.0h);
    outSurfaceData.smoothness = 0.0h;
    outSurfaceData.normalTS = SampleParticleNormalTS(uv, blendUv, _BumpScale);
    outSurfaceData.occlusion = 1.0h;
    outSurfaceData.emission = SampleParticleEmission(uv, blendUv, _EmissionColor.rgb);
    outSurfaceData.clearCoatMask = 0.0h;
    outSurfaceData.clearCoatSmoothness = 0.0h;
}

#endif
