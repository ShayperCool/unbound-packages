// Clean-room HDR display colorimetry and ST.2084 PQ transfer helpers for ShaderLibrary/HDROutput.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_HDROUTPUT_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_HDROUTPUT_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SDF2D.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/ACES.hlsl"

// CIE 1931 XYZ <-> Rec.2020 D65 matrices (ITU-R BT.2020)
static const float3x3 Rec2020_2_XYZ_MAT = float3x3(
    0.6369580, 0.1446169, 0.1688810,
    0.2627002, 0.6779981, 0.0593017,
    0.0000000, 0.0280727, 1.0609851
);

static const float3x3 XYZ_2_Rec2020_MAT = float3x3(
     1.7166512, -0.3556708, -0.2533663,
    -0.6666844,  1.6164812,  0.0157685,
     0.0176399, -0.0427706,  0.9421031
);

// CIE 1931 XYZ <-> Display P3 D65 matrices
static const float3x3 P3D65_2_XYZ_MAT = float3x3(
    0.4865709, 0.2656677, 0.1982173,
    0.2289746, 0.6917385, 0.0792869,
    0.0000000, 0.0451134, 1.0439444
);

static const float3x3 XYZ_2_P3D65_MAT = float3x3(
     2.4934969, -0.9313836, -0.4027108,
    -0.8294890,  1.7626641,  0.0236247,
     0.0358458, -0.0761724,  0.9568845
);

float2 XYZtoxy(float3 XYZ)
{
    float sum = max(XYZ.x + XYZ.y + XYZ.z, 1e-10);
    return float2(XYZ.x / sum, XYZ.y / sum);
}

float3 xyYtoXYZ(float3 xyY)
{
    float y = max(xyY.y, 1e-10);
    return float3(xyY.x * xyY.z / y, xyY.z, (1.0 - xyY.x - xyY.y) * xyY.z / y);
}

float3 RotateOutputSpaceToXYZ(float3 color, int colorGamut)
{
    if (colorGamut == 1) // Rec2020
        return mul(Rec2020_2_XYZ_MAT, color);
    if (colorGamut == 2) // DisplayP3
        return mul(P3D65_2_XYZ_MAT, color);
    return mul(sRGB_2_XYZ_MAT, color);
}

float3 RotateOutputSpaceToXYZ(float3 color)
{
    return mul(sRGB_2_XYZ_MAT, color);
}

float3 RotateXYZToOutputSpace(float3 XYZ, int colorGamut)
{
    if (colorGamut == 1)
        return mul(XYZ_2_Rec2020_MAT, XYZ);
    if (colorGamut == 2)
        return mul(XYZ_2_P3D65_MAT, XYZ);
    return mul(XYZ_2_sRGB_MAT, XYZ);
}

float3 RotateXYZToOutputSpace(float3 XYZ)
{
    return mul(XYZ_2_sRGB_MAT, XYZ);
}

// SMPTE ST.2084 Perceptual Quantizer (PQ) EOTF / OETF (10000 nits peak)
float3 LinearToPQ(float3 linearColor, float maxNits = 10000.0)
{
    const float m1 = 0.1593017578125;
    const float m2 = 78.84375;
    const float c1 = 0.8359375;
    const float c2 = 18.8515625;
    const float c3 = 18.6875;
    float3 Y = saturate(linearColor / maxNits);
    float3 Ym1 = PositivePow(Y, m1);
    return PositivePow((c1 + c2 * Ym1) / (1.0 + c3 * Ym1), m2);
}

float3 PQToLinear(float3 pqColor, float maxNits = 10000.0)
{
    const float m1 = 0.1593017578125;
    const float m2 = 78.84375;
    const float c1 = 0.8359375;
    const float c2 = 18.8515625;
    const float c3 = 18.6875;
    float3 Ep = PositivePow(saturate(pqColor), 1.0 / m2);
    float3 num = max(Ep - c1, 0.0);
    float3 den = max(c2 - c3 * Ep, FLT_EPS);
    return PositivePow(num / den, 1.0 / m1) * maxNits;
}

#endif
