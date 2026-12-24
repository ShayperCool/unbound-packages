// MIT License - Clean-room Unbound Universal RP Light & Mesh Rendering Layer helpers.
#ifndef UNBOUND_URP_RENDERING_LAYERS_INCLUDED
#define UNBOUND_URP_RENDERING_LAYERS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

#ifndef DEFAULT_LIGHT_LAYERS
    #define DEFAULT_LIGHT_LAYERS 0x000000FFu
#endif
#ifndef DEFAULT_RENDERING_LAYER_MASK
    #define DEFAULT_RENDERING_LAYER_MASK 0x00000001u
#endif

uint GetMeshRenderingLayerDefault()
{
    uint mask = GetMeshRenderingLayer();
    return (mask == 0u) ? DEFAULT_RENDERING_LAYER_MASK : mask;
}

float4 EncodeMeshRenderingLayer(uint renderingLayerMask)
{
    float encoded = saturate((float)(renderingLayerMask & 0xFFu) / 255.0);
    return float4(encoded, 0.0, 0.0, 1.0);
}

uint DecodeMeshRenderingLayerMask(float encodedValue)
{
    return (uint)round(saturate(encodedValue) * 255.0);
}

bool IsMatchingLightLayer(uint lightLayers, uint renderingLayers)
{
#if defined(_LIGHT_LAYERS)
    return (lightLayers & renderingLayers) != 0u;
#else
    return true;
#endif
}

#endif
