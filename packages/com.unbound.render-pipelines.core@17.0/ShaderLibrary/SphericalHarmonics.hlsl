// Clean-room Spherical Harmonics evaluation helpers for ShaderLibrary/SphericalHarmonics.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_SPHERICALHARMONICS_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_SPHERICALHARMONICS_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

// Evaluate L0 + L1 linear spherical harmonics from Unity polynomial coefficients (x, y, z, L0)
real3 SHEvalLinearL0L1(real3 N, real4 shAr, real4 shAg, real4 shAb)
{
    real4 vA = real4(N, 1.0);
    real3 x1;
    x1.r = dot(shAr, vA);
    x1.g = dot(shAg, vA);
    x1.b = dot(shAb, vA);
    return x1;
}

// Evaluate L1 linear spherical harmonics where basis & cosine lobe factors are pre-folded into (x, y, z)
real3 SHEvalLinearL1(real3 N, real3 shAr, real3 shAg, real3 shAb)
{
    real3 x1;
    x1.r = dot(shAr, N);
    x1.g = dot(shAg, N);
    x1.b = dot(shAb, N);
    return x1;
}

// Evaluate L2 linear spherical harmonics from Unity polynomial coefficients
real3 SHEvalLinearL2(real3 N, real4 shBr, real4 shBg, real4 shBb, real4 shC)
{
    real3 x2;
    real4 vB = N.xyzz * N.yzzx;
    x2.r = dot(shBr, vB);
    x2.g = dot(shBg, vB);
    x2.b = dot(shBb, vB);

    real vC = N.x * N.x - N.y * N.y;
    real3 x3 = shC.rgb * vC;
    return x2 + x3;
}

// Evaluate full L0 + L1 + L2 spherical harmonics
real3 SampleSH9(real4 SHCoefficients[7], real3 N)
{
    real3 res = SHEvalLinearL0L1(N, SHCoefficients[0], SHCoefficients[1], SHCoefficients[2]);
    res += SHEvalLinearL2(N, SHCoefficients[3], SHCoefficients[4], SHCoefficients[5], SHCoefficients[6]);
    res = max(res, real3(0.0, 0.0, 0.0));
#ifdef UNITY_COLORSPACE_GAMMA
    res = LinearToSRGB(res);
#endif
    return res;
}

#endif
