#ifndef UNBOUND_SAMPLING_COMMON_HLSL
#define UNBOUND_SAMPLING_COMMON_HLSL

#define SOBOL_DIMS 1024u
#define SOBOL_SIZE 52u

float SamplingUintToFloat01(uint x)
{
    return asfloat(0x3F800000u | (x >> 9u)) - 1.0f;
}

#endif
