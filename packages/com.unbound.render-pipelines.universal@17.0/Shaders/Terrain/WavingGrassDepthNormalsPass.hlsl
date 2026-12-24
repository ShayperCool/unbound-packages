// MIT License - Clean-room Unbound Universal RP Terrain Waving Grass DepthNormals pass.
#ifndef UNBOUND_URP_WAVING_GRASS_DEPTH_NORMALS_PASS_INCLUDED
#define UNBOUND_URP_WAVING_GRASS_DEPTH_NORMALS_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/WavingGrassInput.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    half4 color       : COLOR;
    float2 texcoord   : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    float3 normalWS   : TEXCOORD1;
    half alpha        : TEXCOORD2;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

Varyings DepthNormalsVertex(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    half waveAmt;
    float3 displacedOS = input.positionOS.xyz + ComputeWavingGrassOffset(input.positionOS.xyz, input.color.a, waveAmt);
    output.positionCS = TransformObjectToHClip(displacedOS);
    output.uv = TRANSFORM_TEX(input.texcoord, _MainTex);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.alpha = input.color.a;
    return output;
}

half4 DepthNormalsFragment(Varyings input) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);
    half alpha = (half)SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a * input.alpha;
    AlphaDiscard(alpha, max(_Cutoff, 0.001h));
    return half4(UrpPackGBufferNormal((half3)input.normalWS), 0.1h);
}

#endif
