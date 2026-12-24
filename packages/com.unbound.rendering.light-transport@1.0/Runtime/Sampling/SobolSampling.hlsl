#ifndef UNBOUND_SOBOL_SAMPLING_HLSL
#define UNBOUND_SOBOL_SAMPLING_HLSL

#include "Common.hlsl"
#include "Hashes.hlsl"
#include "SamplingResources.hlsl"

uint SobolSampleUint(uint index, uint dimension)
{
    uint dim = dimension % SOBOL_DIMS;
    uint offset = dim * SOBOL_SIZE;
    uint result = 0u;
    uint idx = index;
    for (uint bit = 0u; bit < 32u && idx != 0u; bit++, idx >>= 1u)
    {
        if ((idx & 1u) != 0u)
            result ^= _SobolMatricesBuffer[offset + bit];
    }
    return result;
}

float SobolSampleFloat(uint index, uint dimension, uint scramble = 0u)
{
    uint v = SobolSampleUint(index, dimension);
    if (scramble != 0u)
        v = SamplingOwenScramble(v, scramble);
    return SamplingUintToFloat01(v);
}

#endif
