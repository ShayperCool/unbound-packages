// MIT License - Clean-room Unbound Universal RP Post-Processing common helpers.
#ifndef UNBOUND_URP_POSTPROCESSING_COMMON_INCLUDED
#define UNBOUND_URP_POSTPROCESSING_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D(_BlitTexture);
SAMPLER(sampler_LinearClamp);
SAMPLER(sampler_PointClamp);

float4 _BlitTexture_TexelSize;
float4 _BlitScaleBias;
float4 _Dithering_Params; // xy: scale, zw: offset

struct PostProcessAttributes
{
    uint vertexID : SV_VertexID;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct PostProcessVaryings
{
    float4 positionCS : SV_POSITION;
    float2 texcoord   : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

PostProcessVaryings FullscreenVert(PostProcessAttributes input)
{
    PostProcessVaryings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
    float2 uv = GetFullScreenTriangleTexCoord(input.vertexID);
    float2 scale = (_BlitScaleBias.x != 0.0 || _BlitScaleBias.y != 0.0) ? _BlitScaleBias.xy : float2(1.0, 1.0);
    output.texcoord = uv * scale + _BlitScaleBias.zw;
    return output;
}

half3 SamplePostProcessColor(float2 uv)
{
    return (half3)SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv).rgb;
}

half GetPostProcessLuminance(half3 color)
{
    return dot(color, half3(0.2126h, 0.7152h, 0.0722h));
}

half3 ApplyTriangularDither(half3 color, float2 uv)
{
    float noise = frac(sin(dot(uv * _ScreenParams.xy + _Dithering_Params.zw, float2(12.9898, 78.233))) * 43758.5453);
    half dither = (half)((noise * 2.0 - 1.0) / 255.0);
    return max(color + dither, half3(0.0h, 0.0h, 0.0h));
}

half3 ApplyPostVignette(half3 color, float2 uv, float2 center, half3 vignetteColor, half intensity, half smoothness, half roundness)
{
    float2 dist = abs(uv - center) * intensity;
    dist.x *= roundness;
    half vfactor = (half)pow(saturate(1.0 - dot(dist, dist)), max((float)smoothness, 0.01));
    return lerp(vignetteColor, color, vfactor);
}

#endif
