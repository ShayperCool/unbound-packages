// MIT License - Clean-room Unbound Universal RP Decal mesh bias enum constants.
#ifndef UNBOUND_URP_SG_DECAL_MESH_BIAS_TYPE_ENUM_CS_HLSL
#define UNBOUND_URP_SG_DECAL_MESH_BIAS_TYPE_ENUM_CS_HLSL

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

#define DECALMESHDEPTHTYPE_DEPTHBIAS 0
#define DECALMESHDEPTHTYPE_VIEWBIAS  1

float4 ApplyDecalMeshClipBias(float4 positionCS, float depthBias, float viewBias, int biasType)
{
    if (biasType == DECALMESHDEPTHTYPE_VIEWBIAS)
    {
        positionCS.z += viewBias * 0.001 * positionCS.w;
    }
    else
    {
#if defined(UNITY_REVERSED_Z)
        positionCS.z += depthBias * positionCS.w;
#else
        positionCS.z -= depthBias * positionCS.w;
#endif
    }
    return positionCS;
}

#endif
