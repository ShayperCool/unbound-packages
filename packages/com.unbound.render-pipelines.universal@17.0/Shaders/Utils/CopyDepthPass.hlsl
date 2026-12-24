// MIT License - Clean-room Unbound Universal RP CopyDepth pass.
#ifndef UNBOUND_URP_COPY_DEPTH_PASS_INCLUDED
#define UNBOUND_URP_COPY_DEPTH_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D(_CameraDepthAttachment);
SAMPLER(sampler_CameraDepthAttachment);
float4 _CameraDepthAttachment_TexelSize;

struct CopyDepthAttributes
{
    uint vertexID : SV_VertexID;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct CopyDepthVaryings
{
    float4 positionCS : SV_POSITION;
    float2 texcoord   : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

CopyDepthVaryings CopyDepthVert(CopyDepthAttributes input)
{
    CopyDepthVaryings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
    output.texcoord = GetFullScreenTriangleTexCoord(input.vertexID);
    return output;
}

float SampleDepthAttachment(float2 uv)
{
    return SAMPLE_TEXTURE2D(_CameraDepthAttachment, sampler_CameraDepthAttachment, uv).r;
}

#if defined(_OUTPUT_DEPTH)
float CopyDepthFrag(CopyDepthVaryings input) : SV_Depth
{
    UNITY_SETUP_INSTANCE_ID(input);
    return SampleDepthAttachment(input.texcoord);
}
#else
float4 CopyDepthFrag(CopyDepthVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    float d = SampleDepthAttachment(input.texcoord);
    return float4(d, 0.0, 0.0, 1.0);
}
#endif

#endif
