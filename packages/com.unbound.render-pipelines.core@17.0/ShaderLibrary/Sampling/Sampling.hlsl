#ifndef UNBOUND_CORE_SAMPLING_INCLUDED
#define UNBOUND_CORE_SAMPLING_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Sampling/Hammersley.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Sampling/Fibonacci.hlsl"

float3 SampleHemisphereCosine(float u1, float u2, float3 normal)
{
    float r = sqrt(saturate(u1));
    float phi = TWO_PI * u2;
    float3 localDir = float3(r * cos(phi), r * sin(phi), sqrt(max(1.0 - u1, 0.0)));
    float3 up = abs(normal.z) < 0.999 ? float3(0.0, 0.0, 1.0) : float3(1.0, 0.0, 0.0);
    float3 tangent = SafeNormalize(cross(up, normal));
    float3 bitangent = cross(normal, tangent);
    return tangent * localDir.x + bitangent * localDir.y + normal * localDir.z;
}

#endif
