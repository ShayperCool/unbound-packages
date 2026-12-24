#ifndef UNBOUND_CORE_HAMMERSLEY_INCLUDED
#define UNBOUND_CORE_HAMMERSLEY_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

uint BitFieldReverse(uint x)
{
    x = ((x & 0x55555555u) << 1u) | ((x & 0xAAAAAAAAu) >> 1u);
    x = ((x & 0x33333333u) << 2u) | ((x & 0xCCCCCCCCu) >> 2u);
    x = ((x & 0x0F0F0F0Fu) << 4u) | ((x & 0xF0F0F0F0u) >> 4u);
    x = ((x & 0x00FF00FFu) << 8u) | ((x & 0xFF00FF00u) >> 8u);
    return (x << 16u) | (x >> 16u);
}

float VanDerCorputBase2(uint i)
{
    return float(BitFieldReverse(i)) * 2.3283064365386963e-10;
}

float2 Hammersley2d(uint i, uint maxSampleCount)
{
    return float2(float(i) / float(max(maxSampleCount, 1u)), VanDerCorputBase2(i));
}

float2 Hammersley2dSeq(uint i, uint sequenceLength)
{
    return Hammersley2d(i, sequenceLength);
}

#endif
