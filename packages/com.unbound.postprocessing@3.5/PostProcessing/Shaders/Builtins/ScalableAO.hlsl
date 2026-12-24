#ifndef UNBOUND_POSTFX_SCALABLEAO_HLSL
#define UNBOUND_POSTFX_SCALABLEAO_HLSL

#include "../StdLib.hlsl"

TEXTURE2D_SAMPLER2D(_MainTex, sampler_MainTex);
TEXTURE2D_SAMPLER2D(_CameraDepthTexture, sampler_CameraDepthTexture);
TEXTURE2D_SAMPLER2D(_SAOcclusionTexture, sampler_SAOcclusionTexture);
float4 _MainTex_TexelSize;
float4 _CameraDepthTexture_TexelSize;
float4 _DepthTexelSize;
float4 _AOParams;    // x: intensity, y: radius, z: downsampleScale, w: sampleCount
float4 _AOColor;
float4 _UVToView;    // xy: scale, zw: offset
float4 _AOProjInfo;  // x: near, y: far, z: tanHalfFov, w: isOrtho (0 or 1)

float SampleEyeDepth(float2 uv, out float linear01)
{
    float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, sampler_CameraDepthTexture, saturate(uv));
    if (_AOProjInfo.w > 0.5)
    {
    #if defined(UNITY_REVERSED_Z)
        linear01 = 1.0 - raw;
    #else
        linear01 = raw;
    #endif
        return lerp(_AOProjInfo.x, _AOProjInfo.y, linear01);
    }
    linear01 = Linear01Depth(raw);
    return LinearEyeDepth(raw);
}

float3 ReconstructViewPos(float2 uv, float eyeDepth)
{
    if (_AOProjInfo.w > 0.5)
        return float3(uv * _UVToView.xy + _UVToView.zw, eyeDepth);
    return float3((uv * _UVToView.xy + _UVToView.zw) * eyeDepth, eyeDepth);
}

float3 ReconstructViewNormal(float2 uv, float3 centerPos, float2 texelSize)
{
    float l01;
    float dL1 = SampleEyeDepth(uv - float2(texelSize.x, 0.0), l01);
    float dL2 = SampleEyeDepth(uv - float2(2.0 * texelSize.x, 0.0), l01);
    float dR1 = SampleEyeDepth(uv + float2(texelSize.x, 0.0), l01);
    float dR2 = SampleEyeDepth(uv + float2(2.0 * texelSize.x, 0.0), l01);
    float dD1 = SampleEyeDepth(uv - float2(0.0, texelSize.y), l01);
    float dD2 = SampleEyeDepth(uv - float2(0.0, 2.0 * texelSize.y), l01);
    float dU1 = SampleEyeDepth(uv + float2(0.0, texelSize.y), l01);
    float dU2 = SampleEyeDepth(uv + float2(0.0, 2.0 * texelSize.y), l01);

    // 1/z is strictly linear in screen space across ANY planar polygon at ANY angle!
    // Picking the side with smaller 2nd-order 1/z curvature reconstructs exact face normals
    // right up to 1px of convex corners, concave creases, and silhouettes.
    float iz0 = 1.0 / max(centerPos.z, 1e-4);
    float errL = abs((iz0 - 1.0 / max(dL1, 1e-4)) - (1.0 / max(dL1, 1e-4) - 1.0 / max(dL2, 1e-4)));
    float errR = abs((1.0 / max(dR2, 1e-4) - 1.0 / max(dR1, 1e-4)) - (1.0 / max(dR1, 1e-4) - iz0));
    float errD = abs((iz0 - 1.0 / max(dD1, 1e-4)) - (1.0 / max(dD1, 1e-4) - 1.0 / max(dD2, 1e-4)));
    float errU = abs((1.0 / max(dU2, 1e-4) - 1.0 / max(dU1, 1e-4)) - (1.0 / max(dU1, 1e-4) - iz0));

    float3 posL = ReconstructViewPos(uv - float2(texelSize.x, 0.0), dL1);
    float3 posR = ReconstructViewPos(uv + float2(texelSize.x, 0.0), dR1);
    float3 posD = ReconstructViewPos(uv - float2(0.0, texelSize.y), dD1);
    float3 posU = ReconstructViewPos(uv + float2(0.0, texelSize.y), dU1);

    float3 dPdx = (errR < errL) ? (posR - centerPos) : (centerPos - posL);
    float3 dPdy = (errU < errD) ? (posU - centerPos) : (centerPos - posD);

    float3 n = cross(dPdx, dPdy);
    float lenSq = dot(n, n);
    if (lenSq < 1e-12)
        return float3(0.0, 0.0, -1.0);
    n *= rsqrt(lenSq);
    // Any visible front-facing surface normal must face toward the camera ray (-centerPos), i.e., dot(n, centerPos) < 0
    if (dot(n, centerPos) > 0.0)
        n = -n;
    return n;
}

// High-frequency non-periodic integer pixel hash (eliminates regular crosshatch/grid patterns at both half-res and full-res)
float HashPixelAngle(float2 fragCoord)
{
    uint2 p = uint2(fragCoord);
    uint h = (p.x * 1664525u + 1013904223u) ^ (p.y * 22695477u + 1u);
    h ^= (h >> 16);
    h *= 2246822519u;
    h ^= (h >> 13);
    return float(h & 0xFFFFu) * (TWO_PI / 65536.0);
}

float4 FragAO(VaryingsDefault i) : SV_Target
{
    float2 depthTexel = _DepthTexelSize.xy;
    if (depthTexel.x <= 1e-6 || depthTexel.y <= 1e-6)
        depthTexel = float2(1.0 / max(_ScreenParams.x, 1.0), 1.0 / max(_ScreenParams.y, 1.0));

    // Snap centerUV to exact depth-buffer texel center (eliminates half-res / point-sampling ray mismatch)
    float2 centerUV = (floor(saturate(i.texcoord) / depthTexel) + 0.5) * depthTexel;

    float linear01;
    float centerDepth = SampleEyeDepth(centerUV, linear01);
    if (linear01 >= 0.9995 || centerDepth <= 1e-4)
        return float4(1.0, 0.0, 0.0, 1.0);

    float3 centerPos = ReconstructViewPos(centerUV, centerDepth);
    float3 centerNormal = ReconstructViewNormal(centerUV, centerPos, depthTexel);

    // Morgan McGuire public BSD Alchemy / Scalable Ambient Obscurance (HPG 2012):
    // Scale-invariant world-space radius falloff + epsilon regularization + contrast power.
    float radius = max(_AOParams.y, 1e-3);
    float r2 = radius * radius;
    float invR2 = 1.0 / r2;
    float bias = 0.002 * centerDepth + 0.0005;
    float eps = 0.03 * r2;

    // Project world-space radius to UV radius (generous upper cap so near geometry keeps true world radius)
    float2 screenRadiusUV;
    if (_AOProjInfo.w > 0.5)
        screenRadiusUV = float2(radius / max(abs(_UVToView.x), 1e-3), radius / max(abs(_UVToView.y), 1e-3));
    else
        screenRadiusUV = float2(radius / max(abs(_UVToView.x) * centerDepth, 1e-3), radius / max(abs(_UVToView.y) * centerDepth, 1e-3));
    screenRadiusUV = clamp(screenRadiusUV, depthTexel * 1.5, float2(0.35, 0.35));

    int samples = clamp(int(_AOParams.w), 4, 12);
    float randomAngle = HashPixelAngle(i.vertex.xy);
    const float kGoldenAngle = 2.39996323;

    float occ = 0.0;
    for (int s = 0; s < samples; s++)
    {
        float alpha = (float(s) + 0.5) / float(samples);
        float rFrac = sqrt(alpha);
        float angle = float(s) * kGoldenAngle + randomAngle;
        float2 offsetUV = float2(cos(angle), sin(angle)) * (rFrac * screenRadiusUV);
        float2 sampleUV = (floor(saturate(centerUV + offsetUV) / depthTexel) + 0.5) * depthTexel;

        float sLin01;
        float sampleDepth = SampleEyeDepth(sampleUV, sLin01);
        if (sLin01 >= 0.9995)
            continue;

        float3 samplePos = ReconstructViewPos(sampleUV, sampleDepth);
        float3 v = samplePos - centerPos;
        float vv = dot(v, v);
        if (vv < 1e-6)
            continue;
        float vn = dot(v, centerNormal);

        float f = max(1.0 - vv * invR2, 0.0);
        float horizonCos = vn * rsqrt(vv);
        float grazingGuard = smoothstep(0.04, 0.14, horizonCos);
        occ += (f * f) * grazingGuard * max((vn - bias) / (vv + eps), 0.0);
    }

    float rawAO = saturate(1.0 - (13.5 * radius / float(samples)) * occ);
    float ao = PositivePow(rawAO, max(_AOParams.x, 0.0));
    // Pack (ao, normal.x, normal.y, linear01Depth) for normal+depth cross-bilateral blur
    return float4(ao, centerNormal.x, centerNormal.y, linear01);
}

float3 UnpackViewNormal(float2 nxy)
{
    float nz = -sqrt(max(1.0 - dot(nxy, nxy), 0.0));
    return float3(nxy, nz);
}

float4 BilateralBlur(float2 uv, float2 axisStep)
{
    // 9-tap separable Gaussian cross-bilateral blur weighting by BOTH normal similarity AND relative depth
    static const float weights[5] = { 0.227027, 0.194595, 0.121622, 0.054054, 0.016216 };
    float4 center = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
    float3 centerN = UnpackViewNormal(center.yz);
    float invDepth = 1.0 / max(center.w, 0.005);
    float aoSum = center.x * weights[0];
    float wSum = weights[0];

    [unroll]
    for (int k = 1; k <= 4; k++)
    {
        float2 off = axisStep * float(k);
        float4 sPos = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uv + off));
        float4 sNeg = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uv - off));

        float dzPos = abs(sPos.w - center.w) * invDepth * 35.0;
        float dzNeg = abs(sNeg.w - center.w) * invDepth * 35.0;

        float nPos = pow(saturate(dot(centerN, UnpackViewNormal(sPos.yz))), 8.0);
        float nNeg = pow(saturate(dot(centerN, UnpackViewNormal(sNeg.yz))), 8.0);

        float wPos = weights[k] * exp(-dzPos * dzPos) * nPos;
        float wNeg = weights[k] * exp(-dzNeg * dzNeg) * nNeg;

        aoSum += sPos.x * wPos + sNeg.x * wNeg;
        wSum += wPos + wNeg;
    }

    return float4(aoSum / max(wSum, 1e-5), center.y, center.z, center.w);
}

float4 FragBlurH(VaryingsDefault i) : SV_Target
{
    float scale = 1.0 / max(_AOParams.z, 0.5);
    float stepX = ((_DepthTexelSize.x > 1e-6) ? _DepthTexelSize.x : _MainTex_TexelSize.x) * scale;
    return BilateralBlur(i.texcoord, float2(stepX, 0.0));
}

float4 FragBlurV(VaryingsDefault i) : SV_Target
{
    float scale = 1.0 / max(_AOParams.z, 0.5);
    float stepY = ((_DepthTexelSize.y > 1e-6) ? _DepthTexelSize.y : _MainTex_TexelSize.y) * scale;
    return BilateralBlur(i.texcoord, float2(0.0, stepY));
}

float4 FragComposite(VaryingsDefault i) : SV_Target
{
    float ao = saturate(SAMPLE_TEXTURE2D(_SAOcclusionTexture, sampler_SAOcclusionTexture, i.texcoord).r);
#if defined(UNITY_COLORSPACE_GAMMA)
    ao = PositivePow(ao, 1.0 / 2.2);
#endif
    return float4(lerp(_AOColor.rgb, float3(1.0, 1.0, 1.0), ao), 1.0);
}

#endif
