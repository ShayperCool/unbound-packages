// MIT License - Clean-room Unbound Universal RP SMAA pass bridge.
#ifndef UNBOUND_URP_SMAA_BRIDGE_INCLUDED
#define UNBOUND_URP_SMAA_BRIDGE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/PostProcessing/Common.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/PostProcessing/SubpixelMorphologicalAntialiasing.hlsl"

TEXTURE2D(_BlendTexture);
TEXTURE2D(_AreaTexture);
TEXTURE2D(_SearchTexture);
float4 _Metrics; // xy: 1/width, 1/height, zw: width, height

float2 GetSmaaTexelSize()
{
    return (_Metrics.x > 0.0 && _Metrics.y > 0.0) ? _Metrics.xy : _BlitTexture_TexelSize.xy;
}

PostProcessVaryings VertEdge(PostProcessAttributes input)
{
    return FullscreenVert(input);
}

half4 FragEdge(PostProcessVaryings input) : SV_Target
{
    half2 edges = SMAAColorEdgeDetection(input.texcoord, GetSmaaTexelSize(), _BlitTexture, sampler_LinearClamp);
    return half4(edges, 0.0h, 1.0h);
}

PostProcessVaryings VertBlend(PostProcessAttributes input)
{
    return FullscreenVert(input);
}

half4 FragBlend(PostProcessVaryings input) : SV_Target
{
    return SMAABlendingWeightCalculation(input.texcoord, GetSmaaTexelSize(), _BlitTexture, sampler_LinearClamp);
}

PostProcessVaryings VertNeighbor(PostProcessAttributes input)
{
    return FullscreenVert(input);
}

half4 FragNeighbor(PostProcessVaryings input) : SV_Target
{
    return SMAANeighborhoodBlending(input.texcoord, GetSmaaTexelSize(), _BlitTexture, sampler_LinearClamp, _BlendTexture, sampler_LinearClamp);
}

#endif
