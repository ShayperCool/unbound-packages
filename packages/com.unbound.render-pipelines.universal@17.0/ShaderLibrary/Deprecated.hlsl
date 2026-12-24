// MIT License - Clean-room Unbound Universal RP deprecated compatibility wrappers.
#ifndef UNBOUND_URP_DEPRECATED_INCLUDED
#define UNBOUND_URP_DEPRECATED_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float3 TransformObjectToWorldCompat(float4 positionOS)
{
    return TransformObjectToWorld(positionOS.xyz);
}

half3 SampleSHCompat(half3 normalWS)
{
    return SampleSH(normalWS);
}

half4 GetMainLightShadowParamsCompat()
{
    return (half4)_MainLightShadowParams;
}

half ComputeFogFactorCompat(float zPositionCS)
{
    return (half)ComputeFogFactor(zPositionCS);
}

half3 MixFogCompat(half3 fragColor, half fogFactor)
{
    return MixFog(fragColor, fogFactor);
}

int GetAdditionalLightsCountCompat()
{
    return GetAdditionalLightsCount();
}

#endif
