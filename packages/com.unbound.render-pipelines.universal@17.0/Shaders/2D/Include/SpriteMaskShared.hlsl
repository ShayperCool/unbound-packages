#ifndef UNBOUND_URP_SPRITE_MASK_SHARED_INCLUDED
#define UNBOUND_URP_SPRITE_MASK_SHARED_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

half4 SpriteMaskShared(half4 color, half alphaCutoff)
{
    clip(color.a - alphaCutoff);
    return color;
}

#endif
