// MIT License - Clean-room Unbound Universal RP XR Mirror View blit pass.
#ifndef UNBOUND_URP_XR_MIRROR_VIEW_INCLUDED
#define UNBOUND_URP_XR_MIRROR_VIEW_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D(_SourceTex);
SAMPLER(sampler_SourceTex);

float4 _SourceRects[2];
float4 _DestRects[2];
float _SRGBRead;
float _SRGBWrite;
float _MaxNits;
float _SourceHDREncoding;

struct XRMirrorAttributes
{
    uint vertexID : SV_VertexID;
};

struct XRMirrorVaryings
{
    float4 positionCS : SV_POSITION;
    float2 texcoord   : TEXCOORD0;
};

XRMirrorVaryings VertMirrorView(XRMirrorAttributes input)
{
    XRMirrorVaryings output;
    output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
    output.texcoord = GetFullScreenTriangleTexCoord(input.vertexID);
    return output;
}

half3 ApplyXRMirrorGamma(half3 color)
{
    if (_SRGBRead > 0.5)
        color = (half3)PositivePow((float3)max(color, half3(0.0h, 0.0h, 0.0h)), 2.2);
    if (_SRGBWrite > 0.5)
        color = (half3)PositivePow((float3)max(color, half3(0.0h, 0.0h, 0.0h)), 1.0 / 2.2);
    return color;
}

half4 FragMirrorView(XRMirrorVaryings input) : SV_Target
{
    float4 srcRect = (_SourceRects[0].z > 0.0) ? _SourceRects[0] : float4(0.0, 0.0, 1.0, 1.0);
    float2 uv = input.texcoord * srcRect.zw + srcRect.xy;
    half4 color = (half4)SAMPLE_TEXTURE2D(_SourceTex, sampler_SourceTex, uv);
    color.rgb = ApplyXRMirrorGamma(color.rgb);
    return color;
}

#endif
