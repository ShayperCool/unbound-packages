// Clean-room 2D Morton (Z-order) curve helpers for ShaderLibrary/SpaceFillingCurves.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_SPACEFILLINGCURVES_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_SPACEFILLINGCURVES_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

uint Part1By1(uint x)
{
    x &= 0x0000FFFFu;
    x = (x ^ (x << 8u)) & 0x00FF00FFu;
    x = (x ^ (x << 4u)) & 0x0F0F0F0Fu;
    x = (x ^ (x << 2u)) & 0x33333333u;
    x = (x ^ (x << 1u)) & 0x55555555u;
    return x;
}

uint Compact1By1(uint x)
{
    x &= 0x55555555u;
    x = (x ^ (x >> 1u)) & 0x33333333u;
    x = (x ^ (x >> 2u)) & 0x0F0F0F0Fu;
    x = (x ^ (x >> 4u)) & 0x00FF00FFu;
    x = (x ^ (x >> 8u)) & 0x0000FFFFu;
    return x;
}

uint EncodeMorton2D(uint2 coord)
{
    return Part1By1(coord.x) | (Part1By1(coord.y) << 1u);
}

uint2 DecodeMorton2D(uint code)
{
    return uint2(Compact1By1(code), Compact1By1(code >> 1u));
}

#endif
