// Clean-room 4-tap bilinear Catmull-Rom / B-spline bicubic filtering for ShaderLibrary/Filtering.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_FILTERING_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_FILTERING_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

// Compute 2-tap bilinear weights and offsets approximating 4-tap cubic B-spline kernel
void BicubicFilterWeights(float f, out float2 w, out float2 o)
{
    float f2 = f * f;
    float f3 = f2 * f;

    float w0 = (1.0 / 6.0) * (-f3 + 3.0 * f2 - 3.0 * f + 1.0);
    float w1 = (1.0 / 6.0) * (3.0 * f3 - 6.0 * f2 + 4.0);
    float w2 = (1.0 / 6.0) * (-3.0 * f3 + 3.0 * f2 + 3.0 * f + 1.0);
    float w3 = (1.0 / 6.0) * f3;

    w.x = w0 + w1;
    w.y = w2 + w3;
    o.x = -1.0 + w1 / max(w.x, 1e-6);
    o.y =  1.0 + w3 / max(w.y, 1e-6);
}

// 4-tap hardware-bilinear bicubic texture sampling (texSize = (width, height, 1/width, 1/height))
float4 SampleTexture2DBicubic(TEXTURE2D_PARAM(tex, smp), float2 coord, float4 texSize, float2 maxCoord, uint unused)
{
    float2 tc = coord * texSize.xy - 0.5;
    float2 f = frac(tc);
    float2 baseCoord = tc - f;

    float2 wx, ox, wy, oy;
    BicubicFilterWeights(f.x, wx, ox);
    BicubicFilterWeights(f.y, wy, oy);

    float2 uv0 = min((baseCoord + float2(ox.x, oy.x) + 0.5) * texSize.zw, maxCoord);
    float2 uv1 = min((baseCoord + float2(ox.y, oy.x) + 0.5) * texSize.zw, maxCoord);
    float2 uv2 = min((baseCoord + float2(ox.x, oy.y) + 0.5) * texSize.zw, maxCoord);
    float2 uv3 = min((baseCoord + float2(ox.y, oy.y) + 0.5) * texSize.zw, maxCoord);

    float4 s0 = SAMPLE_TEXTURE2D_LOD(tex, smp, uv0, 0.0);
    float4 s1 = SAMPLE_TEXTURE2D_LOD(tex, smp, uv1, 0.0);
    float4 s2 = SAMPLE_TEXTURE2D_LOD(tex, smp, uv2, 0.0);
    float4 s3 = SAMPLE_TEXTURE2D_LOD(tex, smp, uv3, 0.0);

    return (s0 * wx.x + s1 * wx.y) * wy.x + (s2 * wx.x + s3 * wx.y) * wy.y;
}

float4 SampleTexture2DBicubic(TEXTURE2D_PARAM(tex, smp), float2 coord, float4 texSize)
{
    return SampleTexture2DBicubic(TEXTURE2D_ARGS(tex, smp), coord, texSize, float2(1.0, 1.0) - 0.5 * texSize.zw, 0u);
}

#endif
