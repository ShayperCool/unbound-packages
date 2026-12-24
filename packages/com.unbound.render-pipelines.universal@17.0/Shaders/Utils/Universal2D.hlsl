#ifndef UNBOUND_URP_UNIVERSAL_2D_INCLUDED
#define UNBOUND_URP_UNIVERSAL_2D_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float2 uv         : TEXCOORD0;
};

struct Varyings
{
    float2 uv         : TEXCOORD0;
    float4 positionCS : SV_POSITION;
};

Varyings vert(Attributes input)
{
    Varyings output;
    output.uv = input.uv;
    output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
    return output;
}

half4 frag(Varyings input) : SV_Target
{
    return half4(1.0h, 1.0h, 1.0h, 1.0h);
}

#endif
