// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

#ifndef UNBOUND_RECORDER_PACKING_INCLUDED
#define UNBOUND_RECORDER_PACKING_INCLUDED

#include "CUColorConversions.cginc"

// Packs two horizontally adjacent RGB pixels into 8-bit 4:2:2 '2vuy' (Cb, Y0, Cr, Y1)
inline float4 CU_PackRGBPairTo2vuy8Bit(float3 rgb0, float3 rgb1)
{
    float3 ycc0 = CU_RGBToYCbCr709Studio(rgb0);
    float3 ycc1 = CU_RGBToYCbCr709Studio(rgb1);
    float cbAvg = 0.5 * (ycc0.y + ycc1.y);
    float crAvg = 0.5 * (ycc0.z + ycc1.z);
    return float4(cbAvg, ycc0.x, crAvg, ycc1.x);
}

// Packs an RGBA pixel into 4:4:4:4 AYCbCr normalized channels (A, Y, Cb, Cr) for 16-bit RGBA64 targets
inline float4 CU_PackRGBAToAYCbCr(float4 rgba)
{
    float3 ycc = CU_RGBToYCbCr709Studio(rgba.rgb);
    return float4(saturate(rgba.a), ycc.x, ycc.y, ycc.z);
}

#endif // UNBOUND_RECORDER_PACKING_INCLUDED
