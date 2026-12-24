// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

#ifndef UNBOUND_RECORDER_COLOR_CONVERSIONS_INCLUDED
#define UNBOUND_RECORDER_COLOR_CONVERSIONS_INCLUDED

// IEC 61966-2-1 sRGB <-> Linear transfer functions
inline float CU_LinearToSRGBChannel(float c)
{
    c = max(c, 0.0);
    return (c <= 0.0031308) ? (c * 12.92) : (1.055 * pow(c, 1.0 / 2.4) - 0.055);
}

inline float CU_SRGBToLinearChannel(float c)
{
    c = max(c, 0.0);
    return (c <= 0.04045) ? (c / 12.92) : pow((c + 0.055) / 1.055, 2.4);
}

inline float3 CU_LinearToSRGB(float3 rgb)
{
    return float3(
        CU_LinearToSRGBChannel(rgb.r),
        CU_LinearToSRGBChannel(rgb.g),
        CU_LinearToSRGBChannel(rgb.b));
}

inline float3 CU_SRGBToLinear(float3 rgb)
{
    return float3(
        CU_SRGBToLinearChannel(rgb.r),
        CU_SRGBToLinearChannel(rgb.g),
        CU_SRGBToLinearChannel(rgb.b));
}

// ITU-R BT.709 (Rec.709) RGB [0..1] to studio-range YCbCr normalized [0..1]
// Kr = 0.2126, Kg = 0.7152, Kb = 0.0722
inline float3 CU_RGBToYCbCr709Studio(float3 rgb)
{
    rgb = saturate(rgb);
    float y  =  0.2126 * rgb.r + 0.7152 * rgb.g + 0.0722 * rgb.b;
    float cb = (rgb.b - y) / (2.0 * (1.0 - 0.0722));
    float cr = (rgb.r - y) / (2.0 * (1.0 - 0.2126));

    // Studio range (8-bit: Y in [16..235], Cb/Cr in [16..240])
    float yStudio  = (16.0  + 219.0 * y)  / 255.0;
    float cbStudio = (128.0 + 224.0 * cb) / 255.0;
    float crStudio = (128.0 + 224.0 * cr) / 255.0;
    return float3(yStudio, cbStudio, crStudio);
}

// ITU-R BT.709 studio-range YCbCr [0..1] to RGB [0..1]
inline float3 CU_YCbCr709StudioToRGB(float3 ycbcr)
{
    float y  = (ycbcr.x * 255.0 - 16.0)  / 219.0;
    float cb = (ycbcr.y * 255.0 - 128.0) / 224.0;
    float cr = (ycbcr.z * 255.0 - 128.0) / 224.0;

    float r = y + 1.5748 * cr;
    float g = y - 0.187324 * cb - 0.468124 * cr;
    float b = y + 1.8556 * cb;
    return saturate(float3(r, g, b));
}

#endif // UNBOUND_RECORDER_COLOR_CONVERSIONS_INCLUDED
