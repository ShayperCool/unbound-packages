// MIT License - Clean-room Unbound Universal RP deprecated shadow helper aliases.
#ifndef UNBOUND_URP_SHADOWS_DEPRECATED_INCLUDED
#define UNBOUND_URP_SHADOWS_DEPRECATED_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

half GetMainLightShadowFadeCompat(float3 positionWS)
{
    return GetMainLightShadowFade(positionWS);
}

half SampleMainLightShadowCompat(float4 shadowCoord)
{
    return MainLightRealtimeShadow(shadowCoord);
}

float4 ComputeMainLightShadowCoordCompat(float3 positionWS)
{
    return TransformWorldToShadowCoord(positionWS);
}

#endif
