// Clean-room edge-adaptive spatial upsampling and sharpening (Runtime/PostProcessing/Shaders/ffx_fsr1.hlsl).
#ifndef UNBOUND_CORE_FFX_FSR1_INCLUDED
#define UNBOUND_CORE_FFX_FSR1_INCLUDED

#include "Packages/com.unity.render-pipelines.core/Runtime/PostProcessing/Shaders/ffx_a.hlsl"

// Edge-directed Lanczos-2 directional reconstruction kernel.
float _UnboundEasuWeight(float2 offset, float2 dir, float2 len2, float lobe, float clp)
{
    float2 v = float2(
        offset.x * dir.x + offset.y * dir.y,
        offset.x * (-dir.y) + offset.y * dir.x
    );
    v *= len2;
    float d2 = min(dot(v, v), clp);
    float wB = 0.4 * d2 - 1.0;
    float wA = lobe * d2 - 1.0;
    wB *= wB;
    wA *= wA;
    wB = (25.0 / 16.0) * wB - (25.0 / 16.0 - 1.0);
    return wB * wA;
}

float3 _UnboundApplyEasuCore(
    float3 c00, float3 c10, float3 c01, float3 c11,
    float3 cL, float3 cR, float3 cT, float3 cB,
    float2 f)
{
    float lC = dot(c00, float3(0.25, 0.5, 0.25));
    float lL = dot(cL, float3(0.25, 0.5, 0.25));
    float lR = dot(cR, float3(0.25, 0.5, 0.25));
    float lT = dot(cT, float3(0.25, 0.5, 0.25));
    float lB = dot(cB, float3(0.25, 0.5, 0.25));

    float2 grad = float2(lR - lL, lB - lT);
    float gradLen = length(grad);
    float2 dir = gradLen > 1e-4 ? (grad / gradLen) : float2(1.0, 0.0);
    float stretch = 1.0 / max(max(abs(dir.x), abs(dir.y)), 1e-4);
    float aniso = saturate(gradLen * 4.0);
    float2 len2 = float2(1.0 + (stretch - 1.0) * aniso, 1.0 - 0.5 * aniso);
    float lobe = 0.5 - 0.29 * aniso;
    float clp = rcp(max(lobe, 1e-3));

    float w00 = _UnboundEasuWeight(float2(0.0, 0.0) - f, dir, len2, lobe, clp);
    float w10 = _UnboundEasuWeight(float2(1.0, 0.0) - f, dir, len2, lobe, clp);
    float w01 = _UnboundEasuWeight(float2(0.0, 1.0) - f, dir, len2, lobe, clp);
    float w11 = _UnboundEasuWeight(float2(1.0, 1.0) - f, dir, len2, lobe, clp);

    float wSum = w00 + w10 + w01 + w11;
    float3 col = (c00 * w00 + c10 * w10 + c01 * w01 + c11 * w11) / max(abs(wSum), 1e-5);
    float3 minC = min(min(c00, c10), min(c01, c11));
    float3 maxC = max(max(c00, c10), max(c01, c11));
    return clamp(col, minC, maxC);
}

#endif
