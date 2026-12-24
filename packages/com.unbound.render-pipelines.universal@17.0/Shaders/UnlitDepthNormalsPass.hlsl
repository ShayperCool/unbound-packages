// MIT License - Clean-room Unbound Universal RP Unlit DepthNormals pass.
#ifndef UNBOUND_URP_UNLIT_DEPTH_NORMALS_PASS_INCLUDED
#define UNBOUND_URP_UNLIT_DEPTH_NORMALS_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float2 texcoord   : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    float3 normalWS   : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

Varyings DepthNormalsVertex(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
    return output;
}

half4 DepthNormalsFragment(Varyings input) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);
    LODFadeCrossFade(input.positionCS);
    half4 albedoAlpha = SampleAlbedoAlpha(input.uv, _BaseMap, sampler_BaseMap);
    Alpha(albedoAlpha.a, _BaseColor, _Cutoff);
    return half4(UrpPackGBufferNormal((half3)input.normalWS), 0.0h);
}

#endif
