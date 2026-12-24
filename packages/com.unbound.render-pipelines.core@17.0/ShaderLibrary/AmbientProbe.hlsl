// Clean-room Ambient Probe evaluation helper for ShaderLibrary/AmbientProbe.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_AMBIENTPROBE_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_AMBIENTPROBE_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SphericalHarmonics.hlsl"

#ifndef UNBOUND_AMBIENT_PROBE_DEFINED
#define UNBOUND_AMBIENT_PROBE_DEFINED
float3 EvaluateAmbientProbe(float3 normalWS)
{
    float4 sh[7];
#if defined(UNITY_DOTS_INSTANCING_ENABLED)
    DotsAmbientProbe(sh);
#else
    sh[0] = unity_SHAr;
    sh[1] = unity_SHAg;
    sh[2] = unity_SHAb;
    sh[3] = unity_SHBr;
    sh[4] = unity_SHBg;
    sh[5] = unity_SHBb;
    sh[6] = unity_SHC;
#endif
    return SampleSH9(sh, normalWS);
}

float3 EvaluateAmbientProbeSRGB(float3 normalWS)
{
    return EvaluateAmbientProbe(normalWS);
}
#endif

float3 SampleSH(float3 normalWS)
{
    return EvaluateAmbientProbe(normalWS);
}

#endif
