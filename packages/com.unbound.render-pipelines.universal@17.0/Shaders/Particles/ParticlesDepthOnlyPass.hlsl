// MIT License - Clean-room Unbound Universal RP Particles DepthOnly pass.
#ifndef UNBOUND_URP_PARTICLES_DEPTH_ONLY_PASS_INCLUDED
#define UNBOUND_URP_PARTICLES_DEPTH_ONLY_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/Particles/ParticlesInput.hlsl"

struct AttributesParticle
{
    float4 positionOS   : POSITION;
    half4 color         : COLOR;
    float4 texcoords    : TEXCOORD0;
    float texcoordBlend : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct VaryingsParticle
{
    float4 positionCS        : SV_POSITION;
    float2 uv                : TEXCOORD0;
    float3 blendUv           : TEXCOORD1;
    half4 color              : COLOR;
    float4 projectedPosition : TEXCOORD2;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

VaryingsParticle DepthOnlyVertex(AttributesParticle input)
{
    VaryingsParticle output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
    output.positionCS = posInputs.positionCS;
    output.uv = TRANSFORM_TEX(input.texcoords.xy, _BaseMap);
    output.blendUv = float3(TRANSFORM_TEX(input.texcoords.zw, _BaseMap), input.texcoordBlend);
    output.color = input.color;
    output.projectedPosition = posInputs.positionNDC;
    return output;
}

half DepthOnlyFragment(VaryingsParticle input) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);
    SampleParticleAlbedo(input.uv, input.blendUv, _BaseColor, input.color, input.projectedPosition);
    return input.positionCS.z;
}

#endif
