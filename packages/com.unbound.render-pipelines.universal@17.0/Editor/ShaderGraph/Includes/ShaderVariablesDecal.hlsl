// MIT License - Clean-room Unbound Universal RP ShaderGraph Decal variables & helpers.
#ifndef UNBOUND_URP_SG_SHADER_VARIABLES_DECAL_INCLUDED
#define UNBOUND_URP_SG_SHADER_VARIABLES_DECAL_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/DecalMeshBiasTypeEnum.cs.hlsl"

float _DecalMeshBiasType;
float _DecalMeshDepthBias;
float _DecalMeshViewBias;
float _DrawOrder;
float _DecalAngleFadeRate;
float2 _DecalAngleFadeParams;

float4 TransformDecalMeshPositionCS(float3 positionOS)
{
    float4 posCS = TransformObjectToHClip(positionOS);
    return ApplyDecalMeshClipBias(posCS, _DecalMeshDepthBias, _DecalMeshViewBias, (int)_DecalMeshBiasType);
}

half ComputeShaderGraphDecalAngleFade(half3 surfaceNormalWS, half3 projectorForwardWS)
{
    if (_DecalAngleFadeParams.x == 0.0 && _DecalAngleFadeParams.y == 0.0)
        return 1.0h;
    half ndot = saturate(dot(surfaceNormalWS, -projectorForwardWS));
    return saturate(ndot * (half)_DecalAngleFadeParams.x + (half)_DecalAngleFadeParams.y);
}

#endif
