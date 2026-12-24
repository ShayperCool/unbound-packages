// MIT License - Clean-room Unbound Universal RP Terrain Waving Grass input & wind animation.
#ifndef UNBOUND_URP_WAVING_GRASS_INPUT_INCLUDED
#define UNBOUND_URP_WAVING_GRASS_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST;
    float4 _WaveAndDistance; // x: time, y: speed, z: amount, w: fadeDistanceSq
    half4 _WavingTint;
    half4 _BaseColor;
    half _Cutoff;
CBUFFER_END

float3 ComputeWavingGrassOffset(float3 positionOS, half bendFactor, out half waveIntensity)
{
    float4 waveXSize = float4(0.012, 0.02, 0.06, 0.024) * _WaveAndDistance.y;
    float4 waveZSize = float4(0.006, 0.02, 0.02, 0.05) * _WaveAndDistance.y;
    float4 waveSpeed = float4(0.3, 0.5, 0.4, 1.2) * 4.0;
    float4 waves = positionOS.x * waveXSize + positionOS.z * waveZSize;
    waves += _WaveAndDistance.x * waveSpeed;
    waves = frac(waves);
    float4 s = sin(waves * TWO_PI);
    s = s * s * (float)bendFactor * _WaveAndDistance.z;
    float waveMoveX = dot(s, float4(0.024, 0.04, -0.12, 0.096));
    float waveMoveZ = dot(s, float4(0.006, 0.02, -0.02, 0.1));
    waveIntensity = (half)saturate(dot(s, float4(0.25, 0.25, 0.25, 0.25)) * 2.0);
    return float3(waveMoveX, 0.0, waveMoveZ);
}

#endif
