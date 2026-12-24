#ifndef BUILTIN_SHADOWS_INCLUDED
#define BUILTIN_SHADOWS_INCLUDED

#include "Packages/com.unity.shadergraph/Editor/Generation/Targets/BuiltIn/ShaderLibrary/Core.hlsl"

float3 ApplyShadowBias(float3 positionWS, float3 normalWS, float3 lightDirection)
{
    return positionWS + normalWS * 0.005f;
}

#endif // BUILTIN_SHADOWS_INCLUDED
