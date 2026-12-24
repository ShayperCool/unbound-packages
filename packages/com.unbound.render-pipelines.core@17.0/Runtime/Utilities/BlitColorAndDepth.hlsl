// Clean-room color + depth blit helpers for Runtime/Utilities/BlitColorAndDepth.hlsl.
#ifndef UNBOUND_CORE_BLIT_COLOR_AND_DEPTH_INCLUDED
#define UNBOUND_CORE_BLIT_COLOR_AND_DEPTH_INCLUDED

#include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

TEXTURE2D_X(_BlitDepthTexture);

float4 FragCopyColor(Varyings input) : SV_Target
{
    return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord, _BlitMipLevel);
}

float4 FragCopyColorAndDepth(Varyings input, out float outDepth : SV_Depth) : SV_Target
{
    outDepth = SAMPLE_TEXTURE2D_X_LOD(_BlitDepthTexture, sampler_PointClamp, input.texcoord, _BlitMipLevel).r;
    return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, input.texcoord, _BlitMipLevel);
}

float4 FragColor(Varyings input) : SV_Target { return FragCopyColor(input); }
float4 FragColorOnly(Varyings input) : SV_Target { return FragCopyColor(input); }
float4 FragBlitColor(Varyings input) : SV_Target { return FragCopyColor(input); }
float4 FragCopy(Varyings input) : SV_Target { return FragCopyColor(input); }
float4 FragColorAndDepth(Varyings input, out float outDepth : SV_Depth) : SV_Target { return FragCopyColorAndDepth(input, outDepth); }
float4 FragBlitColorAndDepth(Varyings input, out float outDepth : SV_Depth) : SV_Target { return FragCopyColorAndDepth(input, outDepth); }
float4 Frag(Varyings input) : SV_Target { return FragCopyColor(input); }

#endif
