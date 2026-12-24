// MIT License - Clean-room Unbound Universal RP Particles DepthNormals pass.
#ifndef UNBOUND_URP_PARTICLES_DEPTH_NORMALS_PASS_INCLUDED
#define UNBOUND_URP_PARTICLES_DEPTH_NORMALS_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Particles/ParticlesInput.hlsl"

struct AttributesParticle
{
    float4 positionOS   : POSITION;
    float3 normalOS     : NORMAL;
    float4 tangentOS    : TANGENT;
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
    float3 normalWS          : TEXCOORD2;
    float3 tangentWS         : TEXCOORD3;
    float3 bitangentWS       : TEXCOORD4;
    float4 projectedPosition : TEXCOORD5;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

VaryingsParticle DepthNormalsVertex(AttributesParticle input)
{
    VaryingsParticle output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
    VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);
    output.positionCS = posInputs.positionCS;
    output.uv = TRANSFORM_TEX(input.texcoords.xy, _BaseMap);
    output.blendUv = float3(TRANSFORM_TEX(input.texcoords.zw, _BaseMap), input.texcoordBlend);
    output.color = input.color;
    output.normalWS = normInputs.normalWS;
    output.tangentWS = normInputs.tangentWS;
    output.bitangentWS = normInputs.bitangentWS;
    output.projectedPosition = posInputs.positionNDC;
    return output;
}

half4 DepthNormalsFragment(VaryingsParticle input) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);
    SampleParticleAlbedo(input.uv, input.blendUv, _BaseColor, input.color, input.projectedPosition);

    half3 nWS = NormalizeNormalPerPixel((half3)input.normalWS);
#if defined(_NORMALMAP)
    half3 normalTS = SampleParticleNormalTS(input.uv, input.blendUv, _BumpScale);
    half3 tWS = (half3)SafeNormalize(input.tangentWS);
    half3 bWS = (half3)SafeNormalize(input.bitangentWS);
    nWS = (half3)SafeNormalize(mul(normalTS, half3x3(tWS, bWS, nWS)));
#endif
    return half4(UrpPackGBufferNormal(nWS), _Smoothness);
}

#endif
