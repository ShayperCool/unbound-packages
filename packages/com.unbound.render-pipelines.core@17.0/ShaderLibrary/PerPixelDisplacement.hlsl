// Clean-room parallax occlusion mapping helpers for ShaderLibrary/PerPixelDisplacement.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_PERPIXELDISPLACEMENT_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_PERPIXELDISPLACEMENT_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float2 ComputePerPixelHeightDisplacement(float2 texOffsetCurrent, float2 texOffsetPerStep, int numSteps, float heightSample)
{
    float t = saturate(1.0 - heightSample);
    return texOffsetCurrent + texOffsetPerStep * (t * float(max(numSteps, 1)));
}

#endif
