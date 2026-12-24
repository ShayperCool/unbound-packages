#ifndef CUSTOM_RENDER_TEXTURE_SG_INCLUDED
#define CUSTOM_RENDER_TEXTURE_SG_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

struct CustomRenderTextureInput
{
    float4 positionCS : SV_POSITION;
    float3 localTexcoord : TEXCOORD0;
    float3 direction : TEXCOORD1;
    uint primitiveID : TEXCOORD2;
};

#endif // CUSTOM_RENDER_TEXTURE_SG_INCLUDED
