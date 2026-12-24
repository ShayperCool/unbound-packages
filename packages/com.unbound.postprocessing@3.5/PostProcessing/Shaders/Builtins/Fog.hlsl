#ifndef UNBOUND_POSTFX_FOG_HLSL
#define UNBOUND_POSTFX_FOG_HLSL

float4 _FogColor;
float3 _FogParams;

float ComputeFogFactor(float z)
{
    float fog = 0.0;
#if defined(FOG_LINEAR)
    fog = saturate((_FogParams.z - z) / max(_FogParams.z - _FogParams.y, 1e-4));
#elif defined(FOG_EXP)
    fog = exp2(-_FogParams.x * z * 1.44269504);
#elif defined(FOG_EXP2)
    float f = _FogParams.x * z;
    fog = exp2(-f * f * 1.44269504);
#else
    fog = 1.0;
#endif
    return saturate(fog);
}

#endif
