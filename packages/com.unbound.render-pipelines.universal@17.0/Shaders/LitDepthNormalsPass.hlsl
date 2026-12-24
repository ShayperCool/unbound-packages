// MIT License - Clean-room Unbound Universal RP Lit DepthNormals pass.
#ifndef UNBOUND_URP_LIT_DEPTH_NORMALS_PASS_INCLUDED
#define UNBOUND_URP_LIT_DEPTH_NORMALS_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"

struct Attributes
{
    float4 positionOS   : POSITION;
    float3 normalOS     : NORMAL;
    float4 tangentOS    : TANGENT;
    float2 texcoord     : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS   : SV_POSITION;
    float2 uv           : TEXCOORD0;
    float3 normalWS     : TEXCOORD1;
    float4 tangentWS    : TEXCOORD2;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

Varyings DepthNormalsVertex(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
    float3 tangent = TransformObjectToWorldDir(input.tangentOS.xyz);
    output.positionCS = posInputs.positionCS;
    output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.tangentWS = float4(tangent, UrpTangentSign(input.tangentOS.w));
    return output;
}

half4 DepthNormalsFragment(Varyings input) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);
    LODFadeCrossFade(input.positionCS);

    half4 albedoAlpha = SampleAlbedoAlpha(input.uv, _BaseMap, sampler_BaseMap);
    Alpha(albedoAlpha.a, _BaseColor, _Cutoff);

    half3 nWS = NormalizeNormalPerPixel((half3)input.normalWS);
#if defined(_NORMALMAP)
    half3 normalTS = SampleNormal(input.uv, _BumpMap, sampler_BumpMap, _BumpScale);
    half3x3 tbn = UrpInterpolatedTangentFrame(input.normalWS, input.tangentWS);
    nWS = (half3)SafeNormalize(mul(normalTS, tbn));
#endif

    half4 specGloss = SampleMetallicSpecGloss(input.uv, albedoAlpha.a);
    return half4(UrpPackGBufferNormal(nWS), specGloss.a);
}

#endif
