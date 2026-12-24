// MIT License - Clean-room Unbound Universal RP Unlit GBuffer pass.
#ifndef UNBOUND_URP_UNLIT_GBUFFER_PASS_INCLUDED
#define UNBOUND_URP_UNLIT_GBUFFER_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float2 texcoord   : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float2 uv         : TEXCOORD0;
    float3 normalWS   : TEXCOORD1;
    float4 positionCS : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

Varyings UnlitGBufferPassVertex(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
    return output;
}

FragmentOutput UnlitGBufferPassFragment(Varyings input)
{
    UNITY_SETUP_INSTANCE_ID(input);
    LODFadeCrossFade(input.positionCS);

    SurfaceData surfaceData;
    InitializeUnlitSurfaceData(input.uv, surfaceData);

    FragmentOutput output;
    output.GBuffer0 = half4(0.0h, 0.0h, 0.0h, URP_SPECULAR_HIGHLIGHTS_OFF_BIT / 255.0h);
    output.GBuffer1 = half4(0.0h, 0.0h, 0.0h, 1.0h);
    output.GBuffer2 = half4(UrpPackGBufferNormal((half3)input.normalWS), 0.0h);
    output.GBuffer3 = half4(surfaceData.albedo, 1.0h);
    return output;
}

#endif
