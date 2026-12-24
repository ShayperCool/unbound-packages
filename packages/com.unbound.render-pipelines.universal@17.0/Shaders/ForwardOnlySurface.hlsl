// SPDX-License-Identifier: MIT
// Shared color pass for the forward-only materials. Use the same transform
// and alpha test as the depth, normal and motion passes.
#ifndef UNBOUND_FORWARD_ONLY_SURFACE_INCLUDED
#define UNBOUND_FORWARD_ONLY_SURFACE_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 normalWS : TEXCOORD0;
    float2 uv : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

Varyings Vert(Attributes input)
{
    Varyings o;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, o);
    o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
    o.normalWS = TransformObjectToWorldNormal(input.normalOS);
    o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
    return o;
}

half4 Frag(Varyings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    half4 base = SampleAlbedoAlpha(i.uv, _BaseMap, sampler_BaseMap);
    half4 c = base * _BaseColor;
    AlphaDiscard(c.a, _Cutoff);
    Light ml = GetMainLight();
    half3 diffuse = LightingLambert(ml.color, ml.direction, NormalizeNormalPerPixel((half3)i.normalWS));
    c.rgb *= diffuse + SampleSH((half3)i.normalWS) + half3(0.1h, 0.1h, 0.1h);
    return c;
}

#endif
