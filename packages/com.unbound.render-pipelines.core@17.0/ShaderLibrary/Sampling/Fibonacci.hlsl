#ifndef UNBOUND_CORE_FIBONACCI_INCLUDED
#define UNBOUND_CORE_FIBONACCI_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float2 Fibonacci2d(uint i, uint nbSample)
{
    const float goldenRatio = 1.6180339887498948482;
    return float2((float(i) + 0.5) / float(max(nbSample, 1u)), frac(float(i) * goldenRatio));
}

#endif
