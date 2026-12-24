#ifndef UNBOUND_POSTFX_SMAA_BRIDGE_HLSL
#define UNBOUND_POSTFX_SMAA_BRIDGE_HLSL

#include "../StdLib.hlsl"
#include "SubpixelMorphologicalAntialiasing.hlsl"

TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
TEXTURE2D_SAMPLER2D(_BlendTex, sampler_BlendTex);
TEXTURE2D_SAMPLER2D(_AreaTex, sampler_AreaTex);
TEXTURE2D_SAMPLER2D(_SearchTex, sampler_SearchTex);
float4 _MainTex_TexelSize;

float4 FragEdgeLow(VaryingsDefault i) : SV_Target { return SmaaEdgeDetect(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy, 0.15); }
float4 FragEdgeMed(VaryingsDefault i) : SV_Target { return SmaaEdgeDetect(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy, 0.10); }
float4 FragEdgeHigh(VaryingsDefault i) : SV_Target { return SmaaEdgeDetect(TEXTURE2D_PARAM(_MainTex, sampler_MainTex), i.texcoord, _MainTex_TexelSize.xy, 0.05); }

float4 FragBlendWeight(VaryingsDefault i) : SV_Target
{
    return SmaaBlendWeights(
        TEXTURE2D_PARAM(_MainTex, sampler_MainTex),
        TEXTURE2D_PARAM(_AreaTex, sampler_AreaTex),
        TEXTURE2D_PARAM(_SearchTex, sampler_SearchTex),
        i.texcoord, _MainTex_TexelSize.xy
    );
}

float4 FragNeighbor(VaryingsDefault i) : SV_Target
{
    return SmaaNeighborhoodBlend(
        TEXTURE2D_PARAM(_MainTex, sampler_MainTex),
        TEXTURE2D_PARAM(_BlendTex, sampler_BlendTex),
        i.texcoord, _MainTex_TexelSize.xy
    );
}

#endif
